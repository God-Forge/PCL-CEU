using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class CrashFixUndoStoreTests {

    private static string TempRoot() => Path.Combine(Path.GetTempPath(), "pcl-undo-" + Guid.NewGuid().ToString("N"));

    /// <summary>PCL 目录本身（与 PclPathService.Pcl 一致：Base\PCL）。</summary>
    private static string PclDirectory(string root) => Path.Combine(root, "PCL");

    [Test]
    public async Task 保存后可读回() {
        var root = TempRoot();
        try {
            var pcl = PclDirectory(root);
            Directory.CreateDirectory(pcl);
            var path = CrashFixUndoStore.Save(@"C:\mc\versions\26.3", "-Xmx4G", pcl);
            await Assert.That(File.Exists(path)).IsTrue();
            var record = CrashFixUndoStore.Load(pcl);
            await Assert.That(record).IsNotNull();
            await Assert.That(record!.Value.InstancePath).IsEqualTo(@"C:\mc\versions\26.3");
            await Assert.That(record.Value.PreviousValue).IsEqualTo("-Xmx4G");
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 记录文件直接落在PCL目录下() {
        var root = TempRoot();
        try {
            var pcl = PclDirectory(root);
            Directory.CreateDirectory(pcl);
            var path = CrashFixUndoStore.Save(@"C:\mc", "", pcl);
            // 关键断言：不能再多出一层 PCL\PCL
            await Assert.That(Path.GetDirectoryName(path)).IsEqualTo(pcl);
            await Assert.That(path).IsEqualTo(Path.Combine(pcl, "CrashFixUndo.json"));
            await Assert.That(Directory.Exists(Path.Combine(pcl, "PCL"))).IsFalse();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 没有记录时返回空() {
        var root = TempRoot();
        try {
            var pcl = PclDirectory(root);
            Directory.CreateDirectory(pcl);
            await Assert.That(CrashFixUndoStore.Load(pcl)).IsNull();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 清除后读不到() {
        var root = TempRoot();
        try {
            var pcl = PclDirectory(root);
            Directory.CreateDirectory(pcl);
            CrashFixUndoStore.Save(@"C:\mc", "", pcl);
            CrashFixUndoStore.Clear(pcl);
            await Assert.That(CrashFixUndoStore.Load(pcl)).IsNull();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 损坏内容返回空而不抛异常() {
        var root = TempRoot();
        try {
            var pcl = PclDirectory(root);
            Directory.CreateDirectory(pcl);
            File.WriteAllText(Path.Combine(pcl, "CrashFixUndo.json"), "{ 不是 JSON");
            await Assert.That(CrashFixUndoStore.Load(pcl)).IsNull();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 重复保存覆盖旧记录() {
        var root = TempRoot();
        try {
            var pcl = PclDirectory(root);
            Directory.CreateDirectory(pcl);
            CrashFixUndoStore.Save(@"C:\a", "-Xmx1G", pcl);
            CrashFixUndoStore.Save(@"C:\b", "-Xmx2G", pcl);
            var record = CrashFixUndoStore.Load(pcl);
            await Assert.That(record!.Value.InstancePath).IsEqualTo(@"C:\b");
            await Assert.That(record.Value.PreviousValue).IsEqualTo("-Xmx2G");
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 空目录参数不抛异常() {
        // 修复前 ResolvePath 在 try 之外，传空串会抛出
        await Assert.That(() => CrashFixUndoStore.Save(@"C:\mc", "", "")).ThrowsNothing();
        await Assert.That(CrashFixUndoStore.Load("")).IsNull();
        await Assert.That(() => CrashFixUndoStore.Clear("")).ThrowsNothing();
    }

}
