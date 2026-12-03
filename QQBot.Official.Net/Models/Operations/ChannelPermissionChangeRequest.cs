using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/put_channel_permissions.html">需要授予及移除的子频道权限位图</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class ChannelPermissionChangeRequest
{
    /// <summary>授予权限的十进制位图字符串。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? add { get; set; }

    /// <summary>移除权限的十进制位图字符串。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? remove { get; set; }
}
