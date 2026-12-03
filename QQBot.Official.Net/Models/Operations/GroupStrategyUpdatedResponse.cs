using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id.patch.html">修改入群自动审批策略</see>的回执；保留原始 JSON。</summary>
public sealed class GroupStrategyUpdatedResponse : OperationResponse
{
    /// <summary>修改后的 on/off 状态。缺失或错型为 null。</summary>
    [JsonPropertyName("is_enable")] public string? IsEnable { get; private set; }

    /// <summary>RFC3339 格式到期时间。缺失或错型为 null。</summary>
    [JsonPropertyName("expire_at")] public string? ExpireAt { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        IsEnable = null;
        ExpireAt = null;
        var fields = root as JsonObject;
        try
        {
            if (fields?["is_enable"] is JsonValue field && field.TryGetValue<string>(out var value))
                IsEnable = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        try
        {
            if (fields?["expire_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                ExpireAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        return IsEnable is "on" or "off";
    }
}
