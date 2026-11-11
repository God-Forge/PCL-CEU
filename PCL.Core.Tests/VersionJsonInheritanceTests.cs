using Newtonsoft.Json.Linq;
using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class VersionJsonInheritanceTests {

    private static JObject Parse(string json) => JObject.Parse(json);

    [Test]
    public async Task 没有继承时原样返回() {
        var child = Parse("""{"id":"1.20.1","libraries":[{"name":"a"}]}""");
        var merged = VersionJsonInheritance.Merge(child, _ => null);
        await Assert.That(((JArray)merged["libraries"]!).Count).IsEqualTo(1);
        await Assert.That(merged["inheritsFrom"]).IsNull();
    }

    [Test]
    public async Task 父版本的库会合并进来且只合并一次() {
        var parent = Parse("""{"id":"1.20.1","libraries":[{"name":"p1"},{"name":"p2"}]}""");
        var child = Parse("""{"id":"fabric-loader","inheritsFrom":"1.20.1","libraries":[{"name":"c1"}]}""");
        var merged = VersionJsonInheritance.Merge(child, name => name == "1.20.1" ? parent : null);

        var libraries = (JArray)merged["libraries"]!;
        // 关键断言：父库只出现一次，总数必须是 3 而不是被循环追加成 16 倍
        await Assert.That(libraries.Count).IsEqualTo(3);
        await Assert.That(libraries.Select(item => item["name"]!.ToString()).ToList())
            .IsEquivalentTo(new[] { "p1", "p2", "c1" });
    }

    [Test]
    public async Task 多级继承逐级合并() {
        var grand = Parse("""{"id":"1.20.1","libraries":[{"name":"g1"}]}""");
        var parent = Parse("""{"id":"forge","inheritsFrom":"1.20.1","libraries":[{"name":"p1"}]}""");
        var child = Parse("""{"id":"forge-47","inheritsFrom":"forge","libraries":[{"name":"c1"}]}""");
        var merged = VersionJsonInheritance.Merge(child, name => name switch {
            "1.20.1" => grand,
            "forge" => parent,
            _ => null
        });
        var libraries = (JArray)merged["libraries"]!;
        await Assert.That(libraries.Count).IsEqualTo(3);
        await Assert.That(merged["id"]!.ToString()).IsEqualTo("forge-47");
    }

    [Test]
    public async Task 合并后不残留inheritsFrom() {
        var parent = Parse("""{"id":"1.20.1"}""");
        var child = Parse("""{"id":"x","inheritsFrom":"1.20.1"}""");
        var merged = VersionJsonInheritance.Merge(child, _ => parent);
        await Assert.That(merged["inheritsFrom"]).IsNull();
    }

    [Test]
    public async Task 环形继承会终止() {
        var a = Parse("""{"id":"a","inheritsFrom":"b"}""");
        var b = Parse("""{"id":"b","inheritsFrom":"a"}""");
        var merged = VersionJsonInheritance.Merge(a, name => name == "a" ? a : b);
        // 不死循环即可
        await Assert.That(merged["id"]!.ToString()).IsEqualTo("a");
    }

    [Test]
    public async Task 父版本缺失时停止() {
        var child = Parse("""{"id":"x","inheritsFrom":"missing","libraries":[{"name":"c"}]}""");
        var merged = VersionJsonInheritance.Merge(child, _ => null);
        await Assert.That(((JArray)merged["libraries"]!).Count).IsEqualTo(1);
    }

    [Test]
    public async Task 子版本同名属性覆盖父版本() {
        var parent = Parse("""{"id":"1.20.1","mainClass":"parent.Main"}""");
        var child = Parse("""{"id":"x","inheritsFrom":"1.20.1","mainClass":"child.Main"}""");
        var merged = VersionJsonInheritance.Merge(child, _ => parent);
        await Assert.That(merged["mainClass"]!.ToString()).IsEqualTo("child.Main");
    }

    [Test]
    public async Task 库数量不随继承深度膨胀() {
        // 构造 3 层，每层 2 个库；正确结果是 6，而不是按循环次数放大
        var l0 = Parse("""{"id":"v0","libraries":[{"name":"a0"},{"name":"a1"}]}""");
        var l1 = Parse("""{"id":"v1","inheritsFrom":"v0","libraries":[{"name":"b0"},{"name":"b1"}]}""");
        var l2 = Parse("""{"id":"v2","inheritsFrom":"v1"}""");
        var merged = VersionJsonInheritance.Merge(l2, name => name switch { "v0" => l0, "v1" => l1, _ => null });
        await Assert.That(((JArray)merged["libraries"]!).Count).IsEqualTo(4);
    }

}
