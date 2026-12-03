using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>批量移除群成员请求；仅用于发送官方字段。</summary>
public sealed class RemoveGroupMembersRequest
{
    /// <summary>需要从群中移除的成员，最多二十项。</summary>
    public string[] member_openids { get; set; } = [];
}
