using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/post_api_permission_demand.html">发送频道接口授权链接时使用的申请</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class GuildPermissionDemandRequest
{
    /// <summary>接收链接的子频道 ID。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? channel_id { get; set; }

    /// <summary>接口标识。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public GuildPermissionTarget? api_identify { get; set; }

    /// <summary>调用接口所需用途说明。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? desc { get; set; }
}
