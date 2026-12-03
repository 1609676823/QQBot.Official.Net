using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/put_guild_member_role.html">子频道管理员身份组的目标子频道</see>。仅用于发送，不持有响应原文。</summary>
internal sealed class GuildRoleChannelRequest
{
    /// <summary>仅包含 id 的子频道对象。未提供的字段不写入请求。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public GuildRoleChannelId? channel { get; set; }
}
