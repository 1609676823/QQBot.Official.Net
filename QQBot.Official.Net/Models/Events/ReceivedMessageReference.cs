using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html#messagereference">频道消息引用</see>。</summary>
public sealed class ReceivedMessageReference
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReceivedMessageReference(JsonObject node)
    {
        try
        {
            if (node["message_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                MessageId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["ignore_get_message_error"] is JsonValue field && field.TryGetValue<bool>(out var value))
                IgnoreGetMessageError = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>被引用的消息 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("message_id")] public string? MessageId { get; }

    /// <summary>是否忽略获取引用详情时的错误；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("ignore_get_message_error")] public bool? IgnoreGetMessageError { get; }
}
