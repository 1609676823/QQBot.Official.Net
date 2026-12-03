using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/get_guild_api_permission.html">获取机器人在频道可用权限列表</see>的嵌套数据（GuildApiPermissionItem），与根响应共享一次 JSON 解析。</summary>
public sealed class GuildApiPermissionItem
{
    /// <summary>接口的路径模板，与 method 一同辨别操作；不是完整网址。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("path")] public string? Path { get; private set; }

    /// <summary>该权限条目对应的 HTTP 方法，例如 GET。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("method")] public string? Method { get; private set; }

    /// <summary>平台对该接口的名称或用途说明。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("desc")] public string? Desc { get; private set; }

    /// <summary>此频道对该接口的授权状态；1 表示已授权，不过滤其他状态。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("auth_status")] public long? AuthStatus { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/get_guild_api_permission.html">获取机器人在频道可用权限列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GuildApiPermissionItem。</returns>
    internal static GuildApiPermissionItem FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GuildApiPermissionItem();
        try
        {
            if (fields["path"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Path = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["method"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Method = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["desc"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Desc = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["auth_status"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.AuthStatus = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
