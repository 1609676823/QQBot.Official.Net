using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary>已发送消息的回执；端点校验新消息 ID，不把等待审核当作已发送。</summary>
public abstract class TextReplyResponse : OperationResponse
{
    /// <summary>刚发送的新消息 ID，不是被回复的原消息 ID。缺失、错型或空白时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }
    /// <summary>平台返回的发送时间字符串。缺失或错型时为 null。</summary>
    [JsonPropertyName("timestamp")] public string? Timestamp { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Id = Timestamp = null;
        var fields = root as JsonObject;
        ReadReplyFields(fields);
        if (fields == null) return false;
        try
        {
            if (fields["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsInvalidField(ex)) { }
        try
        {
            if (fields["timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                Timestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsInvalidField(ex)) { }

        return Id is not null;
    }

    /// <summary>重置并提取当前端点特有的响应字段。</summary>
    /// <param name="fields">当前响应对象，解析失败时为 null。</param>
    internal abstract void ReadReplyFields(JsonObject? fields);

    /// <inheritdoc cref="OperationResponse.IsFieldError"/>
    internal static bool IsInvalidField(Exception error) => IsFieldError(error);
}
