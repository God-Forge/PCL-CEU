using System.IO.Compression;
using PCL.Core.Minecraft;
using PCL.Core.Modpack;

namespace PCL.Core.Tests;

public class OfflinePackTrailingSeparatorTests {

    private static (string Mc, string Instance) CreateMinecraft(string root) {
        var mc = Path.Combine(root, ".minecraft");
        var instance = Path.Combine(mc, "versions", "1.20.1");
        Directory.CreateDirectory(Path.Combine(instance, "mods"));
        Directory.CreateDirectory(Path.Combine(instance, "config"));
        File.WriteAllText(Path.Combine(instance, "1.20.1.json"),
            """{"id":"1.20.1","mainClass":"net.minecraft.client.main.Main"}""");
        File.WriteAllText(Path.Combine(instance, "1.20.1.jar"), "jar");
        File.WriteAllText(Path.Combine(instance, "mods", "a.jar"), "mod");
        File.WriteAllText(Path.Combine(instance, "config", "b.json"), "cfg");
        return (mc, instance);
    }

    [Test]
    public async Task 实例路径带尾分隔符时规则仍然生效() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-offline-sep-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var (mc, instance) = CreateMinecraft(root);
            var output = Path.Combine(root, "out.zip");
            // 关键：路径带尾分隔符，修复前会多切首字符导致规则匹配失效
            var withSeparator = instance + Path.DirectorySeparatorChar;
            var rules = ExportRuleSet.Parse("mods/");

            AdvancedMaintenanceService.ExportOfflinePack(withSeparator, mc, output,
                new ModpackExportOptions { IncludeLibraries = false }, rules);

            using var zip = ZipFile.OpenRead(output);
            var entries = zip.Entries.Select(entry => entry.FullName.Replace('\\', '/')).ToList();
            // mods 被包含，config 未被选中
            await Assert.That(entries.Any(name => name.EndsWith("mods/a.jar"))).IsTrue();
            await Assert.That(entries.Any(name => name.Contains("config/b.json"))).IsFalse();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 不带尾分隔符时行为一致() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-offline-nosep-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var (mc, instance) = CreateMinecraft(root);
            var output = Path.Combine(root, "out.zip");
            var rules = ExportRuleSet.Parse("mods/");

            AdvancedMaintenanceService.ExportOfflinePack(instance, mc, output,
                new ModpackExportOptions { IncludeLibraries = false }, rules);

            using var zip = ZipFile.OpenRead(output);
            var entries = zip.Entries.Select(entry => entry.FullName.Replace('\\', '/')).ToList();
            await Assert.That(entries.Any(name => name.EndsWith("mods/a.jar"))).IsTrue();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
