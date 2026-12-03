using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_generate_url_link.post.html">生成分享链接</see>的回执。</summary>
public sealed class BotShareLinkResponse : OperationResponse
{
    /// <summary>链接详情，缺失或错型时为 null。</summary>
    [JsonPropertyName("data")] public ShareDetails? Data { get; private set; }

    /// <summary>响应中 data 对象的字段。</summary>
    public sealed class ShareDetails
    {
        /// <summary>本次生成的链接；不应记入日志。</summary>
        [JsonPropertyName("url")] public string? Url { get; internal set; }
    }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Data = null;
        try
        {
            if ((root as JsonObject)?["data"] is JsonObject child)
            {
                Data = new ShareDetails();
                try
                {
                    if (child["url"] is JsonValue field && field.TryGetValue<string>(out var value))
                        Data.Url = Convert.ToString(value, CultureInfo.InvariantCulture);
                }
                catch (Exception ex) when (IsFieldError(ex)) { }
            }
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        return !string.IsNullOrWhiteSpace(Data?.Url);
    }
}
