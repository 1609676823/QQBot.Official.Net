using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_threads_list.html">获取帖子列表</see>的响应。完整正文由基类保留。</summary>
public sealed class ThreadsResponse : QueryResponse
{
    /// <summary>论坛子频道返回的帖子列表，不是评论或回复列表。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("threads")] public IReadOnlyList<ThreadItem>? Threads { get; private set; }

    /// <summary>平台的拉取完成标记：0 表示未完成，1 表示完成；线上值为整数。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("is_finish")] public long? IsFinish { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Threads = null;
        IsFinish = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["threads"] is JsonArray array)
            {
                var items = new List<ThreadItem>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonObject child)
                            items.Add(ThreadItem.FromFields(child));
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Threads = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["is_finish"] is JsonValue field && field.TryGetValue<long>(out var value))
                IsFinish = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return Threads is not null;
    }
}
