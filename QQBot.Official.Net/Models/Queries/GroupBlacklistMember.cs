using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.get.html">群黑名单查询</see>的嵌套数据（GroupBlacklistMember），与根响应共享一次 JSON 解析。</summary>
public sealed class GroupBlacklistMember
{
    /// <summary>用户在应用/开放平台下的统一标识（如有）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; private set; }

    /// <summary>所列用户在该群内的成员 OpenID，不是真实 QQ 号。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; private set; }

    /// <summary>用户昵称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; private set; }

    /// <summary>拉黑时间戳（RFC3339 格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("banned_at")] public string? BannedAt { get; private set; }

    /// <summary>是否为机器人账号。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("bot")] public bool? Bot { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.get.html">群黑名单查询</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GroupBlacklistMember。</returns>
    internal static GroupBlacklistMember FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GroupBlacklistMember();
        try
        {
            if (fields["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["member_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.MemberOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["username"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Username = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["banned_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.BannedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["bot"] is JsonValue field && field.TryGetValue<bool>(out var value))
                item.Bot = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
