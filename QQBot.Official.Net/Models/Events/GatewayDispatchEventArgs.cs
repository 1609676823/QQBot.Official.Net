using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary>一条已识别的网关业务事件：保留完整<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关信封</see>，从同一棵节点树映射该类型的事件体。</summary>
/// <remarks>事件和观察者共享本对象；请勿在回调中重新赋值原文，也不要将可能含个人信息的原文写入日志。</remarks>
public abstract class GatewayDispatchEventArgs : EventArgs
{
    private readonly string eventType;
    private string? originalText;

    /// <summary>固定该模型对应的官方网关事件名称。</summary>
    /// <param name="eventType">本模型唯一接受的派发事件类型，区分大小写。</param>
    private protected GatewayDispatchEventArgs(string eventType) => this.eventType = eventType;

    /// <summary>本次接收的完整原文，不参与序列化。赋值会清除旧字段并解析本次输入。</summary>
    [JsonIgnore]
    public string? realJsonstring
    {
        get => originalText;
        set => DeserializeRequest(value);
    }

    /// <summary>网关操作码；派发事件应为整数 0。</summary>
    [JsonPropertyName("op")] public long? Op { get; private set; }

    /// <summary>网关派发的事件名；缺失或错型时为 null。</summary>
    [JsonPropertyName("t")] public string? T { get; private set; }

    /// <summary>可选的网关序号，不是消息 ID。</summary>
    [JsonPropertyName("s")] public long? S { get; private set; }

    /// <summary>顶层事件 ID；不同于被动回复应当引用的 d.id。</summary>
    [JsonPropertyName("id")] public string? EventId { get; private set; }

    /// <summary>记录完整<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关信封</see>，替换旧字段；不会发布事件或发送回复。</summary>
    /// <param name="json">本次完整报文；null、空白或畸形原文同样会清除旧字段。</param>
    public void DeserializeRequest(string? json)
    {
        originalText = json;
        Op = S = null;
        T = EventId = null;
        ReadBody(null);
        if (string.IsNullOrWhiteSpace(json)) return;

        JsonNode? node;
        try { node = JsonNode.Parse(json!); }
        catch (JsonException) { return; }
        catch (ArgumentException) { return; }
        if (node is JsonObject envelope) ReadEnvelope(envelope);
    }

    /// <summary>为已解析的<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">Dispatch 信封</see>选择对应的业务模型；不重建 JSON 树。</summary>
    /// <param name="text">接收循环重组的整条原文。</param>
    /// <param name="node">与原文对应的同一棵节点树。</param>
    /// <returns>支持的业务事件模型，或在操作码、事件名或事件体类型不匹配时返回 null。</returns>
    internal static GatewayDispatchEventArgs? FromGateway(string text, JsonObject node)
    {
        if (node["op"] is not JsonValue op || !op.TryGetValue<int>(out var code) || code != 0 ||
            node["t"] is not JsonValue t || !t.TryGetValue<string>(out var type) || node["d"] is not JsonObject)
            return null;
        GatewayDispatchEventArgs? message = type switch
        {
            C2CMessageEventArgs.EventType => new C2CMessageEventArgs(),
            GroupAtMessageEventArgs.EventType => new GroupAtMessageEventArgs(),
            ChannelAtMessageEventArgs.EventType => new ChannelAtMessageEventArgs(),
            DirectMessageEventArgs.EventType => new DirectMessageEventArgs(),
            GroupMessageEventArgs.EventType => new GroupMessageEventArgs(),
            FriendAddEventArgs.EventType => new FriendAddEventArgs(),
            FriendDelEventArgs.EventType => new FriendDelEventArgs(),
            C2CMsgReceiveEventArgs.EventType => new C2CMsgReceiveEventArgs(),
            C2CMsgRejectEventArgs.EventType => new C2CMsgRejectEventArgs(),
            GroupAddRobotEventArgs.EventType => new GroupAddRobotEventArgs(),
            GroupDelRobotEventArgs.EventType => new GroupDelRobotEventArgs(),
            GroupMsgReceiveEventArgs.EventType => new GroupMsgReceiveEventArgs(),
            GroupMsgRejectEventArgs.EventType => new GroupMsgRejectEventArgs(),
            GroupMemberAddEventArgs.EventType => new GroupMemberAddEventArgs(),
            GroupMemberRemoveEventArgs.EventType => new GroupMemberRemoveEventArgs(),
            GroupJoinRequestEventArgs.EventType => new GroupJoinRequestEventArgs(),
            GuildCreateEventArgs.EventType => new GuildCreateEventArgs(),
            GuildUpdateEventArgs.EventType => new GuildUpdateEventArgs(),
            GuildDeleteEventArgs.EventType => new GuildDeleteEventArgs(),
            ChannelCreateEventArgs.EventType => new ChannelCreateEventArgs(),
            ChannelUpdateEventArgs.EventType => new ChannelUpdateEventArgs(),
            ChannelDeleteEventArgs.EventType => new ChannelDeleteEventArgs(),
            _ => null
        };
        if (message is not null)
        {
            message.originalText = text;
            message.ReadEnvelope(node);
        }
        return message;
    }

    /// <summary>独立映射<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关信封</see>各字段；不把类型不符的事件当作本模型。</summary>
    /// <param name="node">已解析的网关信封。</param>
    private void ReadEnvelope(JsonObject node)
    {
        try
        {
            if (node["op"] is JsonValue field && field.TryGetValue<long>(out var value))
                Op = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (node["t"] is JsonValue field && field.TryGetValue<string>(out var value))
                T = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (node["s"] is JsonValue field && field.TryGetValue<long>(out var value))
                S = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        try
        {
            if (node["id"] is JsonValue field && field.TryGetValue<string>(out var value) && !string.IsNullOrWhiteSpace(value))
                EventId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
        if (Op != 0 || T != eventType) return;
        try
        {
            if (node["d"] is JsonObject body) ReadBody(body);
        }
        catch (Exception error) when (IsInvalidField(error)) { }
    }

    /// <summary>按当前事件类型映射事件体，或清除上次解析的事件体。</summary>
    /// <param name="body">当前 d 对象；清除旧值时为 null。</param>
    internal abstract void ReadBody(JsonObject? body);

    /// <summary>仅隔离 JSON 读取、类型转换和溢出的字段级错误。</summary>
    /// <param name="error">读取本字段造成的异常。</param>
    /// <returns>该字段不可读但其他字段仍可处理时为 true。</returns>
    internal static bool IsInvalidField(Exception error) =>
        error is JsonException or InvalidOperationException or FormatException or OverflowException or ArgumentException;
}
