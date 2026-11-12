using PCL.Core.Mods;

namespace PCL.Core.Tests;

public class ModProfileBrokenStoreTests {

    private static string TempInstance() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-modprofile-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "PCL"));
        return root;
    }

    [Test]
    public async Task 损坏的配置档会被备份而不是被覆盖() {
        var instance = TempInstance();
        try {
            var store = ModProfileService.GetStorePath(instance);
            File.WriteAllText(store, "{ 这不是合法 JSON，含用户既有配置档");

            // 读取：返回空库，但原文件必须先被备份
            var library = ModProfileService.Load(instance);
            await Assert.That(library.Profiles.Count).IsEqualTo(0);

            var backups = Directory.GetFiles(Path.GetDirectoryName(store)!, "ModProfiles.json.broken-*");
            await Assert.That(backups.Length).IsEqualTo(1);
            await Assert.That(File.ReadAllText(backups[0])).Contains("含用户既有配置档");
            // 原路径已让位，后续 Save 不会覆盖掉备份内容
            await Assert.That(File.Exists(store)).IsFalse();
        } finally {
            if (Directory.Exists(instance)) Directory.Delete(instance, true);
        }
    }

    [Test]
    public async Task 文件不存在时不产生备份() {
        var instance = TempInstance();
        try {
            var library = ModProfileService.Load(instance);
            await Assert.That(library.Profiles.Count).IsEqualTo(0);
            var backups = Directory.GetFiles(Path.GetDirectoryName(ModProfileService.GetStorePath(instance))!,
                "ModProfiles.json.broken-*");
            await Assert.That(backups.Length).IsEqualTo(0);
        } finally {
            if (Directory.Exists(instance)) Directory.Delete(instance, true);
        }
    }

    [Test]
    public async Task 正常配置档读取后仍可保存() {
        var instance = TempInstance();
        try {
            ModProfileService.Save(instance, new ModProfileLibrary {
                Format = ModProfileLibrary.FormatName,
                Version = ModProfileLibrary.CurrentVersion,
                Profiles = [
                    new ModProfile { Name = "默认", Entries = [] }
                ]
            });
            var loaded = ModProfileService.Load(instance);
            await Assert.That(loaded.Profiles.Count).IsEqualTo(1);
            await Assert.That(loaded.Profiles[0].Name).IsEqualTo("默认");
            var backups = Directory.GetFiles(Path.GetDirectoryName(ModProfileService.GetStorePath(instance))!,
                "ModProfiles.json.broken-*");
            await Assert.That(backups.Length).IsEqualTo(0);
        } finally {
            if (Directory.Exists(instance)) Directory.Delete(instance, true);
        }
    }

}
