using PCL.Core.Tools;

namespace PCL.Core.Tests;

public class HelpXamlNamespaceMapperTests {

    [Test]
    public async Task 替换带程序集限定的旧命名空间() {
        var input = @"xmlns:local=""clr-namespace:PCL;assembly=PCL-0.9.2ceu""";
        var output = HelpXamlNamespaceMapper.Map(input);
        await Assert.That(output).IsEqualTo(@"xmlns:local=""clr-namespace:PCL.App.Controls""");
    }

    [Test]
    public async Task 替换不带程序集的旧命名空间() {
        var input = @"xmlns:local=""clr-namespace:PCL""";
        var output = HelpXamlNamespaceMapper.Map(input);
        await Assert.That(output).IsEqualTo(@"xmlns:local=""clr-namespace:PCL.App.Controls""");
    }

    [Test]
    public async Task 不会产生重复后缀() {
        var input = @"xmlns:local=""clr-namespace:PCL;assembly=PCL-0.9.2ceu"" xmlns:x=""clr-namespace:PCL""";
        var output = HelpXamlNamespaceMapper.Map(input);
        // 关键断言：不能出现 PCL.App.Controls.App.Controls
        await Assert.That(output).DoesNotContain("PCL.App.Controls.App.Controls");
        await Assert.That(output.Contains("clr-namespace:PCL.App.Controls")).IsTrue();
    }

    [Test]
    public async Task 保留真实的子命名空间() {
        var input = @"xmlns:core=""clr-namespace:PCL.Core"" xmlns:local=""clr-namespace:PCL""";
        var output = HelpXamlNamespaceMapper.Map(input);
        await Assert.That(output).Contains("clr-namespace:PCL.Core");
        await Assert.That(output).DoesNotContain("clr-namespace:PCL.App.Controls.Core");
    }

    [Test]
    public async Task 幂等() {
        var input = @"xmlns:local=""clr-namespace:PCL""";
        var once = HelpXamlNamespaceMapper.Map(input);
        var twice = HelpXamlNamespaceMapper.Map(once);
        await Assert.That(twice).IsEqualTo(once);
    }

    [Test]
    public async Task 空输入原样返回() {
        await Assert.That(HelpXamlNamespaceMapper.Map(null)).IsEqualTo("");
        await Assert.That(HelpXamlNamespaceMapper.Map("")).IsEqualTo("");
        await Assert.That(HelpXamlNamespaceMapper.Map("   ")).IsEqualTo("   ");
    }

    [Test]
    public async Task 已迁移的命名空间保持不变() {
        var input = @"xmlns:local=""clr-namespace:PCL.App.Controls""";
        await Assert.That(HelpXamlNamespaceMapper.Map(input)).IsEqualTo(input);
    }

}
