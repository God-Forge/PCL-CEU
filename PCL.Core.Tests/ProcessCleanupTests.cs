using System.Diagnostics;
using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class ProcessCleanupTests {

    [Test]
    public async Task 空进程不抛异常() {
        await Assert.That(ProcessCleanup.KillQuietly(null)).IsFalse();
        await Assert.That(() => ProcessCleanup.KillAndDispose(null)).ThrowsNothing();
    }

    [Test]
    public async Task 已退出的进程返回false() {
        using var process = Process.Start(new ProcessStartInfo("cmd.exe", "/c exit 0") {
            UseShellExecute = false,
            CreateNoWindow = true
        })!;
        process.WaitForExit();
        await Assert.That(ProcessCleanup.KillQuietly(process)).IsFalse();
    }

    [Test]
    public async Task 运行中的进程会被结束() {
        using var process = Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 60 > nul") {
            UseShellExecute = false,
            CreateNoWindow = true
        })!;
        // 给它一点时间真正跑起来
        await Task.Delay(200);
        await Assert.That(ProcessCleanup.KillQuietly(process)).IsTrue();
        process.WaitForExit(5000);
        await Assert.That(process.HasExited).IsTrue();
    }

    [Test]
    public async Task 重复结束不抛异常() {
        using var process = Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 60 > nul") {
            UseShellExecute = false,
            CreateNoWindow = true
        })!;
        await Task.Delay(200);
        ProcessCleanup.KillQuietly(process);
        // 第二次调用时进程已退出，必须安全返回
        await Assert.That(() => ProcessCleanup.KillQuietly(process)).ThrowsNothing();
    }

}
