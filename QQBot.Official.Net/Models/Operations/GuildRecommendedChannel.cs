using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/post_guild_announces.html">推荐子频道及推荐语</see>。仅用于发送，不持有响应原文。</summary>
public sealed class GuildRecommendedChannel
{
    /// <summary>推荐子频道 ID。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? channel_id { get; set; }

    /// <summary>推荐语。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? introduce { get; set; }
}
