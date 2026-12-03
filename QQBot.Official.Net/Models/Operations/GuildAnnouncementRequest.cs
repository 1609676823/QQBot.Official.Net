using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/post_guild_announces.html">消息公告或推荐子频道公告的内容</see>。仅用于发送，不持有响应原文。</summary>
public sealed class GuildAnnouncementRequest
{
    /// <summary>消息公告引用的消息 ID。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? message_id { get; set; }

    /// <summary>消息公告所在子频道 ID。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? channel_id { get; set; }

    /// <summary>成员或欢迎公告类别。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public uint? announces_type { get; set; }

    /// <summary>覆盖现有推荐的子频道列表，最多三条。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public GuildRecommendedChannel[]? recommend_channels { get; set; }
}
