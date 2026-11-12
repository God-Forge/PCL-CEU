using System.Net;
using System.Net.Http;

namespace PCL.Core.Net;

/// <summary>
/// 可替换的字符串下载接口，便于测试与后续迁移 ModNet。
/// </summary>
public interface IStringFetcher {
    Task<string> GetStringAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// 带请求头的取字符串。默认实现忽略请求头，仅实现单参数版本即可。
    /// </summary>
    Task<string> GetStringAsync(string url, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default)
        => GetStringAsync(url, cancellationToken);
}

/// <summary>
/// 基于 HttpClient 的默认实现。
/// </summary>
public sealed class HttpStringFetcher : IStringFetcher, IDisposable {

    private readonly HttpClient _client;

    public HttpStringFetcher() : this(new HttpClientHandler {
        AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
    }) { }

    /// <summary>供测试注入自定义消息处理器。</summary>
    public HttpStringFetcher(HttpMessageHandler handler) {
        ArgumentNullException.ThrowIfNull(handler);
        _client = new HttpClient(handler) {
            Timeout = TimeSpan.FromSeconds(30)
        };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("PCL-CEU/1.0");
    }

    /// <summary>单次请求的整体超时（含读取 body）。</summary>
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    public async Task<string> GetStringAsync(string url, CancellationToken cancellationToken = default) {
        using var timeout = CreateTimeoutSource(cancellationToken);
        using var response = await _client
            .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        // ResponseHeadersRead 下 HttpClient.Timeout 只覆盖到响应头，
        // 读 body 必须自己带上取消令牌，否则服务端慢速吐字节时调用方会永久挂起
        return await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
    }

    public async Task<string> GetStringAsync(string url, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default) {
        using var timeout = CreateTimeoutSource(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        foreach (var (key, value) in headers) {
            request.Headers.TryAddWithoutValidation(key, value);
        }
        using var response = await _client
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
    }

    /// <summary>把外部取消与整体超时合并成一个令牌。</summary>
    private static CancellationTokenSource CreateTimeoutSource(CancellationToken cancellationToken) {
        var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        source.CancelAfter(RequestTimeout);
        return source;
    }

    public void Dispose() => _client.Dispose();

}
