using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class InstanceMigrationGuardTests {

    private static string Root => Path.GetPathRoot(Path.GetTempPath())!;

    [Test]
    public async Task 目标与源相同时拒绝() {
        var path = Path.Combine(Root, "mc", "versions", "1.20.1");
        var message = InstanceMigrationGuard.Validate(path, path);
        await Assert.That(message).IsNotNull();
        await Assert.That(message!).Contains("相同");
    }

    [Test]
    public async Task 目标在源内部时拒绝() {
        var source = Path.Combine(Root, "mc", "versions", "1.20.1");
        var target = Path.Combine(source, "backup");
        var message = InstanceMigrationGuard.Validate(source, target);
        await Assert.That(message).IsNotNull();
        await Assert.That(message!).Contains("内部");
    }

    [Test]
    public async Task 目标是源的上层时拒绝() {
        var source = Path.Combine(Root, "mc", "versions", "1.20.1");
        var target = Path.Combine(Root, "mc", "versions");
        var message = InstanceMigrationGuard.Validate(source, target);
        await Assert.That(message).IsNotNull();
        await Assert.That(message!).Contains("上层");
    }

    [Test]
    public async Task 目标是磁盘根时拒绝() {
        var source = Path.Combine(Root, "mc", "versions", "1.20.1");
        var message = InstanceMigrationGuard.Validate(source, Root);
        await Assert.That(message).IsNotNull();
        await Assert.That(message!).Contains("根目录");
    }

    [Test]
    public async Task 正常的同级目标允许() {
        var source = Path.Combine(Root, "mc", "versions", "1.20.1");
        var target = Path.Combine(Root, "other", "versions", "1.20.1");
        await Assert.That(InstanceMigrationGuard.Validate(source, target)).IsNull();
    }

    [Test]
    public async Task 路径为空时给出提示() {
        await Assert.That(InstanceMigrationGuard.Validate(null, "x")).IsNotNull();
        await Assert.That(InstanceMigrationGuard.Validate("x", "  ")).IsNotNull();
    }

    [Test]
    public async Task 目标存在判断() {
        var folder = Path.Combine(Path.GetTempPath(), "pcl-migrate-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try {
            await Assert.That(InstanceMigrationGuard.TargetExists(folder)).IsTrue();
            await Assert.That(InstanceMigrationGuard.TargetExists(folder + "-missing")).IsFalse();
            await Assert.That(InstanceMigrationGuard.TargetExists(null)).IsFalse();
        } finally {
            Directory.Delete(folder, true);
        }
    }

}
