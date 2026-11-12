using PCL.Core.Settings;

namespace PCL.Core.Tests;

public class IniFileConcurrencyTests {

    private static string TempDir() {
        var dir = Path.Combine(Path.GetTempPath(), "pcl-ini-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Test]
    public async Task 两个实例写同一文件不会互相覆盖() {
        var dir = TempDir();
        try {
            // 关键：两个独立实例，修复前各自持有自己的锁，读-改-写会互相覆盖
            var first = new IniFile(dir);
            var second = new IniFile(dir);

            // 并发写不同的键
            var tasks = new List<Task>();
            for (var i = 0; i < 40; i++) {
                var index = i;
                tasks.Add(Task.Run(() => {
                    var ini = index % 2 == 0 ? first : second;
                    ini.Write("Setup", "Key" + index, "Value" + index);
                }));
            }
            await Task.WhenAll(tasks);

            // 全部键都必须存在
            var check = new IniFile(dir);
            var missing = Enumerable.Range(0, 40)
                .Where(i => check.Read("Setup", "Key" + i) != "Value" + i)
                .ToList();
            await Assert.That(missing.Count).IsEqualTo(0);
        } finally {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Test]
    public async Task 同一实例的读写仍然正确() {
        var dir = TempDir();
        try {
            var ini = new IniFile(dir);
            ini.Write("Setup", "A", "1");
            ini.Write("Setup", "B", "2");
            await Assert.That(ini.Read("Setup", "A")).IsEqualTo("1");
            await Assert.That(ini.Read("Setup", "B")).IsEqualTo("2");
            await Assert.That(ini.HasKey("Setup", "A")).IsTrue();
        } finally {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Test]
    public async Task 删除键后其它键保留() {
        var dir = TempDir();
        try {
            var ini = new IniFile(dir);
            ini.Write("Setup", "A", "1");
            ini.Write("Setup", "B", "2");
            ini.Write("Setup", "A", null);
            await Assert.That(ini.Read("Setup", "A")).IsNull();
            await Assert.That(ini.Read("Setup", "B")).IsEqualTo("2");
        } finally {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

}
