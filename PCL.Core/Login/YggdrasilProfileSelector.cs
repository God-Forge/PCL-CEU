using Newtonsoft.Json.Linq;

namespace PCL.Core.Login;

/// <summary>
/// 从 Yggdrasil 响应里挑选可用角色。
/// 必须显式判类型与数量：JSON 里的 null 在 Newtonsoft 中是 JValue(Type=Null)，
/// `??` 不会生效；空数组上的 [0] 会直接抛 ArgumentOutOfRangeException。
/// 这两种情况正是「账号没有角色」的常见响应，若不处理，
/// 友好提示永远走不到，用户看到的是底层异常。
/// </summary>
public static class YggdrasilProfileSelector {

    /// <summary>取出角色；没有可用角色时抛带说明的 <see cref="InvalidOperationException"/>。</summary>
    public static JObject Select(JObject? json, string message) {
        var profile = TrySelect(json);
        return profile ?? throw new InvalidOperationException(message);
    }

    /// <summary>尝试取出角色；没有时返回 <c>null</c>。</summary>
    public static JObject? TrySelect(JObject? json) {
        if (json is null) return null;

        // selectedProfile 可能是对象、JSON null 或缺失
        if (json["selectedProfile"] is JObject selected) return selected;

        // 退回到第一个可用角色
        if (json["availableProfiles"] is JArray { Count: > 0 } profiles
            && profiles[0] is JObject first) {
            return first;
        }
        return null;
    }

}
