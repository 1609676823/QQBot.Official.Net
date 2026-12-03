using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.get.html">查询入群自动审批策略列表</see>的嵌套数据（GroupJoinApprovalStrategy），与根响应共享一次 JSON 解析。</summary>
public sealed class GroupJoinApprovalStrategy
{
    /// <summary>策略 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("strategy_id")] public string? StrategyId { get; private set; }

    /// <summary>关联的群 openid 列表（创建时使用 group_openids 时返回）。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("group_openids")] public IReadOnlyList<string>? GroupOpenIds { get; private set; }

    /// <summary>该策略关联的群号字符串；官方示例为脱敏号码，不应作为群 OpenID 使用。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("group_ids")] public IReadOnlyList<string>? GroupIds { get; private set; }

    /// <summary>白名单中的号码数量（估算，可能存在少量误差）。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("whitelist_user_count")] public long? WhitelistUserCount { get; private set; }

    /// <summary>策略是否启用，on-启用 off-关闭。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("is_enable")] public string? IsEnable { get; private set; }

    /// <summary>过期时间（RFC3339 格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("expire_at")] public string? ExpireAt { get; private set; }

    /// <summary>创建时间（RFC3339 格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("created_at")] public string? CreatedAt { get; private set; }

    /// <summary>最近更新时间（RFC3339 格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("updated_at")] public string? UpdatedAt { get; private set; }

    /// <summary>策略备注。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("remark")] public string? Remark { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.get.html">查询入群自动审批策略列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GroupJoinApprovalStrategy。</returns>
    internal static GroupJoinApprovalStrategy FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GroupJoinApprovalStrategy();
        try
        {
            if (fields["strategy_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.StrategyId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["group_openids"] is JsonArray array)
            {
                var items = new List<string>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonValue field && field.TryGetValue<string>(out var value))
                            items.Add(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.GroupOpenIds = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["group_ids"] is JsonArray array)
            {
                var items = new List<string>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonValue field && field.TryGetValue<string>(out var value))
                            items.Add(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                item.GroupIds = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["whitelist_user_count"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.WhitelistUserCount = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["is_enable"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.IsEnable = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["expire_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.ExpireAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["created_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.CreatedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["updated_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.UpdatedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["remark"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Remark = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
