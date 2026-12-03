using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html#messagearkobjkv">频道 Ark 嵌套对象内的键值</see>。</summary>
public sealed class ReceivedArkValue
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReceivedArkValue(JsonObject node)
    {
        try
        {
            if (node["key"] is JsonValue field && field.TryGetValue<string>(out var value))
                Key = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["value"] is JsonValue field && field.TryGetValue<string>(out var value))
                Value = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>键名；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("key")] public string? Key { get; }

    /// <summary>模板值，可能含签名或地址，不序列化；字段缺失或类型不符时为 null。</summary>
    [JsonIgnore, JsonPropertyName("value")] public string? Value { get; }
}
