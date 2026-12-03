using System.Text.Json.Nodes;

namespace QQBot.Official.Net.Models.Operations;

/// <summary>无业务数据的操作如收到 JSON，区分空确认、显式成功码和格式不符的响应。</summary>
internal sealed class OperationAcknowledgement : OperationResponse
{
    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root) => root is JsonObject obj &&
        (obj.Count == 0 || ((obj.ContainsKey("code") || obj.ContainsKey("err_code")) &&
            obj.All(p => p.Key is "code" or "err_code" or "message" or "err_msg" or "msg")));
}
