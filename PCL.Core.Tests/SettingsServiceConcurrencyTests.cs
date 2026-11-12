using PCL.Core.Settings;

namespace PCL.Core.Tests;

public class SettingsServiceConcurrencyTests {

    private static (SettingsService Service, string Root) Create() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-settings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return (new SettingsService(root), root);
    }

    [Test]
    public async Task 并发读写设置项不抛异常() {
        var (service, root) = Create();
        try {
            service.Register("Test.Concurrent", 0, SettingSource.Normal);
            var failures = 0;
            var tasks = Enumerable.Range(0, 8).Select(index => Task.Run(() => {
                try {
                    for (var i = 0; i < 200; i++) {
                        service.Set("Test.Concurrent", index * 1000 + i);
                        service.Get("Test.Concurrent");
                    }
                } catch (Exception) {
                    Interlocked.Increment(ref failures);
                }
            })).ToArray();
            await Task.WhenAll(tasks);
            // 修复前普通 Dictionary 并发写可能抛异常或损坏
            await Assert.That(failures).IsEqualTo(0);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 并发注册与读取不抛异常() {
        var (service, root) = Create();
        try {
            service.Register("Test.Base", 1, SettingSource.Normal);
            var failures = 0;
            var writer = Task.Run(() => {
                try {
                    for (var i = 0; i < 200; i++) service.Register("Test.Dynamic." + i, i, SettingSource.Normal);
                } catch (Exception) {
                    Interlocked.Increment(ref failures);
                }
            });
            var readers = Enumerable.Range(0, 4).Select(_ => Task.Run(() => {
                try {
                    for (var i = 0; i < 200; i++) service.Get("Test.Base");
                } catch (Exception) {
                    Interlocked.Increment(ref failures);
                }
            }));
            await Task.WhenAll([writer, .. readers]);
            await Assert.That(failures).IsEqualTo(0);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 并发失效实例缓存不抛异常() {
        var (service, root) = Create();
        try {
            service.Register("VersionRamCustom", 2048, SettingSource.Instance);
            var instance = Path.Combine(root, "versions", "1.20.1");
            Directory.CreateDirectory(instance);
            var failures = 0;
            var tasks = Enumerable.Range(0, 6).Select(index => Task.Run(() => {
                try {
                    for (var i = 0; i < 100; i++) {
                        if (index % 2 == 0) service.InvalidateInstanceCache(instance);
                        else service.Get("VersionRamCustom", instance);
                    }
                } catch (Exception) {
                    Interlocked.Increment(ref failures);
                }
            })).ToArray();
            await Task.WhenAll(tasks);
            await Assert.That(failures).IsEqualTo(0);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
