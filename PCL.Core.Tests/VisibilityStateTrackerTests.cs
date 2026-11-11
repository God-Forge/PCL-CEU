using PCL.Core.Ui;

namespace PCL.Core.Tests;

public class VisibilityStateTrackerTests {

    [Test]
    public async Task 记录首次可见性() {
        var tracker = new VisibilityStateTracker<string>();
        await Assert.That(tracker.Capture("a", true)).IsTrue();
        await Assert.That(tracker.Capture("a", true)).IsFalse(); // 重复不覆盖
        await Assert.That(tracker.Count).IsEqualTo(1);
    }

    [Test]
    public async Task 重复捕获不会把折叠状态当成原值() {
        var tracker = new VisibilityStateTracker<string>();
        tracker.Capture("a", true);   // 原本可见
        // 模拟折叠后再次调用 Capture（此时当前状态是 false）
        await Assert.That(tracker.Capture("a", false)).IsFalse();
        // 还原时必须得到原始值 true，而不是 false
        await Assert.That(tracker.Release("a")).IsTrue();
    }

    [Test]
    public async Task 释放后返回原值并移除记录() {
        var tracker = new VisibilityStateTracker<string>();
        tracker.Capture("hidden", false);
        await Assert.That(tracker.Release("hidden")).IsFalse();
        await Assert.That(tracker.Contains("hidden")).IsFalse();
        await Assert.That(tracker.Release("hidden")).IsNull();
    }

    [Test]
    public async Task 未记录的键释放时返回空() {
        var tracker = new VisibilityStateTracker<int>();
        await Assert.That(tracker.Release(42)).IsNull();
    }

    [Test]
    public async Task 全部释放并清空() {
        var tracker = new VisibilityStateTracker<string>();
        tracker.Capture("a", true);
        tracker.Capture("b", false);
        var all = tracker.ReleaseAll();
        await Assert.That(all.Count).IsEqualTo(2);
        await Assert.That(tracker.Count).IsEqualTo(0);
        // 键值对能还原出原始可见性
        await Assert.That(all.First(pair => pair.Key == "a").Value).IsTrue();
        await Assert.That(all.First(pair => pair.Key == "b").Value).IsFalse();
    }

    [Test]
    public async Task 清空后不再记录() {
        var tracker = new VisibilityStateTracker<string>();
        tracker.Capture("a", true);
        tracker.Clear();
        await Assert.That(tracker.Count).IsEqualTo(0);
        await Assert.That(tracker.Capture("a", false)).IsTrue();
    }

}
