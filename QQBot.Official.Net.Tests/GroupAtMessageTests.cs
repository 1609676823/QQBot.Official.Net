using System.Text;
using System.Text.Json;
using QQBot.Official.Net.Models.Events;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>在同一模拟网关上核对<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 机器人文本</see>的原文与业务通知，不连接生产平台。</summary>
public class GroupAtMessageTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private const string Hello = """{"op":10,"d":{"heartbeat_interval":45001}}""";
    private const string Ready = """{"op":0,"t":"READY","s":1,"d":{"session_id":"test"}}""";
    // 仅合成数据。特意保留不规则间距、实际换行及 JSON 转义；把节点重新序列化不能冒充原文。
    private const string GroupText = """
        { "op":0, "t":"GROUP_AT_MESSAGE_CREATE", "s":42, "id":"event-test",
          "d":{ "id":"message-test", "group_openid":"group-test", "author":{"member_openid":"member-test"},
                "content":" 查天气 ☀️\n\u0040原样保留 ", "timestamp":"2026-11-27T10:00:00+08:00" },
          "fixture_private_extension":{"marker":"ONLY-IN-SYNTHETIC-INPUT"} }
        """;

    /// <summary>在中文字符中间拆分<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 文本</see>；仅完整报文先产生原文通知，再从 d 提取并发布同一份业务参数。</summary>
    /// <returns>假网关关闭、全部事件与观察序列通知核对结束时完成的任务。</returns>
    [Fact]
    public async Task FragmentedGroupTextPublishesRawThenOneSharedMessageWithoutReply()
    {
        await using var f = new HeartbeatFixture();
        f.Feed(Hello, Ready);
        var socket = f.Transport.Socket;
        var bytes = Encoding.UTF8.GetBytes(GroupText);
        var split = Array.FindIndex(bytes, b => b >= 0x80) + 1;
        socket.EnqueueText(bytes.Take(split).ToArray(), false);
        socket.EnqueueText(bytes.Skip(split).ToArray(), true);
        socket.EnqueueClose();

        var order = new List<string>();
        var events = new List<GroupAtMessageEventArgs>();
        var stream = new List<GroupAtMessageEventArgs>();
        f.Bot.Events.RawMessageReceived += (_, e) => { if (e.Text == GroupText) order.Add("raw"); };
        f.Bot.Events.GroupAtMessageReceived += (_, e) => { order.Add("group"); events.Add(e); };
        using var subscription = f.Bot.Events.GroupAtMessageStream.Subscribe(stream.Add);

        await f.Bot.StartBot([Intent.GROUP_AND_C2C_EVENT]).WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);

        Assert.Equal(new[] { Hello, Ready, GroupText }, f.EventIn.ToArray());
        Assert.Equal(f.EventIn.ToArray(), f.StreamIn.ToArray());
        Assert.Equal(new[] { "raw", "group" }, order);
        var message = Assert.Single(events);
        Assert.Same(message, Assert.Single(stream));
        Assert.Equal(f.EventIn.Last(), message.realJsonstring);
        Assert.Equal("event-test", message.EventId);
        Assert.Equal("message-test", message.Id); // 不是顶层事件 id 或网关序号 s。
        Assert.Equal("group-test", message.GroupOpenId);
        Assert.Equal("member-test", message.MemberOpenId);
        Assert.Equal(" 查天气 ☀️\n@原样保留 ", message.Content);
        Assert.Equal(message.Id, message.id);
        Assert.Equal(message.GroupOpenId, message.group_openid);
        Assert.Equal(message.MemberOpenId, message.member_openid);
        Assert.Equal(message.Content, message.content);

        var serialized = JsonSerializer.Serialize(message);
        using var output = JsonDocument.Parse(serialized);
        Assert.Equal("event-test", output.RootElement.GetProperty("id").GetString());
        Assert.Equal("message-test", output.RootElement.GetProperty("d").GetProperty("id").GetString());
        Assert.False(output.RootElement.TryGetProperty("realJsonstring", out _));
        Assert.DoesNotContain("fixture_private_extension", serialized);
        Assert.DoesNotContain("ONLY-IN-SYNTHETIC-INPUT", serialized);
        AssertOnlyStartupAndHeartbeat(f);
    }

    /// <summary>验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关 Payload</see>的类型分派与 SDK 文本筛选：无效输入仅透传，有正文的附件及未知字段不妨碍后续发布。</summary>
    /// <returns>检查所有原文、有效文本的两个入口及没有自动回复后完成的任务。</returns>
    [Fact]
    public async Task InvalidAndUnrelatedFramesStayRawAndDoNotBlockLaterGroupText()
    {
        await using var f = new HeartbeatFixture();
        var author = new { member_openid = "sender" };
        var attachments = new[] { new { url = "https://attachment.invalid/example" } };
        var good = new { id = "with-attachment", group_openid = "group", author, content = " 正文 ", attachments, extra = 1 };
        string[] onlyRaw =
        [
            Frame(new { id = "m", group_openid = "g", author, attachments }),
            Frame(new { id = "m", group_openid = "g", author, content = " \t\n", attachments }),
            Frame(new { id = "m", group_openid = "g", author, content = 7 }),
            Frame(Array.Empty<string>()), Frame(good, "GROUP_MESSAGE_CREATE"), Frame(good, "AT_MESSAGE_CREATE"),
            Frame(good, "UNKNOWN"), Frame(good, "group_at_message_create"), Frame(good, op: 1), Frame(good, op: "0")
        ];
        // 有可用正文就发布；每个错项只影响自身，其他三个字段不因它被丢掉。
        const string content = " text ";
        (string frame, string? id, string? group, string? member)[] partial =
        [
            (Frame(new { id = "m", group_openid = "g", author = new { id = "not-member", user_openid = "not-member" }, content }), "m", "g", null),
            (Frame(new { id = "m", group_openid = "g", author = new { member_openid = " " }, content }), "m", "g", null),
            (Frame(new { id = "m", group_openid = "g", author = "sender", content }), "m", "g", null),
            (Frame(new { id = "m", group_openid = 5, author, content }), "m", null, "sender"),
            (Frame(new { id = "m", group_id = "not-an-openid", author, content }), "m", null, "sender"),
            (Frame(new { group_openid = "g", author, content }), null, "g", "sender"),
            (Frame(new { id = " ", group_openid = "g", author, content }), null, "g", "sender"),
            (Frame(new { id = (string?)null, group_openid = "g", author, content }), null, "g", "sender")
        ];
        var accepted = Frame(good);
        var input = new[] { Hello, Ready }.Concat(onlyRaw).Concat(partial.Select(x => x.frame))
            .Concat(new[] { accepted, GroupText }).ToArray();
        f.Feed(input);
        f.Transport.Socket.EnqueueClose();
        var events = new List<GroupAtMessageEventArgs>();
        var stream = new List<GroupAtMessageEventArgs>();
        f.Bot.Events.GroupAtMessageReceived += (_, e) => events.Add(e);
        using var subscription = f.Bot.Events.GroupAtMessageStream.Subscribe(stream.Add);

        await f.Bot.StartBot([Intent.GROUP_AND_C2C_EVENT]).WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);

        Assert.Equal(input, f.EventIn.ToArray());
        Assert.Equal(input, f.StreamIn.ToArray());
        Assert.Equal(partial.Select(x => x.frame).Concat(new[] { accepted, GroupText }), events.Select(e => e.realJsonstring));
        for (int i = 0; i < partial.Length; i++)
        {
            Assert.Equal(partial[i].id, events[i].Id);
            Assert.Equal(partial[i].group, events[i].GroupOpenId);
            Assert.Equal(partial[i].member, events[i].MemberOpenId);
            Assert.Equal("event-id-not-message-id", events[i].EventId);
            Assert.Equal(content, events[i].Content);
        }
        Assert.Equal("with-attachment", events[partial.Length].Id);
        Assert.Equal(" 正文 ", events[partial.Length].Content);
        Assert.Equal("message-test", events.Last().Id);
        Assert.Equal(events.Count, stream.Count);
        for (int i = 0; i < events.Count; i++) Assert.Same(events[i], stream[i]);
        AssertOnlyStartupAndHeartbeat(f);
    }

    /// <summary>模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 机器人事件</see>的嵌套作者与场景；区别无法解析的整帧和单个无法解码的可选字段。</summary>
    /// <returns>内存网关关闭、核实原文与业务字段后完成的任务。</returns>
    [Fact]
    public async Task BadOptionalAuthorFieldDoesNotHideGroupTextOrExposeSceneExtras()
    {
        const string malformed = """{"op":0,"t":"GROUP_AT_MESSAGE_CREATE","d":{"content":"bad\_escape"}}""";
        const string frame = """
            {"op":0,"s":7,"t":"GROUP_AT_MESSAGE_CREATE","id":"fixture-dispatch","d":{
              "author":{"id":"fixture-author","member_openid":"fixture-member","member_nickname":"\uD800",
                        "member_role":"fixture-role","bot":false,"username":"test-user","union_openid":"fixture-union"},
              "group_openid":"fixture-group","union_group_openid":"fixture-union-group","id":"fixture-message",
              "message_type":0,"timestamp":"2030-01-01T00:00:00Z","content":" /菜单 ",
              "message_scene":{"source":"fixture","ext":["auth_token=NOT-A-REAL-CREDENTIAL"]}}}
            """;
        await using var f = new HeartbeatFixture();
        var messages = new List<GroupAtMessageEventArgs>();
        using var subscription = f.Bot.Events.GroupAtMessageStream.Subscribe(messages.Add);
        f.Feed(Hello, Ready, malformed, frame);
        f.Transport.Socket.EnqueueClose();
        await f.Bot.StartBot([Intent.GROUP_AND_C2C_EVENT]).WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);

        Assert.Equal(new[] { Hello, Ready, malformed, frame }, f.EventIn.ToArray());
        var message = Assert.Single(messages);
        Assert.Equal(frame, message.realJsonstring);
        Assert.Equal(" /菜单 ", message.Content);
        Assert.Equal("fixture-dispatch", message.EventId);
        Assert.Equal("fixture-message", message.Id);
        Assert.Equal("fixture-member", message.MemberOpenId);
        Assert.Equal("fixture-union-group", message.UnionGroupOpenId);
        Assert.Equal("fixture-author", message.Author!.Id);
        Assert.Equal("fixture-union", message.Author.UnionOpenId);
        Assert.Equal("test-user", message.Author.Username);
        Assert.Equal("fixture-role", message.Author.MemberRole);
        Assert.Null(message.Author.MemberNickname);
        Assert.False(message.Author.Bot);
        Assert.Equal(0L, message.MessageType);
        Assert.Equal("2030-01-01T00:00:00Z", message.Timestamp);
        var serialized = JsonSerializer.Serialize(message);
        Assert.DoesNotContain("NOT-A-REAL-CREDENTIAL", serialized);
        Assert.DoesNotContain("message_scene", serialized);
        AssertOnlyStartupAndHeartbeat(f);
    }

    /// <summary>复用一个<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 接收模型</see>；赋值和直接解析都保留本次原文，绝不沿用上一次的字段。</summary>
    [Fact]
    public void ReceiverRetainsEachInputAndClearsStaleFields()
    {
        var message = new GroupAtMessageEventArgs { realJsonstring = GroupText };
        Assert.Equal(GroupText, message.realJsonstring);
        Assert.Equal("message-test", message.Id);
        var next = Frame(new { content = " next " });
        message.DeserializeRequest(next);
        Assert.Equal(next, message.realJsonstring);
        Assert.Equal("event-id-not-message-id", message.EventId);
        Assert.Null(message.Id);
        Assert.Null(message.GroupOpenId);
        Assert.Null(message.MemberOpenId);
        Assert.Equal(" next ", message.Content);

        const string largeSequence = """{"op":0,"t":"GROUP_AT_MESSAGE_CREATE","s":4294967298,"d":{"id":"large-s","content":"ok"}}""";
        message.DeserializeRequest(largeSequence);
        Assert.Equal(4294967298L, message.S);
        Assert.Null(message.EventId); // 上一个报文有顶层 id，这一个没有。
        const string overflow = """{"op":0,"t":"GROUP_AT_MESSAGE_CREATE","s":9223372036854775808,"d":{"id":"overflowing-s","author":{"member_openid":"new-member"},"content":"still text"}}""";
        message.realJsonstring = overflow;
        Assert.Equal(overflow, message.realJsonstring);
        Assert.Null(message.S); // 超出 Int64，不丢失独立的消息、发送者和正文。
        Assert.Equal("overflowing-s", message.Id);
        Assert.Equal("new-member", message.MemberOpenId);
        Assert.Equal("still text", message.Content);

        string?[] ignored = [null, "", " \t\n ", "{broken", "[]",
            Frame(new { id = "not-group", group_openid = "other", author = new { member_openid = "other" }, content = "other" }, "AT_MESSAGE_CREATE")];
        foreach (var input in ignored)
        {
            message.DeserializeRequest(GroupText);
            Assert.Equal("member-test", message.MemberOpenId);
            message.realJsonstring = input;
            if (input is null) Assert.True(string.IsNullOrEmpty(message.realJsonstring));
            else Assert.Equal(input, message.realJsonstring);
            Assert.Null(message.Id);
            Assert.Null(message.GroupOpenId);
            Assert.Null(message.MemberOpenId);
            Assert.Null(message.Content);
        }
        message.DeserializeRequest(GroupText);
        Assert.Equal("message-test", message.Id); // 坏输入不妨碍下一次解析。
    }

    /// <summary>混合接收流透传每条原文和有效<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 文本</see>；按类型筛选不复制事件对象，退订一个观察者不影响其他订阅。</summary>
    /// <returns>连接正常关闭、核对混合与筛选结果及独立的收发方向后完成的任务。</returns>
    [Fact]
    public async Task MixedReceivedStreamFiltersTheOriginalObjectsAndUnsubscribesIndependently()
    {
        await using var f = new HeartbeatFixture();
        var other = Frame(new { id = "other", content = "not a mention" }, "MESSAGE_CREATE");
        var next = Frame(new { id = "next", group_openid = "group", author = new { member_openid = "member" }, content = "again" });
        string[] frames = [Hello, Ready, other, GroupText, next];
        f.Feed(frames);
        f.Transport.Socket.EnqueueClose();
        var beforeLast = new TestGate();
        f.Transport.Socket.BeforeRead = (n, ct) => n == frames.Length ? beforeLast.Wait(ct) : Task.CompletedTask;

        var originals = new List<EventArgs>();
        f.Bot.Events.RawMessageReceived += (_, e) => originals.Add(e);
        f.Bot.Events.Ready += (_, e) => originals.Add(e);
        f.Bot.Events.GroupAtMessageReceived += (_, e) => originals.Add(e);
        var mixed = new List<EventArgs>();
        var asBase = new List<EventArgs>();
        var raw = new List<RawMessageEventArgs>();
        var groups = new List<GroupAtMessageEventArgs>();
        var removed = new List<GroupAtMessageEventArgs>();
        using var all = f.Bot.MessageReceived.Subscribe(mixed.Add);
        using var allAsBase = f.Bot.MessageReceived.OfType<EventArgs>().Subscribe(asBase.Add);
        using var rawOnly = f.Bot.MessageReceived.OfType<RawMessageEventArgs>().Subscribe(raw.Add);
        var groupMessages = f.Bot.MessageReceived.OfType<GroupAtMessageEventArgs>();
        using var groupOnly = groupMessages.Subscribe(groups.Add);
        using var firstOnly = groupMessages.Subscribe(removed.Add);

        await f.Bot.StartBot([Intent.GROUP_AND_C2C_EVENT]).WaitAsync(Limit);
        try
        {
            await beforeLast.Entered.WaitAsync(Limit);
            firstOnly.Dispose();
        }
        finally { beforeLast.Open(); }
        await f.Bot.Completion.WaitAsync(Limit);

        Assert.Equal(frames, raw.Select(e => e.Text));
        Assert.Equal(new[] { "message-test", "next" }, groups.Select(e => e.id));
        Assert.Same(groups[0], Assert.Single(removed));
        // READY 和两个群 @ 均先发布原文，再发布对应的强类型对象；Hello、未知事件仅有原文。
        var ready = Assert.Single(originals.OfType<ReadyEventArgs>());
        EventArgs[] expected = [raw[0], raw[1], ready, raw[2], raw[3], groups[0], raw[4], groups[1]];
        foreach (var observed in new[] { originals, mixed, asBase })
        {
            Assert.Equal(expected.Length, observed.Count);
            for (int i = 0; i < expected.Length; i++) Assert.Same(expected[i], observed[i]);
        }
        AssertOnlyStartupAndHeartbeat(f); // 已发生实际发送和断开，但不在上述接收序列中。
    }

    /// <summary>低层 ListenAsync 收到相同的<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 消息</see>时仅透传原文，不发布业务通知或触发发送。</summary>
    /// <returns>低层监听结束并核对通知、传输所有权和零 HTTP 调用后完成的任务。</returns>
    [Fact]
    public async Task LowLevelListenerStillPublishesOnlyTheRawFrame()
    {
        await using var f = new HeartbeatFixture();
        using var socket = f.Transport.Socket;
        f.Feed(GroupText);
        socket.EnqueueClose();
        int events = 0, stream = 0;
        f.Bot.Events.GroupAtMessageReceived += (_, _) => events++;
        using var subscription = f.Bot.Events.GroupAtMessageStream.Subscribe(_ => stream++);

        await f.Bot.ListenAsync(socket).WaitAsync(Limit);

        Assert.Equal(GroupText, Assert.Single(f.EventIn));
        Assert.Equal(GroupText, Assert.Single(f.StreamIn));
        Assert.Equal(0, events);
        Assert.Equal(0, stream);
        Assert.Empty(f.Transport.Calls);
        Assert.Equal(0, socket.ApplicationSends);
        Assert.Empty(f.EventOut);
        Assert.Empty(f.StreamOut);
        Assert.False(socket.Disposed);
    }

    /// <summary>构造完整的模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关 Payload</see>，可替换单个字段以隔离负例。</summary>
    /// <param name="body">按本例设置的 d，含故意错误的类型。</param>
    /// <param name="type">顶层事件名称，默认群 @ 消息。</param>
    /// <param name="op">覆盖业务分发操作码以验证过滤；默认数值 0。</param>
    /// <returns>序列化得到的完整网关原文。</returns>
    private static string Frame(object body, string type = "GROUP_AT_MESSAGE_CREATE", object? op = null) =>
        JsonSerializer.Serialize(new { op = op ?? 0, t = type, s = 43, id = "event-id-not-message-id", d = body });

    /// <summary>核对接收消息不额外发起 HTTP 或网关发送：只有连接、<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">Identify 与首包心跳</see>，最后一次断开。</summary>
    /// <param name="f">已经关闭的托管假网关，手动时钟未推进。</param>
    private static void AssertOnlyStartupAndHeartbeat(HeartbeatFixture f)
    {
        Assert.Equal(new[] { $"POST {TokenUrl}", $"GET {DiscoveryUrl}", $"CONNECT {GatewayUrl}" }, f.Transport.Calls);
        Assert.Equal(2, f.Transport.Socket.ApplicationSends);
        Assert.Equal(new[] { "sent", "sent", "end" }, f.EventOrder.ToArray());
        Assert.Equal(f.EventOrder.ToArray(), f.StreamOrder.ToArray());
        Assert.Equal(f.EventOut.ToArray(), f.StreamOut.ToArray());
        using var identify = JsonDocument.Parse(f.EventOut.First());
        Assert.Equal(2, identify.RootElement.GetProperty("op").GetInt32());
        using var heartbeat = JsonDocument.Parse(f.EventOut.Last());
        Assert.Equal(1, heartbeat.RootElement.GetProperty("op").GetInt32());
        Assert.Equal(JsonValueKind.Null, heartbeat.RootElement.GetProperty("d").ValueKind);
    }
}
