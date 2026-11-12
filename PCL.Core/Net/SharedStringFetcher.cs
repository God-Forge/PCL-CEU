using System.Collections.Concurrent;

namespace PCL.Core.Net;

/// <summary>
/// 进程级共享的 HTTP 文本获取器。
/// HttpClient 设计上应当长期复用：每个服务类各自 new 一个会不断创建新的
/// HttpClientHandler 与连接池，而它们又都不实现 IDisposable，
/// 页面反复打开就会持续泄漏 socket 句柄。这里统一成一个共享实例。
/// </summary>
public static class SharedStringFetcher {

    private static readonly Lazy<IStringFetcher> LazyInstance =
        new(() => new HttpStringFetcher(), LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>共享实例；进程退出时随进程释放。</summary>
    public static IStringFetcher Instance => LazyInstance.Value;

    /// <summary>是否已经有共享实例被创建（测试用）。</summary>
    public static bool IsCreated => LazyInstance.IsValueCreated;

}
