using System.IO.Compression;
using Newtonsoft.Json.Linq;
using PCL.Core.Modpack;
using PCL.Core.Net;

namespace PCL.Core.Tests;

public class ModpackInstallerOutcomeTests {

    /// <summary>构造一个 CurseForge 格式的整合包（清单里只有 projectID/fileID，没有下载地址）。</summary>
    private static string CreateCurseForgePack(string root) {
        var zipPath = Path.Combine(root, "cf-pack.zip");
        var manifest = new JObject {
            ["manifestType"] = "minecraftModpack",
            ["manifestVersion"] = 1,
            ["name"] = "Test Pack",
            ["minecraft"] = new JObject { ["version"] = "1.20.1" },
            ["files"] = new JArray {
                new JObject { ["projectID"] = 123, ["fileID"] = 456, ["required"] = true },
                new JObject { ["projectID"] = 789, ["fileID"] = 101, ["required"] = false }
            }
        };
        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        var entry = zip.CreateEntry("manifest.json");
        using var writer = new StreamWriter(entry.Open());
        writer.Write(manifest.ToString());
        return zipPath;
    }

    private sealed class NeverCalledDownload : IDownloadService {
        public int Calls;
        public Task<DownloadResult> DownloadAsync(DownloadRequest request,
            IProgress<DownloadProgress>? progress = null,
            CancellationToken cancellationToken = default) {
            Calls++;
            return Task.FromResult(new DownloadResult { Success = true });
        }
    }

    [Test]
    public async Task 全部跳过时不报告成功() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-modpack-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var zipPath = CreateCurseForgePack(root);
            var instance = Path.Combine(root, "instances", "demo");
            var download = new NeverCalledDownload();

            var result = await new ModpackInstaller(download).InstallAsync(zipPath, instance);

            // 关键断言：一个文件都没装，不能报成功
            await Assert.That(result.Success).IsFalse();
            await Assert.That(result.Downloaded).IsEqualTo(0);
            await Assert.That(result.Skipped).IsGreaterThan(0);
            await Assert.That(result.Message).Contains("暂不支持自动解析下载地址");
            await Assert.That(download.Calls).IsEqualTo(0);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 清单为空且无覆盖文件时也算未安装() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-modpack-empty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var zipPath = Path.Combine(root, "empty.zip");
            var manifest = new JObject {
                ["manifestType"] = "minecraftModpack",
                ["minecraft"] = new JObject { ["version"] = "1.20.1" },
                ["files"] = new JArray()
            };
            using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create)) {
                var entry = zip.CreateEntry("manifest.json");
                using var writer = new StreamWriter(entry.Open());
                writer.Write(manifest.ToString());
            }
            var instance = Path.Combine(root, "instances", "empty");
            var result = await new ModpackInstaller(new NeverCalledDownload()).InstallAsync(zipPath, instance);
            // 没有文件也没有覆盖内容：不算失败，但也不应声称安装了东西
            await Assert.That(result.Downloaded).IsEqualTo(0);
            await Assert.That(result.Overrides).IsEqualTo(0);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
