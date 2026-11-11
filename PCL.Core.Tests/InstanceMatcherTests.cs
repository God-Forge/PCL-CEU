using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class InstanceMatcherTests {

    private static MinecraftInstanceLocation Location(string mcPath, string folder) => new() {
        Folder = new MinecraftFolder { Path = mcPath, Name = mcPath },
        Version = new MinecraftVersionInfo { Folder = folder, Id = folder }
    };

    private static readonly MinecraftInstanceLocation[] Instances = [
        Location(@"D:\mc-a", "1.20.1"),
        Location(@"D:\mc-b", "1.20.1"),
        Location(@"D:\mc-b", "1.21")
    ];

    [Test]
    public async Task 同名版本按路径消歧() {
        var first = InstanceMatcher.Find(Instances, "1.20.1", @"D:\mc-a");
        var second = InstanceMatcher.Find(Instances, "1.20.1", @"D:\mc-b");
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotNull();
        await Assert.That(first!.Folder.Path).IsEqualTo(@"D:\mc-a");
        // 关键断言：不能两个都落到同一个实例上
        await Assert.That(second!.Folder.Path).IsEqualTo(@"D:\mc-b");
    }

    [Test]
    public async Task 路径不匹配时退回按名称() {
        var matched = InstanceMatcher.Find(Instances, "1.21", @"D:\mc-a");
        await Assert.That(matched).IsNotNull();
        await Assert.That(matched!.Version.Folder).IsEqualTo("1.21");
        await Assert.That(matched.Folder.Path).IsEqualTo(@"D:\mc-b");
    }

    [Test]
    public async Task 没有名称时返回空() {
        await Assert.That(InstanceMatcher.Find(Instances, null, @"D:\mc-a")).IsNull();
        await Assert.That(InstanceMatcher.Find(Instances, "", @"D:\mc-a")).IsNull();
    }

    [Test]
    public async Task 名称不存在时返回空() {
        await Assert.That(InstanceMatcher.Find(Instances, "1.19.2", @"D:\mc-a")).IsNull();
    }

    [Test]
    public async Task 空列表返回空() {
        await Assert.That(InstanceMatcher.Find(null, "1.20.1", @"D:\mc-a")).IsNull();
        await Assert.That(InstanceMatcher.Find([], "1.20.1", @"D:\mc-a")).IsNull();
    }

}
