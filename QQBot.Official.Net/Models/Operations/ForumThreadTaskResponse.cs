using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/put_thread.html">论坛发帖任务回执，不表示帖子已可见</see>。</summary>
public sealed class ForumThreadTaskResponse : OperationResponse
{
    /// <summary>发帖任务 ID，不是帖子 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("task_id")] public string? TaskId { get; private set; }

    /// <summary>发帖时间的 Unix 秒数字字符串；缺失或错型时为 null。</summary>
    [JsonPropertyName("create_time")] public string? CreateTime { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        TaskId = null;
        CreateTime = null;
        if (root is not JsonObject fields) return false;
        try
        {
            if (fields["task_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                TaskId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        try
        {
            if (fields["create_time"] is JsonValue field && field.TryGetValue<string>(out var value))
                CreateTime = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (OperationResponse.IsFieldError(ex)) { }
        return !string.IsNullOrWhiteSpace(TaskId);
    }
}
