using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary>群 @ 消息的事件体 d。只保存本模型使用的官方字段；扩展字段保留在根模型的原文中。</summary>
public sealed class GroupAtMessageBody
{
    /// <summary>从已解析的<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 机器人消息</see>节点逐项读取，单个坏字段不影响其余字段。</summary>
    /// <param name="node">事件体 d 对象。</param>
    internal GroupAtMessageBody(JsonObject node)
    {
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["group_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                GroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["content"] is JsonValue field && field.TryGetValue<string>(out var value))
                Content = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                Timestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["message_type"] is JsonValue field && field.TryGetValue<long>(out var value))
                MessageType = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["union_group_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                UnionGroupOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["author"] is JsonObject author) Author = new GroupAtMessageAuthor(author);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>消息 ID，来自事件体而非网关顶层；缺失或空白时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>消息所在群的 OpenID；缺失或空白时为 null。</summary>
    [JsonPropertyName("group_openid")] public string? GroupOpenId { get; }

    /// <summary>文本正文，群文本通知需要非空白正文；保留原有空白和换行，缺失时为 null。</summary>
    [JsonPropertyName("content")] public string? Content { get; }

    /// <summary>可选的 RFC3339 发送时间，保留线上字符串；未提供时为 null。</summary>
    [JsonPropertyName("timestamp")] public string? Timestamp { get; }

    /// <summary>可选的消息内容类型，按官方整数读取；缺失或非整数时为 null。</summary>
    [JsonPropertyName("message_type")] public long? MessageType { get; }

    /// <summary>绑定第三方应用时可能下发的跨应用关联群 OpenID；缺失时为 null。</summary>
    [JsonPropertyName("union_group_openid")] public string? UnionGroupOpenId { get; }

    /// <summary>可选的消息发送者；缺失或不是对象时为 null。</summary>
    [JsonPropertyName("author")] public GroupAtMessageAuthor? Author { get; }
}
