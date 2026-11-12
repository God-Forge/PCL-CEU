using System.IO.Compression;
using Newtonsoft.Json.Linq;
using PCL.Core.Modpack;
using PCL.Core.Net;

namespace PCL.Core.Tests;

public class ModpackImportCancellationTests {

    /// <summary>下载被阻塞，直到传入的 CancellationToken 被取消。</summary>
    private sealed class BlockingDownload : IDownloadService {
        public int Calls;

        public async Task<DownloadResult> DownloadAsync(DownloadRequest request,
            IProgress<DownloadProgress>? progress = null,
            CancellationToken cancellationToken = default) {
            Interlocked.Increment(ref Calls);
            // 只有真正收到取消信号才会结束
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
            return new DownloadResult { Success = true };
        }
    }

    private static string CreateModrinthPack(string root) {
        var zipPath = Path.Combine(root, "pack.zip");
        var index = new JObject {
            ["formatVersion"] = 1,
            ["game"] = "minecraft",
            ["name"] = "Test Pack",
            ["versionId"] = "1.0.0",
            ["files"] = new JArray {
                new JObject {
                    ["path"] = "mods/demo.jar",
                    ["downloads"] = new JArray("https://example.invalid/demo.jar"),
                    ["fileSize"] = 16,
                    ["hashes"] = new JObject { ["sha1"] = "0000000000000000000000000000000000000000" }
                }
            }
        };
        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        var entry = zip.CreateEntry("modrinth.index.json");
        using var writer = new StreamWriter(entry.Open());
        writer.Write(index.ToString());
        return zipPath;
    }

    [Test]
    public async Task 取消令牌能中断导入() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-import-cancel-" + Guid.NewGuid().ToString("N"));
        var versions = Path.Combine(root, "versions");
        Directory.CreateDirectory(versions);
        try {
            var zipPath = CreateModrinthPack(root);
            var download = new BlockingDownload();
            var service = new ModpackImportService(download);
            using var cts = new CancellationTokenSource();

            var importTask = service.ImportAsync(zipPath, versions, "demo", cts.Token);
            // 等下载真正开始，再取消
            var started = await Task.WhenAny(
                Task.Run(async () => {
                    while (download.Calls == 0) await Task.Delay(20);
                }),
                Task.Delay(3000));
            await Assert.That(download.Calls).IsGreaterThan(0);

            cts.Cancel();
            // 修复前 token 被丢弃，这里会一直挂起；加超时让失败可见
            var finished = await Task.WhenAny(importTask, Task.Delay(5000));
            await Assert.That(finished).IsSameReferenceAs(importTask);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
