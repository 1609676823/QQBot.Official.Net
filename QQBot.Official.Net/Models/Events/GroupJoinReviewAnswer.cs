using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_join_request.html">一项入群验证问答</see>，逐字段读取。</summary>
public sealed class GroupJoinReviewAnswer
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupJoinReviewAnswer(JsonObject node)
    {
        try
        {
            if (node["question"] is JsonValue field && field.TryGetValue<string>(out var value))
                Question = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["answer"] is JsonValue field && field.TryGetValue<string>(out var value))
                Answer = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>管理员设置的问题；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("question")] public string? Question { get; }

    /// <summary>申请人的回答；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("answer")] public string? Answer { get; }
}
