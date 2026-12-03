using System.Text.Json.Nodes;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/patch_guild_role.html">修改身份组</see>的回执，除身份组字段外还应返回所属频道。</summary>
public sealed class GuildRoleUpdatedResponse : GuildRoleChangeResponse
{
    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root) =>
        base.ReadFields(root) && !string.IsNullOrWhiteSpace(GuildId);
}
