using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>的嵌套数据（GroupMutedMember），与根响应共享一次 JSON 解析。</summary>
public sealed class GroupMutedMember
{
    /// <summary>被禁言成员的 openid。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("member_openid")] public string? MemberOpenId { get; private set; }

    /// <summary>禁言到期时间（RFC3339 格式）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("mute_expire_at")] public string? MuteExpireAt { get; private set; }

    /// <summary>被禁言成员的昵称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; private set; }

    /// <summary>用户在应用/开放平台下的统一标识（如有）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GroupMutedMember。</returns>
    internal static GroupMutedMember FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GroupMutedMember();
        try
        {
            if (fields["member_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.MemberOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["mute_expire_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.MuteExpireAt = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (fields["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
