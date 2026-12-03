using System.Net.WebSockets;
using System.Reflection;
using System.Text.Json;
using QQBot.Official.Net.Api;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>只将检查进程共享客户端引用的测试与其他集合互斥，其他测试仍可并行运行。</summary>
[CollectionDefinition("BotClient.Instance", DisableParallelization = true)]
public sealed class BotClientInstanceCollection { }

/// <summary>用离线传输区分“当前客户端引用”和“已经登录的会话”。</summary>
[Collection("BotClient.Instance")]
public sealed class BotClientInstanceTests : IDisposable
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);
    private readonly BotClient? previous = BotClient.Instance;

    /// <summary>恢复本用例开始前的引用，不处置原先的客户端。</summary>
    public void Dispose() => BotClient.Instance = previous;

    /// <summary>只有成功构造才替换公开引用，调用者可以自行重设和清空；释放旧实例不清除新引用。</summary>
    /// <returns>在验证构造、手动赋值和实例释放均未联网后完成。</returns>
    [Fact]
    public async Task ConstructionManualAssignmentAndDisposalRespectTheCurrentReference()
    {
        var property = typeof(BotClient).GetProperty(nameof(BotClient.Instance), BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(property);
        Assert.Equal(typeof(BotClient), property!.PropertyType);
        Assert.NotNull(property.GetGetMethod());
        Assert.NotNull(property.GetSetMethod());

        var fake = new GatewayFixture();
        using var http = new HttpClient(fake);
        await using var first = new BotClient(AppId, Secret, http, fake.Connect);
        Assert.Same(first, BotClient.Instance);
        Assert.Throws<ArgumentException>(() => new BotClient(" ", Secret, http, fake.Connect));
        Assert.Same(first, BotClient.Instance);
        await using var second = new BotClient(AppId, Secret, http, fake.Connect);
        Assert.Same(second, BotClient.Instance);

        BotClient.Instance = null;
        Assert.Null(BotClient.Instance);
        BotClient.Instance = first;
        Assert.Same(first, BotClient.Instance);
        await second.DisposeAsync();
        Assert.Same(first, BotClient.Instance);
        await first.DisposeAsync();
        Assert.Null(BotClient.Instance);
        Assert.Empty(fake.Calls);
    }

    /// <summary>先留住旧客户端的 API，再构造新客户端切换 Instance；两组<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">令牌交换</see>与<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">通用网关发现</see>各用各自的传输。</summary>
    /// <returns>在核对管理器归属、两套独立请求和凭据后完成。</returns>
    [Fact]
    public async Task SavedApiStaysBoundToItsClientAfterInstanceChanges()
    {
        var firstTransport = new GatewayFixture();
        using var firstHttp = new HttpClient(firstTransport);
        await using var first = new BotClient(AppId, Secret, firstHttp, firstTransport.Connect);
        BotApiManager firstApi = first.Api;
        var secondTransport = new GatewayFixture
        {
            TokenResponse = System.Text.Json.JsonSerializer.Serialize(new { access_token = "offline-second-only", expires_in = 90 }),
            GatewayResponse = System.Text.Json.JsonSerializer.Serialize(new { url = "wss://second.invalid/socket" })
        };
        using var secondHttp = new HttpClient(secondTransport);
        await using var second = new BotClient("second-offline-id", "second-offline-secret", secondHttp, secondTransport.Connect);
        Assert.Same(second, BotClient.Instance);
        Assert.Same(firstApi, first.Api);
        Assert.NotSame(firstApi, second.Api);
        Assert.True(typeof(BotApiManager).IsPublic && typeof(BotApiManager).IsSealed);
        Assert.NotNull(typeof(BotClient).GetProperty(nameof(BotClient.Api))?.GetGetMethod());

        var firstToken = await firstApi.getAppAccessToken(appId: "first-once");
        var secondToken = await second.Api.getAppAccessToken();
        using var firstBody = JsonDocument.Parse(firstTransport.CredentialsJson!);
        using var secondBody = JsonDocument.Parse(secondTransport.CredentialsJson!);
        Assert.Equal("first-once", firstBody.RootElement.GetProperty("appId").GetString());
        Assert.Equal(Secret, firstBody.RootElement.GetProperty("clientSecret").GetString());
        Assert.Equal("second-offline-id", secondBody.RootElement.GetProperty("appId").GetString());
        Assert.Equal("second-offline-secret", secondBody.RootElement.GetProperty("clientSecret").GetString());
        Assert.Equal(Token, firstToken.access_token);
        Assert.Equal("offline-second-only", secondToken.access_token);
        Assert.Equal(90L, secondToken.expires_in);
        Assert.Equal(new Uri(GatewayUrl), await firstApi.GetGatewayAsync(firstToken.access_token));
        Assert.Equal(new Uri("wss://second.invalid/socket"), await second.Api.GetGatewayAsync(secondToken.access_token));
        Assert.Equal($"QQBot {firstToken.access_token}", firstTransport.GatewayAuthorization);
        Assert.Equal($"QQBot {secondToken.access_token}", secondTransport.GatewayAuthorization);
        Assert.Equal(new[] { $"POST {TokenUrl}", $"GET {DiscoveryUrl}" }, firstTransport.Calls);
        Assert.Equal(new[] { $"POST {TokenUrl}", $"GET {DiscoveryUrl}" }, secondTransport.Calls);
        Assert.Null(first.ShardedGatewayInfo);
        Assert.Null(second.ShardedGatewayInfo);
        Assert.Same(second, BotClient.Instance);
    }

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html">网关发现</see>或<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">机器人详情</see>收到显式令牌时只做 GET；省略、null、空串及空白则每次用所属客户端凭据换新令牌，即使 Instance 指向另一应用。</summary>
    /// <param name="gateway">为 true 验证网关地址，为 false 验证机器人详情。</param>
    /// <returns>逐次核对请求次序、鉴权头及实例边界后完成。</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MissingQueryTokenUsesOwningClientsCredentialsEveryTime(bool gateway)
    {
        var ownTransport = new GatewayFixture();
        using var ownHttp = new HttpClient(ownTransport);
        await using var owner = new BotClient(AppId, Secret, ownHttp, ownTransport.Connect);
        var api = owner.Api;
        var otherTransport = new GatewayFixture();
        using var otherHttp = new HttpClient(otherTransport);
        await using var other = new BotClient("other-app-only", "other-secret-only", otherHttp, otherTransport.Connect);
        Assert.Same(other, BotClient.Instance);
        string get = $"GET {(gateway ? DiscoveryUrl : BotInfoUrl)}";

        const string supplied = "explicit-token-for-first-call-only";
        if (gateway) await api.GetGatewayAsync(supplied);
        else await api.GetBotInfoAsync(supplied);
        Assert.Equal(new[] { get }, ownTransport.Calls);
        Assert.Equal($"QQBot {supplied}", gateway ? ownTransport.GatewayAuthorization : ownTransport.BotInfoAuthorization);

        Func<Task>[] queries = gateway
            ? [() => api.GetGatewayAsync(), () => api.GetGatewayAsync(null), () => api.GetGatewayAsync(""), () => api.GetGatewayAsync(" \t ")]
            : [() => api.GetBotInfoAsync(), () => api.GetBotInfoAsync(null), () => api.GetBotInfoAsync(""), () => api.GetBotInfoAsync(" \t ")];
        for (int i = 0; i < queries.Length; i++)
        {
            string fresh = $"new-offline-token-{i}";
            ownTransport.TokenResponse = JsonSerializer.Serialize(new { access_token = fresh, expires_in = 60 });
            int before = ownTransport.Calls.Count;
            await queries[i]();

            Assert.Equal(new[] { $"POST {TokenUrl}", get }, ownTransport.Calls.Skip(before));
            Assert.Equal($"QQBot {fresh}", gateway ? ownTransport.GatewayAuthorization : ownTransport.BotInfoAuthorization);
            using var body = JsonDocument.Parse(ownTransport.CredentialsJson!);
            Assert.Equal(AppId, body.RootElement.GetProperty("appId").GetString());
            Assert.Equal(Secret, body.RootElement.GetProperty("clientSecret").GetString());
        }
        Assert.Null(ownHttp.DefaultRequestHeaders.Authorization);
        Assert.Empty(otherTransport.Calls);
    }

    /// <summary>暂挂模拟握手：启动一经接纳就更新引用，不等握手成功，也不会在故障后恢复旧值。</summary>
    /// <returns>当模拟握手失败且本次启动与完成任务均报告失败后结束。</returns>
    [Fact]
    public async Task AcceptedStartPublishesBeforeHandshakeAndFailureDoesNotRestoreTheOldReference()
    {
        var fake = new GatewayFixture();
        var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handshake = new TaskCompletionSource<WebSocket>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var http = new HttpClient(fake);
        await using var starting = new BotClient(AppId, Secret, http, (_, _) =>
        {
            entered.TrySetResult(true);
            return handshake.Task;
        });
        await using var other = new BotClient(AppId, Secret, http, fake.Connect);
        Assert.Same(other, BotClient.Instance);

        var start = starting.StartBot();
        try
        {
            await entered.Task.WaitAsync(Limit);
            Assert.False(start.IsCompleted);
            Assert.Same(starting, BotClient.Instance);
        }
        finally { handshake.TrySetException(new WebSocketException()); }

        await Assert.ThrowsAsync<BotGatewayException>(() => start.WaitAsync(Limit));
        await Assert.ThrowsAsync<BotGatewayException>(() => starting.Completion.WaitAsync(Limit));
        Assert.Same(starting, BotClient.Instance);
    }

    /// <summary>被参数校验或运行占用拒绝的启动不抢引用；停止即使已清理活动连接也保留该引用。</summary>
    /// <returns>当模拟接收终止、客户端已停止且引用断言完成后结束。</returns>
    [Fact]
    public async Task RejectedStartsLeaveTheReferenceAloneAndStopRetainsIt()
    {
        var fake = new GatewayFixture();
        fake.Socket.WaitForCancellationWhenEmpty = true;
        using var http = new HttpClient(fake);
        await using var running = new BotClient(AppId, Secret, http, fake.Connect);
        await using var other = new BotClient(AppId, Secret, http, fake.Connect);

        await Assert.ThrowsAsync<ArgumentException>(() => running.StartBot(new[] { Intent.GUILDS }, new[] { 1, 1 }));
        Assert.Same(other, BotClient.Instance);
        Assert.Empty(fake.Calls);
        await running.StartBot().WaitAsync(Limit);
        Assert.Same(running, BotClient.Instance);
        BotClient.Instance = other;
        await Assert.ThrowsAsync<InvalidOperationException>(() => running.StartBot());
        Assert.Same(other, BotClient.Instance);

        BotClient.Instance = running;
        await running.StopAsync().WaitAsync(Limit);
        Assert.Same(running, BotClient.Instance);
        Assert.True(fake.Socket.Disposed);
    }
}
