namespace PCL.Core.Ui;

/// <summary>
/// 下拉框选项匹配。保存值可能因为版本升级、大小写差异或格式变化而不在选项列表里，
/// 这时必须返回 -1 让调用方保持原样，绝不能把 SelectedItem 置空——
/// WPF 会因此触发 SelectionChanged，把用户已保存的配置覆盖成空字符串。
/// </summary>
public static class ComboBoxSelectionMatcher {

    /// <summary>返回匹配的下标；找不到或值为空时返回 -1。</summary>
    public static int IndexOf(IEnumerable<string?>? items, string? value) {
        if (items is null || string.IsNullOrEmpty(value)) return -1;
        var index = 0;
        foreach (var item in items) {
            if (item is not null && string.Equals(item, value, StringComparison.OrdinalIgnoreCase)) {
                return index;
            }
            index++;
        }
        return -1;
    }

}
