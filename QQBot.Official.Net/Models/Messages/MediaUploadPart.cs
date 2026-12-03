using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">一个待上传的分片</see>；不得在日志中输出原始内容。</summary>
internal sealed class MediaUploadPart
{
    /// <summary>分片序号（从零起）；缺失或错型时为 null。</summary>
    [JsonPropertyName("index")] public long? Index { get; }

    /// <summary>分片 PUT 签名地址，不附带 QQBot 认证头、不应记录；缺失或错型时为 null。</summary>
    [JsonPropertyName("presigned_url")] public string? PresignedUrl { get; }

    /// <summary>本分块的字节数（协议字符串）；缺失或错型时为 null。</summary>
    [JsonPropertyName("block_size")] public string? BlockSize { get; }

    /// <summary>签名地址、序号和实际字节数有效时才允许将此清单交给调用方。</summary>
    internal bool IsUsable => Index >= 0 && Uri.TryCreate(PresignedUrl, UriKind.Absolute, out var uri) &&
        uri.Scheme == "https" && !string.IsNullOrEmpty(uri.Host) && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0 &&
        long.TryParse(BlockSize, NumberStyles.None, CultureInfo.InvariantCulture, out var size) && size > 0;

    /// <summary>从所属回执的同一棵节点树读取，不重新解析 JSON。</summary>
    /// <param name="node">嵌套对象节点。</param>
    internal MediaUploadPart(JsonObject node)
    {
        try
        {
            if (node["index"] is JsonValue field && field.TryGetValue<long>(out var value))
                Index = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["presigned_url"] is JsonValue field && field.TryGetValue<string>(out var value))
                PresignedUrl = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
        try
        {
            if (node["block_size"] is JsonValue field && field.TryGetValue<string>(out var value))
                BlockSize = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (OperationResponse.IsFieldError(error)) { }
    }
}
