using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using QQBot.Official.Net.Models.Events;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>用模拟网关验证托管连接首次确认 <see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">READY</see> 时公开的通知及其接收模型。</summary>
public sealed class ReadyEventTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private const string Hello = """{"op":10,"d":{"heartbeat_interval":45001}}""";
    private const string Ready = """
        { "op":0, "t":"READY", "id":"event-id", "s":42,
          "d":{"version":1,"session_id":"  离线/会话  ","user":{"id":"bot-id","username":"测试机器人","bot":true},"shard":[1,3]},
          "unknown":"extension-not-to-serialize" }
        """;
    private const string NextReady = """{"op":0,"t":"READY","s":[],"d":{"session_id":"second-session","version":{},"user":[]}}""";

    /// <summary>提前、错误及重复的 READY 都只透传；分片重组后的首次有效 READY 在原文之后向三个公开入口只发布一次。</summary>
    /// <returns>正常关闭后完成，期间未推进模拟时钟。</returns>
    [Fact]
    public async Task FirstAuthenticatedReadySharesOneObjectAfterItsCompleteRawFrame()
    {
        await using var f = new HeartbeatFixture();
        string[] before = [NextReady, Hello, "{broken",
            """{"op":"0","t":"READY","d":{"session_id":"bad-op"}}""",
            """{"op":0,"t":"ready","d":{"session_id":"bad-name"}}""",
            """{"op":0,"t":"READY","d":{"session_id":" "}}""",
            """{"op":0,"t":"READY","d":{"session_id":123}}"""];
        f.Feed(before);
        var bytes = Encoding.UTF8.GetBytes(Ready);
        var split = Array.FindIndex(bytes, b => b >= 0x80) + 1;
        var socket = f.Transport.Socket;
        socket.EnqueueText(bytes.Take(split).ToArray(), false);
        socket.EnqueueText(bytes.Skip(split).ToArray(), true);
        f.Feed(NextReady);
        socket.EnqueueClose();

        var notifications = new List<ReadyEventArgs>();
        var stream = new List<ReadyEventArgs>();
        var mixed = new List<ReadyEventArgs>();
        var delivery = new List<string>();
        f.Bot.Events.RawMessageReceived += (_, e) => { if (e.Text == Ready) delivery.Add("raw"); };
        f.Bot.Events.Ready += (_, e) => { delivery.Add("event"); notifications.Add(e); };
        using var subscription = f.Bot.Events.ReadyStream.Subscribe(e => { delivery.Add("stream"); stream.Add(e); });
        using var filtered = f.Bot.MessageReceived.OfType<ReadyEventArgs>().Subscribe(e => { delivery.Add("mixed"); mixed.Add(e); });

        await f.Bot.StartBot().WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        Assert.Equal(before.Concat(new[] { Ready, NextReady }), f.EventIn.ToArray());
        Assert.Equal(f.EventIn.ToArray(), f.StreamIn.ToArray());
        Assert.Equal(4, delivery.Count);
        Assert.Equal("raw", delivery[0]); // 三个公开入口之间没有先后顺序契约。
        var args = Assert.Single(notifications);
        Assert.Same(args, Assert.Single(stream));
        Assert.Same(args, Assert.Single(mixed));
        Assert.Equal(Ready, args.realJsonstring);
        Assert.Equal(0L, args.Op);
        Assert.Equal("READY", args.T);
        Assert.Equal(42L, args.S);
        Assert.Equal("event-id", args.EventId);
        Assert.Equal("  离线/会话  ", args.SessionId);
        Assert.Equal(1L, args.Data?.Version);
        Assert.Equal("bot-id", args.Data?.User?.Id);
        Assert.Equal("测试机器人", args.Data?.User?.Username);
        Assert.True(args.Data?.User?.Bot);
        Assert.Equal(new long?[] { 1, 3 }, args.Data!.Shard!.ToArray());
        Assert.Equal(2, socket.ApplicationSends); // Identify 和唯一的首包心跳。
    }

    /// <summary>订阅不重放旧会话结果；同一客户端重新启动时，只向仍订阅的观察者交付第二条连接的首次 READY。</summary>
    /// <returns>两次离线托管连接均正常关闭后完成。</returns>
    [Fact]
    public async Task RestartPublishesFreshReadyOnlyToCurrentObservers()
    {
        await using var f = new HeartbeatFixture();
        var kept = new List<ReadyEventArgs>();
        var removed = new List<ReadyEventArgs>();
        EventHandler<ReadyEventArgs> handler = (_, e) => removed.Add(e);
        f.Bot.Events.Ready += handler;
        using var original = f.Bot.Events.ReadyStream.Subscribe(kept.Add);
        f.Feed(Hello, Ready);
        f.Transport.Socket.EnqueueClose();
        await f.Bot.StartBot().WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        Assert.Same(Assert.Single(kept), Assert.Single(removed));

        f.Bot.Events.Ready -= handler;
        var late = new List<ReadyEventArgs>();
        var lateStream = new List<ReadyEventArgs>();
        var disposed = new List<ReadyEventArgs>();
        using var filtered = f.Bot.MessageReceived.OfType<ReadyEventArgs>().Subscribe(late.Add);
        using var dedicated = f.Bot.Events.ReadyStream.Subscribe(lateStream.Add);
        f.Bot.Events.ReadyStream.Subscribe(disposed.Add).Dispose();
        Assert.Empty(late);
        Assert.Empty(lateStream);
        f.Transport.Socket = new FakeSocket(WebSocketState.Open);
        f.Feed(Ready, Hello, NextReady, Ready);
        f.Transport.Socket.EnqueueClose();
        await f.Bot.StartBot().WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        Assert.Equal(new[] { "  离线/会话  ", "second-session" }, kept.Select(e => e.SessionId));
        Assert.NotSame(kept[0], kept[1]);
        Assert.Same(kept[0], Assert.Single(removed));
        Assert.Same(kept[1], Assert.Single(late));
        Assert.Same(kept[1], Assert.Single(lateStream));
        Assert.Empty(disposed);
    }

    /// <summary>调用者自管套接字时，即使 Hello 和有效 READY 按序抵达，低层监听也只负责原文，不代为握手鉴权或发布就绪。</summary>
    /// <returns>假网关关闭、检查原文和套接字所有权后完成。</returns>
    [Fact]
    public async Task LowLevelListenerDoesNotConfirmReadiness()
    {
        await using var f = new HeartbeatFixture();
        using var socket = f.Transport.Socket;
        f.Feed(Hello, Ready);
        socket.EnqueueClose();
        var received = new List<EventArgs>();
        var notifications = new List<ReadyEventArgs>();
        using var mixed = f.Bot.MessageReceived.Subscribe(received.Add);
        using var stream = f.Bot.Events.ReadyStream.Subscribe(notifications.Add);
        f.Bot.Events.Ready += (_, e) => notifications.Add(e);
        await f.Bot.ListenAsync(socket).WaitAsync(Limit);
        Assert.Equal(new[] { Hello, Ready }, received.Select(e => Assert.IsType<RawMessageEventArgs>(e).Text));
        Assert.Empty(notifications);
        Assert.Empty(f.Transport.Calls);
        Assert.Empty(socket.SentFrames);
        Assert.False(socket.Disposed);
    }

    /// <summary>两个解析入口保留原文且清除旧值；单个可选字段或分片元素出错不影响同级字段，不将原文及未知字段重新序列化。</summary>
    [Fact]
    public void ReusedReadyModelIsolatesBadFieldsAndReplacesPreviousInput()
    {
        const string partial = """
            {"op":0,"t":"READY","id":"dispatch","s":[],"d":{"session_id":"new","version":{},
             "user":{"id":[],"username":"still-readable","bot":true},"shard":[{},3]}}
            """;
        var model = new ReadyEventArgs();
        foreach (Action<string?> read in new Action<string?>[] { s => model.realJsonstring = s, model.DeserializeRequest })
        {
            read(Ready);
            var serialized = JsonSerializer.Serialize(model);
            using var output = JsonDocument.Parse(serialized);
            Assert.False(output.RootElement.TryGetProperty("realJsonstring", out _));
            Assert.DoesNotContain("extension-not-to-serialize", serialized);
            Assert.Equal("  离线/会话  ", output.RootElement.GetProperty("d").GetProperty("session_id").GetString());
            read(partial);
            Assert.Equal(partial, model.realJsonstring);
            Assert.Equal("new", model.SessionId);
            Assert.Equal("dispatch", model.EventId);
            Assert.Null(model.S);
            Assert.Null(model.Data?.Version);
            Assert.Null(model.Data?.User?.Id);
            Assert.Equal("still-readable", model.Data?.User?.Username);
            Assert.True(model.Data?.User?.Bot);
            Assert.Equal(new long?[] { null, 3 }, model.Data!.Shard!.ToArray());
            foreach (var input in new[] { "{broken", null })
            {
                read(input);
                Assert.Equal(input, model.realJsonstring);
                Assert.Null(model.Op); Assert.Null(model.T); Assert.Null(model.S); Assert.Null(model.EventId);
                Assert.Null(model.SessionId); Assert.Null(model.Data);
            }
        }
    }
}
