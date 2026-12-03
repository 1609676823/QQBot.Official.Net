using System.Net;
using System.Net.WebSockets;
using System.Text.Json;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>在内存中模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>及握手，验证请求顺序和失败边界。</summary>
public class GatewayTests
{
    /// <summary>独立连接操作仍服从调用方预先取消的令牌；既不进入令牌 HTTP 请求，也不尝试发现或握手。</summary>
    /// <returns>当低层操作取消且传输记录为空时完成。</returns>
    [Fact]
    public async Task PrecancelledConnectionDoesNotEnterAnyTransport()
    {
        var fake = new GatewayFixture();
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => bot.ConnectGatewayAsync(cancelled.Token));
        Assert.Empty(fake.Calls);
    }

    /// <summary>核对<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>与<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>的请求顺序和鉴权头，确认成功握手后由调用者接管套接字。</summary>
    /// <param name="explicitFalse">显式关闭分片发现或省略选项；两者应产生相同的通用发现请求。</param>
    /// <returns>在检查模拟请求、打开状态及释放行为后完成的测试任务。</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpenIsReturnedOnlyAfterTokenAndAuthenticatedGatewayDiscovery(bool explicitFalse)
    {
        var fake = new GatewayFixture();
        using var http = new HttpClient(fake);
        await using var bot = explicitFalse ? new BotClient(AppId, Secret, http, fake.Connect, useShardedEndpoint: false)
            : new BotClient(AppId, Secret, http, fake.Connect);

        using (var socket = await bot.ConnectGatewayAsync())
        {
            Assert.Same(fake.Socket, socket);
            Assert.Equal(WebSocketState.Open, socket.State);
            Assert.Equal([$"POST {TokenUrl}", $"GET {DiscoveryUrl}", $"CONNECT {GatewayUrl}"], fake.Calls);
            using var json = JsonDocument.Parse(fake.CredentialsJson!);
            Assert.Equal(AppId, json.RootElement.GetProperty("appId").GetString());
            Assert.Equal(Secret, json.RootElement.GetProperty("clientSecret").GetString());
            Assert.Null(fake.TokenAuthorization);
            Assert.Equal($"QQBot {Token}", fake.GatewayAuthorization);
            Assert.False(fake.GatewayHasBody);
            Assert.Null(http.DefaultRequestHeaders.Authorization);
            Assert.Null(bot.ShardedGatewayInfo);
        }
        Assert.True(fake.Socket.Disposed);
    }

    /// <summary>用<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">凭证交换</see>和<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">通用网关发现</see>依次验证数字或数字字符串零码；通用接口不解析分片专有数据。</summary>
    /// <returns>两个模拟 HTTP 请求完成、返回的凭证和地址经检查后结束。</returns>
    [Fact]
    public async Task ZeroCodesAreAcceptedWithoutInterpretingShardedFieldsOnTheGeneralEndpoint()
    {
        var fake = new GatewayFixture
        {
            TokenResponse = JsonSerializer.Serialize(new { code = "0", access_token = Token, expires_in = 60 }),
            GatewayResponse = JsonSerializer.Serialize(new { code = 0, err_code = "0", url = GatewayUrl, shards = false, session_start_limit = "unused" })
        };
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect);
        var token = await client.Api.getAppAccessToken();
        var uri = await client.Api.GetGatewayAsync(token.access_token);
        Assert.Equal(Token, token.access_token);
        Assert.Equal(new Uri(GatewayUrl), uri);
        Assert.Null(client.ShardedGatewayInfo);
        Assert.Equal(new[] { $"POST {TokenUrl}", $"GET {DiscoveryUrl}" }, fake.Calls);
    }

    /// <summary>为<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">获取通用 WSS 接入点</see>注入错误或无效地址，确认 SDK 不尝试握手，也不泄露响应。</summary>
    /// <param name="status">模拟网关发现接口的 HTTP 状态码。</param>
    /// <param name="response">用于触发错误的模拟响应正文。</param>
    /// <returns>在确认连接器未被调用并检查异常后完成的测试任务。</returns>
    [Theory]
    [InlineData(403, """{"url":"wss://unused.invalid/","message":"fixture-secret-never-log"}""")]
    [InlineData(200, """{"err_code":1,"url":"wss://unused.invalid/","message":"fixture-secret-never-log"}""")]
    [InlineData(200, """{"code":2,"url":"wss://unused.invalid/","message":"fixture-secret-never-log"}""")]
    [InlineData(200, """{"message":"fixture-secret-never-log"}""")]
    [InlineData(200, """{"url":"ws://unused.invalid/"}""")]
    [InlineData(200, """{"url":"relative"}""")]
    [InlineData(200, """{"url":"wss://fixture-secret-never-log@unused.invalid"}""")]
    [InlineData(200, """{"url":"wss://unused.invalid/#fixture-secret-never-log"}""")]
    [InlineData(200, "fixture-secret-never-log-not-json")]
    public async Task BadDiscoveryNeverReachesWebSocket(int status, string response)
    {
        var fake = new GatewayFixture { GatewayStatus = (HttpStatusCode)status, GatewayResponse = response };
        using var http = new HttpClient(fake);
        var bot = new BotClient(AppId, Secret, http, fake.Connect);

        var ex = await Assert.ThrowsAsync<BotGatewayException>(() => bot.ConnectGatewayAsync());

        Assert.Equal([$"POST {TokenUrl}", $"GET {DiscoveryUrl}"], fake.Calls);
        Assert.DoesNotContain(Secret, ex.ToString());
        Assert.DoesNotContain(Token, ex.ToString());
        Assert.DoesNotContain(response, ex.ToString());
    }

    /// <summary>确认连接器返回的模拟套接字不是打开状态时，SDK 拒绝并释放它。</summary>
    /// <param name="state">连接器模拟返回的非打开状态。</param>
    /// <returns>在检查握手失败和套接字释放后完成的测试任务。</returns>
    [Theory]
    [InlineData(WebSocketState.Connecting)]
    [InlineData(WebSocketState.Closed)]
    [InlineData(WebSocketState.Aborted)]
    public async Task AReturnedSocketMustBeOpen(WebSocketState state)
    {
        var fake = new GatewayFixture { Socket = new FakeSocket(state) };
        using var http = new HttpClient(fake);
        var bot = new BotClient(AppId, Secret, http, fake.Connect);
        await Assert.ThrowsAsync<BotGatewayException>(() => bot.ConnectGatewayAsync());
        Assert.Equal([$"POST {TokenUrl}", $"GET {DiscoveryUrl}", $"CONNECT {GatewayUrl}"], fake.Calls);
        Assert.True(fake.Socket.Disposed);
    }

    /// <summary>确认模拟握手的底层异常即使含假凭据，也不会原样向调用方抛出。</summary>
    /// <returns>在检查握手异常未泄露测试信息后完成的测试任务。</returns>
    [Fact]
    public async Task ConnectorFailureIsNotRethrownWithSensitiveInformation()
    {
        var fake = new GatewayFixture { ConnectFailure = new WebSocketException($"{Secret} {Token}") };
        using var http = new HttpClient(fake);
        var bot = new BotClient(AppId, Secret, http, fake.Connect);
        var ex = await Assert.ThrowsAsync<BotGatewayException>(() => bot.ConnectGatewayAsync());
        Assert.DoesNotContain(Secret, ex.ToString());
        Assert.DoesNotContain(Token, ex.ToString());
    }
}
