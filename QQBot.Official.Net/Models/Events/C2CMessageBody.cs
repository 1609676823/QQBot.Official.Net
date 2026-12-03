using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_message_create.html">QQ 单聊事件体</see>中用于接收文本和定位会话的字段；未建模的扩展仍在原文中。</summary>
public sealed class C2CMessageBody
{
    /// <summary>从网关已解析的事件体逐字段映射，坏字段不影响其余字段。</summary>
    /// <param name="node">d 对象，不是整个网关信封。</param>
    internal C2CMessageBody(JsonObject node)
    {
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (node["author"] is JsonObject author) Author = new Sender(author);
        }
        catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>本条消息的 ID。缺失或错型时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>消息正文，保留空白与换行。缺失或错型时为 null。</summary>
    [JsonPropertyName("content")] public string? Content { get; }

    /// <summary>RFC3339 发送时间，保留线上字符串。缺失或错型时为 null。</summary>
    [JsonPropertyName("timestamp")] public string? Timestamp { get; }

    /// <summary>可选的整数消息内容类型。缺失或错型时为 null。</summary>
    [JsonPropertyName("message_type")] public long? MessageType { get; }

    /// <summary>该消息的可选发送者对象；缺失或错型时为 null。</summary>
    [JsonPropertyName("author")] public Sender? Author { get; }

    /// <summary>QQ 单聊事件体中的 author 对象，只读取此场景的身份字段。</summary>
    public sealed class Sender
    {
        /// <summary>从同一份事件树逐项映射发送者，不重新解析文本。</summary>
        /// <param name="node">事件体中的 author 节点。</param>
        internal Sender(JsonObject node)
        {
            try
            {
                if (node["user_openid"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                    UserOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
            try
            {
                if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                    Id = Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            catch (Exception error) when (GatewayTextMessageEventArgs.IsInvalidField(error)) { }
        }

        /// <summary>单聊用户 OpenID。缺失或错型时为 null。</summary>
        [JsonPropertyName("user_openid")] public string? UserOpenId { get; }

        /// <summary>发送者 ID；不作为 user_openid 的替代值。缺失或错型时为 null。</summary>
        [JsonPropertyName("id")] public string? Id { get; }
    }
}
