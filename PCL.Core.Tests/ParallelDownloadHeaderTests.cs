using System.Net;
using System.Net.Http;
using PCL.Core.Net;

namespace PCL.Core.Tests;

public class ParallelDownloadHeaderTests {

    /// <summary>记录所有请求头的处理器，并返回 206 让分片流程继续。</summary>
    private sealed class RecordingHandler : HttpMessageHandler {
        public List<(string? Accept, string? Referer, string? Range)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) {
            var accept = request.Headers.TryGetValues("Accept", out var acceptValues)
                ? string.Join(",", acceptValues) : null;
            var referer = request.Headers.TryGetValues("Referer", out var refererValues)
                ? string.Join(",", refererValues) : null;
            var range = request.Headers.Range?.ToString();
            lock (Requests) Requests.Add((accept, referer, range));

            // 探测长度用的 0-0 请求
            var response = new HttpResponseMessage(HttpStatusCode.PartialContent);
            response.Content = new ByteArrayContent(new byte[] { 1, 2, 3, 4 });
            response.Content.Headers.ContentRange =
                new System.Net.Http.Headers.ContentRangeHeaderValue(0, 3, 4);
            return Task.FromResult(response);
        }
    }

    [Test]
    public async Task 并行下载的请求带上浏览器请求头() {
        var handler = new RecordingHandler();
        using var single = new HttpDownloadService(new RecordingHandler());
        using var service = new ParallelDownloadService(handler, single);

        var root = Path.Combine(Path.GetTempPath(), "pcl-parallel-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var target = Path.Combine(root, "file.bin");
            var request = new DownloadRequest {
                Url = "https://example.invalid/file.bin",
                TargetPath = target,
                SimulateBrowserHeaders = true,
                ParallelCount = 2,
                MinPartSize = 1
            };

            try {
                await service.DownloadAsync(request);
            } catch {
                // 假响应不满足分片校验，这里只关心「请求头是否被带上」
            }

            await Assert.That(handler.Requests.Count).IsGreaterThan(0);
            // 关键断言：每一个发出的请求都必须带 Accept 与 Referer
            await Assert.That(handler.Requests.All(item => item.Accept is not null)).IsTrue();
            await Assert.That(handler.Requests.All(item => item.Referer is not null)).IsTrue();
            await Assert.That(handler.Requests[0].Referer).Contains("minecraft.net");
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 未开启模拟请求头时不额外添加() {
        var handler = new RecordingHandler();
        using var single = new HttpDownloadService(new RecordingHandler());
        using var service = new ParallelDownloadService(handler, single);

        var root = Path.Combine(Path.GetTempPath(), "pcl-parallel-plain-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var request = new DownloadRequest {
                Url = "https://example.invalid/file.bin",
                TargetPath = Path.Combine(root, "file.bin"),
                SimulateBrowserHeaders = false,
                ParallelCount = 2,
                MinPartSize = 1
            };
            try { await service.DownloadAsync(request); } catch { /* 忽略 */ }

            await Assert.That(handler.Requests.Count).IsGreaterThan(0);
            await Assert.That(handler.Requests.All(item => item.Referer is null)).IsTrue();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
