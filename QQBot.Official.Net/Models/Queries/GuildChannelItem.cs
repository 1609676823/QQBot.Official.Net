using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Queries;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.get.html">获取子频道列表</see>的嵌套数据（GuildChannelItem），与根响应共享一次 JSON 解析。</summary>
public sealed class GuildChannelItem
{
    /// <summary>子频道 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; private set; }

    /// <summary>所属频道 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; private set; }

    /// <summary>子频道名。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; private set; }

    /// <summary>子频道类型: 0=文字, 2=语音, 4=分组, 10005=直播, 10006=应用, 10007=论坛。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("type")] public long? Type { get; private set; }

    /// <summary>子频道子类型（文字子频道）: 0=闲聊, 1=公告, 2=攻略, 3=开黑。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("sub_type")] public long? SubType { get; private set; }

    /// <summary>排序值，从 1 开始。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("position")] public long? Position { get; private set; }

    /// <summary>所属分组 ID（仅子频道有效）。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("parent_id")] public string? ParentId { get; private set; }

    /// <summary>创建人 ID。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("owner_id")] public string? OwnerId { get; private set; }

    /// <summary>子频道私密类型: 0=公开, 1=群主管理员可见, 2=群主管理员+指定成员。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("private_type")] public long? PrivateType { get; private set; }

    /// <summary>子频道发言权限: 0=无效, 1=所有人, 2=群主管理员+指定成员。缺失、非整数或超出 Int64 范围时为 null。</summary>
    [JsonPropertyName("speak_permission")] public long? SpeakPermission { get; private set; }

    /// <summary>应用子频道标识。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("application_id")] public string? ApplicationId { get; private set; }

    /// <summary>用户拥有的子频道权限。缺失或类型不符时为 null。</summary>
    [JsonPropertyName("permissions")] public string? Permissions { get; private set; }

    /// <summary>从同一棵节点树读取<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.get.html">获取子频道列表</see>的嵌套对象；坏字段彼此隔离。</summary>
    /// <param name="fields">本次对象的 JSON 节点。</param>
    /// <returns>已提取可用字段的 GuildChannelItem。</returns>
    internal static GuildChannelItem FromFields(JsonObject fields)
    {
        _ = fields.Count;
        var item = new GuildChannelItem();
        try
        {
            if (fields["id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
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
            if (fields["type"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.Type = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["sub_type"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.SubType = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["position"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.Position = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["parent_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.ParentId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["owner_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.OwnerId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["private_type"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.PrivateType = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["speak_permission"] is JsonValue field && field.TryGetValue<long>(out var value))
                item.SpeakPermission = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["application_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.ApplicationId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        try
        {
            if (fields["permissions"] is JsonValue field && field.TryGetValue<string>(out var value))
                item.Permissions = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (QueryResponse.IsFieldError(ex)) { }

        return item;
    }
}
