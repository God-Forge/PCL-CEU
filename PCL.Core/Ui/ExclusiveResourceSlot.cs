namespace PCL.Core.Ui;

/// <summary>
/// 只管「同一时刻只保留一个资源」的槽。
/// Swap 会把旧资源交还给调用方，由调用方决定如何收尾（退订事件、释放进程等），
/// 槽本身不擅自释放，避免在调用方还需要读取旧资源状态时被提前销毁。
/// </summary>
public sealed class ExclusiveResourceSlot<T> where T : class {

    private T? _current;

    public T? Current => _current;

    public bool HasValue => _current is not null;

    /// <summary>放入新资源并返回被替换下来的旧资源（可能为 null）。</summary>
    public T? Swap(T? next) {
        var previous = _current;
        _current = next;
        return previous;
    }

    /// <summary>取出并清空。</summary>
    public T? Take() {
        var current = _current;
        _current = null;
        return current;
    }

    public void Clear() => _current = null;

}
