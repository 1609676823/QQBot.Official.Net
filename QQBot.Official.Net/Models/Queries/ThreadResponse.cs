using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_thread.html">获取帖子详情</see>的响应。完整正文由基类保留。</summary>
public sealed class ThreadResponse : QueryResponse
{
    /// <summary>查询到的帖子，包含其所在频道、作者及主帖信息。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("thread")] public ThreadItem? Thread { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Thread = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["thread"] is JsonObject child)
                Thread = ThreadItem.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(Thread?.ThreadInfo?.ThreadId);
    }
}
