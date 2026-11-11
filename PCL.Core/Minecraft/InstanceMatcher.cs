namespace PCL.Core.Minecraft;

/// <summary>
/// 按「版本文件夹名 + Minecraft 文件夹路径」定位实例。
/// 多个 Minecraft 文件夹里可能存在同名版本，只按文件夹名匹配会命中先扫描到的那个，
/// 导致界面显示、重命名甚至删除作用在错误的实例上。
/// </summary>
public static class InstanceMatcher {

    /// <summary>
    /// 查找最匹配的实例：优先同时匹配名称与路径；否则退回仅按名称匹配；
    /// 都没有匹配时返回 <c>null</c>（由调用方决定是否兜底取第一个）。
    /// </summary>
    public static MinecraftInstanceLocation? Find(
        IReadOnlyList<MinecraftInstanceLocation>? instances,
        string? versionFolder,
        string? minecraftPath) {
        if (instances is null || instances.Count == 0) return null;
        var hasName = !string.IsNullOrWhiteSpace(versionFolder);
        var hasPath = !string.IsNullOrWhiteSpace(minecraftPath);

        if (hasName && hasPath) {
            var exact = instances.FirstOrDefault(instance =>
                string.Equals(instance.Version?.Folder, versionFolder, StringComparison.OrdinalIgnoreCase)
                && string.Equals(instance.Folder?.Path, minecraftPath, StringComparison.OrdinalIgnoreCase));
            if (exact is not null) return exact;
        }
        if (hasName) {
            var byName = instances.FirstOrDefault(instance =>
                string.Equals(instance.Version?.Folder, versionFolder, StringComparison.OrdinalIgnoreCase));
            if (byName is not null) return byName;
        }
        return null;
    }

}
