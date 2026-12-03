using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/get_guild_roles.html">获取频道身份组列表</see>的嵌套数据（GuildRoleItem），与根响应共享一次 JSON 解析。</summary>
public sealed class GuildRoleItem
{
    /// <summary>频道内的身份组 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>身份组名称。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; private set; }

    /// <summary>身份组颜色，以 ARGB 颜色值的无符号十进制整数表示。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("color")] public long? Color { get; private set; }

    /// <summary>在成员列表中单独显示此组的标记：0 否、1 是，线上类型为整数。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("hoist")] public long? Hoist { get; private set; }

    /// <summary>身份组当前人数，单位为人。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("number")] public long? Number { get; private set; }

    /// <summary>身份组人数上限，单位为人。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("member_limit")] public long? MemberLimit { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/get_guild_roles.html">获取频道身份组列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GuildRoleItem。</returns>
    internal static GuildRoleItem FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GuildRoleItem();
        try
        {
            if (fields["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["color"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.Color = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["hoist"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.Hoist = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["number"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.Number = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["member_limit"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.MemberLimit = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
