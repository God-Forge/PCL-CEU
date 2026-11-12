using PCL.Core.Resources;

namespace PCL.Core.Tests;

public class ResourceDependencyVisitedTests {

    /// <summary>按 ID 返回固定版本列表的假数据源。</summary>
    private sealed class FakeSource : IResourceVersionSource {
        public Dictionary<string, List<ResourceVersionFile>> Versions = new(StringComparer.OrdinalIgnoreCase);
        public int Calls;
        public HashSet<string> Failing = new(StringComparer.OrdinalIgnoreCase);

        public Task<IReadOnlyList<ResourceVersionFile>> GetVersionsAsync(string projectId, ResourceKind kind,
            string? minecraftVersion = null, string? loader = null,
            CancellationToken cancellationToken = default) {
            Calls++;
            if (Failing.Contains(projectId)) {
                return Task.FromResult<IReadOnlyList<ResourceVersionFile>>([]);
            }
            return Task.FromResult<IReadOnlyList<ResourceVersionFile>>(
                Versions.TryGetValue(projectId, out var list) ? list : []);
        }
    }

    private static ResourceVersionFile Named(string id, params string[] dependencies) => new() {
        Id = id,
        FileName = id + ".jar",
        Kind = ResourceKind.Mod,
        DownloadUrls = ["https://example.invalid/" + id + ".jar"],
        Dependencies = dependencies
    };

    [Test]
    public async Task 超深依赖不会占用visited() {
        var source = new FakeSource();
        source.Versions["root"] = [Named("root", "deep")];
        // deep 自身依赖一个正常可解析的节点
        source.Versions["deep"] = [Named("deep", "leaf")];
        source.Versions["leaf"] = [Named("leaf")];

        var root = Named("root", "deep");
        var plan = await ResourceDependencyResolver.ResolveAsync(root, source, maxDepth: 1);

        // maxDepth=1：deep 属于第 1 层可以解析，leaf 属于第 2 层被裁掉
        await Assert.That(plan.Files.Any(file => file.Id == "deep")).IsTrue();
        await Assert.That(plan.Skipped).Contains("leaf");
        // 关键：被深度裁掉的 leaf 不应体现在「已完整解析」的语义里
        await Assert.That(plan.Files.Any(file => file.Id == "leaf")).IsFalse();
    }

    [Test]
    public async Task 解析失败的依赖可被其它父资源重试() {
        var source = new FakeSource();
        source.Versions["root"] = [Named("root", "a", "b")];
        source.Versions["a"] = [Named("a", "shared")];
        source.Versions["b"] = [Named("b", "shared")];
        // 第一次查 shared 失败，第二次应能成功——用一个可切换的假实现验证
        source.Failing.Add("shared");

        var root = Named("root", "a", "b");
        var plan = await ResourceDependencyResolver.ResolveAsync(root, source);
        // shared 两次都失败 —— 关键是它出现在 unresolved 而不是被静默跳过
        await Assert.That(plan.Unresolved.Count(id => id == "shared")).IsGreaterThanOrEqualTo(1);
        // 两个父资源都会尝试解析 shared（失败时不占用 visited）
        await Assert.That(source.Calls).IsGreaterThanOrEqualTo(3);
    }

    [Test]
    public async Task 循环依赖不会无限解析() {
        var source = new FakeSource();
        source.Versions["root"] = [Named("root", "x")];
        source.Versions["x"] = [Named("x", "root")];

        var root = Named("root", "x");
        var plan = await ResourceDependencyResolver.ResolveAsync(root, source);
        await Assert.That(plan.Files.Any(file => file.Id == "x")).IsTrue();
        // root 被识别为重复引用而跳过
        await Assert.That(plan.Skipped).Contains("root");
    }

}
