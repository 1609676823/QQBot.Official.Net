using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id_whitelist_users.post.html">修改入群自动审批策略的白名单号码</see>的回执；保留原始 JSON。</summary>
public sealed class GroupStrategyWhitelistResponse : OperationResponse
{
    /// <summary>被操作的策略 ID。缺失或错型为 null。</summary>
    [JsonPropertyName("strategy_id")] public string? StrategyId { get; private set; }

    /// <summary>修改后估算的 QQ 号码数量。缺失或错型为 null。</summary>
    [JsonPropertyName("whitelist_user_count")] public long? WhitelistUserCount { get; private set; }

    /// <summary>RFC3339 格式的更新时间。缺失或错型为 null。</summary>
    [JsonPropertyName("updated_at")] public string? UpdatedAt { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        StrategyId = null;
        WhitelistUserCount = null;
        UpdatedAt = null;
        var fields = root as JsonObject;
        try
        {
            if (fields?["strategy_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                StrategyId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        try
        {
            if (fields?["whitelist_user_count"] is JsonValue field && field.TryGetValue<long>(out var value))
                WhitelistUserCount = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        try
        {
            if (fields?["updated_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                UpdatedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        return !string.IsNullOrWhiteSpace(StrategyId) && WhitelistUserCount >= 0;
    }
}
