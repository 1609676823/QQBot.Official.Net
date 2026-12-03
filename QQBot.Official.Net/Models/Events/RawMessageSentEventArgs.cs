namespace QQBot.Official.Net.Models.Events;

/// <summary>SDK 成功发送的一条网关文本报文。敏感字段在交给应用前已脱敏。</summary>
/// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
public sealed class RawMessageSentEventArgs : EventArgs
{
    /// <summary>封装已完成写入的报文视图；调用处应先完成字段脱敏。</summary>
    /// <param name="text">只供诊断的脱敏出站报文，不是带令牌的线上文本。</param>
    internal RawMessageSentEventArgs(string text) => Text = text;
    /// <summary>已发送报文的日志视图；Identify 与 Resume 的 <c>d.token</c> 固定为 <c>QQBot [REDACTED]</c>，Resume 的 <c>d.session_id</c> 也会遮盖。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public string Text { get; }
}
