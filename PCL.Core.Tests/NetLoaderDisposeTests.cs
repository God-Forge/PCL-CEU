using PCL.Core.Minecraft;
using PCL.Core.Net;

namespace PCL.Core.Tests;

public class NetLoaderDisposeTests {

    private sealed class FakeDownloadService : IDownloadService, IDisposable {
        public int DisposeCount;
        public Task<DownloadResult> DownloadAsync(DownloadRequest request,
            IProgress<DownloadProgress>? progress = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new DownloadResult { Success = true });
        public void Dispose() => DisposeCount++;
    }

    private sealed class FakeFetcher : IStringFetcher, IDisposable {
        public int DisposeCount;
        public Task<string> GetStringAsync(string url, CancellationToken cancellationToken = default) =>
            Task.FromResult("{}");
        public Task<string> GetStringAsync(string url, IReadOnlyDictionary<string, string> headers,
            CancellationToken cancellationToken = default) => Task.FromResult("{}");
        public void Dispose() => DisposeCount++;
    }

    [Test]
    public async Task 外部传入的服务不会被NetLoader释放() {
        var single = new FakeDownloadService();
        var parallel = new FakeDownloadService();
        using (var loader = new NetLoader(single, parallel)) {
            // 使用期间不应释放
            await Assert.That(single.DisposeCount).IsEqualTo(0);
        }
        // 所有权在调用方，NetLoader 不能替它释放
        await Assert.That(single.DisposeCount).IsEqualTo(0);
        await Assert.That(parallel.DisposeCount).IsEqualTo(0);
    }

    [Test]
    public async Task 重复释放是安全的() {
        var single = new FakeDownloadService();
        var loader = new NetLoader(single, single);
        loader.Dispose();
        loader.Dispose();   // 不应抛异常
        await Assert.That(single.DisposeCount).IsEqualTo(0);
    }

    [Test]
    public async Task 自建的安装服务可以释放且幂等() {
        var service = new VanillaInstallService();
        service.Dispose();
        service.Dispose();   // 幂等
        await Assert.That(true).IsTrue();
    }

    [Test]
    public async Task 外部传入的fetcher不会被安装服务释放() {
        var fetcher = new FakeFetcher();
        var single = new FakeDownloadService();
        using (var service = new VanillaInstallService(fetcher, single, single)) {
            await Assert.That(fetcher.DisposeCount).IsEqualTo(0);
        }
        await Assert.That(fetcher.DisposeCount).IsEqualTo(0);
    }

}
