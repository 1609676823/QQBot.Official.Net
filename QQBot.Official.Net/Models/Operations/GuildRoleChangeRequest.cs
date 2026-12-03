using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/post_guild_role.html">新建或修改频道身份组的可变属性</see>。仅用于发送，不持有响应原文。</summary>
public sealed class GuildRoleChangeRequest
{
    /// <summary>身份组名称。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? name { get; set; }

    /// <summary>十进制 ARGB 值。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public uint? color { get; set; }

    /// <summary>是否单独展示，0 或 1。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? hoist { get; set; }
}
