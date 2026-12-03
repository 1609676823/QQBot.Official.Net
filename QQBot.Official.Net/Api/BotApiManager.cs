using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using QQBot.Official.Net.Models.Connection;

namespace QQBot.Official.Net.Api;

/// <summary>一个 QQ 机器人客户端的 HTTP 接口。通过 <see cref="BotClient.Api"/> 获取，不负责 WebSocket 握手或接收。</summary>
/// <remarks>参见<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>和<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">带分片 WSS 接入点</see>。</remarks>
public sealed partial class BotApiManager
{
    /// <summary>以 POST 请求进行<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>的官方地址。</summary>
    private static readonly Uri TokenEndpoint = new("https://api.bot.qq.com/app/getAppAccessToken");
#if NETFRAMEWORK
    // 经典 HttpClientHandler 会在联网前拒绝平台要求的 GET 分页正文；WinHTTP 可按协议发送。
    private static readonly HttpClient DefaultHttpClient = new(new WinHttpHandler
    {
        AutomaticRedirection = false,
        CookieUsePolicy = CookieUsePolicy.IgnoreCookies
    });
#else
    private static readonly HttpClient DefaultHttpClient = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    });
#endif

    /// <summary>用于<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>的 HTTP 地址。</summary>
    private static readonly Uri GatewayEndpoint = new("https://api.bot.qq.com/gateway");
    /// <summary>查询建议片数和 Session 启动配额的<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">带分片 WSS 接入点</see>。</summary>
    private static readonly Uri ShardedGatewayEndpoint = new("https://api.bot.qq.com/gateway/bot");
    private readonly bool useShardedEndpoint;
    private volatile ShardedGatewayInfo? lastShardedGatewayInfo;

    private readonly BotClient owner;
    private readonly string appId;
    private readonly string clientSecret;
    private readonly HttpClient httpClient;

    /// <summary>绑定所属客户端、已校验的凭据和 HTTP 传输；构造时不联网。</summary>
    /// <param name="owner">受理新调用时检查生命周期的客户端。</param>
    /// <param name="appId">本客户端的 QQ 机器人应用 ID。</param>
    /// <param name="clientSecret">本客户端的应用密钥，不写入日志或异常。</param>
    /// <param name="httpClient">调用方管理的传输；为 null 时使用 SDK 的共享客户端。</param>
    /// <param name="useShardedEndpoint">是否只查询带分片信息的接入点。</param>
    /// <param name="mediaUploadClient">仅供内部分片 PUT 的独立传输；不复用调用方的 QQBot 客户端或其默认鉴权头。</param>
    internal BotApiManager(BotClient owner, string appId, string clientSecret, HttpClient? httpClient,
        bool useShardedEndpoint, HttpClient? mediaUploadClient = null)
    {
        this.owner = owner;
        this.appId = appId;
        this.clientSecret = clientSecret;
        this.httpClient = httpClient ?? DefaultHttpClient;
        this.mediaUploadClient = mediaUploadClient ?? DefaultMediaUploadClient;
        this.useShardedEndpoint = useShardedEndpoint;
    }

    /// <summary>本实例最近一次完整有效的分片发现结果。通用模式或尚无有效结果时为 null。</summary>
    /// <remarks>这是<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">带分片 WSS 接入点</see>的查询快照，不代表已经握手成功或额度仍未变化。未通过校验的响应不会覆盖它。</remarks>
    public ShardedGatewayInfo? ShardedGatewayInfo => lastShardedGatewayInfo;

    /// <summary>用本次指定的凭据换取令牌；未指定的字段使用所属客户端的配置，不改写默认值。</summary>
    /// <param name="appId">本次应用 ID；省略或为 null 时使用创建客户端时传入的应用 ID。</param>
    /// <param name="clientSecret">本次应用密钥；省略或为 null 时使用创建客户端时传入的密钥。</param>
    /// <returns>一次 HTTP 交换完成并通过校验后返回访问令牌及有效秒数；不缓存，也不建立网关连接。</returns>
    /// <exception cref="ArgumentException">显式提供的应用 ID 或密钥为空字符串或只含空白；未发送请求。</exception>
    /// <exception cref="ObjectDisposedException">客户端已经释放或正在释放。</exception>
    /// <exception cref="BotAuthenticationException">请求失败、平台拒绝请求或响应缺少有效凭证。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</remarks>
    public Task<AppAccessToken> getAppAccessToken(string? appId = null, string? clientSecret = null)
    {
        owner.ThrowIfDisposed();
        return ExchangeTokenAsync(CancellationToken.None, appId, clientSecret);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</summary>
    /// <inheritdoc cref="getAppAccessToken"/>
    public AppAccessToken GetAppAccessTokenSync(string? appId = null, string? clientSecret = null) =>
        getAppAccessToken(appId, clientSecret).GetAwaiter().GetResult();

    /// <summary>选择本次凭据，执行一次<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">令牌交换</see>；建连流程可中断这一步。</summary>
    /// <param name="cancellationToken">建连流程的取消信号；普通 HTTP 调用使用 <see cref="CancellationToken.None"/>。</param>
    /// <param name="appId">本次使用的应用 ID；null 使用所属客户端的值。</param>
    /// <param name="clientSecret">本次使用的应用密钥；null 使用所属客户端的值。</param>
    /// <returns>请求和业务校验成功后的访问令牌及有效秒数。</returns>
    /// <exception cref="ArgumentException">选定的应用 ID 或密钥为空白。</exception>
    /// <exception cref="OperationCanceledException">建连流程取消了本次交换。</exception>
    /// <exception cref="BotAuthenticationException">请求失败或未收到有效的访问凭证。</exception>
    internal async Task<AppAccessToken> ExchangeTokenAsync(CancellationToken cancellationToken,
        string? appId = null, string? clientSecret = null)
    {
        appId ??= this.appId;
        clientSecret ??= this.clientSecret;
        if (string.IsNullOrWhiteSpace(appId)) throw new ArgumentException("应用 ID 不能为空白。", nameof(appId));
        if (string.IsNullOrWhiteSpace(clientSecret)) throw new ArgumentException("应用密钥不能为空白。", nameof(clientSecret));

        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using var payload = new StringContent(JsonSerializer.Serialize(new AppAccessTokenRequest(appId, clientSecret)),
                Encoding.UTF8, "application/json");
            using var response = await httpClient.PostAsync(TokenEndpoint, payload, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw new BotAuthenticationException($"令牌交换失败（HTTP {(int)response.StatusCode}）。");

            using var body = await ReadBodyAsync(response.Content, cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            var received = new AppAccessTokenResponse(document.RootElement);
            if (string.IsNullOrWhiteSpace(received.access_token))
                throw new BotAuthenticationException("令牌响应缺少有效的 access_token。");
            if (received.expires_in is not > 0)
                throw new BotAuthenticationException("令牌响应缺少有效的 expires_in。");
            cancellationToken.ThrowIfCancellationRequested();
            return new AppAccessToken(received.access_token!, received.expires_in.Value);
        }
        catch (JsonException)
        {
            throw new BotAuthenticationException("令牌响应不是有效的 JSON。");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw new BotAuthenticationException("令牌请求超时或已中断。");
        }
        catch (HttpRequestException)
        {
            throw new BotAuthenticationException("无法完成令牌请求，请检查网络。");
        }
        catch (IOException)
        {
            throw new BotAuthenticationException("无法读取令牌响应。");
        }
        catch (BotAuthenticationException) { throw; }
        catch (Exception)
        {
            // 自定义 HTTP 传输或无效的 JSON 转义可能在异常中回显原文。
            throw new BotAuthenticationException("无法完成令牌交换或解析响应。");
        }
    }

    /// <summary>查询本客户端配置的普通或分片网关，返回 WSS 地址，不建立连接。</summary>
    /// <param name="token">可直接复用的原始访问令牌（不含 QQBot 前缀）；省略、为 null 或空白时，用本客户端凭据换取一次。</param>
    /// <returns>由平台返回并通过 SDK 地址校验的绝对 WSS URI。</returns>
    /// <exception cref="BotAuthenticationException">未提供可用令牌，且本次换取令牌失败；未请求网关地址。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端已经释放或正在释放。</exception>
    /// <exception cref="BotGatewayException">请求被拒绝、响应无效或分片网关当前无可用 Session 启动额度。</exception>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>、
    /// <see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/api-use.html#鉴权方式">API 调用的鉴权方式</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</remarks>
    public async Task<Uri> GetGatewayAsync(string? token = null)
    {
        owner.ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;

        return await QueryGatewayAsync(token!, CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>按本客户端的配置同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>或<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>，不建立 WebSocket 连接。</summary>
    /// <inheritdoc cref="GetGatewayAsync"/>
    public Uri GetGateway(string? token = null) =>
        GetGatewayAsync(token).GetAwaiter().GetResult();

    /// <summary>携带 QQBot 鉴权头查询网关，校验响应中的 WSS 地址。</summary>
    /// <param name="token">用于 HTTP 鉴权的访问令牌。</param>
    /// <param name="cancellationToken">发现请求及响应读取的取消信号。</param>
    /// <returns>由平台返回并通过 SDK 地址校验的绝对 WSS URI。</returns>
    /// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">获取带分片 WSS 接入点</see>、
    /// <see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/api-use.html#鉴权方式">API 调用的鉴权方式</see>。</remarks>
    internal async Task<Uri> QueryGatewayAsync(string token, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, useShardedEndpoint ? ShardedGatewayEndpoint : GatewayEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("QQBot", token);
            using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw new BotGatewayException($"获取网关地址失败（HTTP {(int)response.StatusCode}）。");

            using var body = await ReadBodyAsync(response.Content, cancellationToken).ConfigureAwait(false);
            using var json = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            var received = new GatewayResponse(json.RootElement, useShardedEndpoint);
            var endpoint = received.GetEndpoint();
            cancellationToken.ThrowIfCancellationRequested();
            if (useShardedEndpoint)
            {
                var info = received.ToShardedGatewayInfo();
                cancellationToken.ThrowIfCancellationRequested();
                lastShardedGatewayInfo = info;
                if (info.session_start_limit.remaining == 0 || info.session_start_limit.max_concurrency == 0)
                    throw new BotGatewayException("网关当前无可用的 Session 启动额度。");
            }
            return endpoint;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (BotGatewayException) { throw; }
        catch (Exception)
        {
            throw new BotGatewayException("无法获取或解析网关地址。");
        }
    }

    /// <summary>打开已缓冲的 HTTP 响应内容，在旧框架上先检查取消信号再读取。</summary>
    /// <param name="content">待解析的响应内容。</param>
    /// <param name="cancellationToken">取消本次读取。</param>
    /// <returns>供调用方读取并释放的响应流。</returns>
    private static Task<Stream> ReadBodyAsync(HttpContent content, CancellationToken cancellationToken)
    {
#if NET5_0_OR_GREATER
        return content.ReadAsStreamAsync(cancellationToken);
#else
        cancellationToken.ThrowIfCancellationRequested();
        return content.ReadAsStreamAsync();
#endif
    }
}
