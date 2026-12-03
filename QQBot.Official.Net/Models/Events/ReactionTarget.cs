using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/reaction/model.html#reactiontarget">频道表态的目标</see>。</summary>
public sealed class ReactionTarget
{
    /// <summary>从该条派发的同一棵 JSON 树读取；个别字段异常不会妨碍同级有效字段。</summary>
    /// <param name="node">已解析的对象节点，不复制或重新解析原文。</param>
    internal ReactionTarget(JsonObject node)
    {
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["type"] is JsonValue field && field.TryGetValue<long>(out var value))
                Type = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>目标 ID，不是表情或消息事件 ID；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>目标类型：0 消息、1 帖子、2 评论、3 回复；其他值原样保留；字段缺失或类型不符时为 null。</summary>
    [JsonPropertyName("type")] public long? Type { get; }
}
