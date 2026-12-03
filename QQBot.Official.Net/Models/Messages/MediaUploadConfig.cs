using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">服务端建议的上传设置</see>；不得在日志中输出原始内容。</summary>
public sealed class MediaUploadConfig
{
    /// <summary>并发上传数；缺失或错型时为 null。</summary>
    [JsonPropertyName("concurrency")] public long? Concurrency { get; }

    /// <summary>重试超时（秒）；缺失或错型时为 null。</summary>
    [JsonPropertyName("retry_timeout")] public long? RetryTimeout { get; }

    /// <summary>重试延迟（秒）；缺失或错型时为 null。</summary>
    [JsonPropertyName("retry_delay")] public long? RetryDelay { get; }

    /// <summary>从所属回执的同一棵节点树读取，不重新解析 JSON。</summary>
    /// <param name="node">嵌套对象节点。</param>
    internal MediaUploadConfig(JsonObject node)
    {
        try
        {
            if (node["concurrency"] is JsonValue field && field.TryGetValue<long>(out var value))
                Concurrency = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["retry_timeout"] is JsonValue field && field.TryGetValue<long>(out var value))
                RetryTimeout = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["retry_delay"] is JsonValue field && field.TryGetValue<long>(out var value))
                RetryDelay = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
    }
}
