using PCL.Core.Launch;

namespace PCL.Core.Tests;

public class LaunchCommandRunnerOutputTests {

    private static string TempDir() {
        var dir = Path.Combine(Path.GetTempPath(), "pcl-cmd-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Test]
    public async Task 大量输出不会导致超时() {
        // 3000 行 × 40 字符 ≈ 120KB，远超管道缓冲区（约 4KB）。
        // 修复前子进程会阻塞在写 stdout 上，只能等超时被强杀。
        var dir = TempDir();
        try {
            var command = "for /L %i in (1,1,3000) do @echo 1234567890123456789012345678901234567890";
            var result = await LaunchCommandRunner.RunAsync(command, dir, wait: true, timeoutSeconds: 20);

            await Assert.That(result.Started).IsTrue();
            await Assert.That(result.Error).IsNull();
            await Assert.That(result.ExitCode).IsEqualTo(0);
            await Assert.That(result.Waited).IsTrue();
            // 输出被截断保存，但必须确实读到了内容
            await Assert.That(string.IsNullOrWhiteSpace(result.Output)).IsFalse();
            await Assert.That(result.Output!.Length).IsLessThanOrEqualTo(4001);
        } finally {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Test]
    public async Task 捕获标准输出内容() {
        var dir = TempDir();
        try {
            var result = await LaunchCommandRunner.RunAsync("echo hello-pcl", dir, wait: true, timeoutSeconds: 15);
            await Assert.That(result.Started).IsTrue();
            await Assert.That(result.Output).Contains("hello-pcl");
        } finally {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Test]
    public async Task 不等待模式立即返回() {
        var dir = TempDir();
        try {
            var result = await LaunchCommandRunner.RunAsync("echo quick", dir, wait: false);
            await Assert.That(result.Started).IsTrue();
            await Assert.That(result.Waited).IsFalse();
        } finally {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Test]
    public async Task 空命令返回错误() {
        var result = await LaunchCommandRunner.RunAsync("   ", Path.GetTempPath(), wait: true);
        await Assert.That(result.Started).IsFalse();
        await Assert.That(result.Error).IsNotNull();
    }

}
