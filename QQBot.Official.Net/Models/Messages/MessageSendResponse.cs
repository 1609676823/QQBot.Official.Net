using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html">子频道发送结果</see>：新消息 ID 或待审核的审核 ID；两者含义不同。</summary>
public sealed class MessageSendResponse : OperationResponse
{
    /// <summary>真正发送后的新消息标识；待审核时为空。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }
    /// <summary>响应的消息时间字符串。</summary>
    [JsonPropertyName("timestamp")] public string? Timestamp { get; private set; }
    /// <summary>回执的官方业务码，304023/304024 表示等待审核而不是发送成功。</summary>
    [JsonPropertyName("code")] public long? Code { get; private set; }
    /// <summary>平台的待审核响应数据；普通已发消息不含此对象。</summary>
    [JsonPropertyName("data")] public AuditData? Data { get; private set; }

    /// <summary>嵌套在回执中的审核数据，仅由信封解析，不单独持有原文。</summary>
    public sealed class AuditData
    {
        /// <summary>本次等待审核的消息。</summary>
        [JsonPropertyName("message_audit")] public AuditInfo? MessageAudit { get; internal set; }
    }

    /// <summary>待审核消息的关联标识。</summary>
    public sealed class AuditInfo
    {
        /// <summary>审核 ID，不能用来撤回消息。</summary>
        [JsonPropertyName("audit_id")] public string? AuditId { get; internal set; }
    }

    /// <summary>data.message_audit.audit_id；仅供关联后续审核结果，不是消息 ID。</summary>
    [JsonIgnore] public string? AuditId => Data?.MessageAudit?.AuditId;
    /// <summary>当前回执包含有效的审核码和审核 ID。</summary>
    [JsonIgnore] public bool IsPendingAudit => IsSuccess && Code is 304023 or 304024 && AuditId is not null;

    /// <inheritdoc/>
    internal override bool AcceptsCode(string field, long code) => code == 0 || field == "code" && code is 304023 or 304024;

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Id = Timestamp = null;
        Data = null;
        Code = null;
        if (root is not JsonObject o) return false;
        try
        {
            if (o["code"] is JsonValue field && field.TryGetValue<JsonElement>(out var value))
                Code = HttpErrorCodeAndExpiry.ReadInteger(value);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        if (Code is 304023 or 304024)
        {
            try
            {
                if (o["data"] is JsonObject data && data["message_audit"] is JsonObject audit &&
                    audit["audit_id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                    Data = new AuditData { MessageAudit = new AuditInfo { AuditId = Convert.ToString(value, CultureInfo.InvariantCulture) } };
            }
            catch (Exception ex) when (IsFieldError(ex)) { }
            return AuditId is not null;
        }
        try
        {
            if (o["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        try
        {
            if (o["timestamp"] is JsonValue field && field.TryGetValue<string>(out var value))
                Timestamp = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        return Id is not null;
    }
}
