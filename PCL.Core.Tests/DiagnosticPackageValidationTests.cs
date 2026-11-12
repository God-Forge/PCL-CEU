using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class DiagnosticPackageValidationTests {

    [Test]
    public async Task 实例目录不存在时抛出明确异常() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-diag-" + Guid.NewGuid().ToString("N"));
        var missing = Path.Combine(root, "versions", "not-installed");
        var output = Path.Combine(root, "out.zip");
        // 修复前：直接抛底层 DirectoryNotFoundException，信息含糊
        await Assert.That(() => DiagnosticPackageService.Create(missing, root, output))
            .Throws<DirectoryNotFoundException>();
    }

    [Test]
    public async Task 空实例目录抛出参数异常() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-diag-" + Guid.NewGuid().ToString("N"));
        await Assert.That(() => DiagnosticPackageService.Create("", root, Path.Combine(root, "out.zip")))
            .Throws<ArgumentException>();
        await Assert.That(() => DiagnosticPackageService.Create("   ", root, Path.Combine(root, "out.zip")))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task 存在的实例目录能正常生成诊断包() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-diag-ok-" + Guid.NewGuid().ToString("N"));
        var instance = Path.Combine(root, "versions", "1.20.1");
        Directory.CreateDirectory(Path.Combine(instance, "logs"));
        Directory.CreateDirectory(Path.Combine(instance, "mods"));
        File.WriteAllText(Path.Combine(instance, "logs", "latest.log"), "log-line");
        var output = Path.Combine(root, "diag.zip");
        try {
            var result = DiagnosticPackageService.Create(instance, root, output);
            await Assert.That(result).IsNotNull();
            await Assert.That(File.Exists(output)).IsTrue();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
