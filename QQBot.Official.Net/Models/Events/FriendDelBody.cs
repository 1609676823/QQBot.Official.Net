using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/friend_del.html">删除机器人好友的事件体</see>，逐字段读取。</summary>
public sealed class FriendDelBody
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal FriendDelBody(JsonObject node)
    {
        try
        {
            if (node["timestamp"] is JsonValue field && field.TryGetValue<long>(out var value))
                Timestamp = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                OpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["author"] is JsonObject field) Author = new FriendEventAuthor(field);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>事件发生时间（Unix 秒）；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("timestamp")] public long? Timestamp { get; }

    /// <summary>用户 OpenID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("openid")] public string? OpenId { get; }

    /// <summary>好友的跨应用信息；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("author")] public FriendEventAuthor? Author { get; }
}
