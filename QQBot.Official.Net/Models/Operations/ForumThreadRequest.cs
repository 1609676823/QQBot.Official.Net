using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/put_thread.html">发表频道帖子的请求</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class ForumThreadRequest
{
    /// <summary>帖子标题。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? title { get; set; }

    /// <summary>帖子正文，格式由 format 决定。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? content { get; set; }

    /// <summary>正文格式：文本 1、HTML 2、Markdown 3、JSON 4。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public uint? format { get; set; }
}
