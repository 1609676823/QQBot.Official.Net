using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute_multi_member.html">批量设置频道成员禁言的请求</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class GuildBatchMuteRequest
{
    /// <summary>到期时间，Unix 秒数字字符串。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? mute_end_timestamp { get; set; }

    /// <summary>时长秒数字符串。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? mute_seconds { get; set; }

    /// <summary>要设置禁言的频道成员 ID 列表。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[]? user_ids { get; set; }
}
