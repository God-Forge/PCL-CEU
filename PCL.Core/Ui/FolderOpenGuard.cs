namespace PCL.Core.Ui;

/// <summary>
/// 打开文件夹前的校验。
/// ShellExecute 打开不存在的目录会抛 Win32Exception，
/// 若发生在事件处理器里且未捕获，会直接终止启动器。
/// </summary>
public static class FolderOpenGuard {

    /// <summary>可以打开时返回 <c>null</c>，否则返回给用户看的原因。</summary>
    public static string? Validate(string? path) {
        if (string.IsNullOrWhiteSpace(path)) return "路径为空。";
        try {
            return Directory.Exists(path) ? null : "目录不存在：" + path;
        } catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) {
            return "路径不合法：" + ex.Message;
        }
    }

}
