using System.Net.WebSockets;

namespace QQBot.Official.Net.Models.Events;

/// <summary>一次监听已结束。关闭帧、帧内状态码和经过筛选的原因分别记录。</summary>
/// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
public sealed class DisconnectionEventArgs : EventArgs
{
    /// <summary>记录本次监听的结束状态，不保留任意远端正文。</summary>
    /// <param name="receivedCloseFrame">是否实际读取到 Close 帧。</param>
    /// <param name="closeStatus">传输返回的关闭码；可能没有。</param>
    /// <param name="reason">待筛选的远端原因。</param>
    internal DisconnectionEventArgs(bool receivedCloseFrame, WebSocketCloseStatus? closeStatus, string? reason)
    {
        ReceivedCloseFrame = receivedCloseFrame;
        CloseStatus = closeStatus;
        CloseReason = SafeReason(reason);
    }

    /// <summary>本次接收是否实际读到 WebSocket Close 帧；即使帧没有状态码也为 true。</summary>
    public bool ReceivedCloseFrame { get; }
    /// <summary>对端关闭帧中的状态码；连接异常中断或主动取消时可能没有状态码。</summary>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public WebSocketCloseStatus? CloseStatus { get; }

    /// <summary>对端提供的关闭原因：只公开已知固定短语；其他文本显示 [REDACTED]，缺失时为 null。不返回任意远端正文。</summary>
    public string? CloseReason { get; }

    /// <summary>只允许已知诊断整句，不通过猜测字符形状来识别凭据或其他敏感内容。</summary>
    /// <param name="reason">可能包含用户数据或控制字符的关闭原因。</param>
    /// <returns>已知诊断、固定脱敏标记或 null。</returns>
    private static string? SafeReason(string? reason)
    {
        if (string.IsNullOrEmpty(reason)) return null;
        foreach (string known in KnownReasons)
            if (string.Equals(known, reason, StringComparison.OrdinalIgnoreCase)) return known;
        return "[REDACTED]";
    }

    private static readonly string[] KnownReasons =
    [
        "Normal closure", "Going away", "Session timed out", "Session expired", "Invalid session",
        "Invalid seq", "Invalid sequence", "Rate limited", "Reconnect", "Heartbeat timeout",
        "Authentication failed", "Invalid token", "Invalid intents", "Disallowed intents", "Internal server error"
    ];
}
