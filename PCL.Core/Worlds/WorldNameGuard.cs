namespace PCL.Core.Worlds;

/// <summary>
/// 世界名称校验。世界名会被拼进文件路径，且来源可能是备份 zip 内的元数据，
/// 必须限制为单段合法名称，否则可被构造成 "..\..\其他目录" 之类的越界路径。
/// </summary>
public static class WorldNameGuard {

    private static readonly char[] InvalidChars = ['/', '\\', ':', '*', '?', '"', '<', '>', '|'];

    /// <summary>合法时返回 <c>null</c>，否则返回原因。</summary>
    public static string? Validate(string? name) {
        if (string.IsNullOrWhiteSpace(name)) return "世界名称为空。";
        if (name.Length > 128) return "世界名称过长。";
        if (name is "." or "..") return "世界名称不能是相对路径标记。";
        if (name.IndexOfAny(InvalidChars) >= 0) return "世界名称包含路径分隔符或非法字符。";
        if (name.Any(char.IsControl)) return "世界名称包含控制字符。";
        // Windows 不允许以空格或点结尾的目录名
        if (name.EndsWith(' ') || name.EndsWith('.')) return "世界名称不能以空格或点结尾。";
        if (name.Contains("..")) return "世界名称不能包含连续的点。";
        return null;
    }

    /// <summary>是否为合法世界名称。</summary>
    public static bool IsSafe(string? name) => Validate(name) is null;

}
