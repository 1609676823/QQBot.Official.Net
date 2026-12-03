using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_member.html">获取频道成员详情</see>的响应。完整正文由基类保留。</summary>
public sealed class GuildMemberResponse : QueryResponse
{
    /// <summary>该成员的频道用户资料，标识仅在机器人场景流通。缺失或不是对象时为 null。</summary>
    [JsonPropertyName("user")] public GuildMemberUser? User { get; private set; }

    /// <summary>该用户在频道内的昵称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("nick")] public string? Nick { get; private set; }

    /// <summary>该成员所属的频道身份组 ID 列表。缺失或不是数组时为 null；空数组保留为空集合。</summary>
    [JsonPropertyName("roles")] public IReadOnlyList<string>? Roles { get; private set; }

    /// <summary>该成员加入频道的时间，保留 ISO 8601 字符串。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("joined_at")] public string? JoinedAt { get; private set; }

    /// <summary>响应中可选的 deaf 状态；成员数据字典未进一步定义其取值语义。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("deaf")] public bool? Deaf { get; private set; }

    /// <summary>响应中可选的 mute 状态；成员数据字典未进一步定义其作用范围。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("mute")] public bool? Mute { get; private set; }

    /// <summary>响应中可选的 pending 状态；不据此推断入群申请或审核权限。缺失或不是 JSON 布尔值时为 null。</summary>
    [JsonPropertyName("pending")] public bool? Pending { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        User = null;
        Nick = null;
        Roles = null;
        JoinedAt = null;
        Deaf = null;
        Mute = null;
        Pending = null;
        var fields = root as JsonObject;

        try
        {
            if (fields?["user"] is JsonObject child)
                User = GuildMemberUser.FromFields(child);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["nick"] is JsonValue field && field.TryGetValue<string>(out var value))
                Nick = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["roles"] is JsonArray array)
            {
                var items = new List<string>();
                foreach (var element in array)
                {
                    try
                    {
                        if (element is JsonValue field && field.TryGetValue<string>(out var value))
                            items.Add(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                    }
                    catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }
                }
                Roles = items;
            }
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["joined_at"] is JsonValue field && field.TryGetValue<string>(out var value))
                JoinedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["deaf"] is JsonValue field && field.TryGetValue<bool>(out var value))
                Deaf = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["mute"] is JsonValue field && field.TryGetValue<bool>(out var value))
                Mute = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields?["pending"] is JsonValue field && field.TryGetValue<bool>(out var value))
                Pending = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return !string.IsNullOrWhiteSpace(User?.Id);
    }
}
