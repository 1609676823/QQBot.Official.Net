using System.Text.Json;
using System.Text.Json.Nodes;
using QQBot.Official.Net.Models.Events;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>按阶段 05 的 18 个业务事件验证整条托管接收路径；令牌、网关、申请及用户数据均为离线夹具。</summary>
public sealed class BusinessDispatchTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private const string Hello = """{"op":10,"d":{"heartbeat_interval":45000}}""";
    private const string Ready = """{"op":0,"t":"READY","d":{"session_id":"fixture"}}""";

    /// <summary>把一种合法业务事件、缺字段、单字段错型、未知和错误信封依次送进模拟网关，再验证后续正常消息；原文先行，各订阅获得同一实例。</summary>
    /// <param name="kind">官方网关事件名，大小写精确匹配。</param>
    /// <returns>模拟网关正常关闭，接收顺序、参数、字段容错与无意外出站均核对后完成。</returns>
    [Theory]
    [InlineData("GROUP_MESSAGE_CREATE")]
    [InlineData("FRIEND_ADD")]
    [InlineData("FRIEND_DEL")]
    [InlineData("C2C_MSG_RECEIVE")]
    [InlineData("C2C_MSG_REJECT")]
    [InlineData("GROUP_ADD_ROBOT")]
    [InlineData("GROUP_DEL_ROBOT")]
    [InlineData("GROUP_MSG_RECEIVE")]
    [InlineData("GROUP_MSG_REJECT")]
    [InlineData("GROUP_MEMBER_ADD")]
    [InlineData("GROUP_MEMBER_REMOVE")]
    [InlineData("GROUP_JOIN_REQUEST")]
    [InlineData("GUILD_CREATE")]
    [InlineData("GUILD_UPDATE")]
    [InlineData("GUILD_DELETE")]
    [InlineData("CHANNEL_CREATE")]
    [InlineData("CHANNEL_UPDATE")]
    [InlineData("CHANNEL_DELETE")]
    public async Task DispatchPreservesWireTextAndSharesOnlyTheMatchingNotification(string kind)
    {
        await using var f = new HeartbeatFixture();
        var received = new List<GatewayDispatchEventArgs>();
        var stream = new List<GatewayDispatchEventArgs>();
        var filtered = new List<GatewayDispatchEventArgs>();
        var mixed = new List<EventArgs>();
        var notifyAfter = new List<string?>();
        string? latestRaw = null;
        f.Bot.Events.RawMessageReceived += (_, frame) => latestRaw = frame.Text;
        var subscriptions = SubscribeToCase(kind, f.Bot, args =>
        {
            received.Add(args);
            notifyAfter.Add(latestRaw);
        }, stream.Add, filtered.Add);
        using var namedStream = subscriptions.Named;
        using var typedStream = subscriptions.Filtered;
        using var all = f.Bot.MessageReceived.Subscribe(mixed.Add);

        var (body, identityKey) = Example(kind);
        var good = Frame(kind, body);
        var empty = Frame(kind, new JsonObject());
        var brokenField = JsonNode.Parse(body.ToJsonString())!.AsObject();
        brokenField[identityKey] = new JsonObject { ["not"] = "a string" };
        var partial = Frame(kind, brokenField);
        string[] rawOnly = [Frame("FUTURE_EVENT", body), Frame(kind.ToLowerInvariant(), body),
            Frame(kind, body, op: "0"), Frame(kind, body, op: 11), Frame(kind, new JsonArray()),
            Frame(kind, null), JsonSerializer.Serialize(new { op = 0, t = kind }), "{bad json"];
        string[] accepted = [good, empty, partial, good];
        var frames = new[] { Hello, Ready, good, empty, partial }.Concat(rawOnly).Concat(new[] { good }).ToArray();
        f.Feed(frames);
        f.Transport.Socket.EnqueueClose();

        await f.Bot.StartBot([Intent.GUILDS, Intent.GROUP_MEMBER_EVENT, Intent.GROUP_AND_C2C_EVENT]).WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);

        Assert.Equal(frames, f.EventIn.ToArray());
        Assert.Equal(frames, f.StreamIn.ToArray());
        Assert.Equal(accepted, notifyAfter.ToArray());
        Assert.Equal(accepted, received.Select(e => e.realJsonstring).ToArray());
        Assert.Equal(accepted.Length, stream.Count);
        Assert.Equal(accepted.Length, filtered.Count);
        Assert.Equal(frames.Length + 1 + accepted.Length, mixed.Count);
        Assert.Equal(frames, mixed.OfType<RawMessageEventArgs>().Select(e => e.Text).ToArray());
        Assert.Single(mixed.OfType<ReadyEventArgs>());
        var business = mixed.Where(e => e is not RawMessageEventArgs && e is not ReadyEventArgs).ToArray();
        for (int i = 0; i < received.Count; i++)
        {
            Assert.Same(received[i], stream[i]);
            Assert.Same(received[i], filtered[i]);
            Assert.Same(received[i], business[i]);
            var previous = Assert.IsType<RawMessageEventArgs>(mixed[mixed.IndexOf(received[i]) - 1]);
            Assert.Equal(accepted[i], previous.Text);
            Assert.Equal("outer-fixture-event", received[i].EventId);
            Assert.Equal(4294967301L, received[i].S);
            Assert.Equal(0L, received[i].Op);
            Assert.Equal(kind, received[i].T);
        }
        Assert.NotSame(received[0], received[3]); // 相同报文字节是两次独立入站。
        var goodData = SerializedBody(received[0]);
        AssertContainsFields(body, goodData);
        Assert.Null(SerializedBody(received[1])[identityKey]);
        var partialData = SerializedBody(received[2]);
        Assert.Null(partialData[identityKey]);
        brokenField.Remove(identityKey);
        AssertContainsFields(brokenField, partialData);

        // 对同一模型先换入缺字段的对象，再送未知类型和畸形文本。不可沿用上次成功解析的字段。
        var reusable = received[0];
        reusable.realJsonstring = empty;
        Assert.Equal(empty, reusable.realJsonstring);
        Assert.Null(SerializedBody(reusable)[identityKey]);
        reusable.DeserializeRequest(rawOnly[0]);
        Assert.Equal(rawOnly[0], reusable.realJsonstring);
        Assert.Null(JsonNode.Parse(JsonSerializer.Serialize(reusable, reusable.GetType()))!["d"]);
        reusable.DeserializeRequest("{truncated");
        Assert.Equal("{truncated", reusable.realJsonstring);
        Assert.Null(reusable.S);
        Assert.Null(reusable.EventId);
        reusable.realJsonstring = good;
        AssertContainsFields(body, SerializedBody(reusable));

        Assert.Equal(new[] { $"POST {TokenUrl}", $"GET {DiscoveryUrl}", $"CONNECT {GatewayUrl}" }, f.Transport.Calls);
        Assert.Equal(new[] { "sent", "sent", "end" }, f.EventOrder.ToArray());
        Assert.Equal(2, f.Transport.Socket.ApplicationSends); // 只有 Identify 和首包心跳，无自动回复或审批。
    }

    /// <summary>结构化<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html">群全量消息</see>无需正文；一个坏作者字段、集合元素或递归子项不能吞掉相邻的有效值。</summary>
    [Fact]
    public void NonTextGroupMessageIsolatesNestedAndCollectionErrors()
    {
        const string frame = """
            { "op":0,"t":"GROUP_MESSAGE_CREATE","d":{
              "id":"msg-X","group_openid":"group-X","author":{"member_openid":"member-Y","bot":"wrong"},
              "message_type":103,"message_scene":{"source":"default","ext":["auth_token=FIXTURE-DO-NOT-EXPORT","msg_idx=idx"]},
              "attachments":[null,12,{"filename":"picture-X","width":"wrong","height":75}],
              "mentions":[false,{"member_openid":"someone-Y","is_you":false}],
              "ark_data":{"ark_type":"feed","fields":{"title":"卡片标题"}},
              "msg_elements":[false,{"msg_idx":"first","msg_elements":[null,{"content":"嵌套正文"}]}]}}
            """;
        var message = new GroupMessageEventArgs { realJsonstring = frame };
        Assert.Equal(frame, message.realJsonstring);
        var data = Assert.IsType<GroupMessageBody>(message.Data);
        Assert.Null(data.Content);
        Assert.Equal(103L, data.MessageType);
        Assert.Equal("member-Y", data.Author!.MemberOpenId);
        Assert.Null(data.Author.Bot);
        var attachment = Assert.Single(data.Attachments!);
        Assert.Equal("picture-X", attachment.Filename);
        Assert.Null(attachment.Width);
        Assert.Equal(75L, attachment.Height);
        var mention = Assert.Single(data.Mentions!);
        Assert.Equal("someone-Y", mention.MemberOpenId);
        Assert.False(mention.IsYou);
        var item = Assert.Single(data.MsgElements!);
        Assert.Equal("first", item.MsgIdx);
        Assert.Equal("嵌套正文", Assert.Single(item.MsgElements!).Content);
        Assert.Equal("feed", data.ArkData!.ArkType);
        Assert.Equal("卡片标题", data.ArkData.Fields!["title"]);
        Assert.DoesNotContain("FIXTURE-DO-NOT-EXPORT", JsonSerializer.Serialize(message));
    }

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_join_request.html">群申请</see>中的提问或回答错型只影响当前字段，后一个问题和独立的自动审批信息仍可读取。</summary>
    [Fact]
    public void JoinRequestKeepsSiblingsAfterInvalidReviewAnswers()
    {
        const string frame = """
            {"t":"GROUP_JOIN_REQUEST","op":0,"id":"event-X","d":{
              "group_openid":"group-X","join_request_id":"request-Y","member_openid":"applicant-Z",
              "verify_info":{"method":"admin_review_qa","review_qa_list":[null,42,
                {"question":["invalid"],"answer":"回答一"},{"question":"问题二","answer":"回答二"}]},
              "auto_approved":{"strategy_id":"strategy-X"}}}
            """;
        var request = new GroupJoinRequestEventArgs { realJsonstring = frame };
        Assert.Equal("event-X", request.EventId);
        Assert.Equal("request-Y", request.Data!.JoinRequestId);
        Assert.Equal("applicant-Z", request.Data.MemberOpenId);
        Assert.Equal("strategy-X", request.Data.AutoApproved!.StrategyId);
        var answers = request.Data.VerifyInfo!.ReviewQaList!;
        Assert.Equal(2, answers.Count);
        Assert.Null(answers[0].Question);
        Assert.Equal("回答一", answers[0].Answer);
        Assert.Equal("问题二", answers[1].Question);
        Assert.Equal("回答二", answers[1].Answer);
    }

    /// <summary>从属于 <see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_member_add.html">群成员加入</see> 的订阅类别生成 Identify；增加具名类别不应使默认启动额外申请权限。</summary>
    /// <param name="explicitMember">显式订阅群成员事件时为 true；否则使用默认启动入口。</param>
    /// <returns>从模拟网关确认实际 Identify 订阅掩码后完成。</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GroupMemberIntentUsesBit24OnlyWhenSelected(bool explicitMember)
    {
        Assert.Equal(24, Intent.GROUP_MEMBER_EVENT.BitIndex);
        Assert.Equal(1u, Intent.GROUP_MEMBER_EVENT.BaseValue);
        Assert.Equal(1u << 24, Intent.GROUP_MEMBER_EVENT.Mask);
        await using var f = new HeartbeatFixture();
        f.Feed(Hello);
        f.Transport.Socket.EnqueueClose();
        if (explicitMember) await f.Bot.StartBot([Intent.GROUP_MEMBER_EVENT]).WaitAsync(Limit);
        else await f.Bot.StartBot().WaitAsync(Limit);
        await f.Bot.Completion.WaitAsync(Limit);
        using var identify = JsonDocument.Parse(Assert.Single(f.EventOut));
        Assert.Equal(2, identify.RootElement.GetProperty("op").GetInt32());
        Assert.Equal(explicitMember ? 1u << 24 : (1u << 0 | 1u << 1 | 1u << 30),
            identify.RootElement.GetProperty("d").GetProperty("intents").GetUInt32());
    }

    /// <summary>按腾讯各业务事件详情的字段独立构造合成事件体，不向被测 SDK 询问期望字段或名称。</summary>
    /// <param name="kind">需要模拟的事件名。</param>
    /// <returns>事件体和需分别改成错型的首要标识字段。</returns>
    private static (JsonObject Body, string IdentityKey) Example(string kind)
    {
        (string json, string id) = kind switch
        {
            "GROUP_MESSAGE_CREATE" => ("""{"id":"inner-message","group_openid":"group-X","author":{"id":"author-X","member_openid":"member-Y"},"attachments":[{"filename":"fixture.png","width":120}],"message_type":0}""", "id"),
            "FRIEND_ADD" => ("""{"openid":"user-X","timestamp":4294967299,"scene":2003,"scene_param":"fixture","author":{"union_openid":"union-X"},"short_code":"short-X"}""", "openid"),
            "FRIEND_DEL" => ("""{"openid":"user-X","timestamp":4294967299,"author":{"union_openid":"union-X"}}""", "openid"),
            "C2C_MSG_RECEIVE" or "C2C_MSG_REJECT" => ("""{"openid":"user-X","timestamp":4294967299}""", "openid"),
            "GROUP_ADD_ROBOT" or "GROUP_DEL_ROBOT" => ("""{"group_openid":"group-X","op_member_openid":"operator-Y","timestamp":4294967299,"union_group_openid":"union-Z"}""", "group_openid"),
            "GROUP_MSG_RECEIVE" or "GROUP_MSG_REJECT" => ("""{"group_openid":"group-X","op_member_openid":"operator-Y","timestamp":4294967299}""", "group_openid"),
            "GROUP_MEMBER_ADD" => ("""{"group_openid":"group-X","member_openid":"member-Y","union_group_openid":"union-Z","timestamp":4294967299}""", "group_openid"),
            "GROUP_MEMBER_REMOVE" => ("""{"group_openid":"group-X","member_openid":"member-Y","user_openid":"user-Z","union_group_openid":"union-Z","timestamp":4294967299}""", "group_openid"),
            "GROUP_JOIN_REQUEST" => ("""{"group_openid":"group-X","join_request_id":"request-Y","member_openid":"member-Z","apply_source":"invited","invited_by":"operator-X","bot":false,"verify_info":{"method":"admin_review_qa","review_qa_list":[{"question":"测试题","answer":"测试答案"}]},"auto_approved":{"strategy_id":"policy-X"}}""", "join_request_id"),
            "GUILD_CREATE" or "GUILD_UPDATE" or "GUILD_DELETE" => ("""{"id":"guild-X","name":"测试频道","owner_id":"owner-X","op_user_id":"operator-Y","member_count":4294967299,"max_members":4294967399}""", "id"),
            "CHANNEL_CREATE" or "CHANNEL_UPDATE" or "CHANNEL_DELETE" => ("""{"id":"channel-X","guild_id":"guild-Y","name":"测试子频道","type":10007,"sub_type":0,"op_user_id":"operator-X","owner_id":"owner-Y"}""", "id"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        return (JsonNode.Parse(json)!.AsObject(), id);
    }

    /// <summary>保留额外字段和空白，检验模型保存的是实际网关文本而不是重新序列化的近似文本。</summary>
    /// <param name="type">派发事件名称，故意错误的类型也允许注入。</param>
    /// <param name="body">d 对象，或空值及其他类型的反例。</param>
    /// <param name="op">整数派发操作码或用于筛选的反例。</param>
    /// <returns>整个模拟网关信封文本。</returns>
    private static string Frame(string type, JsonNode? body, object? op = null) =>
        " \n" + JsonSerializer.Serialize(new { op = op ?? 0, t = type, id = "outer-fixture-event", s = 4294967301L,
            d = body, unknown_wire_member = "preserved-only-in-raw" }) + "\n ";

    /// <summary>从强类型模型的序列化视图检验官方字段名；真实原文和未知字段不应随模型再次输出。</summary>
    /// <param name="args">已交付或重新赋值过原文的模型。</param>
    /// <returns>序列化结果中的 d 对象。</returns>
    private static JsonObject SerializedBody(GatewayDispatchEventArgs args)
    {
        var json = JsonSerializer.Serialize(args, args.GetType());
        Assert.DoesNotContain("realJsonstring", json);
        Assert.DoesNotContain("preserved-only-in-raw", json);
        return JsonNode.Parse(json)!["d"]!.AsObject();
    }

    /// <summary>核对夹具刻意设置的字段与集合元素，允许输出额外的可空模型字段。</summary>
    /// <param name="expected">独立编写的官方键与具体值。</param>
    /// <param name="actual">接收模型实际序列化的结构。</param>
    private static void AssertContainsFields(JsonNode? expected, JsonNode? actual)
    {
        if (expected is JsonObject fields)
        {
            var output = Assert.IsType<JsonObject>(actual);
            foreach (var field in fields)
            {
                Assert.True(output.ContainsKey(field.Key), $"模型缺少官方字段 {field.Key}");
                AssertContainsFields(field.Value, output[field.Key]);
            }
        }
        else if (expected is JsonArray elements)
        {
            var output = Assert.IsType<JsonArray>(actual);
            Assert.Equal(elements.Count, output.Count);
            for (int i = 0; i < elements.Count; i++) AssertContainsFields(elements[i], output[i]);
        }
        else Assert.Equal(expected?.ToJsonString(), actual?.ToJsonString());
    }

    /// <summary>使用具体类型绑定命名事件、同类序列与混合入站视图，错误接线或漏掉一个来源都能被发现。</summary>
    /// <param name="kind">本例的官方网关名称。</param>
    /// <param name="bot">本次模拟客户端。</param>
    /// <param name="eventNotice">记录传统事件及其与原文的顺序。</param>
    /// <param name="streamNotice">记录该类型的专用观察序列。</param>
    /// <param name="filteredNotice">记录从混合流筛出的同类型消息。</param>
    /// <returns>专用序列与筛选序列各自的退订句柄。</returns>
    private static (IDisposable Named, IDisposable Filtered) SubscribeToCase(string kind, BotClient bot,
        Action<GatewayDispatchEventArgs> eventNotice, Action<GatewayDispatchEventArgs> streamNotice, Action<GatewayDispatchEventArgs> filteredNotice)
    {
        var e = bot.Events;
        switch (kind)
        {
            case "GROUP_MESSAGE_CREATE":
                e.GroupMessageReceived += (_, args) => eventNotice(args);
                return (e.GroupMessageStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GroupMessageEventArgs>().Subscribe(filteredNotice));
            case "FRIEND_ADD":
                e.FriendAddReceived += (_, args) => eventNotice(args);
                return (e.FriendAddStream.Subscribe(streamNotice), bot.MessageReceived.OfType<FriendAddEventArgs>().Subscribe(filteredNotice));
            case "FRIEND_DEL":
                e.FriendDelReceived += (_, args) => eventNotice(args);
                return (e.FriendDelStream.Subscribe(streamNotice), bot.MessageReceived.OfType<FriendDelEventArgs>().Subscribe(filteredNotice));
            case "C2C_MSG_RECEIVE":
                e.C2CMsgReceiveReceived += (_, args) => eventNotice(args);
                return (e.C2CMsgReceiveStream.Subscribe(streamNotice), bot.MessageReceived.OfType<C2CMsgReceiveEventArgs>().Subscribe(filteredNotice));
            case "C2C_MSG_REJECT":
                e.C2CMsgRejectReceived += (_, args) => eventNotice(args);
                return (e.C2CMsgRejectStream.Subscribe(streamNotice), bot.MessageReceived.OfType<C2CMsgRejectEventArgs>().Subscribe(filteredNotice));
            case "GROUP_ADD_ROBOT":
                e.GroupAddRobotReceived += (_, args) => eventNotice(args);
                return (e.GroupAddRobotStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GroupAddRobotEventArgs>().Subscribe(filteredNotice));
            case "GROUP_DEL_ROBOT":
                e.GroupDelRobotReceived += (_, args) => eventNotice(args);
                return (e.GroupDelRobotStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GroupDelRobotEventArgs>().Subscribe(filteredNotice));
            case "GROUP_MSG_RECEIVE":
                e.GroupMsgReceiveReceived += (_, args) => eventNotice(args);
                return (e.GroupMsgReceiveStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GroupMsgReceiveEventArgs>().Subscribe(filteredNotice));
            case "GROUP_MSG_REJECT":
                e.GroupMsgRejectReceived += (_, args) => eventNotice(args);
                return (e.GroupMsgRejectStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GroupMsgRejectEventArgs>().Subscribe(filteredNotice));
            case "GROUP_MEMBER_ADD":
                e.GroupMemberAddReceived += (_, args) => eventNotice(args);
                return (e.GroupMemberAddStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GroupMemberAddEventArgs>().Subscribe(filteredNotice));
            case "GROUP_MEMBER_REMOVE":
                e.GroupMemberRemoveReceived += (_, args) => eventNotice(args);
                return (e.GroupMemberRemoveStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GroupMemberRemoveEventArgs>().Subscribe(filteredNotice));
            case "GROUP_JOIN_REQUEST":
                e.GroupJoinRequestReceived += (_, args) => eventNotice(args);
                return (e.GroupJoinRequestStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GroupJoinRequestEventArgs>().Subscribe(filteredNotice));
            case "GUILD_CREATE":
                e.GuildCreateReceived += (_, args) => eventNotice(args);
                return (e.GuildCreateStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GuildCreateEventArgs>().Subscribe(filteredNotice));
            case "GUILD_UPDATE":
                e.GuildUpdateReceived += (_, args) => eventNotice(args);
                return (e.GuildUpdateStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GuildUpdateEventArgs>().Subscribe(filteredNotice));
            case "GUILD_DELETE":
                e.GuildDeleteReceived += (_, args) => eventNotice(args);
                return (e.GuildDeleteStream.Subscribe(streamNotice), bot.MessageReceived.OfType<GuildDeleteEventArgs>().Subscribe(filteredNotice));
            case "CHANNEL_CREATE":
                e.ChannelCreateReceived += (_, args) => eventNotice(args);
                return (e.ChannelCreateStream.Subscribe(streamNotice), bot.MessageReceived.OfType<ChannelCreateEventArgs>().Subscribe(filteredNotice));
            case "CHANNEL_UPDATE":
                e.ChannelUpdateReceived += (_, args) => eventNotice(args);
                return (e.ChannelUpdateStream.Subscribe(streamNotice), bot.MessageReceived.OfType<ChannelUpdateEventArgs>().Subscribe(filteredNotice));
            case "CHANNEL_DELETE":
                e.ChannelDeleteReceived += (_, args) => eventNotice(args);
                return (e.ChannelDeleteStream.Subscribe(streamNotice), bot.MessageReceived.OfType<ChannelDeleteEventArgs>().Subscribe(filteredNotice));
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }
}
