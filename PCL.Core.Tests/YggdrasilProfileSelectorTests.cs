using Newtonsoft.Json.Linq;
using PCL.Core.Login;

namespace PCL.Core.Tests;

public class YggdrasilProfileSelectorTests {

    [Test]
    public async Task 优先使用selectedProfile() {
        var json = JObject.Parse("""
        {"selectedProfile":{"name":"Steve","id":"uuid-1"},"availableProfiles":[{"name":"Alex","id":"uuid-2"}]}
        """);
        var profile = YggdrasilProfileSelector.TrySelect(json);
        await Assert.That(profile).IsNotNull();
        await Assert.That(profile!["name"]!.ToString()).IsEqualTo("Steve");
    }

    [Test]
    public async Task selectedProfile为JSONnull时退回可用列表() {
        // 修复前：JValue(Type=Null) 不是 C# null，?? 不生效，
        // 随后 profile["name"] 在 JValue 上访问子元素抛 InvalidOperationException
        var json = JObject.Parse("""
        {"selectedProfile":null,"availableProfiles":[{"name":"Alex","id":"uuid-2"}]}
        """);
        var profile = YggdrasilProfileSelector.TrySelect(json);
        await Assert.That(profile).IsNotNull();
        await Assert.That(profile!["name"]!.ToString()).IsEqualTo("Alex");
    }

    [Test]
    public async Task 没有角色时返回空而不是抛异常() {
        // 修复前：空数组上的 [0] 抛 ArgumentOutOfRangeException
        var json = JObject.Parse("""{"selectedProfile":null,"availableProfiles":[]}""");
        await Assert.That(YggdrasilProfileSelector.TrySelect(json)).IsNull();
    }

    [Test]
    public async Task 两个字段都缺失时返回空() {
        var json = JObject.Parse("""{"accessToken":"token"}""");
        await Assert.That(YggdrasilProfileSelector.TrySelect(json)).IsNull();
        await Assert.That(YggdrasilProfileSelector.TrySelect(null)).IsNull();
    }

    [Test]
    public async Task Select在没有角色时抛出可读异常() {
        var json = JObject.Parse("""{"availableProfiles":[]}""");
        await Assert.That(() => YggdrasilProfileSelector.Select(json, "登录成功，但账号没有可用角色。"))
            .Throws<InvalidOperationException>();
    }

}
