using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>自动审批策略创建请求；仅用于发送官方字段。</summary>
public sealed class CreateGroupStrategyRequest
{
    /// <summary>关联群的 OpenID；与群号二选一。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[]? group_openids { get; set; }

    /// <summary>关联的 QQ 群号；与 OpenID 二选一。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ulong[]? group_ids { get; set; }

    /// <summary>on 或 off。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? is_enable { get; set; }

    /// <summary>RFC3339 到期时间；缺省由平台决定。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? expire_at { get; set; }

    /// <summary>开发者为策略设置的备注。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? remark { get; set; }
}
