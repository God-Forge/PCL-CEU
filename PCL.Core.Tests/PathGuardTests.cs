using PCL.Core.IO;

namespace PCL.Core.Tests;

public class PathGuardTests {

    private static string Root => Path.GetPathRoot(Path.GetTempPath())!;

    [Test]
    public async Task 识别磁盘根目录() {
        await Assert.That(PathGuard.IsRoot(Root)).IsTrue();
        await Assert.That(PathGuard.IsRoot(Path.Combine(Root, "some", "dir"))).IsFalse();
    }

    [Test]
    public async Task 判断相同或子目录() {
        var parent = Path.Combine(Root, "a", "b");
        await Assert.That(PathGuard.IsSameOrInside(parent, parent)).IsTrue();
        await Assert.That(PathGuard.IsSameOrInside(Path.Combine(parent, "c"), parent)).IsTrue();
        await Assert.That(PathGuard.IsSameOrInside(Path.Combine(Root, "a", "bc"), parent)).IsFalse();
        await Assert.That(PathGuard.IsSameOrInside(Path.Combine(Root, "a"), parent)).IsFalse();
    }

    [Test]
    public async Task 拒绝删除根目录() {
        await Assert.That(() => PathGuard.EnsureCanDelete(Root))
            .Throws<ArgumentException>();
        await Assert.That(() => PathGuard.EnsureCanDelete(Root + "\\"))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task 拒绝删除受保护目录自身() {
        var source = Path.Combine(Root, "mc", "versions", "1.20.1");
        await Assert.That(() => PathGuard.EnsureCanDelete(source, source))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task 拒绝删除受保护目录的子目录() {
        var source = Path.Combine(Root, "mc", "versions", "1.20.1");
        var target = Path.Combine(source, "mods");
        await Assert.That(() => PathGuard.EnsureCanDelete(target, source))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task 拒绝删除受保护目录的上层目录() {
        var source = Path.Combine(Root, "mc", "versions", "1.20.1");
        var target = Path.Combine(Root, "mc", "versions");
        await Assert.That(() => PathGuard.EnsureCanDelete(target, source))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task 允许删除同级目录() {
        var source = Path.Combine(Root, "mc", "versions", "1.20.1");
        var target = Path.Combine(Root, "mc", "versions", "1.21");
        // 不抛异常即为通过
        PathGuard.EnsureCanDelete(target, source);
        await Assert.That(true).IsTrue();
    }

    [Test]
    public async Task 规范化时保留根路径分隔符() {
        var normalized = PathGuard.Normalize(Root);
        await Assert.That(normalized.EndsWith(Path.DirectorySeparatorChar)).IsTrue();
        var dir = Path.Combine(Root, "x") + Path.DirectorySeparatorChar;
        await Assert.That(PathGuard.Normalize(dir).EndsWith(Path.DirectorySeparatorChar)).IsFalse();
    }

    [Test]
    public async Task 路径为空时抛参数异常() {
        await Assert.That(() => PathGuard.Normalize("")).Throws<ArgumentException>();
        await Assert.That(() => PathGuard.Normalize("   ")).Throws<ArgumentException>();
    }

}
