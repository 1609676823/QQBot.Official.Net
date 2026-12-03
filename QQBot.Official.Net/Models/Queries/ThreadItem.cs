using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_threads_list.html">获取帖子列表</see>的嵌套数据（ThreadItem），与根响应共享一次 JSON 解析。</summary>
public sealed class ThreadItem
{
    /// <summary>帖子所属的频道 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; private set; }

    /// <summary>帖子所属的子频道 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("channel_id")] public string? ChannelId { get; private set; }

    /// <summary>发帖人的频道用户 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("author_id")] public string? AuthorId { get; private set; }

    /// <summary>主帖的标识、标题、正文和发表时间。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("thread_info")] public ThreadDetails? ThreadInfo { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_threads_list.html">获取帖子列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 ThreadItem。</returns>
    internal static ThreadItem FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new ThreadItem();
        try
        {
            if (fields["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["channel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.ChannelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["author_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.AuthorId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["thread_info"] is JsonObject child)
                item.ThreadInfo = ThreadDetails.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
