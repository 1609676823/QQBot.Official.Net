using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/post_api_permission_demand.html">授权请求所指的官方接口</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class GuildPermissionTarget
{
    /// <summary>官方接口模板路径。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? path { get; set; }

    /// <summary>HTTP 方法。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? method { get; set; }
}
