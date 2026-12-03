using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/delete_member.html">删除频道成员时随请求发送的处置选项</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class GuildMemberRemovalRequest
{
    /// <summary>是否同时加入黑名单。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? add_blacklist { get; set; }

    /// <summary>撤回消息的天数，0 不撤回、-1 全部。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? delete_history_msg_days { get; set; }
}
