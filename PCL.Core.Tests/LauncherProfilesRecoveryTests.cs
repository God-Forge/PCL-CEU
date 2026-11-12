using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class LauncherProfilesRecoveryTests {

    private static string TempMinecraft() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-profiles-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    [Test]
    public async Task 内容损坏时先备份再重建() {
        var mc = TempMinecraft();
        try {
            var path = Path.Combine(mc, "launcher_profiles.json");
            File.WriteAllText(path, "{ 这不是合法 JSON");

            var result = LauncherProfilesService.Update(mc, "PCL", "token");

            await Assert.That(result.Success).IsTrue();
            await Assert.That(result.BackupPath).IsNotNull();
            // 关键断言：原文件没有被删除，而是被备份保留
            await Assert.That(File.Exists(result.BackupPath!)).IsTrue();
            await Assert.That(File.ReadAllText(result.BackupPath!)).Contains("这不是合法 JSON");
            // 新文件是有效 JSON
            await Assert.That(File.Exists(path)).IsTrue();
            await Assert.That(Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path))["profiles"]).IsNotNull();
        } finally {
            if (Directory.Exists(mc)) Directory.Delete(mc, true);
        }
    }

    [Test]
    public async Task 文件被占用时不删除原文件() {
        var mc = TempMinecraft();
        try {
            var path = Path.Combine(mc, "launcher_profiles.json");
            // 先写一个有效文件，再独占打开制造 IO 失败
            LauncherProfilesService.EnsureCreated(mc);
            var original = File.ReadAllText(path);

            using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            var result = LauncherProfilesService.Update(mc, "PCL", "token");

            // IO 类失败不应触发重建
            await Assert.That(result.Success).IsFalse();
            await Assert.That(result.BackupPath).IsNull();
            hold.Dispose();
            // 原文件必须还在，内容未变
            await Assert.That(File.Exists(path)).IsTrue();
            await Assert.That(File.ReadAllText(path)).IsEqualTo(original);
        } finally {
            if (Directory.Exists(mc)) Directory.Delete(mc, true);
        }
    }

    [Test]
    public async Task 正常更新不产生备份() {
        var mc = TempMinecraft();
        try {
            var result = LauncherProfilesService.Update(mc, "PCL", "token");
            await Assert.That(result.Success).IsTrue();
            await Assert.That(result.BackupPath).IsNull();
        } finally {
            if (Directory.Exists(mc)) Directory.Delete(mc, true);
        }
    }

}
