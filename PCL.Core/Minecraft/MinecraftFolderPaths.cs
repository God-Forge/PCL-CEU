namespace PCL.Core.Minecraft;

/// <summary>
/// Minecraft 文件夹路径解析。
/// PCL 支持多个 .minecraft 文件夹，凡是「装东西」的操作都应作用在用户当前选中的那个，
/// 而不是固定用默认 .minecraft——否则装完在界面上看不到实例。
/// </summary>
public static class MinecraftFolderPaths {

    /// <summary>选定文件夹优先；未选中时退回默认 .minecraft。</summary>
    public static string Resolve(string? selectedFolder, string defaultMinecraft) {
        return string.IsNullOrWhiteSpace(selectedFolder) ? defaultMinecraft : selectedFolder;
    }

    /// <summary>由 Minecraft 根目录推出 versions 目录。</summary>
    public static string VersionsOf(string minecraftPath) {
        ArgumentException.ThrowIfNullOrWhiteSpace(minecraftPath);
        return Path.Combine(minecraftPath, "versions");
    }

}
