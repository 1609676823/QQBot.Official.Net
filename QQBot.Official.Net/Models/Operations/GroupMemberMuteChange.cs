using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>群成员的单条禁言变更；仅用于发送官方字段。</summary>
public sealed class GroupMemberMuteChange
{
    /// <summary>add、update 或 del。</summary>
    public string op { get; set; } = string.Empty;

    /// <summary>被操作成员的 OpenID。</summary>
    public string member_openid { get; set; } = string.Empty;

    /// <summary>RFC3339 到期时间；解除时可传空串。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? mute_expire_at { get; set; }
}
