using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html#messagearkkv">频道 Ark 的一项模板数据</see>。</summary>
public sealed class ReceivedArkEntry
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReceivedArkEntry(JsonObject node)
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
        try
        {
            if (node["obj"] is JsonArray array)
            {
                var result = new List<ReceivedArkObject>();
                foreach (var item in array)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new ReceivedArkObject(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                Obj = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>模板键；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("key")] public string? Key { get; }

    /// <summary>模板值，可能含签名或地址，不序列化；字段缺失或类型不符时为 null。</summary>
    [JsonIgnore, JsonPropertyName("value")] public string? Value { get; }

    /// <summary>嵌套对象列表；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("obj")] public IReadOnlyList<ReceivedArkObject>? Obj { get; }
}
