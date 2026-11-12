using System.IO.Compression;
using Newtonsoft.Json.Linq;
using PCL.Core.Modpack;

namespace PCL.Core.Tests;

public class ModpackCurseForgeEntryTests {

    private static string CreatePack(string root, JObject manifest) {
        var zipPath = Path.Combine(root, "cf.zip");
        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        var entry = zip.CreateEntry("manifest.json");
        using var writer = new StreamWriter(entry.Open());
        writer.Write(manifest.ToString());
        return zipPath;
    }

    [Test]
    public async Task CurseForge条目保留项目与文件ID() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-cf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var manifest = new JObject {
                ["manifestType"] = "minecraftModpack",
                ["name"] = "TestPack",
                ["minecraft"] = new JObject { ["version"] = "1.20.1" },
                ["files"] = new JArray {
                    new JObject { ["projectID"] = 123456, ["fileID"] = 7890, ["required"] = true },
                    new JObject { ["projectID"] = 222, ["fileID"] = 333, ["required"] = false }
                }
            };
            var zipPath = CreatePack(root, manifest);
            var parsed = ModpackManifestParser.ReadFromZip(zipPath);

            await Assert.That(parsed).IsNotNull();
            await Assert.That(parsed!.Format).IsEqualTo(ModpackFormat.CurseForge);
            await Assert.That(parsed.Files.Count).IsEqualTo(2);
            // 关键断言：ID 必须被保留，否则这些文件永远无法解析下载地址
            await Assert.That(parsed.Files[0].ProjectId).IsEqualTo(123456);
            await Assert.That(parsed.Files[0].FileId).IsEqualTo(7890);
            await Assert.That(parsed.Files[0].HasPlatformReference).IsTrue();
            await Assert.That(parsed.Files[0].HasDownload).IsFalse();
            await Assert.That(parsed.Files[1].Required).IsFalse();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task Modrinth条目没有平台ID() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-mr-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var index = new JObject {
                ["formatVersion"] = 1,
                ["game"] = "minecraft",
                ["name"] = "MR",
                ["files"] = new JArray {
                    new JObject {
                        ["path"] = "mods/a.jar",
                        ["downloads"] = new JArray("https://example.invalid/a.jar"),
                        ["fileSize"] = 10,
                        ["hashes"] = new JObject { ["sha1"] = "abc" }
                    }
                }
            };
            var zipPath = Path.Combine(root, "mr.zip");
            using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create)) {
                var entry = zip.CreateEntry("modrinth.index.json");
                using var writer = new StreamWriter(entry.Open());
                writer.Write(index.ToString());
            }
            var parsed = ModpackManifestParser.ReadFromZip(zipPath);
            await Assert.That(parsed!.Format).IsEqualTo(ModpackFormat.Modrinth);
            await Assert.That(parsed.Files[0].HasDownload).IsTrue();
            await Assert.That(parsed.Files[0].HasPlatformReference).IsFalse();
            await Assert.That(parsed.Files[0].ProjectId).IsNull();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
