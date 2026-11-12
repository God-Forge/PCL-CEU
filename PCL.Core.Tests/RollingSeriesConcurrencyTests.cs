using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class RollingSeriesConcurrencyTests {

    private static PerformancePoint Point(int index) =>
        new(DateTime.UtcNow, 100 + index, index % 100, 8);

    [Test]
    public async Task 并发写入与读取统计不抛异常() {
        var series = new RollingPerformanceSeries(64);
        var failures = 0;
        var writers = Enumerable.Range(0, 4).Select(writer => Task.Run(() => {
            try {
                for (var i = 0; i < 500; i++) series.Add(Point(writer * 1000 + i));
            } catch (Exception) {
                Interlocked.Increment(ref failures);
            }
        })).ToArray();
        var readers = Enumerable.Range(0, 4).Select(readerIndex => Task.Run(() => {
            try {
                for (var i = 0; i < 200; i++) {
                    // 只取值不使用，验证读取不会因并发写入而抛异常
                    var count = series.Count;
                    var points = series.Points;
                    var averageCpu = series.AverageCpu;
                    var peakCpu = series.PeakCpu;
                    var averageMemory = series.AverageWorkingSetMb;
                    var peakMemory = series.PeakWorkingSetMb;
                    var duration = series.Duration;
                    var latest = series.Latest;
                    _ = count + points.Count + averageCpu + peakCpu + averageMemory + peakMemory
                        + duration.TotalSeconds + (latest is null ? 0 : 1) + readerIndex;
                }
            } catch (Exception) {
                Interlocked.Increment(ref failures);
            }
        })).ToArray();

        await Task.WhenAll(writers.Concat(readers));
        // 修复前裸 Queue 在枚举期间被修改会抛 Collection was modified
        await Assert.That(failures).IsEqualTo(0);
        await Assert.That(series.Count).IsLessThanOrEqualTo(64);
    }

    [Test]
    public async Task 容量限制在并发下仍然成立() {
        var series = new RollingPerformanceSeries(16);
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => {
            for (var i = 0; i < 200; i++) series.Add(Point(i));
        })));
        await Assert.That(series.Count).IsEqualTo(16);
    }

    [Test]
    public async Task 统计值与快照一致() {
        var series = new RollingPerformanceSeries(8);
        for (var i = 1; i <= 4; i++) series.Add(new PerformancePoint(
            new DateTime(2026, 1, 1, 0, 0, i), 100 * i, i * 10, 4));
        var points = series.Points;
        await Assert.That(series.Count).IsEqualTo(points.Count);
        await Assert.That(series.PeakCpu).IsEqualTo(points.Max(point => point.CpuPercent));
        await Assert.That(series.AverageWorkingSetMb).IsEqualTo(points.Average(point => point.WorkingSetMb));
    }

}
