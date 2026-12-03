using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/friend_add.html">好友事件中的用户信息</see>，逐字段读取。</summary>
public sealed class FriendEventAuthor
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal FriendEventAuthor(JsonObject node)
    {
        try
        {
            if (node["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>跨应用用户 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; }
}
