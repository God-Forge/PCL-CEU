using Newtonsoft.Json.Linq;

namespace PCL.Core.Minecraft;

/// <summary>
/// 处理版本 JSON 的 inheritsFrom 继承链。
/// 关键点：下一次要读的父版本名必须从「父 JSON 自身」获取，而不是从合并结果获取——
/// 合并会把子版本的 inheritsFrom 一并带进来，若从合并结果读取就会反复读取同一个父文件。
/// 同时合并后要移除 inheritsFrom，避免它再次出现在后续判断中。
/// </summary>
public static class VersionJsonInheritance {

    /// <summary>继承链最大深度，防止环形继承。</summary>
    public const int MaxDepth = 16;

    /// <summary>
    /// 把子版本与它的所有父版本合并成一个完整的版本 JSON。
    /// <paramref name="loadParent"/> 按版本名返回父 JSON，找不到时返回 <c>null</c> 结束继承。
    /// </summary>
    public static JObject Merge(JObject childJson, Func<string, JObject?> loadParent) {
        ArgumentNullException.ThrowIfNull(childJson);
        ArgumentNullException.ThrowIfNull(loadParent);

        var current = (JObject)childJson.DeepClone();
        var parentName = current["inheritsFrom"]?.ToString();
        current.Remove("inheritsFrom");

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var depth = 0;
        while (!string.IsNullOrWhiteSpace(parentName) && depth++ < MaxDepth) {
            if (!visited.Add(parentName!)) break; // 环形继承
            var parentJson = loadParent(parentName!);
            if (parentJson is null) break;
            var nextParent = parentJson["inheritsFrom"]?.ToString();
            parentJson = (JObject)parentJson.DeepClone();
            parentJson.Remove("inheritsFrom");
            // 父版本在前、子版本覆盖，数组按追加合并（父库保留）
            parentJson.Merge(current, new JsonMergeSettings {
                MergeArrayHandling = MergeArrayHandling.Concat
            });
            current = parentJson;
            parentName = nextParent;
        }
        return current;
    }

    /// <summary>按 versions 目录约定从磁盘加载父版本 JSON。</summary>
    public static Func<string, JObject?> FileLoader(string mcFolder) {
        return parent => {
            try {
                var path = Path.Combine(mcFolder, "versions", parent, parent + ".json");
                return File.Exists(path) ? JObject.Parse(File.ReadAllText(path)) : null;
            } catch (Exception ex) when (ex is not OutOfMemoryException) {
                Logger.Warn(ex, "读取父版本 JSON 失败：" + parent);
                return null;
            }
        };
    }

}
