using PCL.Core.Ui;

namespace PCL.Core.Tests;

public class RequestGenerationTests {

    [Test]
    public async Task 只有最新一次请求是当前的() {
        var tracker = new RequestGeneration();
        var first = tracker.Start();
        await Assert.That(tracker.IsCurrent(first)).IsTrue();

        var second = tracker.Start();
        // 关键：先发请求返回时已不是最新，必须丢弃其 UI 更新
        await Assert.That(tracker.IsCurrent(first)).IsFalse();
        await Assert.That(tracker.IsCurrent(second)).IsTrue();
    }

    [Test]
    public async Task 代际号单调递增() {
        var tracker = new RequestGeneration();
        var a = tracker.Start();
        var b = tracker.Start();
        var c = tracker.Start();
        await Assert.That(b).IsGreaterThan(a);
        await Assert.That(c).IsGreaterThan(b);
    }

    [Test]
    public async Task 初始代际为零且没有请求是当前的() {
        var tracker = new RequestGeneration();
        await Assert.That(tracker.Current).IsEqualTo(0);
        await Assert.That(tracker.IsCurrent(0)).IsTrue();
        await Assert.That(tracker.IsCurrent(1)).IsFalse();
    }

    [Test]
    public async Task 并发启动后代际唯一且只有最后一个有效() {
        var tracker = new RequestGeneration();
        var generations = new int[32];
        Parallel.For(0, generations.Length, index => {
            generations[index] = tracker.Start();
        });
        // 代际号互不相同
        await Assert.That(generations.Distinct().Count()).IsEqualTo(generations.Length);
        // 只有最大值（最后启动的那个）属于当前
        var max = generations.Max();
        await Assert.That(tracker.IsCurrent(max)).IsTrue();
        await Assert.That(generations.Where(g => g != max).All(g => !tracker.IsCurrent(g))).IsTrue();
    }

}
