using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>群黑名单变更；仅用于发送官方字段。</summary>
public sealed class GroupBlacklistRequest
{
    /// <summary>add 或 del。</summary>
    public string op { get; set; } = string.Empty;

    /// <summary>目标成员的 OpenID，最多二十项。</summary>
    public string[] member_openids { get; set; } = [];
}
