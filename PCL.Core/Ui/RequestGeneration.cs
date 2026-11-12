namespace PCL.Core.Ui;

/// <summary>
/// 请求代际标记。界面上「搜索 / 翻页」这类操作，用户在慢网络下连点会并行发出
/// 多个请求，而它们共用一个偏移量字段：后发请求改写它，先发请求返回后又用它
/// 计算页码，结果是内容与页码对不上，或结果互相覆盖。
/// 用代际号可以只让最新一次请求提交结果，其余静默丢弃。
/// </summary>
public sealed class RequestGeneration {

    private int _current;

    /// <summary>当前代际号。</summary>
    public int Current => Volatile.Read(ref _current);

    /// <summary>开始一次新请求，返回它的代际号。</summary>
    public int Start() => Interlocked.Increment(ref _current);

    /// <summary>该代际是否仍是最新的一次请求。</summary>
    public bool IsCurrent(int generation) => Volatile.Read(ref _current) == generation;

}
