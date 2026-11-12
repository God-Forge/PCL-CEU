using PCL.Core.Ui;

namespace PCL.Core.Tests;

public class ReentrancyGuardTests {

    [Test]
    public async Task 首次进入成功第二次被拒绝() {
        var guard = new ReentrancyGuard();
        await Assert.That(guard.TryEnter()).IsTrue();
        await Assert.That(guard.IsBusy).IsTrue();
        await Assert.That(guard.TryEnter()).IsFalse();
    }

    [Test]
    public async Task 退出后可以再次进入() {
        var guard = new ReentrancyGuard();
        guard.TryEnter();
        guard.Exit();
        await Assert.That(guard.IsBusy).IsFalse();
        await Assert.That(guard.TryEnter()).IsTrue();
    }

    [Test]
    public async Task 并发只有一个能进入() {
        var guard = new ReentrancyGuard();
        var entered = 0;
        Parallel.For(0, 32, _ => {
            if (guard.TryEnter()) Interlocked.Increment(ref entered);
        });
        await Assert.That(entered).IsEqualTo(1);
    }

    [Test]
    public async Task RunAsync异常时也会释放() {
        var guard = new ReentrancyGuard();
        await Assert.That(async () => await guard.RunAsync(() =>
            Task.FromException(new InvalidOperationException("boom"))))
            .Throws<InvalidOperationException>();
        // 关键：异常后守卫必须已释放，否则后续操作会被永久挡住
        await Assert.That(guard.IsBusy).IsFalse();
        await Assert.That(guard.TryEnter()).IsTrue();
    }

    [Test]
    public async Task RunAsync重入时抛异常() {
        var guard = new ReentrancyGuard();
        guard.TryEnter();
        await Assert.That(async () => await guard.RunAsync(() => Task.CompletedTask))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task 重复退出是安全的() {
        var guard = new ReentrancyGuard();
        guard.TryEnter();
        guard.Exit();
        guard.Exit();
        await Assert.That(guard.IsBusy).IsFalse();
    }

}
