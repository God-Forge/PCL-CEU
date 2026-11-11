namespace PCL.Core.IO;

/// <summary>
/// 路径安全校验。所有「递归删除目录」的操作都应先经过这里，
/// 避免把源目录、上层目录或磁盘根目录误删。
/// </summary>
public static class PathGuard {

    /// <summary>规范化路径；根路径保持原样（不去掉结尾分隔符）。</summary>
    public static string Normalize(string path) {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full);
        // 根路径不能去掉结尾分隔符，否则 "D:\" 会变成 "D:"，语义改变
        if (!string.IsNullOrEmpty(root) && string.Equals(full, root, StringComparison.OrdinalIgnoreCase)) {
            return root;
        }
        return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    /// <summary>是否为磁盘或卷根目录（如 C:\）。</summary>
    public static bool IsRoot(string path) {
        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full);
        if (string.IsNullOrEmpty(root)) return false;
        var trimmed = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return string.Equals(trimmed, root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>child 是否等于 parent，或位于 parent 之下。</summary>
    public static bool IsSameOrInside(string child, string parent) {
        var c = Normalize(child);
        var p = Normalize(parent);
        if (string.Equals(c, p, StringComparison.OrdinalIgnoreCase)) return true;
        var prefix = p.EndsWith(Path.DirectorySeparatorChar) ? p : p + Path.DirectorySeparatorChar;
        return c.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 校验「删除 <paramref name="target"/>」是否安全。
    /// <paramref name="protectedPath"/> 通常是源目录：不能被删除、也不能是 target 的下级。
    /// 不安全时抛 <see cref="ArgumentException"/>。
    /// </summary>
    public static void EnsureCanDelete(string target, string? protectedPath = null) {
        var normalized = Normalize(target);
        if (IsRoot(normalized)) {
            throw new ArgumentException("拒绝删除磁盘根目录：" + normalized, nameof(target));
        }
        if (string.IsNullOrWhiteSpace(protectedPath)) return;
        if (IsSameOrInside(normalized, protectedPath)) {
            throw new ArgumentException("拒绝删除：目标是受保护目录本身或其子目录：" + normalized, nameof(target));
        }
        if (IsSameOrInside(protectedPath, normalized)) {
            throw new ArgumentException("拒绝删除：目标是受保护目录的上层目录：" + normalized, nameof(target));
        }
    }

}
