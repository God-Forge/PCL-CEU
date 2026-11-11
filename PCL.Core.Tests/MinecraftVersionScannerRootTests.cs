using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class MinecraftVersionScannerRootTests {

    /// <summary>构造一个 .minecraft 结构，验证 Scan 的参数应当是 .minecraft 根目录。</summary>
    private static string CreateMinecraft(string root) {
        var mc = Path.Combine(root, ".minecraft");
        var version = Path.Combine(mc, "versions", "1.20.1");
        Directory.CreateDirectory(version);
        File.WriteAllText(Path.Combine(version, "1.20.1.json"),
            """{"id":"1.20.1","type":"release","mainClass":"net.minecraft.client.main.Main"}""");
        return mc;
    }

    [Test]
    public async Task 扫描参数是minecraft根目录而不是程序目录() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-scan-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var mc = CreateMinecraft(root);

            // 传 .minecraft 根：能扫到实例
            var fromMinecraft = MinecraftVersionScanner.Scan(mc);
            await Assert.That(fromMinecraft.Count).IsEqualTo(1);
            await Assert.That(fromMinecraft[0].Folder).IsEqualTo("1.20.1");

            // 传程序目录（旧的错误用法）：扫不到任何实例
            var fromBase = MinecraftVersionScanner.Scan(root);
            await Assert.That(fromBase.Count).IsEqualTo(0);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 缺失versions目录时返回空而不抛异常() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-scan-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            await Assert.That(MinecraftVersionScanner.Scan(root).Count).IsEqualTo(0);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
