using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">群消息结构化卡片</see>，逐字段读取。</summary>
public sealed class GroupMessageArk
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupMessageArk(JsonObject node)
    {
        try
        {
            if (node["prompt"] is JsonValue field && field.TryGetValue<string>(out var value))
                Prompt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["ark_type"] is JsonValue field && field.TryGetValue<string>(out var value))
                ArkType = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["ark_name"] is JsonValue field && field.TryGetValue<string>(out var value))
                ArkName = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["fields"] is JsonObject fields)
            {
                var result = new Dictionary<string, string>();
                foreach (var field in fields)
                {
                    try
                    {
                        // 卡片布局由 ark_type 决定。只投影已知的文本字段，其他结构留在信封原文。
                        if (field.Key is "tag" or "tags" or "title" or "desc" or "jump_url" or
                            "preview" or "source" or "source_logo" or "tag_icon" or "nickname" or
                            "avatar" or "address" && field.Value is JsonValue item &&
                            item.TryGetValue<string>(out var value) && value is not null)
                            result.Add(field.Key, Convert.ToString(value, CultureInfo.InvariantCulture)!);
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                Fields = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(result);
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>卡片提示文字；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("prompt")] public string? Prompt { get; }

    /// <summary>卡片类型标识；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("ark_type")] public string? ArkType { get; }

    /// <summary>卡片类型名称；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("ark_name")] public string? ArkName { get; }

    /// <summary>该卡片已知的文本字段；非文本和扩展字段仍在完整原文。地址可能含签名，不应打印。字段缺失或错型时为 null。</summary>
    [JsonIgnore, JsonPropertyName("fields")] public IReadOnlyDictionary<string, string>? Fields { get; }
}
