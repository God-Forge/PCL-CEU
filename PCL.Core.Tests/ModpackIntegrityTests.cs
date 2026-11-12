using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using PCL.Core.Modpack;
using PCL.Core.Net;

namespace PCL.Core.Tests;

public class ModpackIntegrityTests {

    private sealed class ScriptedDownload : IDownloadService {
        public DownloadRequest? LastRequest;
        public Func<DownloadRequest, Task<DownloadResult>> Handler = _ =>
            Task.FromResult(new DownloadResult { Success = true });

        public async Task<DownloadResult> DownloadAsync(DownloadRequest request,
            IProgress<DownloadProgress>? progress = null,
            CancellationToken cancellationToken = default) {
            LastRequest = request;
            return await Handler(request);
        }
    }

    private static string Sha1Hex(string content) {
        var hash = SHA1.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string CreatePack(string root, string fileContent, string declaredSha1, long declaredSize) {
        var zipPath = Path.Combine(root, "pack.zip");
        var index = new JObject {
            ["formatVersion"] = 1,
            ["game"] = "minecraft",
            ["name"] = "IntegrityPack",
            ["files"] = new JArray {
                new JObject {
                    ["path"] = "mods/demo.jar",
                    ["downloads"] = new JArray("https://example.invalid/demo.jar"),
                    ["fileSize"] = declaredSize,
                    ["hashes"] = new JObject { ["sha1"] = declaredSha1 }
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
    public async Task 哈希不符的文件计为失败并被删除() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-integrity-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var expected = Sha1Hex("correct-content");
            var zipPath = CreatePack(root, "correct-content", expected, "correct-content".Length);
            var instance = Path.Combine(root, "instances", "demo");
            var download = new ScriptedDownload {
                Handler = request => {
                    // 模拟镜像返回了错误内容
                    Directory.CreateDirectory(Path.GetDirectoryName(request.TargetPath)!);
                    File.WriteAllText(request.TargetPath, "corrupted-content");
                    return Task.FromResult(new DownloadResult { Success = true });
                }
            };

            var result = await new ModpackInstaller(download).InstallAsync(zipPath, instance);

            await Assert.That(result.Downloaded).IsEqualTo(0);
            await Assert.That(result.Failed).IsEqualTo(1);
            await Assert.That(result.Success).IsFalse();
            // 校验失败的文件必须被清掉，不能留下损坏内容
            await Assert.That(File.Exists(Path.Combine(instance, "mods", "demo.jar"))).IsFalse();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 哈希正确的文件计为成功() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-integrity-ok-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            const string content = "good-content";
            var zipPath = CreatePack(root, content, Sha1Hex(content), content.Length);
            var instance = Path.Combine(root, "instances", "demo");
            var download = new ScriptedDownload {
                Handler = request => {
                    Directory.CreateDirectory(Path.GetDirectoryName(request.TargetPath)!);
                    File.WriteAllText(request.TargetPath, content);
                    return Task.FromResult(new DownloadResult { Success = true });
                }
            };

            var result = await new ModpackInstaller(download).InstallAsync(zipPath, instance);
            await Assert.That(result.Downloaded).IsEqualTo(1);
            await Assert.That(result.Failed).IsEqualTo(0);
            await Assert.That(File.Exists(Path.Combine(instance, "mods", "demo.jar"))).IsTrue();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 清单中的文件大小会传给下载请求() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-integrity-size-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            const string content = "sized-content";
            var zipPath = CreatePack(root, content, "", 128);
            var instance = Path.Combine(root, "instances", "demo");
            var download = new ScriptedDownload {
                Handler = request => {
                    Directory.CreateDirectory(Path.GetDirectoryName(request.TargetPath)!);
                    File.WriteAllText(request.TargetPath, content);
                    return Task.FromResult(new DownloadResult { Success = true });
                }
            };

            await new ModpackInstaller(download).InstallAsync(zipPath, instance);
            await Assert.That(download.LastRequest).IsNotNull();
            await Assert.That(download.LastRequest!.MinSize).IsEqualTo(128);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
