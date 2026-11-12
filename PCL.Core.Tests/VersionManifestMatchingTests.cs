using Newtonsoft.Json.Linq;
using PCL.Core.Download;
using PCL.Core.Net;

namespace PCL.Core.Tests;

public class VersionManifestMatchingTests {

    private sealed class FakeFetcher(string manifestJson) : IStringFetcher {
        public int Calls;
        public Task<string> GetStringAsync(string url, CancellationToken cancellationToken = default) {
            Calls++;
            return Task.FromResult(manifestJson);
        }
        public Task<string> GetStringAsync(string url, IReadOnlyDictionary<string, string> headers,
            CancellationToken cancellationToken = default) => GetStringAsync(url, cancellationToken);
    }

    private static string Manifest(params (string Id, string Url)[] versions) {
        var json = new JObject {
            ["versions"] = new JArray(versions.Select(item => new JObject {
                ["id"] = item.Id,
                ["url"] = item.Url
            }))
        };
        return json.ToString();
    }

    [Test]
    public async Task 下划线版本号能匹配到原始id() {
        // 修复前：查询被规范化成 1.16-combat-3，manifest 里是 1.16_combat-3，永远匹配不到
        var fetcher = new FakeFetcher(Manifest(
            ("1.16_combat-3", "https://example.invalid/combat.json"),
            ("1.20.1", "https://example.invalid/1.20.1.json")));
        var service = new VersionManifestService(fetcher);

        var url = await service.GetVersionUrlAsync("1.16_combat-3");
        await Assert.That(url).IsEqualTo("https://example.invalid/combat.json");
    }

    [Test]
    public async Task 用连字符查询下划线版本也能匹配() {
        var fetcher = new FakeFetcher(Manifest(("1.16_combat-3", "https://example.invalid/combat.json")));
        var service = new VersionManifestService(fetcher);
        var url = await service.GetVersionUrlAsync("1.16-combat-3");
        await Assert.That(url).IsEqualTo("https://example.invalid/combat.json");
    }

    [Test]
    public async Task 普通版本号正常匹配() {
        var fetcher = new FakeFetcher(Manifest(("1.20.1", "https://example.invalid/1.20.1.json")));
        var service = new VersionManifestService(fetcher);
        await Assert.That(await service.GetVersionUrlAsync("1.20.1"))
            .IsEqualTo("https://example.invalid/1.20.1.json");
    }

    [Test]
    public async Task 不存在的版本抛出可读异常() {
        var fetcher = new FakeFetcher(Manifest(("1.20.1", "https://example.invalid/1.20.1.json")));
        var service = new VersionManifestService(fetcher);
        await Assert.That(async () => await service.GetVersionUrlAsync("9.9.9"))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task 空版本号抛出参数异常() {
        var service = new VersionManifestService(new FakeFetcher(Manifest()));
        await Assert.That(async () => await service.GetVersionUrlAsync("  "))
            .Throws<ArgumentException>();
    }

}
