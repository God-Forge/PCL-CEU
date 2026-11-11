using PCL.Core.IO;

namespace PCL.Core.Minecraft;

/// <summary>
/// 实例迁移的前置校验：把「目标位置是否可用」的判断集中在这里，
/// 让界面能在动手之前给出可读的提示，而不是等到删除阶段抛异常。
/// </summary>
public static class InstanceMigrationGuard {

    /// <summary>
    /// 校验迁移目标；可以迁移时返回 <c>null</c>，否则返回给用户看的原因。
    /// </summary>
    public static string? Validate(string? sourceInstance, string? targetInstance) {
        if (string.IsNullOrWhiteSpace(sourceInstance) || string.IsNullOrWhiteSpace(targetInstance)) {
            return "源实例或目标位置为空。";
        }
        string source;
        string target;
        try {
            source = PathGuard.Normalize(sourceInstance);
            target = PathGuard.Normalize(targetInstance);
        } catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) {
            return "路径不合法：" + ex.Message;
        }
        if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase)) {
            return "目标位置与当前实例相同，无需迁移。";
        }
        if (PathGuard.IsRoot(target)) {
            return "不能迁移到磁盘根目录。";
        }
        if (PathGuard.IsSameOrInside(target, source)) {
            return "目标位置位于当前实例内部。";
        }
        if (PathGuard.IsSameOrInside(source, target)) {
            return "目标位置是当前实例的上层目录。";
        }
        return null;
    }

    /// <summary>目标是否已存在（存在时需要用户确认覆盖）。</summary>
    public static bool TargetExists(string? targetInstance) {
        if (string.IsNullOrWhiteSpace(targetInstance)) return false;
        try {
            return Directory.Exists(PathGuard.Normalize(targetInstance));
        } catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) {
            return false;
        }
    }

}
