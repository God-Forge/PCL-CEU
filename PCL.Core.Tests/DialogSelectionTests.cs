using PCL.Core.Ui;

namespace PCL.Core.Tests;

public class DialogSelectionTests {

    [Test]
    public async Task 确认后返回选中项() {
        await Assert.That(DialogSelection.Resolve(true, "world-1")).IsEqualTo("world-1");
    }

    [Test]
    public async Task 取消后返回空() {
        // 点「取消」：不能让调用方以为选定了项目
        await Assert.That(DialogSelection.Resolve(false, "world-1")).IsNull();
    }

    [Test]
    public async Task 直接关闭窗口返回空() {
        // 点标题栏 X 时 ShowDialog 返回 null
        await Assert.That(DialogSelection.Resolve(null, "world-1")).IsNull();
    }

    [Test]
    public async Task 没有选中项时返回空() {
        await Assert.That(DialogSelection.Resolve<string>(true, null)).IsNull();
    }

}
