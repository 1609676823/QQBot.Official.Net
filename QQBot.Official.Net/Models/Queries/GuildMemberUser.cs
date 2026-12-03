using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_members.html">获取频道成员列表</see>的嵌套数据（GuildMemberUser），与根响应共享一次 JSON 解析。</summary>
public sealed class GuildMemberUser
{
    /// <summary>用户在机器人频道场景下的 ID，不是真实 QQ 号。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>用户的名称，区别于成员在频道内的昵称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("username")] public string? Username { get; private set; }

    /// <summary>用户头像地址；此属性不下载图片。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("avatar")] public string? Avatar { get; private set; }

    /// <summary>该用户是否为机器人。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("bot")] public bool? Bot { get; private set; }

    /// <summary>响应示例中的用户公开标记整数；不按未文档化的位解释。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("public_flags")] public long? PublicFlags { get; private set; }

    /// <summary>响应示例中的 system 布尔标记；不据此判断成员权限。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("system")] public bool? System { get; private set; }

    /// <summary>用户在特殊关联应用中的 OpenID；需单独申请并配置，不保证在本接口返回。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_openid")] public string? UnionOpenId { get; private set; }

    /// <summary>与 union_openid 同一关联应用中的用户信息；未开通或未下发时无此值。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("union_user_account")] public string? UnionUserAccount { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_members.html">获取频道成员列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GuildMemberUser。</returns>
    internal static GuildMemberUser FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GuildMemberUser();
        try
        {
            if (fields["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Id = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (fields["avatar"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Avatar = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["bot"] is JsonValue field && field.TryGetValue<bool>(out var value))
                item.Bot = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["public_flags"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.PublicFlags = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["system"] is JsonValue field && field.TryGetValue<bool>(out var value))
                item.System = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["union_openid"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.UnionOpenId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["union_user_account"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.UnionUserAccount = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
