using PCL.Core.Ui;

namespace PCL.Core.Tests;

public class FolderOpenGuardTests {

    [Test]
    public async Task 存在的目录可以打开() {
        var dir = Path.Combine(Path.GetTempPath(), "pcl-open-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            await Assert.That(FolderOpenGuard.Validate(dir)).IsNull();
        } finally {
            Directory.Delete(dir, true);
        }
    }

    [Test]
    public async Task 不存在的目录给出原因() {
        var dir = Path.Combine(Path.GetTempPath(), "pcl-open-missing-" + Guid.NewGuid().ToString("N"));
        var reason = FolderOpenGuard.Validate(dir);
        await Assert.That(reason).IsNotNull();
        await Assert.That(reason!).Contains("不存在");
    }

    [Test]
    public async Task 空路径给出原因() {
        await Assert.That(FolderOpenGuard.Validate(null)).IsNotNull();
        await Assert.That(FolderOpenGuard.Validate("")).IsNotNull();
        await Assert.That(FolderOpenGuard.Validate("   ")).IsNotNull();
    }

    [Test]
    public async Task 非法路径不抛异常而是返回原因() {
        // 含非法字符的路径在部分平台上会抛异常，这里必须被转换成可读原因
        var reason = FolderOpenGuard.Validate("C:\\<>:\"|?*");
        await Assert.That(reason).IsNotNull();
    }

}
