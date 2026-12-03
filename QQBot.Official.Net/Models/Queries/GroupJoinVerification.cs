using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html">入群申请列表拉取</see>的嵌套数据（GroupJoinVerification），与根响应共享一次 JSON 解析。</summary>
public sealed class GroupJoinVerification
{
    /// <summary>入群验证方式：verify_message / admin_review_qa。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("method")] public string? Method { get; private set; }

    /// <summary>验证方式为 verify_message 时可能返回的验证留言。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("verify_message")] public string? VerifyMessage { get; private set; }

    /// <summary>验证方式为 admin_review_qa 时可能返回的管理员问题及申请人的答案。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("review_qa_list")] public IReadOnlyList<GroupReviewAnswer>? ReviewQaList { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html">入群申请列表拉取</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GroupJoinVerification。</returns>
    internal static GroupJoinVerification FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GroupJoinVerification();
        try
        {
            if (fields["method"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Method = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["verify_message"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.VerifyMessage = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["review_qa_list"] is JsonArray array)
            {
                var items = new List<GroupReviewAnswer>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GroupReviewAnswer.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.ReviewQaList = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
