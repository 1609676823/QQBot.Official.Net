using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>用内存传输核对<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">带分片 WSS 接入点</see>的请求、单连接策略及最近有效配额快照。</summary>
public class ShardedDiscoveryTests
{
    private const string SocketUrl = "wss://sharded.example.invalid/returned-url";
    private static readonly string[] Discovery = [$"POST {TokenUrl}", $"GET {ShardedDiscoveryUrl}"];
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    /// <summary>即使<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">发现</see>建议七片，仍只连接一次；<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">Identify</see>遵循调用者选择而非建议值。</summary>
    /// <param name="mode">无参启动、显式 null 或显式 [2,4]。</param>
    /// <returns>在完整写入、配额快照及关闭均经检查后完成。</returns>
    [Theory]
    [InlineData("default")]
    [InlineData("null")]
    [InlineData("custom")]
    public async Task ManagedStartupReadsQuotaButStillUsesOneSocketOneShardAndOneFirstHeartbeat(string mode)
    {
        var payload = Payload();
        payload["shards"] = 7;
        var fake = new GatewayFixture { GatewayResponse = JsonSerializer.Serialize(payload) };
        var socket = fake.Socket;
        socket.EnqueueText(Encoding.UTF8.GetBytes("""{"op":10,"d":{"heartbeat_interval":45001}}"""), true);
        socket.EnqueueText(Encoding.UTF8.GetBytes("""{"op":0,"s":26,"t":"READY","d":{"session_id":"offline"}}"""), true);
        socket.WaitForCancellationWhenEmpty = true;
        using var http = new HttpClient(fake);
        var clock = new ManualHeartbeatClock();
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect, clock.Delay, useShardedEndpoint: true);
        Assert.Null(bot.ShardedGatewayInfo);
        Assert.Empty(fake.Calls);
        var start = mode switch
        {
            "default" => bot.StartBot(),
            "null" => bot.StartBot([Intent.GUILDS], shard: null),
            _ => bot.StartBot([Intent.GUILDS], shard: [2, 4])
        };
        await start.WaitAsync(Limit);
        await clock.Tick(1).Entered.WaitAsync(Limit);
        await bot.StopAsync().WaitAsync(Limit);

        Assert.Equal(Discovery.Concat([$"CONNECT {SocketUrl}"]), fake.Calls);
        Assert.Equal($"QQBot {Token}", fake.GatewayAuthorization);
        Assert.Null(fake.TokenAuthorization);
        Assert.False(fake.GatewayHasBody);
        Assert.Null(http.DefaultRequestHeaders.Authorization);
        var info = bot.ShardedGatewayInfo;
        Assert.NotNull(info);
        Assert.Equal(SocketUrl, info.url);
        Assert.Equal(7, info.shards);
        Assert.Equal(24, info.session_start_limit.total);
        Assert.Equal(12, info.session_start_limit.remaining);
        Assert.Equal(45001, info.session_start_limit.reset_after);
        Assert.Equal(2, info.session_start_limit.max_concurrency);
        Assert.Equal(2, socket.SentFrames.Count);
        using var identify = JsonDocument.Parse(socket.SentFrames[0].Text);
        Assert.Equal(2, identify.RootElement.GetProperty("op").GetInt32());
        Assert.Equal(mode == "custom" ? new[] { 2, 4 } : new[] { 0, 1 },
            identify.RootElement.GetProperty("d").GetProperty("shard").EnumerateArray().Select(x => x.GetInt32()));
        using var heartbeat = JsonDocument.Parse(socket.SentFrames[1].Text);
        Assert.Equal(1, heartbeat.RootElement.GetProperty("op").GetInt32());
        Assert.Equal(JsonValueKind.Null, heartbeat.RootElement.GetProperty("d").ValueKind);
    }

    /// <summary>两种额度阻断均在握手前生效；下次调用重新查询<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">分片接入点</see>，用新快照替换旧对象，即使随后的握手失败也不回退。</summary>
    /// <param name="remaining">剩余 Session 数。</param>
    /// <param name="concurrency">每五秒可启动数。</param>
    /// <returns>两次调用的请求边界及各自的快照都经核对后完成。</returns>
    [Theory]
    [InlineData(0, 2)]
    [InlineData(12, 0)]
    public async Task ExhaustedQuotaIsPublishedAndAValidNewDiscoveryReplacesItBeforeHandshake(int remaining, int concurrency)
    {
        int total = remaining == 0 ? 0 : 24;
        var fake = new GatewayFixture { GatewayResponse = JsonSerializer.Serialize(Payload(remaining, concurrency, total, reset_after: 0)) };
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect, useShardedEndpoint: true);
        int disconnects = 0;
        bot.Events.DisconnectionHappened += (_, _) => disconnects++;
        await Assert.ThrowsAsync<BotGatewayException>(() => bot.StartBot().WaitAsync(Limit));
        var old = bot.ShardedGatewayInfo;
        Assert.NotNull(old);
        Assert.Equal(total, old.session_start_limit.total);
        Assert.Equal(0, old.session_start_limit.reset_after);
        Assert.Equal(remaining, old.session_start_limit.remaining);
        Assert.Equal(concurrency, old.session_start_limit.max_concurrency);
        Assert.Equal(Discovery, fake.Calls);

        fake.GatewayResponse = JsonSerializer.Serialize(Payload(3, 1));
        fake.ConnectFailure = new WebSocketException(Secret);
        var error = await Assert.ThrowsAsync<BotGatewayException>(() => bot.ConnectGatewayAsync().WaitAsync(Limit));
        Assert.DoesNotContain(Secret, error.ToString());
        var latest = bot.ShardedGatewayInfo;
        Assert.NotNull(latest);
        Assert.NotSame(old, latest);
        Assert.Equal(3, latest.session_start_limit.remaining);
        Assert.Equal(1, latest.session_start_limit.max_concurrency);
        Assert.Equal(remaining, old.session_start_limit.remaining);
        Assert.Equal(concurrency, old.session_start_limit.max_concurrency);
        Assert.Equal(0, disconnects);
        Assert.Equal(Discovery.Concat(Discovery).Concat([$"CONNECT {SocketUrl}"]), fake.Calls);
    }

    /// <summary>给<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">分片接入点</see>注入不完整、类型错误、越界、HTTP 或业务失败响应；每次只发一次查询，不握手、不更换上一份有效快照。</summary>
    /// <param name="field">要破坏的字段，或响应状态。</param>
    /// <returns>当前类别的全部负例均验证失败边界后完成。</returns>
    [Theory]
    [InlineData("url")]
    [InlineData("shards")]
    [InlineData("session_start_limit")]
    [InlineData("total")]
    [InlineData("remaining")]
    [InlineData("reset_after")]
    [InlineData("max_concurrency")]
    [InlineData("response")]
    public async Task BadDiscoveryDoesNotFallbackConnectLeakOrReplacePreviousSnapshot(string field)
    {
        var fake = new GatewayFixture { GatewayResponse = JsonSerializer.Serialize(Payload()) };
        using var http = new HttpClient(fake);
        await using var bot = new BotClient(AppId, Secret, http, fake.Connect, useShardedEndpoint: true);
        using var originalSocket = await bot.ConnectGatewayAsync();
        var old = bot.ShardedGatewayInfo;
        Assert.NotNull(old);
        foreach (var (status, body) in InvalidResponses(field))
        {
            fake.Calls.Clear();
            fake.GatewayStatus = status;
            fake.GatewayResponse = body;
            var error = await Assert.ThrowsAsync<BotGatewayException>(() => bot.ConnectGatewayAsync().WaitAsync(Limit));
            Assert.DoesNotContain(Secret, error.ToString());
            Assert.DoesNotContain(Token, error.ToString());
            Assert.Equal(Discovery, fake.Calls);
            Assert.Same(old, bot.ShardedGatewayInfo);
        }
    }

    /// <summary>构造含全部协议字段的独立离线响应对象，用于序列化和单字段变异。</summary>
    /// <param name="remaining">返回的剩余会话数。</param>
    /// <param name="concurrency">每五秒允许创建的会话数。</param>
    /// <param name="total">可创建的会话总数。</param>
    /// <param name="reset_after">距额度重置的毫秒数。</param>
    /// <returns>不含实际凭据的完整发现响应模型。</returns>
    private static Dictionary<string, object?> Payload(int remaining = 12, int concurrency = 2, int total = 24, int reset_after = 45001) => new()
    {
        ["url"] = SocketUrl, ["shards"] = 4,
        ["session_start_limit"] = new Dictionary<string, object?>
        {
            ["total"] = total, ["remaining"] = remaining, ["reset_after"] = reset_after, ["max_concurrency"] = concurrency
        }
    };

    /// <summary>通过结构化替换单个字段产生负例；仅损坏的 JSON 使用字面原文。</summary>
    /// <param name="field">目标字段或 response（整体失败）。</param>
    /// <returns>模拟 HTTP 状态及对应正文。</returns>
    private static IEnumerable<(HttpStatusCode, string)> InvalidResponses(string field)
    {
        var payload = Payload();
        payload["message"] = Secret;
        if (field == "response")
        {
            yield return (HttpStatusCode.Forbidden, JsonSerializer.Serialize(payload));
            payload["err_code"] = 17;
            yield return (HttpStatusCode.OK, JsonSerializer.Serialize(payload));
            payload["err_code"] = null;
            payload["code"] = 0;
            yield return (HttpStatusCode.OK, JsonSerializer.Serialize(payload));
            payload["err_code"] = 0;
            payload["code"] = "17";
            yield return (HttpStatusCode.OK, JsonSerializer.Serialize(payload));
            yield return (HttpStatusCode.OK, "{broken");
            yield break;
        }
        var fields = payload.ContainsKey(field) ? payload : (Dictionary<string, object?>)payload["session_start_limit"]!;
        fields.Remove(field);
        yield return (HttpStatusCode.OK, JsonSerializer.Serialize(payload));
        object?[] invalid = field switch
        {
            "url" => [null, 42, "ws://unused.invalid/", "wss://unused.invalid/#fragment"],
            "session_start_limit" => [null, "wrong", Array.Empty<int>()],
            "shards" => [null, -1, 0, "4", 1.5, (long)int.MaxValue + 1],
            _ => [null, -1, "1", 1.5, (long)int.MaxValue + 1]
        };
        foreach (var value in invalid)
        {
            fields[field] = value;
            yield return (HttpStatusCode.OK, JsonSerializer.Serialize(payload));
        }
    }
}
