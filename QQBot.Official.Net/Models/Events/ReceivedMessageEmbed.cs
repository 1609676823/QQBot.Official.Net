using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html#messageembed">频道 Embed 内容</see>。</summary>
public sealed class ReceivedMessageEmbed
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReceivedMessageEmbed(JsonObject node)
    {
        try
        {
            if (node["title"] is JsonValue field && field.TryGetValue<string>(out var value))
                Title = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["prompt"] is JsonValue field && field.TryGetValue<string>(out var value))
                Prompt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["thumbnail"] is JsonObject entry) Thumbnail = new ReceivedEmbedThumbnail(entry);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["fields"] is JsonArray array)
            {
                var result = new List<ReceivedEmbedField>();
                foreach (var item in array)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new ReceivedEmbedField(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                Fields = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>标题；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("title")] public string? Title { get; }

    /// <summary>弹窗文字；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("prompt")] public string? Prompt { get; }

    /// <summary>缩略图；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("thumbnail")] public ReceivedEmbedThumbnail? Thumbnail { get; }

    /// <summary>平台按序下发的字段；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("fields")] public IReadOnlyList<ReceivedEmbedField>? Fields { get; }
}
