using System.Diagnostics;

namespace PCL.Core.Minecraft;

/// <summary>
/// 进程清理的工具方法。
/// 启动流程里「进程已起来但后续步骤失败」时必须把进程收掉，
/// 否则界面显示启动失败、实际游戏仍在后台运行。
/// </summary>
public static class ProcessCleanup {

    /// <summary>尽力结束进程；进程已退出、已被释放或无权操作时不抛异常。</summary>
    public static bool KillQuietly(Process? process) {
        if (process is null) return false;
        try {
            if (process.HasExited) return false;
            process.Kill(true);
            return true;
        } catch (Exception ex) when (ex is not OutOfMemoryException) {
            Logger.Warn(ex, "结束进程失败");
            return false;
        }
    }

    /// <summary>同上，并释放进程句柄。</summary>
    public static void KillAndDispose(Process? process) {
        if (process is null) return;
        KillQuietly(process);
        try {
            process.Dispose();
        } catch (Exception ex) when (ex is not OutOfMemoryException) {
            Logger.Warn(ex, "释放进程句柄失败");
        }
    }

}
