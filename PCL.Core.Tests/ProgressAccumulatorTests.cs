using PCL.Core.Net;

namespace PCL.Core.Tests;

public class ProgressAccumulatorTests {

    [Test]
    public async Task 顺序上报累加正确() {
        var accumulator = new ProgressAccumulator();
        await Assert.That(accumulator.Report(100)).IsEqualTo(100);
        await Assert.That(accumulator.Report(250)).IsEqualTo(150);
        await Assert.That(accumulator.Report(250)).IsEqualTo(0);   // 重复
        await Assert.That(accumulator.Total).IsEqualTo(250);
    }

    [Test]
    public async Task 回退上报被忽略() {
        var accumulator = new ProgressAccumulator();
        accumulator.Report(300);
        // 主流程已写入最终值后，迟到的中间值不能把进度拉回去
        await Assert.That(accumulator.Report(200)).IsEqualTo(0);
        await Assert.That(accumulator.Total).IsEqualTo(300);
        await Assert.That(accumulator.LastReported).IsEqualTo(300);
    }

    [Test]
    public async Task 结束时补齐差额() {
        var accumulator = new ProgressAccumulator();
        accumulator.Report(400);
        // 回调只跑到 400，实际文件是 1000
        await Assert.That(accumulator.Finish(1000)).IsEqualTo(600);
        await Assert.That(accumulator.Total).IsEqualTo(1000);
        // 再补一次不应重复累加
        await Assert.That(accumulator.Finish(1000)).IsEqualTo(0);
    }

    [Test]
    public async Task 并发上报不会重复计数() {
        var accumulator = new ProgressAccumulator();
        const int threads = 8;
        const int steps = 500;
        Parallel.For(0, threads, _ => {
            for (var i = 1; i <= steps; i++) accumulator.Report(i);
        });
        // 无论多少线程重复上报同样的序列，最多只累加到最终值
        await Assert.That(accumulator.Total).IsEqualTo(steps);
    }

    [Test]
    public async Task 初始状态为零() {
        var accumulator = new ProgressAccumulator();
        await Assert.That(accumulator.Total).IsEqualTo(0);
        await Assert.That(accumulator.LastReported).IsEqualTo(0);
        await Assert.That(accumulator.Report(0)).IsEqualTo(0);
    }

}
