using PCL.Core.Ui;

namespace PCL.Core.Tests;

public class DialogResultSemanticsTests {

    [Test]
    public async Task 未选择是None() {
        var none = DialogResult.None;
        await Assert.That(none.IsNone).IsTrue();
        await Assert.That(none.IsPrimaryButton).IsFalse();
        // 关键：调用方的 if (choice != 1) return; 必须能据此识别「用户关闭了窗口」
        await Assert.That(none.ButtonIndex).IsNotEqualTo(1);
    }

    [Test]
    public async Task 确认按钮是主按钮() {
        var confirm = new DialogResult { ButtonIndex = 1 };
        await Assert.That(confirm.IsPrimaryButton).IsTrue();
        await Assert.That(confirm.IsNone).IsFalse();
    }

    [Test]
    public async Task 取消按钮既非主按钮也非None() {
        var cancel = DialogResult.Cancel(2);
        await Assert.That(cancel.IsPrimaryButton).IsFalse();
        await Assert.That(cancel.IsNone).IsFalse();
        await Assert.That(cancel.ButtonIndex).IsEqualTo(2);
    }

    [Test]
    public async Task None与取消语义不同() {
        // None = 用户没做选择；Cancel(2) = 用户明确点了取消
        // 两者对调用方都应视为「不继续」，但语义不同，便于上层区分
        await Assert.That(DialogResult.None.IsNone).IsTrue();
        await Assert.That(DialogResult.Cancel(2).IsNone).IsFalse();
    }

}
