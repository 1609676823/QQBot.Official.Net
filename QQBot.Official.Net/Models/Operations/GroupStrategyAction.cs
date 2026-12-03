using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>策略关联群变更；仅用于发送官方字段。</summary>
public sealed class GroupStrategyAction
{
    /// <summary>add 或 del。</summary>
    public string op { get; set; } = string.Empty;

    /// <summary>群 OpenID 列表。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[]? group_openids { get; set; }

    /// <summary>群号列表。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ulong[]? group_ids { get; set; }
}
