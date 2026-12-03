namespace QQBot.Official.Net;

/// <summary>网关发现、WebSocket 握手、收发或鉴权失败。消息不包含令牌、网关地址或远端正文。</summary>
/// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
public sealed class BotGatewayException : Exception
{
    /// <summary>从本地诊断信息创建网关操作异常，不附带远端正文。</summary>
    /// <param name="message">调用处准备的不含密钥或令牌的错误说明。</param>
    internal BotGatewayException(string message) : base(message) { }
}
