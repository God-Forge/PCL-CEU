using PCL.Core.Java;

namespace PCL.Core.Tests;

public class JavaPackageServiceTests {

    /// <summary>构造一个能被 Detect 识别的最小 Java 目录。</summary>
    private static string CreateJavaHome(string root) {
        var home = Path.Combine(root, "jdk-17");
        Directory.CreateDirectory(Path.Combine(home, "bin"));
        File.WriteAllText(Path.Combine(home, "bin", "java.exe"), "stub");
        File.WriteAllText(Path.Combine(home, "release"),
            "JAVA_VERSION=\"17.0.9\"\nIMPLEMENTOR=\"Test\"\nOS_NAME=\"windows\"\nOS_ARCH=\"amd64\"\n");
        File.WriteAllText(Path.Combine(home, "readme.txt"), "hello");
        return home;
    }

    [Test]
    public async Task 目标已存在时覆盖为新包而不是删除() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-javapkg-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var home = CreateJavaHome(root);
            var output = Path.Combine(root, "out.javapkg");
            // 先放一个「用户已有的旧包」
            File.WriteAllText(output, "OLD-PACKAGE-CONTENT");

            var info = JavaPackageService.CreatePackage(home, output);

            await Assert.That(File.Exists(output)).IsTrue();
            await Assert.That(new FileInfo(output).Length).IsGreaterThan(20);
            // 旧内容必须已被新包替换，且临时文件不残留
            await Assert.That(File.ReadAllText(output).Contains("OLD-PACKAGE-CONTENT")).IsFalse();
            await Assert.That(Directory.GetFiles(root, "*.tmp-*").Length).IsEqualTo(0);
            await Assert.That(info.Size).IsGreaterThan(0);
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test]
    public async Task 导出失败时保留旧包() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-javapkg-fail-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var output = Path.Combine(root, "keep.javapkg");
            File.WriteAllText(output, "KEEP-ME");
            // 这个目录没有 bin/java.exe，Detect 会失败
            var brokenHome = Path.Combine(root, "broken-jdk");
            Directory.CreateDirectory(brokenHome);

            await Assert.That(() => JavaPackageService.CreatePackage(brokenHome, output))
                .Throws<Exception>();

            // 关键断言：失败后旧包必须原样保留
            await Assert.That(File.Exists(output)).IsTrue();
            await Assert.That(File.ReadAllText(output)).IsEqualTo("KEEP-ME");
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
