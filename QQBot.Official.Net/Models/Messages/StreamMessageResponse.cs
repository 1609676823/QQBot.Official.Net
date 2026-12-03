using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_stream_messages.post.html">流式分片回执</see>；不得在日志中输出原始内容。</summary>
public sealed class StreamMessageResponse : OperationResponse
{
    /// <summary>本条流式消息 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>发送时间（RFC3339）；缺失或错型时为 null。</summary>
    [JsonPropertyName("timestamp")] public string? Timestamp { get; private set; }

    /// <summary>剩余字符数；缺失或错型时为 null。</summary>
    [JsonPropertyName("remain_msg_len")] public long? RemainMsgLen { get; private set; }

    /// <summary>可选的消息引用信息；缺失或错型时为 null。</summary>
    [JsonPropertyName("ext_info")] public StreamMessageReference? ExtInfo { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Id = null;
        Timestamp = null;
        RemainMsgLen = null;
        ExtInfo = null;
        if (root is not JsonObject node) return false;
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                Timestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["remain_msg_len"] is JsonValue field && field.TryGetValue<long>(out var value))
                RemainMsgLen = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["ext_info"] is JsonObject entry) ExtInfo = new StreamMessageReference(entry);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        return !string.IsNullOrWhiteSpace(Id);
    }
}
