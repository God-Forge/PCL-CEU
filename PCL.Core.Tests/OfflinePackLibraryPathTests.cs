using System.IO.Compression;
using Newtonsoft.Json.Linq;
using PCL.Core.Minecraft;
using PCL.Core.Modpack;

namespace PCL.Core.Tests;

public class OfflinePackLibraryPathTests {

    /// <summary>构造一个最小可用的 .minecraft 结构：版本 JSON + 一个库文件 + 主 jar。</summary>
    private static (string Mc, string Instance) CreateMinecraft(string root) {
        var mc = Path.Combine(root, ".minecraft");
        var instance = Path.Combine(mc, "versions", "1.20.1");
        Directory.CreateDirectory(instance);

        // 库文件放在标准 Maven 路径下
        // JSON 中的 artifact.path 是 Maven 相对路径（不含 libraries 前缀）
        const string mavenPath = "org/example/demo/1.0/demo-1.0.jar";
        var libraryRelative = Path.Combine("libraries",
            mavenPath.Replace('/', Path.DirectorySeparatorChar));
        var libraryFull = Path.Combine(mc, libraryRelative);
        Directory.CreateDirectory(Path.GetDirectoryName(libraryFull)!);
        File.WriteAllText(libraryFull, "library-bytes");

        var json = new JObject {
            ["id"] = "1.20.1",
            ["mainClass"] = "net.minecraft.client.main.Main",
            ["libraries"] = new JArray {
                new JObject {
                    ["name"] = "org.example:demo:1.0",
                    ["downloads"] = new JObject {
                        ["artifact"] = new JObject {
                            ["path"] = mavenPath,
                            ["url"] = "https://example.invalid/demo-1.0.jar"
                        }
                    }
                }
            }
        };
        File.WriteAllText(Path.Combine(instance, "1.20.1.json"), json.ToString());
        File.WriteAllText(Path.Combine(instance, "1.20.1.jar"), "jar-bytes");
        return (mc, instance);
    }

    [Test]
    public async Task 离线包内库路径只有一层libraries() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-offline-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var (mc, instance) = CreateMinecraft(root);
            var output = Path.Combine(root, "offline.zip");

            AdvancedMaintenanceService.ExportOfflinePack(instance, mc, output,
                new ModpackExportOptions { IncludeLibraries = true });

            using var zip = ZipFile.OpenRead(output);
            var entries = zip.Entries.Select(entry => entry.FullName.Replace('\\', '/')).ToList();

            await Assert.That(entries).Contains("libraries/org/example/demo/1.0/demo-1.0.jar");
            // 关键断言：不能出现 libraries/libraries 双层
            await Assert.That(entries.Any(name => name.StartsWith("libraries/libraries/"))).IsFalse();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
