using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_threads_list.html">获取帖子列表</see>的嵌套数据（ThreadDetails），与根响应共享一次 JSON 解析。</summary>
public sealed class ThreadDetails
{
    /// <summary>主帖 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("thread_id")] public string? ThreadId { get; private set; }

    /// <summary>主帖标题。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("title")] public string? Title { get; private set; }

    /// <summary>主帖正文，保留平台返回的富文本字符串；不在此字段内再次解析。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("content")] public string? Content { get; private set; }

    /// <summary>主帖发表时间，保留 ISO 8601 字符串。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("date_time")] public string? DateTime { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_threads_list.html">获取帖子列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 ThreadDetails。</returns>
    internal static ThreadDetails FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new ThreadDetails();
        try
        {
            if (fields["thread_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.ThreadId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["title"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Title = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["content"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Content = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["date_time"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.DateTime = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
