using System.Text.Json.Nodes;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#删除图片">删除素材图片</see>明确返回空 JSON 对象，不将缺失的正文或其他对象当作删除确认。</summary>
internal sealed class DeletedMaterialImageResponse : OperationResponse
{
    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root) => root is JsonObject { Count: 0 };
}
