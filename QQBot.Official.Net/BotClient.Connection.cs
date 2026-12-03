using System.Net.Http;
using System.Net.WebSockets;
using QQBot.Official.Net.Models.Connection;

namespace QQBot.Official.Net;

public sealed partial class BotClient
{
#if NET7_0_OR_GREATER
    private static readonly HttpMessageInvoker WebSocketTransport = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    });
#endif
    private readonly Func<Uri, CancellationToken, Task<WebSocket>> connectWebSocket;

    /// <summary>本实例最近一次完整有效的分片发现结果。通用模式或尚无有效结果时为 null。</summary>
    /// <remarks>这是<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">带分片 WSS 接入点</see>的查询快照，不代表已经握手成功或额度仍未变化。未通过校验的响应不会覆盖它。</remarks>
    public ShardedGatewayInfo? ShardedGatewayInfo => Api.ShardedGatewayInfo;

    /// <summary>
    /// 交换访问令牌、获取网关地址，并建立一次 WSS 连接。返回的套接字由调用者释放。
    /// 此低级方法不自动接收报文、不发送 Identify，也不等待 READY；需要托管会话时使用 <see cref="StartBot()"/>。
    /// </summary>
    /// <param name="cancellationToken">取消令牌交换、网关发现或握手。</param>
    /// <returns>已打开的套接字；调用方负责监听和释放。</returns>
    /// <exception cref="ObjectDisposedException">客户端已经释放或正在释放。</exception>
    /// <exception cref="OperationCanceledException">调用方取消了本次操作。</exception>
    /// <exception cref="BotAuthenticationException">令牌交换失败。</exception>
    /// <exception cref="BotGatewayException">网关发现失败、平台拒绝请求、返回地址无效或 WebSocket 握手失败。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    public async Task<WebSocket> ConnectGatewayAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        var token = await Api.ExchangeTokenAsync(cancellationToken).ConfigureAwait(false);
        var endpoint = await Api.QueryGatewayAsync(token.access_token, cancellationToken).ConfigureAwait(false);
        return await HandshakeAsync(endpoint, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>与已经发现的地址握手，成功后才移交打开的套接字。</summary>
    /// <param name="endpoint">已经过网关发现校验的绝对 WSS 地址。</param>
    /// <param name="cancellationToken">握手的取消信号。</param>
    /// <returns>已打开、尚未启动接收的连接。</returns>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    private async Task<WebSocket> HandshakeAsync(Uri endpoint, CancellationToken cancellationToken)
    {
        WebSocket? socket = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            socket = await connectWebSocket(endpoint, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (socket?.State != WebSocketState.Open)
                throw new BotGatewayException("WebSocket 握手未建立打开的连接。");

            var connected = socket;
            socket = null; // 所有权移交给调用者。
            return connected;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (BotGatewayException) { throw; }
        catch (Exception)
        {
            // 握手异常可能包含网关地址、查询参数或远端诊断，不向上透传。
            throw new BotGatewayException("WebSocket 握手失败。");
        }
        finally
        {
            if (socket is not null)
                try { socket.Dispose(); }
                catch (Exception) { /* 保留原本的握手错误或取消，不透出传输的清理细节。 */ }
        }
    }

    /// <summary>对发现的地址执行 WSS 握手，不在握手头中附加应用凭据。</summary>
    /// <param name="endpoint">发现请求得到的 WSS 地址。</param>
    /// <param name="cancellationToken">握手的取消信号。</param>
    /// <returns>调用方接管的套接字；失败时由本方法清理。</returns>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">WebSocket 网关协议</see>。</remarks>
    private static async Task<WebSocket> OpenWebSocketAsync(Uri endpoint, CancellationToken cancellationToken)
    {
        var socket = new ClientWebSocket();
        try
        {
            // 握手不携带 appId、clientSecret 或 QQBot 令牌。
#if NET7_0_OR_GREATER
            await socket.ConnectAsync(endpoint, WebSocketTransport, cancellationToken).ConfigureAwait(false);
#else
            // 早期 ClientWebSocket 不接受自定义握手处理程序。使用平台默认的 WSS 客户端；
            // 不启用默认凭据、不添加 Cookie 或鉴权头。可通过构造函数注入自定义连接器。
            await socket.ConnectAsync(endpoint, cancellationToken).ConfigureAwait(false);
#endif
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
