using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class InstanceSelectionResolverTests {

    private static MinecraftInstanceLocation Location(string minecraftPath, string folder, string id) => new() {
        Folder = new MinecraftFolder { Path = minecraftPath, Name = "默认" },
        Version = new MinecraftVersionInfo { Folder = folder, Id = id }
    };

    [Test]
    public async Task 按索引解析出文件夹名与MC路径() {
        var instances = new[] {
            Location(@"D:\mc", "1.20.1", "1.20.1"),
            Location(@"D:\mc2", "fabric-1.20.1", "1.20.1-fabric")
        };
        var selection = InstanceSelectionResolver.Resolve(instances, 1);
        await Assert.That(selection).IsNotNull();
        // 关键：必须是版本文件夹名，而不是 JSON 里的 id
        await Assert.That(selection!.Value.VersionFolder).IsEqualTo("fabric-1.20.1");
        await Assert.That(selection.Value.MinecraftPath).IsEqualTo(@"D:\mc2");
    }

    [Test]
    public async Task 文件夹名与id不同时取文件夹名() {
        var instances = new[] { Location(@"D:\mc", "custom-folder", "vanilla-id") };
        var selection = InstanceSelectionResolver.Resolve(instances, 0);
        await Assert.That(selection!.Value.VersionFolder).IsEqualTo("custom-folder");
        await Assert.That(selection.Value.VersionFolder).IsNotEqualTo("vanilla-id");
    }

    [Test]
    public async Task 按文件夹名查找下标() {
        var instances = new[] {
            Location(@"D:\mc", "1.20.1", "1.20.1"),
            Location(@"D:\mc", "fabric-1.20.1", "id-x"),
            Location(@"E:\mc", "1.20.1", "1.20.1")
        };
        await Assert.That(InstanceSelectionResolver.FindIndex(instances, "fabric-1.20.1")).IsEqualTo(1);
        await Assert.That(InstanceSelectionResolver.FindIndex(instances, "1.20.1")).IsEqualTo(0);
    }

    [Test]
    public async Task 找不到时返回负一() {
        var instances = new[] { Location(@"D:\mc", "1.20.1", "1.20.1") };
        await Assert.That(InstanceSelectionResolver.FindIndex(instances, "1.19.2")).IsEqualTo(-1);
        await Assert.That(InstanceSelectionResolver.FindIndex(instances, null)).IsEqualTo(-1);
        await Assert.That(InstanceSelectionResolver.FindIndex(instances, "")).IsEqualTo(-1);
        await Assert.That(InstanceSelectionResolver.FindIndex([], "1.20.1")).IsEqualTo(-1);
        await Assert.That(InstanceSelectionResolver.FindIndex(null, "1.20.1")).IsEqualTo(-1);
    }

    [Test]
    public async Task 越界或空列表返回空() {
        var instances = new[] { Location(@"D:\mc", "1.20.1", "1.20.1") };
        await Assert.That(InstanceSelectionResolver.Resolve(instances, -1)).IsNull();
        await Assert.That(InstanceSelectionResolver.Resolve(instances, 1)).IsNull();
        await Assert.That(InstanceSelectionResolver.Resolve(null, 0)).IsNull();
        await Assert.That(InstanceSelectionResolver.Resolve([], 0)).IsNull();
    }

    [Test]
    public async Task 数据不完整时返回空() {
        var instances = new[] { Location("", "1.20.1", "1.20.1") };
        await Assert.That(InstanceSelectionResolver.Resolve(instances, 0)).IsNull();
        var noFolder = new[] { Location(@"D:\mc", "", "id") };
        await Assert.That(InstanceSelectionResolver.Resolve(noFolder, 0)).IsNull();
    }

}
