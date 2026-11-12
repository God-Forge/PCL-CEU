using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class MinecraftFolderPathsTests {

    private const string Default = @"D:\PCL\.minecraft";
    private const string Selected = @"E:\Games\mc";

    [Test]
    public async Task 选中文件夹优先() {
        await Assert.That(MinecraftFolderPaths.Resolve(Selected, Default)).IsEqualTo(Selected);
    }

    [Test]
    public async Task 未选中时退回默认() {
        await Assert.That(MinecraftFolderPaths.Resolve(null, Default)).IsEqualTo(Default);
        await Assert.That(MinecraftFolderPaths.Resolve("", Default)).IsEqualTo(Default);
        await Assert.That(MinecraftFolderPaths.Resolve("   ", Default)).IsEqualTo(Default);
    }

    [Test]
    public async Task versions目录拼接正确() {
        await Assert.That(MinecraftFolderPaths.VersionsOf(Selected))
            .IsEqualTo(Path.Combine(Selected, "versions"));
    }

    [Test]
    public async Task 空路径抛出参数异常() {
        await Assert.That(() => MinecraftFolderPaths.VersionsOf("")).Throws<ArgumentException>();
        await Assert.That(() => MinecraftFolderPaths.VersionsOf("  ")).Throws<ArgumentException>();
    }

    [Test]
    public async Task 组合使用得到选中文件夹的versions() {
        var mc = MinecraftFolderPaths.Resolve(Selected, Default);
        var versions = MinecraftFolderPaths.VersionsOf(mc);
        // 关键：不能落到默认 .minecraft 下
        await Assert.That(versions.StartsWith(Selected, StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(versions.Contains("PCL", StringComparison.OrdinalIgnoreCase)).IsFalse();
    }

}
