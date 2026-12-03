using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html#messageembedfield">频道 Embed 的展示字段</see>。</summary>
public sealed class ReceivedEmbedField
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReceivedEmbedField(JsonObject node)
    {
        try
        {
            if (node["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>字段名；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; }
}
