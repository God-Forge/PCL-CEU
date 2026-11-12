using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class ForgelikeFailureExceptionTests {

    [Test]
    public async Task 成功时没有异常() {
        await Assert.That(ForgelikeInjectorRunner.BuildFailureException("Forge", true, false, "")).IsNull();
        // 即使 token 已被取消，只要有成功标记就算成功
        await Assert.That(ForgelikeInjectorRunner.BuildFailureException("Forge", true, true, "")).IsNull();
    }

    [Test]
    public async Task 用户取消时抛取消异常() {
        // 关键：不能显示成「安装器出错」，否则会触发错误上报或重试
        var failure = ForgelikeInjectorRunner.BuildFailureException("Forge", false, true, "some log");
        await Assert.That(failure).IsNotNull();
        await Assert.That(failure).IsAssignableTo<OperationCanceledException>();
    }

    [Test]
    public async Task 真正失败时带日志尾部() {
        var failure = ForgelikeInjectorRunner.BuildFailureException("NeoForge", false, false, "line1\nline2");
        await Assert.That(failure).IsNotNull();
        await Assert.That(failure).IsAssignableTo<InvalidOperationException>();
        await Assert.That(failure!.Message).Contains("NeoForge");
        await Assert.That(failure.Message).Contains("line2");
    }

    [Test]
    public async Task 分离器能把取消与失败区分开() {
        var canceled = ForgelikeInjectorRunner.BuildFailureException("Forge", false, true, "");
        var failed = ForgelikeInjectorRunner.BuildFailureException("Forge", false, false, "");
        await Assert.That(canceled is OperationCanceledException).IsTrue();
        await Assert.That(failed is OperationCanceledException).IsFalse();
    }

}
