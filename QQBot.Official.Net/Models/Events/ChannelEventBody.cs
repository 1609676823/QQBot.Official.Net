using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/channel_create.html">子频道创建、更新和删除事件中的子频道信息</see>，逐字段读取。</summary>
public sealed class ChannelEventBody
{
    /// <summary>读取当前节点；个别缺失或错型字段不影响其余字段。</summary>
    /// <param name="node">当前事件体或其中的对象节点。</param>
    internal ChannelEventBody(JsonObject node)
    {
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                Id = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["guild_id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                GuildId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["name"] is JsonValue field && field.TryGetValue<string>(out var value))
                Name = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["type"] is JsonValue field && field.TryGetValue<long>(out var value))
                Type = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["sub_type"] is JsonValue field && field.TryGetValue<long>(out var value))
                SubType = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["owner_id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                OwnerId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
        try
        {
            if (node["op_user_id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                OpUserId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (GatewayDispatchEventArgs.IsInvalidField(error)) { }
    }

    /// <summary>对象 ID，不取网关顶层事件 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("id")] public string? Id { get; }

    /// <summary>所属频道 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("guild_id")] public string? GuildId { get; }

    /// <summary>子频道名称；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("name")] public string? Name { get; }

    /// <summary>子频道类型；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("type")] public long? Type { get; }

    /// <summary>子频道子类型；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("sub_type")] public long? SubType { get; }

    /// <summary>创建者 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("owner_id")] public string? OwnerId { get; }

    /// <summary>操作人 ID；字段缺失或错型时为 null。</summary>
    [JsonPropertyName("op_user_id")] public string? OpUserId { get; }
}
