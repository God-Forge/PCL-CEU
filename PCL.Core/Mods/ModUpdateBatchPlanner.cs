namespace PCL.Core.Mods;

/// <summary>
/// 批量更新时的目标解析。
/// 更新是跨多次 await 的长流程，期间界面可能切换实例并替换 Mod 列表；
/// 必须在开始时把「本地文件」解析成快照，后续只使用快照，
/// 否则后半段更新会写进另一个实例。
/// </summary>
public static class ModUpdateBatchPlanner {

    /// <summary>一条待更新计划：更新项 + 它对应的本地文件。</summary>
    public readonly record struct Plan(ModUpdateResult Update, string LocalFilePath, string LocalFileName);

    /// <summary>
    /// 把更新列表与本地 Mod 快照配对；找不到本地文件的更新项被跳过。
    /// 返回的计划不依赖调用方后续的任何状态变化。
    /// </summary>
    public static IReadOnlyList<Plan> Build(
        IEnumerable<ModUpdateResult>? updates,
        IReadOnlyList<ModInfo>? localMods) {
        if (updates is null || localMods is null) return [];
        var byId = new Dictionary<string, ModInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var mod in localMods) {
            if (string.IsNullOrWhiteSpace(mod.ModId)) continue;
            // 同一 ModId 出现多次时保留第一个，避免计划里重复更新同一文件
            if (!byId.ContainsKey(mod.ModId)) byId[mod.ModId] = mod;
        }

        var plans = new List<Plan>();
        foreach (var update in updates) {
            if (string.IsNullOrWhiteSpace(update.ModId)) continue;
            if (!byId.TryGetValue(update.ModId, out var mod)) continue;
            if (string.IsNullOrWhiteSpace(mod.FilePath)) continue;
            plans.Add(new Plan(update, mod.FilePath, mod.FileName));
        }
        return plans;
    }

}
