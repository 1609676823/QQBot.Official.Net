using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>自动审批策略修改请求；仅用于发送官方字段。</summary>
public sealed class UpdateGroupStrategyRequest
{
    /// <summary>on 或 off。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? is_enable { get; set; }

    /// <summary>RFC3339 到期时间。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? expire_at { get; set; }

    /// <summary>关联群的增删操作。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public GroupStrategyAction? group_action { get; set; }

    /// <summary>用于标记策略的备注。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? remark { get; set; }
}
