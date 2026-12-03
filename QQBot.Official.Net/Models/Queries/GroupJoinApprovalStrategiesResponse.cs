using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.get.html">查询入群自动审批策略列表</see>的响应。完整正文由基类保留。</summary>
public sealed class GroupJoinApprovalStrategiesResponse : QueryResponse
{
    /// <summary>生效中的策略列表。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("strategies")] public IReadOnlyList<GroupJoinApprovalStrategy>? Strategies { get; private set; }

    /// <summary>下一页游标，空串表示已到末页。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("next_cursor")] public string? NextCursor { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Strategies = null;
        NextCursor = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["strategies"] is JsonArray array)
            {
                var items = new List<GroupJoinApprovalStrategy>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(GroupJoinApprovalStrategy.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Strategies = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["next_cursor"] is JsonValue field && field.TryGetValue<string>(out var value))
                NextCursor = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Strategies != null;
    }
}
