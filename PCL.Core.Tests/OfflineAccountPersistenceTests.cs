using PCL.Core.Login;

namespace PCL.Core.Tests;

public class OfflineAccountPersistenceTests {

    /// <summary>模拟 LoginSessionService.SetOffline 走到的持久化链路：Upsert → 序列化 → 重新解析。</summary>
    private static AccountEntry OfflineEntry(string name) => new() {
        Name = name,
        Uuid = "offline-" + name.ToLowerInvariant(),
        AccessToken = "",
        UserType = "legacy"
    };

    [Test]
    public async Task 切换离线账号后可重新读回() {
        var store = AccountStore.Empty;
        // 第一次切换
        store = store.Upsert(OfflineEntry("Steve"));
        var json = store.Serialize();

        // 模拟重启：从设置里解析回来
        var reloaded = AccountStore.Parse(json);
        await Assert.That(reloaded.Accounts.Count).IsEqualTo(1);
        await Assert.That(reloaded.Current).IsNotNull();
        await Assert.That(reloaded.Current!.Name).IsEqualTo("Steve");
    }

    [Test]
    public async Task 切换到新账号后当前选中随之改变() {
        var store = AccountStore.Empty.Upsert(OfflineEntry("Steve"));
        store = store.Upsert(OfflineEntry("Alex"));

        var reloaded = AccountStore.Parse(store.Serialize());
        // 不持久化当前选中就会回退到第一个账号，本次切换等于无效
        await Assert.That(reloaded.Current!.Name).IsEqualTo("Alex");
    }

    [Test]
    public async Task 同名账号不会重复添加() {
        var store = AccountStore.Empty.Upsert(OfflineEntry("Steve")).Upsert(OfflineEntry("Steve"));
        await Assert.That(AccountStore.Parse(store.Serialize()).Accounts.Count).IsEqualTo(1);
    }

}
