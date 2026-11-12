using System.Net;
using System.Net.Http;
using PCL.Core.Net;

namespace PCL.Core.Tests;

public class HttpStringFetcherCancellationTests {

    /// <summary>响应头立刻返回，但 body 永远不结束（模拟服务端慢速吐字节）。</summary>
    private sealed class StalledBodyHandler : HttpMessageHandler {
        public int Calls;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) {
            Interlocked.Increment(ref Calls);
            var response = new HttpResponseMessage(HttpStatusCode.OK) {
                Content = new StreamContent(new StalledStream())
            };
            return Task.FromResult(response);
        }
    }

    private sealed class StalledStream : Stream {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) {
            // 只有取消才会结束
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
            return 0;
        }
    }

    [Test]
    public async Task 取消令牌能中断读取响应体() {
        var handler = new StalledBodyHandler();
        using var fetcher = new HttpStringFetcher(handler);
        using var cts = new CancellationTokenSource();

        var task = fetcher.GetStringAsync("https://example.invalid/slow", cts.Token);
        cts.CancelAfter(150);

        // 修复前 ReadAsStringAsync 不带 token，这里会一直挂住
        var finished = await Task.WhenAny(task, Task.Delay(5000));
        await Assert.That(finished).IsSameReferenceAs(task);
        await Assert.That(async () => await task).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task 带请求头的重载同样能被取消() {
        var handler = new StalledBodyHandler();
        using var fetcher = new HttpStringFetcher(handler);
        using var cts = new CancellationTokenSource();

        var headers = new Dictionary<string, string> { ["X-Test"] = "1" };
        var task = fetcher.GetStringAsync("https://example.invalid/slow", headers, cts.Token);
        cts.CancelAfter(150);

        var finished = await Task.WhenAny(task, Task.Delay(5000));
        await Assert.That(finished).IsSameReferenceAs(task);
        await Assert.That(async () => await task).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task 正常响应仍能读取() {
        var handler = new StubHandler("hello");
        using var fetcher = new HttpStringFetcher(handler);
        var text = await fetcher.GetStringAsync("https://example.invalid/ok");
        await Assert.That(text).IsEqualTo("hello");
    }

    private sealed class StubHandler(string content) : HttpMessageHandler {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {
                Content = new StringContent(content)
            });
    }

}
