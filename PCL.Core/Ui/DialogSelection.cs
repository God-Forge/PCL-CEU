namespace PCL.Core.Ui;

/// <summary>
/// 对话框选择结果的判定。
/// WPF 的 ShowDialog 返回 bool?：点按钮确认是 true，点标题栏关闭 / 按 Esc 是 false 或 null。
/// 必须只在「明确确认」时才把选中项交给调用方，否则用户以为取消了，
/// 程序却仍然执行「恢复世界」「删除配置档」这类操作。
/// </summary>
public static class DialogSelection {

    /// <summary>确认时返回选中项，否则返回 <c>null</c>。</summary>
    public static T? Resolve<T>(bool? dialogResult, T? selected) where T : class {
        return dialogResult == true ? selected : null;
    }

}
