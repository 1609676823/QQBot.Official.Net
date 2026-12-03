using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Connection;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">READY 的会话数据</see>，来自本次连接的 d 对象，不表示 SDK 已接受这次会话。</summary>
public sealed class ReadyData
{
    /// <summary>从<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">READY 载荷</see>的已有节点读取会话字段，不因可选字段的坏值丢弃有效标识。</summary>
    /// <param name="data">当前信封内的 d 对象。</param>
    internal ReadyData(JsonObject data)
    {
        try
        {
            if (data["session_id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                SessionId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (data["version"] is JsonValue field && field.TryGetValue<long>(out var value))
                Version = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (data["user"] is JsonObject user) User = new ReadyUser(user);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (data["shard"] is JsonArray shard)
            {
                var entries = new long?[shard.Count];
                for (var i = 0; i < entries.Length; i++)
                {
                    try
                    {
                        if (shard[i] is JsonValue field && field.TryGetValue<long>(out var value))
                            entries[i] = Convert.ToInt64(value, CultureInfo.InvariantCulture);
                    }
                    catch (Exception error) when (IsInvalidField(error)) { }
                }
                Shard = Array.AsReadOnly(entries);
            }
        }
        catch (Exception error) when (IsInvalidField(error)) { }
    }

    /// <summary>平台下发的协议版本；缺失或非整数时为 null。</summary>
    [JsonPropertyName("version")] public long? Version { get; }

    /// <summary>标识本次网关会话的不透明字符串；缺失、错型、空或纯空白时为 null，不按 GUID 转换。</summary>
    [JsonPropertyName("session_id")] public string? SessionId { get; }

    /// <summary>平台返回的当前机器人用户；缺失或非对象时为 null。</summary>
    [JsonPropertyName("user")] public ReadyUser? User { get; }

    /// <summary>网关返回的分片信息，按原位置读取分片编号和总片数；缺失或非数组时为 null，不可读的元素在原位置为 null。</summary>
    [JsonPropertyName("shard")] public IReadOnlyList<long?>? Shard { get; }

    /// <summary>READY 中的当前机器人身份，读取 d.user，不用会话或事件标识补齐身份。</summary>
    public sealed class ReadyUser
    {
        /// <summary>从<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session">READY</see>的用户节点独立读取各字段。</summary>
        /// <param name="user">本次 d.user 对象。</param>
        internal ReadyUser(JsonObject user)
        {
            try
            {
                if (user["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                    Id = Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            catch (Exception error) when (IsInvalidField(error)) { }
            try
            {
                if (user["username"] is JsonValue field && field.TryGetValue<string>(out var value))
                    Username = Convert.ToString(value, CultureInfo.InvariantCulture);
            }
            catch (Exception error) when (IsInvalidField(error)) { }
            try
            {
                if (user["bot"] is JsonValue field && field.TryGetValue<bool>(out var value))
                    Bot = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
            }
            catch (Exception error) when (IsInvalidField(error)) { }
        }

        /// <summary>网关标识的机器人用户 ID；缺失、错型或空白时为 null。</summary>
        [JsonPropertyName("id")] public string? Id { get; }

        /// <summary>平台提供的机器人用户名；缺失或错型时为 null。</summary>
        [JsonPropertyName("username")] public string? Username { get; }

        /// <summary>平台返回的机器人账户标记；缺失或非布尔值时为 null。</summary>
        [JsonPropertyName("bot")] public bool? Bot { get; }
    }

    /// <summary>只隔离字段的 JSON 读取与类型转换异常。</summary>
    /// <param name="error">访问或转换当前字段时遇到的异常。</param>
    /// <returns>当前字段不可读但其余字段可继续解析时为 true。</returns>
    internal static bool IsInvalidField(Exception error) =>
        error is JsonException or InvalidOperationException or FormatException or OverflowException or ArgumentException;
}
