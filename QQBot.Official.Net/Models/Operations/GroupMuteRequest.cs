using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>群成员禁言设置；仅用于发送官方字段。</summary>
public sealed class GroupMuteRequest
{
    /// <summary>成员禁言变更列表，最多二十项。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public GroupMemberMuteChange[]? members { get; set; }
}
