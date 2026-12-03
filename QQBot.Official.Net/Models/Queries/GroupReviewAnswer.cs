using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html">入群申请列表拉取</see>的嵌套数据（GroupReviewAnswer），与根响应共享一次 JSON 解析。</summary>
public sealed class GroupReviewAnswer
{
    /// <summary>管理员设置的问题。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("question")] public string? Question { get; private set; }

    /// <summary>申请人填写的答案。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("answer")] public string? Answer { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html">入群申请列表拉取</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GroupReviewAnswer。</returns>
    internal static GroupReviewAnswer FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GroupReviewAnswer();
        try
        {
            if (fields["question"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Question = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["answer"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Answer = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
