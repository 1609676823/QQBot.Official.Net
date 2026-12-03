using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_files.post.html">群聊或单聊富媒体上传凭据</see>；不得在日志中输出原始内容。</summary>
internal sealed class ConversationMediaResponse : OperationResponse
{
    /// <summary>文件唯一 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("file_uuid")] public string? FileUuid { get; private set; }

    /// <summary>下次发送应原样交给平台的不透明文件凭据，不应记录；缺失或错型时为 null。</summary>
    [JsonPropertyName("file_info")] public string? FileInfo { get; private set; }

    /// <summary>文件凭据有效秒数；0 表示可长期使用；缺失或错型时为 null。</summary>
    [JsonPropertyName("ttl")] public long? Ttl { get; private set; }

    /// <summary>同时发送成功时的消息 ID；缺失或错型时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>平台提供的短时下载地址，可能含签名，不应记录；缺失或错型时为 null。</summary>
    [JsonPropertyName("raw_url")] public string? RawUrl { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        FileUuid = null;
        FileInfo = null;
        Ttl = null;
        Id = null;
        RawUrl = null;
        if (root is not JsonObject node) return false;
        try
        {
            if (node["file_uuid"] is JsonValue field && field.TryGetValue<string>(out var value))
                FileUuid = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["file_info"] is JsonValue field && field.TryGetValue<string>(out var value))
                FileInfo = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["ttl"] is JsonValue field && field.TryGetValue<long>(out var value))
                Ttl = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["raw_url"] is JsonValue field && field.TryGetValue<string>(out var value))
                RawUrl = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        return !string.IsNullOrWhiteSpace(FileInfo);
    }
}
