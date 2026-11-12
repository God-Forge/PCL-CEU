using System.IO.Compression;
using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class NativesExtractorLockedFileTests {

    private static string CreateJar(string root, params (string Name, string Content)[] entries) {
        var jar = Path.Combine(root, "natives.jar");
        using var zip = ZipFile.Open(jar, ZipArchiveMode.Create);
        foreach (var (name, content) in entries) {
            var entry = zip.CreateEntry(name);
            using var writer = new StreamWriter(entry.Open());
            writer.Write(content);
        }
        return jar;
    }

    [Test]
    public async Task 被占用的DLL不会中断其余文件的解压() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-natives-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            // 两个 DLL：a 已存在且被独占打开（模拟游戏正在使用），b 正常
            var jar = CreateJar(root, ("a.dll", "new-a-content"), ("b.dll", "new-b-content"));
            var target = Path.Combine(root, "natives");
            Directory.CreateDirectory(target);
            var locked = Path.Combine(target, "a.dll");
            File.WriteAllText(locked, "old");

            using var hold = new FileStream(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            // 修复前：info.Delete() 抛 IOException 未被捕获，整个 Extract 抛出异常
            var result = NativesExtractor.Extract([jar], target);

            // 被占用的文件计入 failed，但流程不中断
            await Assert.That(result.Failed.Count).IsGreaterThanOrEqualTo(1);
            await Assert.That(result.Failed.Any(path => path.EndsWith("a.dll", StringComparison.OrdinalIgnoreCase))).IsTrue();
            // 关键断言：后续的 b.dll 仍然被解压出来
            var b = Path.Combine(target, "b.dll");
            await Assert.That(File.Exists(b)).IsTrue();
            await Assert.That(File.ReadAllText(b)).IsEqualTo("new-b-content");
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 正常解压不受影响() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-natives-ok-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var jar = CreateJar(root, ("x.dll", "content-x"));
            var target = Path.Combine(root, "natives");
            var result = NativesExtractor.Extract([jar], target);
            await Assert.That(result.Extracted.Count).IsEqualTo(1);
            await Assert.That(result.Failed.Count).IsEqualTo(0);
            await Assert.That(File.Exists(Path.Combine(target, "x.dll"))).IsTrue();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
