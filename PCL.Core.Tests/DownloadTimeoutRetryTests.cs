using System.Net;
using System.Net.Http;
using PCL.Core.Net;

namespace PCL.Core.Tests;

public class DownloadTimeoutRetryTests {

    /// <summary>模拟「响应头之前就超时」的处理器：每次调用都抛出取消异常。</summary>
    private sealed class TimeoutHandler : HttpMessageHandler {
        public int Calls;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) {
            Interlocked.Increment(ref Calls);
            // HttpClient 在内部超时时抛出的正是 TaskCanceledException
            return Task.FromException<HttpResponseMessage>(
                new TaskCanceledException("模拟请求超时", new OperationCanceledException()));
        }
    }

    /// <summary>模拟「用户主动取消」的处理器。</summary>
    private sealed class CancelHandler : HttpMessageHandler {
        public int Calls;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) {
            Interlocked.Increment(ref Calls);
            return Task.FromException<HttpResponseMessage>(new OperationCanceledException(cancellationToken));
        }
    }

    private static string TempTarget(string root) => Path.Combine(root, "file.bin");

    [Test]
    public async Task 内部超时会重试而不是直接抛出() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-dl-timeout-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var handler = new TimeoutHandler();
            using var service = new HttpDownloadService(handler);
            var request = new DownloadRequest {
                Url = "https://example.invalid/file.bin",
                TargetPath = TempTarget(root),
                MaxRetries = 2,
                TimeoutSeconds = 5
            };

            // 修复前：内部超时被当作取消，直接抛 OperationCanceledException，且只请求 1 次。
            // 修复后：走重试，最终以 HttpRequestException 收场，请求次数为 MaxRetries + 1。
            await Assert.That(async () => await service.DownloadAsync(request))
                .Throws<HttpRequestException>();
            await Assert.That(handler.Calls).IsEqualTo(3);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 外部取消仍然立即抛出() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-dl-cancel-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var handler = new CancelHandler();
            using var service = new HttpDownloadService(handler);
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var request = new DownloadRequest {
                Url = "https://example.invalid/file.bin",
                TargetPath = TempTarget(root),
                MaxRetries = 2,
                TimeoutSeconds = 5
            };

            await Assert.That(async () => await service.DownloadAsync(request, null, cts.Token))
                .Throws<OperationCanceledException>();
            // 用户取消不应重试：要么在发请求前就被拦下（0 次），最多也只发出 1 次
            await Assert.That(handler.Calls).IsLessThanOrEqualTo(1);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
