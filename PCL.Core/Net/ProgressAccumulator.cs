namespace PCL.Core.Net;

/// <summary>
/// 进度累加器。多个并发下载会各自异步上报进度，
/// 必须用「已上报字节数」的差值来累加，而不是读共享字段——
/// Progress&lt;T&gt; 的回调是异步投递的，主流程若先把字段写成最终值，
/// 排队中的回调会算出负数增量，导致总进度永久少算。
/// 本类型保证：只累加正增量、回退与重复上报被忽略、并发安全。
/// </summary>
public sealed class ProgressAccumulator {

    private long _lastReported;
    private long _total;

    /// <summary>当前累计值。</summary>
    public long Total => Interlocked.Read(ref _total);

    /// <summary>最近一次被接受的已接收字节数。</summary>
    public long LastReported => Interlocked.Read(ref _lastReported);

    /// <summary>上报新的已接收字节数，返回本次被累加的正增量（无变化时返回 0）。</summary>
    public long Report(long bytesReceived) {
        while (true) {
            var last = Interlocked.Read(ref _lastReported);
            var delta = bytesReceived - last;
            if (delta <= 0) return 0;
            // 只有成功把 last 推进到新值的那一次才累加，避免并发重复计数
            if (Interlocked.CompareExchange(ref _lastReported, bytesReceived, last) != last) continue;
            Interlocked.Add(ref _total, delta);
            return delta;
        }
    }

    /// <summary>
    /// 下载结束时补齐到最终值：异步回调可能还没跑完，
    /// 这里把差额补上并锁定，保证进度不会少算也不会倒退。
    /// </summary>
    public long Finish(long finalBytes) {
        while (true) {
            var last = Interlocked.Read(ref _lastReported);
            if (finalBytes <= last) return 0;
            var delta = finalBytes - last;
            if (Interlocked.CompareExchange(ref _lastReported, finalBytes, last) != last) continue;
            Interlocked.Add(ref _total, delta);
            return delta;
        }
    }

}
