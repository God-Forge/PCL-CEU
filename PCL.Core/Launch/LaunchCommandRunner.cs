using System.Diagnostics;

namespace PCL.Core.Launch;

/// <summary>命令执行结果。</summary>
public sealed class LaunchCommandResult {

    public bool Started { get; init; }
    public int ExitCode { get; init; }
    public string? Error { get; init; }
    public bool Waited { get; init; }

    /// <summary>标准输出摘要（截断后），便于排查命令执行情况。</summary>
    public string? Output { get; init; }

    public bool Success => Started && Error is null;

}

/// <summary>
/// 执行启动前后的自定义命令。命令通过 cmd.exe 执行以支持管道与重定向，
/// 工作目录固定为实例目录（与 VB 版一致）。
/// </summary>
public static class LaunchCommandRunner {

    /// <summary>输出保留的最大字符数，避免命令刷屏时占满内存。</summary>
    private const int MaxOutputLength = 4000;

    /// <summary>
    /// 执行一条命令。<paramref name="wait"/> 为真时等待其结束并返回退出码，
    /// 否则立即返回（适合启动游戏后再执行的场景）。
    /// </summary>
    public static async Task<LaunchCommandResult> RunAsync(
        string? command,
        string workingDirectory,
        bool wait,
        int timeoutSeconds = 120,
        CancellationToken cancellationToken = default) {
        if (string.IsNullOrWhiteSpace(command)) {
            return new LaunchCommandResult { Started = false, Error = "命令为空" };
        }
        var startInfo = new ProcessStartInfo("cmd.exe") {
            Arguments = "/c " + command,
            WorkingDirectory = string.IsNullOrWhiteSpace(workingDirectory) ? AppContext.BaseDirectory : workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            // 只在需要等待时重定向：不等待时若重定向并立即释放进程对象，
            // 子进程后续写输出会失败
            RedirectStandardOutput = wait,
            RedirectStandardError = wait
        };
        try {
            using var process = new Process { StartInfo = startInfo };
            if (!process.Start()) {
                return new LaunchCommandResult { Started = false, Error = "无法启动进程" };
            }
            if (!wait) {
                return new LaunchCommandResult { Started = true, ExitCode = 0, Waited = false };
            }
            // 必须与等待并行读取：输出超过管道缓冲区时子进程会阻塞在写 stdout 上，
            // 永远退不出来，只能等超时被强杀
            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, timeoutSeconds)));
            try {
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            } catch (OperationCanceledException) {
                try { if (!process.HasExited) process.Kill(true); } catch { /* 忽略 */ }
                if (cancellationToken.IsCancellationRequested) throw;
                return new LaunchCommandResult { Started = true, Waited = true, Error = "执行超时" };
            }

            // 进程已退出，读取任务会随管道关闭结束；给个上限避免个别情况下卡住
            string output;
            try {
                var combined = await Task.WhenAll([stdoutTask, stderrTask])
                    .WaitAsync(TimeSpan.FromSeconds(5))
                    .ConfigureAwait(false);
                output = string.Join(Environment.NewLine,
                    combined.Where(text => !string.IsNullOrWhiteSpace(text)));
            } catch (TimeoutException) {
                output = "";
            }
            if (output.Length > MaxOutputLength) output = output[..MaxOutputLength] + "…";

            return new LaunchCommandResult {
                Started = true,
                ExitCode = process.ExitCode,
                Waited = true,
                Output = output
            };
        } catch (Exception ex) when (ex is not OutOfMemoryException) {
            Logger.Warn(ex, "执行启动命令失败：" + command);
            return new LaunchCommandResult { Started = false, Error = ex.Message };
        }
    }

}
