using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute.html">设置禁言到期时间或时长；不含批量成员列表</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class GuildMuteRequest
{
    /// <summary>到期时间，Unix 秒数字字符串；零表示解除。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? mute_end_timestamp { get; set; }

    /// <summary>时长秒数字符串；零表示解除。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? mute_seconds { get; set; }
}
