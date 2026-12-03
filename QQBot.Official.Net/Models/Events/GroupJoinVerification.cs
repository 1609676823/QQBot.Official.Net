using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_join_request.html">入群验证方式和可能的问答</see>，逐字段读取。</summary>
public sealed class GroupJoinVerification
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal GroupJoinVerification(JsonObject node)
    {
        try
        {
            if (node["method"] is JsonValue field && field.TryGetValue<string>(out var value))
                Method = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["verify_message"] is JsonValue field && field.TryGetValue<string>(out var value))
                VerifyMessage = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["review_qa_list"] is JsonArray items)
            {
                var result = new List<GroupJoinReviewAnswer>();
                foreach (var item in items)
                {
                    try
                    {
                        if (item is JsonObject entry) result.Add(new GroupJoinReviewAnswer(entry));
                    }
                    catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
                }
                ReviewQaList = result.AsReadOnly();
            }
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>验证方式；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("method")] public string? Method { get; }

    /// <summary>申请人提交的验证消息；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("verify_message")] public string? VerifyMessage { get; }

    /// <summary>管理员问题及申请人的回答；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("review_qa_list")] public IReadOnlyList<GroupJoinReviewAnswer>? ReviewQaList { get; }
}
