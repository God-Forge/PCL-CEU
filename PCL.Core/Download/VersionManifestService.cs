using Newtonsoft.Json.Linq;
using PCL.Core.Net;

namespace PCL.Core.Download;

/// <summary>
/// 获取指定 Minecraft 版本的版本 JSON，优先 Mojang，失败后使用 BMCLAPI。
/// </summary>
public sealed class VersionManifestService {

    private static readonly string[] ManifestUrls = [
        "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json",
        "https://bmclapi2.bangbang93.com/mc/game/version_manifest_v2.json"
    ];

    private readonly IStringFetcher _fetcher;

    public VersionManifestService(IStringFetcher fetcher) {
        _fetcher = fetcher;
    }

    public async Task<IReadOnlyList<(string Id, string Type, string Url)>> GetVersionsAsync(CancellationToken cancellationToken = default) {
        Exception? lastError = null;
        foreach (var manifestUrl in ManifestUrls) {
            try {
                var manifest = JObject.Parse(await _fetcher.GetStringAsync(manifestUrl, cancellationToken).ConfigureAwait(false));
                var versions = manifest["versions"]?.OfType<JObject>()
                    .Select(item => (Id: item["id"]?.ToString() ?? "", Type: item["type"]?.ToString() ?? "", Url: item["url"]?.ToString() ?? ""))
                    .Where(item => !string.IsNullOrWhiteSpace(item.Id))
                    .ToList();
                if (versions is { Count: > 0 }) return versions!;
            } catch (OperationCanceledException) {
                throw;
            } catch (Exception ex) {
                lastError = ex;
            }
        }
        throw new InvalidOperationException("未能获取 Minecraft 版本列表。", lastError);
    }

    public async Task<string> GetVersionJsonAsync(string versionId, CancellationToken cancellationToken = default) {
        var url = await GetVersionUrlAsync(versionId, cancellationToken).ConfigureAwait(false);
        return await _fetcher.GetStringAsync(url, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> GetVersionUrlAsync(string versionId, CancellationToken cancellationToken = default) {
        if (string.IsNullOrWhiteSpace(versionId)) throw new ArgumentException("版本号不能为空。", nameof(versionId));
        Exception? lastError = null;
        foreach (var manifestUrl in ManifestUrls) {
            try {
                var manifest = JObject.Parse(await _fetcher.GetStringAsync(manifestUrl, cancellationToken).ConfigureAwait(false));
                var versions = manifest["versions"]?.OfType<JObject>().ToList() ?? [];
                // 先按原样精确匹配（manifest 里保存的是原始 id，例如 1.16_combat-3），
                // 未命中再退回到规范化后的比较，避免下划线被换成连字符后永远匹配不到
                var entry = versions.FirstOrDefault(item =>
                                string.Equals(item["id"]?.ToString(), versionId, StringComparison.OrdinalIgnoreCase))
                            ?? versions.FirstOrDefault(item =>
                                string.Equals(NormalizeToken(item["id"]?.ToString()), NormalizeToken(versionId),
                                    StringComparison.OrdinalIgnoreCase));
                var url = entry?["url"]?.ToString();
                if (!string.IsNullOrWhiteSpace(url)) return url!;
            } catch (OperationCanceledException) {
                throw;
            } catch (Exception ex) {
                lastError = ex;
            }
        }
        throw new InvalidOperationException($"未能获取 Minecraft {versionId} 的版本 JSON 地址。", lastError);
    }

    /// <summary>宽松比较用：只抹平下划线与连字符的差异，不做其它变换。</summary>
    private static string NormalizeToken(string? id) => (id ?? "").Replace('_', '-');

    private static string NormalizeId(string id) {
        var normalized = NormalizeToken(id);
        if (normalized != "1.0" && normalized.EndsWith(".0", StringComparison.Ordinal)) {
            normalized = normalized.Substring(0, normalized.Length - 2);
        }
        return normalized;
    }

}

