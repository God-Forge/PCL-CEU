namespace PCL.Core.Minecraft;

/// <summary>
/// 从实例列表里解析「选中某一项」时应当写入的全局状态。
/// 界面之前用显示文本 split 反推，会把版本 JSON 里的 id 当成文件夹名，
/// 两者不一致时全局选中状态就指向了不存在的目录；这里统一按索引取真实对象。
/// </summary>
public static class InstanceSelectionResolver {

    /// <summary>一条选中的实例状态。</summary>
    public readonly record struct Selection(string VersionFolder, string MinecraftPath);

    /// <summary>按索引解析；越界或数据不完整时返回 <c>null</c>。</summary>
    public static Selection? Resolve(IReadOnlyList<MinecraftInstanceLocation>? instances, int index) {
        if (instances is null || index < 0 || index >= instances.Count) return null;
        var instance = instances[index];
        var versionFolder = instance.Version?.Folder;
        var minecraftPath = instance.Folder?.Path;
        if (string.IsNullOrWhiteSpace(versionFolder) || string.IsNullOrWhiteSpace(minecraftPath)) return null;
        return new Selection(versionFolder!, minecraftPath!);
    }

}
