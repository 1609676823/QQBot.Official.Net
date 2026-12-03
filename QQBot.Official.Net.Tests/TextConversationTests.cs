using System.Net;
using System.Text;
using System.Text.Json;
using QQBot.Official.Net.Models.Events;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>在同一个离线客户端上走完网关文本接收、通知与调用者选择的同会话 HTTP 回复，不自动回复或访问生产网关。</summary>
public sealed class TextConversationTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private const string Hello = """{"op":10,"d":{"heartbeat_interval":45000}}""";
    private const string Ready = """{"op":0,"t":"READY","d":{"session_id":"offline-session"}}""";
    private const string Text = " 待回的正文 ☀\n ";
    private const string Reply = " 已收到 \"你好\"\n☀ ";
    private const string Receipt = """{ "id":"reply-id", "timestamp":"2026-11-30T10:00:00+08:00", "unused":"private-extension" }""";

    /// <summary>托管连接按 <see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html">网关 Payload</see> 分派；确认同一事件对象后显式回复，仅向原会话发 HTTP，并保持网关在线。</summary>
    /// <param name="kind">官方 Dispatch 名称。</param>
    /// <param name="path">独立于实现的完整路径，检验原会话标识经过 URL 转义。</param>
    /// <returns>核对一收一回、入出站边界和连接停止后完成的任务。</returns>
    [Theory]
    [InlineData("C2C_MESSAGE_CREATE", "/v2/users/user%2F1/messages")]
    [InlineData("GROUP_AT_MESSAGE_CREATE", "/v2/groups/group%2F2/messages")]
    [InlineData("AT_MESSAGE_CREATE", "/channels/channel%2F3/messages")]
    [InlineData("DIRECT_MESSAGE_CREATE", "/dms/guild%2F4/messages")]
    public async Task ReceivedTextIsSharedAndExplicitReplyReturnsToThatConversation(string kind, string path)
    {
        await using var f = new HeartbeatFixture();
        // 顶层 id、消息 id、群、成员、用户、频道及私信来源频道刻意不同，以发现取错字段。
        var frame = " " + JsonSerializer.Serialize(new { op = 0, s = 49, t = kind, id = "outer-event",
            d = new { id = "incoming-id", group_openid = "group/2", channel_id = "channel/3", guild_id = "guild/4",
                src_guild_id = "not-the-dm", author = new { user_openid = "user/1", member_openid = "member/2", id = "author/3" },
                content = Text, extension = "private-extension" } }) + "\n";
        f.Feed(Hello, Ready, frame);
        f.Transport.Socket.WaitForCancellationWhenEmpty = true;
        var events = new List<EventArgs>();
        var typed = new List<EventArgs>();
        f.Bot.Events.C2CMessageReceived += (_, e) => events.Add(e);
        f.Bot.Events.GroupAtMessageReceived += (_, e) => events.Add(e);
        f.Bot.Events.ChannelAtMessageReceived += (_, e) => events.Add(e);
        f.Bot.Events.DirectMessageReceived += (_, e) => events.Add(e);
        using var c2c = f.Bot.MessageReceived.OfType<C2CMessageEventArgs>().Subscribe(typed.Add);
        using var group = f.Bot.MessageReceived.OfType<GroupAtMessageEventArgs>().Subscribe(typed.Add);
        using var channel = f.Bot.MessageReceived.OfType<ChannelAtMessageEventArgs>().Subscribe(typed.Add);
        using var direct = f.Bot.MessageReceived.OfType<DirectMessageEventArgs>().Subscribe(typed.Add);
        string? body = null, authorization = null, contentType = null;
        f.Transport.HandleQuery = request =>
        {
            body = request.Content?.ReadAsStringAsync().GetAwaiter().GetResult();
            authorization = request.Headers.Authorization?.ToString();
            contentType = request.Content?.Headers.ContentType?.MediaType;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Receipt, Encoding.UTF8, "application/json") };
        };

        await f.Bot.StartBot([Intent.GROUP_AND_C2C_EVENT, Intent.PUBLIC_GUILD_MESSAGES, Intent.DIRECT_MESSAGE]).WaitAsync(Limit);
        await f.Transport.Socket.WaitingForFrame.Task.WaitAsync(Limit);
        await f.Clock.Tick(1).Entered.WaitAsync(Limit);
        Assert.Equal(new[] { Hello, Ready, frame }, f.EventIn.ToArray());
        Assert.Equal(f.EventIn.ToArray(), f.StreamIn.ToArray());
        var sessionCalls = new[] { $"POST {TokenUrl}", $"GET {DiscoveryUrl}", $"CONNECT {GatewayUrl}" };
        Assert.Equal(sessionCalls, f.Transport.Calls); // 只有调用者能选择回复。
        var message = Assert.Single(events);
        Assert.Same(message, Assert.Single(typed));
        string? sourceJson, content, sender, receiptJson, sentId;
        switch (kind)
        {
            case "C2C_MESSAGE_CREATE":
                var user = Assert.IsType<C2CMessageEventArgs>(message);
                (sourceJson, content, sender) = (user.realJsonstring, user.Content, user.UserOpenId);
                var u = await f.Bot.Api.ReplyToUserAsync(user.UserOpenId!, user.Id!, Reply);
                (receiptJson, sentId) = (u.realJsonstring, u.Id);
                break;
            case "GROUP_AT_MESSAGE_CREATE":
                var mention = Assert.IsType<GroupAtMessageEventArgs>(message);
                (sourceJson, content, sender) = (mention.realJsonstring, mention.Content, mention.MemberOpenId);
                var g = await f.Bot.Api.ReplyToGroupAsync(mention.GroupOpenId!, mention.Id!, Reply);
                (receiptJson, sentId) = (g.realJsonstring, g.Id);
                break;
            case "AT_MESSAGE_CREATE":
                var at = Assert.IsType<ChannelAtMessageEventArgs>(message);
                (sourceJson, content, sender) = (at.realJsonstring, at.Content, at.AuthorId);
                var c = await f.Bot.Api.ReplyToChannelAsync(at.ChannelId!, at.Id!, Reply);
                (receiptJson, sentId) = (c.realJsonstring, c.Id);
                break;
            default:
                var dm = Assert.IsType<DirectMessageEventArgs>(message);
                (sourceJson, content, sender) = (dm.realJsonstring, dm.Content, dm.AuthorId);
                var d = await f.Bot.Api.ReplyToDirectMessageAsync(dm.GuildId!, dm.Id!, Reply);
                (receiptJson, sentId) = (d.realJsonstring, d.Id);
                break;
        }
        Assert.Equal(frame, sourceJson);
        Assert.Equal(Text, content);
        Assert.Equal(kind == "C2C_MESSAGE_CREATE" ? "user/1" : kind == "GROUP_AT_MESSAGE_CREATE" ? "member/2" : "author/3", sender);
        Assert.Equal("reply-id", sentId);
        Assert.Equal(Receipt, receiptJson);
        var onWire = JsonSerializer.Serialize(message, message.GetType());
        Assert.DoesNotContain("private-extension", onWire);
        Assert.DoesNotContain("realJsonstring", onWire);
        using var envelope = JsonDocument.Parse(onWire);
        Assert.Equal("outer-event", envelope.RootElement.GetProperty("id").GetString());
        Assert.Equal("incoming-id", envelope.RootElement.GetProperty("d").GetProperty("id").GetString());
        Assert.Equal(sessionCalls.Concat(new[] { $"POST {TokenUrl}", $"POST https://api.bot.qq.com{path}" }), f.Transport.Calls);
        Assert.Equal("QQBot " + Token, authorization);
        Assert.Equal("application/json", contentType);
        using var json = JsonDocument.Parse(body!);
        var posted = json.RootElement;
        Assert.Equal(Reply, posted.GetProperty("content").GetString());
        Assert.Equal("incoming-id", posted.GetProperty("msg_id").GetString());
        if (path.StartsWith("/v2/", StringComparison.Ordinal))
        {
            Assert.Equal(4, posted.EnumerateObject().Count());
            Assert.Equal(0, posted.GetProperty("msg_type").GetInt32());
            Assert.Equal(1, posted.GetProperty("msg_seq").GetInt32());
        }
        else Assert.Equal(2, posted.EnumerateObject().Count());
        Assert.Equal(2, f.EventOut.Count); // 仅 Identify 与首包心跳；HTTP 回复不是 WebSocket 输出。
        Assert.Equal(f.EventOut.ToArray(), f.StreamOut.ToArray());
        Assert.False(f.Bot.Completion.IsCompleted);
        await f.Bot.StopAsync().WaitAsync(Limit);
    }

    /// <summary>业务筛选只认精确事件名、整数 Dispatch 与有效正文。坏标识不串用其他字段，后续合法文本仍送达。</summary>
    /// <param name="kind">本次单独检验的业务事件。</param>
    /// <returns>原文和两个分发入口均已核对并关闭内存连接时完成。</returns>
    [Theory]
    [InlineData("C2C_MESSAGE_CREATE")]
    [InlineData("AT_MESSAGE_CREATE")]
    [InlineData("DIRECT_MESSAGE_CREATE")]
    public async Task InvalidTextStaysRawButBadOptionalFieldsDoNotHideGoodContent(string kind)
    {
        await using var f = new HeartbeatFixture();
        var accepted = Frame(kind, 0, Text);
        string[] frames = [Hello, Ready, Frame("UNKNOWN_MESSAGE", 0, Text), Frame(kind.ToLowerInvariant(), 0, Text),
            Frame(kind, "0", Text), Frame(kind, 11, Text), Frame(kind, 0, 7), Frame(kind, 0, " \t "), accepted];
        f.Feed(frames);
        f.Transport.Socket.EnqueueClose();
        var business = new List<EventArgs>();
        using var all = f.Bot.MessageReceived.Subscribe(e => { if (e is not RawMessageEventArgs) business.Add(e); });
        await f.Bot.StartBot([Intent.GROUP_AND_C2C_EVENT, Intent.PUBLIC_GUILD_MESSAGES, Intent.DIRECT_MESSAGE]).WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        Assert.Equal(frames, f.EventIn.ToArray());
        Assert.Equal(2, business.Count);
        Assert.IsType<ReadyEventArgs>(business[0]);
        var only = business[1];
        switch (only)
        {
            case C2CMessageEventArgs user:
                Assert.Equal("C2C_MESSAGE_CREATE", kind);
                Assert.Null(user.Id); Assert.Null(user.UserOpenId);
                Assert.Equal(Text, user.Content); Assert.Equal(accepted, user.realJsonstring);
                break;
            case ChannelAtMessageEventArgs at:
                Assert.Equal("AT_MESSAGE_CREATE", kind);
                Assert.Null(at.Id); Assert.Null(at.AuthorId); Assert.Null(at.ChannelId);
                Assert.Equal(Text, at.Content); Assert.Equal(accepted, at.realJsonstring);
                break;
            default:
                var dm = Assert.IsType<DirectMessageEventArgs>(only);
                Assert.Equal("DIRECT_MESSAGE_CREATE", kind);
                Assert.Null(dm.Id); Assert.Null(dm.AuthorId); Assert.Null(dm.GuildId);
                Assert.Equal(Text, dm.Content); Assert.Equal(accepted, dm.realJsonstring);
                break;
        }
    }

    /// <summary>独立复用同一接收模型，赋值原文与直接解析都严格匹配事件名；错型、畸形输入不保留上一次的字段。</summary>
    /// <param name="kind">与本条具体接收模型对应的官方事件名。</param>
    [Theory]
    [InlineData("C2C_MESSAGE_CREATE")]
    [InlineData("AT_MESSAGE_CREATE")]
    [InlineData("DIRECT_MESSAGE_CREATE")]
    public void ReusedReceiverRetainsOnlyTheCurrentInput(string kind)
    {
        GatewayTextMessageEventArgs model = kind switch
        {
            "C2C_MESSAGE_CREATE" => new C2CMessageEventArgs(),
            "AT_MESSAGE_CREATE" => new ChannelAtMessageEventArgs(),
            _ => new DirectMessageEventArgs()
        };
        var body = new { id = "message", content = Text };
        var valid = JsonSerializer.Serialize(new { op = 0, t = kind, s = 42, id = "event", d = body });
        var wrongCase = JsonSerializer.Serialize(new { op = 0, t = kind.ToLowerInvariant(), d = body });
        foreach (Action<string> read in new Action<string>[] { json => model.realJsonstring = json, model.DeserializeRequest })
        {
            read(valid);
            Assert.Equal(valid, model.realJsonstring);
            Assert.Equal(Text, model.Content);
            Assert.Equal("event", model.EventId);
            Assert.Equal(42L, model.S);

            read(wrongCase);
            Assert.Equal(wrongCase, model.realJsonstring);
            Assert.Equal(kind.ToLowerInvariant(), model.T);
            Assert.Null(model.Content);
            Assert.Null(model.EventId);
            Assert.Null(model.S);
            Assert.Null(model switch
            {
                C2CMessageEventArgs user => (object?)user.Data,
                ChannelAtMessageEventArgs at => at.Data,
                DirectMessageEventArgs dm => dm.Data,
                _ => throw new InvalidOperationException()
            });

            read("{broken");
            Assert.Equal("{broken", model.realJsonstring);
            Assert.Null(model.Op);
            Assert.Null(model.T);
            Assert.Null(model.Content);
        }
    }

    /// <summary>用错型 ID 和非官方名称构造网关报文；单个字段无法解码不应改变同级正文。</summary>
    /// <param name="kind">顶层事件名称。</param>
    /// <param name="op">测试网关分发用的数字或错误类型。</param>
    /// <param name="content">合法内容或故意错型的字段。</param>
    /// <returns>完整的离线入站文本。</returns>
    private static string Frame(string kind, object op, object content) => JsonSerializer.Serialize(new
    {
        op, t = kind, id = "not-a-message-id", d = new { id = new { wrong = 1 }, channel_id = false, guild_id = new[] { 1 },
            src_guild_id = "not-the-dm", author = new { UserOpenId = "not-official", Id = "not-official" }, content }
    });
}
