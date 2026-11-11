namespace PCL.Core.Ui;

/// <summary>
/// 记录「折叠前」的可见性，供展开时还原。
/// 折叠是临时的界面状态，不能把调用方原本设置的可见性覆盖掉——
/// 例如页面在没装背景图时主动隐藏了若干控件，卡片折叠再展开后不应把它们重新显示。
/// </summary>
public sealed class VisibilityStateTracker<TKey> where TKey : notnull {

    private readonly Dictionary<TKey, bool> _original = new();

    /// <summary>已记录的数量。</summary>
    public int Count => _original.Count;

    /// <summary>
    /// 记录折叠前的可见性。已有记录时不覆盖，
    /// 避免把「已经折叠」的状态误当成原始值。返回是否新记录了值。
    /// </summary>
    public bool Capture(TKey key, bool currentVisible) {
        if (_original.ContainsKey(key)) return false;
        _original[key] = currentVisible;
        return true;
    }

    /// <summary>取出并移除原可见性；没有记录时返回 <c>null</c>。</summary>
    public bool? Release(TKey key) {
        if (!_original.TryGetValue(key, out var original)) return null;
        _original.Remove(key);
        return original;
    }

    /// <summary>取出全部记录并清空，供「标题被移除」这类场景整体还原。</summary>
    public IReadOnlyList<KeyValuePair<TKey, bool>> ReleaseAll() {
        var all = _original.ToList();
        _original.Clear();
        return all;
    }

    public void Clear() => _original.Clear();

    /// <summary>是否记录过该键。</summary>
    public bool Contains(TKey key) => _original.ContainsKey(key);

}
