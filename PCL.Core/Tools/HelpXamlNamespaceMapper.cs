using System.Text.RegularExpressions;

namespace PCL.Core.Tools;

/// <summary>
/// 帮助文档里的 XAML 用的是旧版命名空间（clr-namespace:PCL），
/// 需要映射到迁移后的 clr-namespace:PCL.App.Controls。
/// 必须一次性完成：分两次 Replace 会把第一遍的产物再次替换，
/// 变成 PCL.App.Controls.App.Controls，导致 XamlReader 解析失败。
/// </summary>
public static class HelpXamlNamespaceMapper {

    // 只匹配「PCL 后面不再跟点或标识符字符」的命名空间，
    // 从而保留 clr-namespace:PCL.Core 这类真实子命名空间
    private static readonly Regex NamespacePattern = new(
        "clr-namespace:PCL(?![.\\w])(;[A-Za-z]+=[^\"\\s]*)?");

    /// <summary>替换成迁移后的命名空间；多次调用结果一致（幂等）。</summary>
    public static string Map(string? xaml) {
        if (string.IsNullOrWhiteSpace(xaml)) return xaml ?? "";
        return NamespacePattern.Replace(xaml, "clr-namespace:PCL.App.Controls");
    }

}
