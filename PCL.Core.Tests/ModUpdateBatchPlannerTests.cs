using PCL.Core.Mods;

namespace PCL.Core.Tests;

public class ModUpdateBatchPlannerTests {

    private static ModInfo Local(string modId, string fileName = "") => new() {
        FilePath = @"D:\mc\mods\" + (fileName.Length > 0 ? fileName : modId + ".jar"),
        FileName = fileName.Length > 0 ? fileName : modId + ".jar",
        ModId = modId,
        Enabled = true
    };

    private static ModUpdateResult Update(string modId) => new() {
        ModId = modId,
        LocalVersion = "1.0",
        LatestVersion = "2.0",
        HasUpdate = true
    };

    [Test]
    public async Task 按ModId配对本地文件() {
        var plans = ModUpdateBatchPlanner.Build(
            [Update("sodium"), Update("lithium")],
            [Local("sodium", "sodium-1.0.jar"), Local("lithium", "lithium-1.0.jar")]);

        await Assert.That(plans.Count).IsEqualTo(2);
        await Assert.That(plans[0].LocalFileName).IsEqualTo("sodium-1.0.jar");
        await Assert.That(plans[1].LocalFileName).IsEqualTo("lithium-1.0.jar");
    }

    [Test]
    public async Task 找不到本地文件的更新被跳过() {
        var plans = ModUpdateBatchPlanner.Build([Update("missing")], [Local("sodium")]);
        await Assert.That(plans.Count).IsEqualTo(0);
    }

    [Test]
    public async Task 大小写不敏感匹配() {
        var plans = ModUpdateBatchPlanner.Build([Update("SODIUM")], [Local("sodium")]);
        await Assert.That(plans.Count).IsEqualTo(1);
    }

    [Test]
    public async Task 同一ModId只计划一次() {
        var plans = ModUpdateBatchPlanner.Build(
            [Update("sodium")],
            [Local("sodium", "a.jar"), Local("sodium", "b.jar")]);
        await Assert.That(plans.Count).IsEqualTo(1);
        // 保留第一个匹配项，避免重复更新同一 Mod
        await Assert.That(plans[0].LocalFileName).IsEqualTo("a.jar");
    }

    [Test]
    public async Task 空输入返回空计划() {
        await Assert.That(ModUpdateBatchPlanner.Build(null, [Local("a")]).Count).IsEqualTo(0);
        await Assert.That(ModUpdateBatchPlanner.Build([Update("a")], null).Count).IsEqualTo(0);
        await Assert.That(ModUpdateBatchPlanner.Build([], []).Count).IsEqualTo(0);
    }

    [Test]
    public async Task 计划与调用方后续状态变化无关() {
        var localMods = new List<ModInfo> { Local("sodium", "sodium-1.0.jar") };
        var plans = ModUpdateBatchPlanner.Build([Update("sodium")], localMods);

        // 模拟界面在更新过程中切换实例：原列表被清空替换
        localMods.Clear();
        localMods.Add(Local("other", "other.jar"));

        // 已生成的计划仍指向原来的文件
        await Assert.That(plans[0].LocalFileName).IsEqualTo("sodium-1.0.jar");
        await Assert.That(plans[0].LocalFilePath).Contains("sodium-1.0.jar");
    }

}
