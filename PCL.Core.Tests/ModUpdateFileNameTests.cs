using PCL.Core.Mods;

namespace PCL.Core.Tests;

public class ModUpdateFileNameTests {

    [Test]
    public async Task 正常文件名通过校验() {
        await Assert.That(ModUpdateApplier.ValidateFileName("sodium-0.5.8.jar")).IsNull();
        await Assert.That(ModUpdateApplier.ValidateFileName("模组-v1.jar")).IsNull();
    }

    [Test]
    public async Task 空文件名被拒绝() {
        await Assert.That(ModUpdateApplier.ValidateFileName("")).IsNotNull();
        await Assert.That(ModUpdateApplier.ValidateFileName(null)).IsNotNull();
        await Assert.That(ModUpdateApplier.ValidateFileName("   ")).IsNotNull();
    }

    [Test]
    public async Task 含路径分隔符被拒绝() {
        // 关键：允许 '..' 就能把文件写到 mods 目录之外
        await Assert.That(ModUpdateApplier.ValidateFileName(@"..\evil.jar")).IsNotNull();
        await Assert.That(ModUpdateApplier.ValidateFileName("../evil.jar")).IsNotNull();
        await Assert.That(ModUpdateApplier.ValidateFileName(@"sub/evil.jar")).IsNotNull();
        await Assert.That(ModUpdateApplier.ValidateFileName(@"C:\evil.jar")).IsNotNull();
    }

    [Test]
    public async Task 相对路径标记被拒绝() {
        await Assert.That(ModUpdateApplier.ValidateFileName(".")).IsNotNull();
        await Assert.That(ModUpdateApplier.ValidateFileName("..")).IsNotNull();
        await Assert.That(ModUpdateApplier.ValidateFileName("a..jar")).IsNotNull();
    }

    [Test]
    public async Task 非法字符被拒绝() {
        foreach (var name in new[] { "a:b.jar", "a*b.jar", "a?b.jar", "a<b.jar", "a>b.jar", "a|b.jar" }) {
            await Assert.That(ModUpdateApplier.ValidateFileName(name)).IsNotNull();
        }
    }

    [Test]
    public async Task 非法文件名时更新直接失败且不动原文件() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-modupdate-" + Guid.NewGuid().ToString("N"));
        var mods = Path.Combine(root, "mods");
        Directory.CreateDirectory(mods);
        try {
            var oldFile = Path.Combine(mods, "sodium-1.0.jar");
            File.WriteAllText(oldFile, "old");

            var update = new ModUpdateResult {
                ModId = "sodium",
                LocalVersion = "1.0",
                LatestVersion = "2.0",
                HasUpdate = true,
                LatestFile = new PCL.Core.Resources.ResourceVersionFile {
                    Id = "sodium",
                    Kind = PCL.Core.Resources.ResourceKind.Mod,
                    FileName = @"..\evil.jar",
                    DownloadUrls = ["https://example.invalid/x.jar"]
                }
            };

            var result = await new ModUpdateApplier().ApplyAsync(update, mods, oldFile);

            await Assert.That(result.Success).IsFalse();
            await Assert.That(result.Message).Contains("非法");
            // 原文件必须保持原样
            await Assert.That(File.ReadAllText(oldFile)).IsEqualTo("old");
            await Assert.That(File.Exists(Path.Combine(root, "evil.jar"))).IsFalse();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
