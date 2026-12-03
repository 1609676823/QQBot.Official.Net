using System.Net;
using System.Text.Json;
using QQBot.Official.Net.Api;
using QQBot.Official.Net.Models.Connection;
using QQBot.Official.Net.Models.Queries;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>检验独立 HTTP 调用的边界：无托管连接、无握手、无重复令牌交换。</summary>
public sealed class BotApiManagerTests
{
    /// <summary>异步 HTTP 入口使用业务参数；换令牌的两个凭据和查询用的原始令牌均可省略。</summary>
    [Fact]
    public void PublicHttpMethodsAcceptOnlyBusinessArguments()
    {
        var methods = typeof(BotApiManager).GetMethods();
        string exchangeName = nameof(BotApiManager.getAppAccessToken);
        Assert.DoesNotContain(typeof(BotClient).GetMethods(), m => m.Name == exchangeName);
        var exchange = Assert.Single(methods, m => m.Name == exchangeName);
        Assert.False(exchange.IsStatic);
        Assert.Equal(typeof(Task<AppAccessToken>), exchange.ReturnType);
        var credentials = exchange.GetParameters();
        Assert.Equal(new[] { "appId", "clientSecret" }, credentials.Select(p => p.Name));
        Assert.All(credentials, p =>
        {
            Assert.Equal(typeof(string), p.ParameterType);
            Assert.True(p.IsOptional);
            Assert.Null(p.DefaultValue);
        });

        foreach (var (name, result) in new[]
        {
            (nameof(BotApiManager.GetGatewayAsync), typeof(Task<Uri>)),
            (nameof(BotApiManager.GetBotInfoAsync), typeof(Task<BotInfoResponse>))
        })
        {
            var query = Assert.Single(methods, m => m.Name == name);
            Assert.False(query.IsStatic);
            Assert.Equal(result, query.ReturnType);
            var token = Assert.Single(query.GetParameters());
            Assert.Equal("token", token.Name);
            Assert.Equal(typeof(string), token.ParameterType);
            Assert.True(token.IsOptional);
            Assert.Null(token.DefaultValue);
        }
    }

    /// <summary>每个公开异步 HTTP 操作对应一个同步实例方法；结果类型与全部业务参数（含名称、顺序和默认值）一致。</summary>
    [Fact]
    public void AllHttpOperationsHaveMatchingSynchronousSignatures()
    {
        var methods = typeof(BotApiManager).GetMethods().Where(m => m.DeclaringType == typeof(BotApiManager) && !m.IsSpecialName).ToArray();
        var asyncMethods = methods.Where(m => typeof(Task).IsAssignableFrom(m.ReturnType)).ToArray();
        Assert.Equal(110, asyncMethods.Length); // 原有 108 对，另有群和单聊各一对本地文件上传入口。
        Assert.Equal(2 * asyncMethods.Length, methods.Length);
        foreach (var asyncMethod in asyncMethods)
        {
            string name = asyncMethod.Name == nameof(BotApiManager.getAppAccessToken)
                ? nameof(BotApiManager.GetAppAccessTokenSync)
                : asyncMethod.Name.Substring(0, asyncMethod.Name.Length - "Async".Length);
            var syncMethod = Assert.Single(methods, m => m.Name == name &&
                m.GetParameters().Select(p => p.ParameterType).SequenceEqual(asyncMethod.GetParameters().Select(p => p.ParameterType)));
            Assert.False(syncMethod.IsStatic);
            Assert.Equal(asyncMethod.ReturnType == typeof(Task) ? typeof(void) : Assert.Single(asyncMethod.ReturnType.GetGenericArguments()), syncMethod.ReturnType);
            Assert.Equal(asyncMethod.GetParameters().Select(p => (p.Name, p.ParameterType, p.IsOptional, p.DefaultValue)),
                syncMethod.GetParameters().Select(p => (p.Name, p.ParameterType, p.IsOptional, p.DefaultValue)));
        }
    }

    /// <summary>同步换令牌按本次参数交换；省略或空白的查询令牌用所属客户端重新换取，显式令牌不换取；不握手。</summary>
    /// <returns>在内存传输上核对凭据、地址、原文和请求顺序后释放客户端。</returns>
    [Fact]
    public async Task SyncTokenGatewayAndBotInfoUseOnlyTheCurrentCallsCredentials()
    {
        var fake = new GatewayFixture();
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect);
        AppAccessToken token = client.Api.GetAppAccessTokenSync(appId: "override-id", clientSecret: "override-secret");
        AssertCredentials(fake.CredentialsJson, "override-id", "override-secret");
        Assert.Equal(Token, token.access_token);
        Assert.Equal(123L, token.expires_in);

        Assert.Equal(new Uri(GatewayUrl), client.Api.GetGateway(token: " \t"));
        AssertCredentials(fake.CredentialsJson, AppId, Secret);
        Assert.Equal($"QQBot {Token}", fake.GatewayAuthorization);
        BotInfoResponse bot = client.Api.GetBotInfo();
        Assert.Equal(fake.BotInfoResponse, bot.realJsonstring);
        Assert.Equal("bot-offline", bot.Id);
        Assert.Equal($"QQBot {Token}", fake.BotInfoAuthorization);
        client.Api.GetBotInfo(token: "provided");
        Assert.Equal("QQBot provided", fake.BotInfoAuthorization);
        Assert.Equal(new[] { $"POST {TokenUrl}", $"POST {TokenUrl}", $"GET {DiscoveryUrl}",
            $"POST {TokenUrl}", $"GET {BotInfoUrl}", $"GET {BotInfoUrl}" }, fake.Calls);
    }

    /// <summary>同步入口保留参数、鉴权、网关和接口异常的原类型；本地拒绝不联网，失败不重试。</summary>
    /// <returns>核对实际异常和请求记录后释放客户端。</returns>
    [Fact]
    public async Task SyncFailuresKeepTheirExceptionTypesAndRequestBoundaries()
    {
        var fake = new GatewayFixture { TokenStatus = HttpStatusCode.Unauthorized, GatewayStatus = HttpStatusCode.Forbidden,
            BotInfoStatus = HttpStatusCode.Forbidden };
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect);
        Assert.ThrowsAny<ArgumentException>(() => client.Api.GetGroupInfo(group_openid: ""));
        Assert.ThrowsAny<ArgumentException>(() => client.Api.GetAppAccessTokenSync(clientSecret: " "));
        Assert.Empty(fake.Calls);

        Assert.Throws<BotAuthenticationException>(() => client.Api.GetBotInfo());
        Assert.Throws<BotGatewayException>(() => client.Api.GetGateway(token: Token));
        Assert.Throws<BotApiException>(() => client.Api.GetBotInfo(token: Token));
        Assert.Equal(new[] { $"POST {TokenUrl}", $"GET {DiscoveryUrl}", $"GET {BotInfoUrl}" }, fake.Calls);
    }

    /// <summary>有效的<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">分片接入点</see>更新快照；下一次查询失败时保留该对象，不回显正文或访问令牌。</summary>
    /// <returns>两个独立查询的地址、HTTP 请求、鉴权与快照均经核对后完成。</returns>
    [Fact]
    public async Task StandaloneShardedDiscoveryUsesSuppliedTokenAndPreservesSnapshotOnFailure()
    {
        var fake = new GatewayFixture
        {
            GatewayResponse = JsonSerializer.Serialize(new
            {
                url = GatewayUrl, shards = 3,
                session_start_limit = new { total = 12, remaining = 7, reset_after = 345, max_concurrency = 2 }
            })
        };
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect, useShardedEndpoint: true);
        const string token = "offline-supplied-only";
        Uri endpoint = await client.Api.GetGatewayAsync(token);
        Assert.Equal(new Uri(GatewayUrl), endpoint);
        Assert.Equal($"QQBot {token}", fake.GatewayAuthorization);
        Assert.False(fake.GatewayHasBody);
        Assert.Null(http.DefaultRequestHeaders.Authorization);
        var snapshot = client.Api.ShardedGatewayInfo;
        Assert.NotNull(snapshot);
        Assert.Same(snapshot, client.ShardedGatewayInfo);
        Assert.Equal(3, snapshot!.shards);
        Assert.Equal(7, snapshot.session_start_limit.remaining);

        fake.GatewayResponse = JsonSerializer.Serialize(new { code = 42, message = token, detail = Secret });
        var failure = await Assert.ThrowsAsync<BotGatewayException>(() => client.Api.GetGatewayAsync(token));
        Assert.DoesNotContain(token, failure.ToString());
        Assert.DoesNotContain(Secret, failure.ToString());
        Assert.Same(snapshot, client.ShardedGatewayInfo);
        Assert.Equal(new[] { $"GET {ShardedDiscoveryUrl}", $"GET {ShardedDiscoveryUrl}" }, fake.Calls);
    }

    /// <summary>保存的管理器在所属客户端释放后拒绝请求，无论是否需要先用默认凭据换令牌，都不访问网络。</summary>
    /// <returns>确认独立换令牌和两种网关查询均在本地拒绝后完成。</returns>
    [Fact]
    public async Task SavedApiRejectsDisposalBeforeTokenExchangeOrDiscovery()
    {
        var fake = new GatewayFixture();
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect);
        BotApiManager api = client.Api;
        Assert.Null(client.ShardedGatewayInfo);
        await client.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => api.getAppAccessToken());
        await Assert.ThrowsAsync<ObjectDisposedException>(() => api.GetGatewayAsync(Token));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => api.GetGatewayAsync());
        await Assert.ThrowsAsync<ObjectDisposedException>(() => api.getAppAccessToken("offline-id", "offline-secret"));
        Assert.Empty(fake.Calls);
    }

    /// <summary>未提供令牌时先<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">交换凭据</see>；交换失败在两个公开查询中都保留鉴权异常，不继续 GET 或握手。</summary>
    /// <param name="gateway">为 true 查询网关；为 false 查询机器人详情。</param>
    /// <returns>确认只发生一次 POST 并核对错误脱敏后完成。</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FailedTokenExchangePreventsTheQuery(bool gateway)
    {
        var fake = new GatewayFixture { TokenStatus = HttpStatusCode.Unauthorized, TokenResponse = Secret };
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect);
        Func<Task> query = gateway ? () => client.Api.GetGatewayAsync() : () => client.Api.GetBotInfoAsync();

        var error = await Assert.ThrowsAsync<BotAuthenticationException>(query);

        Assert.Contains("401", error.Message);
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.Equal(new[] { $"POST {TokenUrl}" }, fake.Calls);
    }

    /// <summary>显式提供的令牌被<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">网关发现</see>接口拒绝时，保留发现失败，不自行换新令牌重试。</summary>
    /// <returns>核对一次无正文 GET、原始令牌及失败诊断后完成。</returns>
    [Fact]
    public async Task SuppliedTokenRejectedByGatewayIsNotRefreshed()
    {
        var fake = new GatewayFixture { GatewayStatus = HttpStatusCode.Forbidden, GatewayResponse = Token };
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect);

        var error = await Assert.ThrowsAsync<BotGatewayException>(() => client.Api.GetGatewayAsync(Token));

        Assert.Contains("403", error.Message);
        Assert.DoesNotContain(Token, error.ToString());
        Assert.Equal(new[] { $"GET {DiscoveryUrl}" }, fake.Calls);
        Assert.Equal($"QQBot {Token}", fake.GatewayAuthorization);
        Assert.False(fake.GatewayHasBody);
    }

    /// <summary>请求<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">访问凭证</see>时可按字段覆盖；组合、单项、显式 null 或省略均不更改下次使用的凭据。</summary>
    /// <returns>每次检查该次 POST 的 JSON 字段及最后的完整调用序列后完成。</returns>
    [Fact]
    public async Task TokenCredentialsUseIndependentOverridesForOneRequestOnly()
    {
        var fake = new GatewayFixture();
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect);
        BotApiManager api = client.Api;
        const string otherId = "test-override-id", otherSecret = "test-override-secret";

        await api.getAppAccessToken(otherId, otherSecret);
        AssertCredentials(fake.CredentialsJson, otherId, otherSecret);
        await api.getAppAccessToken(clientSecret: otherSecret);
        AssertCredentials(fake.CredentialsJson, AppId, otherSecret);
        await api.getAppAccessToken(appId: otherId);
        AssertCredentials(fake.CredentialsJson, otherId, Secret);
        await api.getAppAccessToken(null, null);
        AssertCredentials(fake.CredentialsJson, AppId, Secret);
        await api.getAppAccessToken();
        AssertCredentials(fake.CredentialsJson, AppId, Secret);
        Assert.Equal(Enumerable.Repeat($"POST {TokenUrl}", 5), fake.Calls);
    }

    /// <summary>显式传递空字符串或空白不等于省略；本地拒绝时只给出参数名，不披露另一字段或发送凭据。</summary>
    /// <param name="appId">本次指定的假应用标识。</param>
    /// <param name="clientSecret">本次指定的假密钥。</param>
    /// <param name="parameter">预期校验失败的参数名。</param>
    /// <returns>核对异常和空传输记录后完成。</returns>
    [Theory]
    [InlineData("", "offline-other-secret", "appId")]
    [InlineData(" \t", null, "appId")]
    [InlineData("offline-other-id", "", "clientSecret")]
    [InlineData(null, " \t", "clientSecret")]
    public async Task BlankTokenOverridesAreRejectedBeforeNetwork(string? appId, string? clientSecret, string parameter)
    {
        var fake = new GatewayFixture();
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect);

        var error = await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Api.getAppAccessToken(appId, clientSecret));

        Assert.Equal(parameter, error.ParamName);
        Assert.DoesNotContain("offline-other-secret", error.ToString());
        Assert.DoesNotContain("offline-other-id", error.ToString());
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.Empty(fake.Calls);
    }

    /// <summary>即使平台将本次临时密钥写入业务错误，也不沿异常链回显密钥、默认密钥或响应原文。</summary>
    /// <returns>确认平台拒绝及请求使用的临时凭据后完成。</returns>
    [Fact]
    public async Task RejectedTokenExchangeDoesNotExposeTheOverride()
    {
        const string otherSecret = "synthetic-secret-for-one-request";
        var fake = new GatewayFixture { TokenResponse = JsonSerializer.Serialize(new { code = 19, message = otherSecret, detail = Secret }) };
        using var http = new HttpClient(fake);
        await using var client = new BotClient(AppId, Secret, http, fake.Connect);

        var error = await Assert.ThrowsAsync<BotAuthenticationException>(() => client.Api.getAppAccessToken(clientSecret: otherSecret));

        Assert.DoesNotContain(otherSecret, error.ToString());
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.DoesNotContain(fake.TokenResponse, error.ToString());
        AssertCredentials(fake.CredentialsJson, AppId, otherSecret);
        Assert.Equal(new[] { $"POST {TokenUrl}" }, fake.Calls);
    }

    /// <summary>保持一次指定 ID 的令牌请求在途，同时只覆盖另一请求的密钥；两个 JSON 各自独立，结束后再调用仍用构造凭据。</summary>
    /// <returns>两个交错请求及后续默认请求完成并核对正文后结束。</returns>
    [Fact]
    public async Task OverlappingTokenExchangesDoNotShareOverrides()
    {
        var gate = new TestGate();
        var handler = new StubHandler(HttpStatusCode.OK, """{"access_token":"offline","expires_in":60}""") { BeforeFirstResponse = gate };
        using var http = new HttpClient(handler);
        await using var client = new BotClient(AppId, Secret, http);
        var limit = TimeSpan.FromSeconds(5);

        var first = client.Api.getAppAccessToken(appId: "first-request-id");
        try
        {
            await gate.Entered.WaitAsync(limit);
            AssertCredentials(handler.Body, "first-request-id", Secret);
            await client.Api.getAppAccessToken(clientSecret: "second-request-secret").WaitAsync(limit);
            AssertCredentials(handler.Body, AppId, "second-request-secret");
        }
        finally { gate.Open(); }
        await first.WaitAsync(limit);

        await client.Api.getAppAccessToken();
        AssertCredentials(handler.Body, AppId, Secret);
        Assert.Equal(3, handler.Calls);
    }

    /// <summary>检查模拟 HTTP 传输实际收到的请求体，既无字段丢失也无额外凭据字段。</summary>
    /// <param name="json">模拟传输记录的实际 JSON 请求。</param>
    /// <param name="appId">本次请求预期的假应用标识。</param>
    /// <param name="clientSecret">本次请求预期的假密钥。</param>
    private static void AssertCredentials(string? json, string appId, string clientSecret)
    {
        using var body = JsonDocument.Parse(json!);
        Assert.Equal(2, body.RootElement.EnumerateObject().Count());
        Assert.Equal(appId, body.RootElement.GetProperty("appId").GetString());
        Assert.Equal(clientSecret, body.RootElement.GetProperty("clientSecret").GetString());
    }
}
