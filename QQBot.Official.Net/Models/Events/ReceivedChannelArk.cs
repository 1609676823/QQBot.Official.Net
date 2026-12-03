using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html#messageark">频道 Ark 模板及键值</see>。</summary>
public sealed class ReceivedChannelArk
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReceivedChannelArk(JsonObject node)
    {
        try
        {
            if (node["template_id"] is JsonValue field && field.TryGetValue<long>(out var value))
                TemplateId = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["kv"] is JsonArray array)
            {
                var result = new List<ReceivedArkEntry>();
                foreach (var item in array)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new ReceivedArkEntry(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                Kv = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>平台 Ark 模板 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("template_id")] public long? TemplateId { get; }

    /// <summary>模板的键值项；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("kv")] public IReadOnlyList<ReceivedArkEntry>? Kv { get; }
}
