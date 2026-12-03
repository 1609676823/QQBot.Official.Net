using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using System.Text;
using System.Text.Json;
using QQBot.Official.Net;
using QQBot.Official.Net.Tests;

/// <summary>给两个示例的真实 Main 提供内存 HTTP 与网关传输，检查各分支的输出与驻留。只在脱敏验收副本编译。</summary>
internal static class HeartbeatDemoScenario
{
    private const string Hello = """{"op":10,"d":{"heartbeat_interval":1000}}""";
    private const string InvalidReady = """{"op":0,"t":"READY","d":{"session_id":" "}}""";
    private const string Ready = """{"op":0,"t":"READY","s":1,"d":{"session_id":"offline-demo"}}""";
    private const string RepeatedReady = """{"op":0,"t":"READY","d":{"session_id":"offline-demo"}}""";
    private const string Ack = """{"op":11}""";
    private const string UnknownEvent = """{"op":0,"t":"OFFLINE_UNKNOWN","d":{"id":"unknown-message","content":"未知事件只输出原文"}}""";
    private const string C2C = """{"op":0,"t":"C2C_MESSAGE_CREATE","id":"c2c-event","d":{"id":"c2c-message","author":{"user_openid":"c2c-user","id":"not-openid"},"content":" 单聊文本 "}}""";
    private const string ChannelAt = """{"op":0,"t":"AT_MESSAGE_CREATE","id":"channel-event","d":{"id":"channel-message","guild_id":"parent-guild","channel_id":"text-channel","author":{"id":"channel-author"},"content":" 子频道文本 "}}""";
    private const string Direct = """{"op":0,"t":"DIRECT_MESSAGE_CREATE","id":"direct-event","d":{"id":"direct-message","guild_id":"direct-session","src_guild_id":"source-guild","channel_id":"direct-channel","author":{"id":"direct-author"},"content":" 频道私信文本 "}}""";
    private const string AttachmentOnly = """{"op":0,"t":"GROUP_AT_MESSAGE_CREATE","d":{"id":"attachment-message","group_openid":"other-group","author":{"member_openid":"other-member"},"attachments":[{"filename":"example.png"}]}}""";
    private const string GroupAt = """{"op":0,"t":"GROUP_AT_MESSAGE_CREATE","s":42,"id":"event-not-message","d":{"id":"message-offline","group_openid":"group-offline","author":{"member_openid":"member-offline"},"content":" 查天气 ☀️ "}}""";
    private const string GroupLine = "[群@] 群=group-offline 成员=member-offline 消息=message-offline： 查天气 ☀️ ";
    // 单独投递每一种事件；此内存网关不模拟平台权限，也不改变示例的默认订阅。
    private static readonly (string Raw, string Label, string Line)[] BusinessEvents =
    [
        ("""{"op":0,"t":"GROUP_MESSAGE_CREATE","id":"event-GroupMessage","d":{"id":"all-message","group_openid":"all-group","author":{"member_openid":"all-member"},"content":"普通群消息"}}""",
            "[群全量消息]", "[群全量消息] 群=all-group 成员=all-member 消息=all-message：普通群消息"),
        ("""{"op":0,"t":"FRIEND_ADD","id":"event-FriendAdd","d":{"openid":"u-FriendAdd"}}""",
            "[用户添加机器人]", "[用户添加机器人] 用户=u-FriendAdd"),
        ("""{"op":0,"t":"FRIEND_DEL","id":"event-FriendDel","d":{"openid":"u-FriendDel"}}""",
            "[用户删除机器人]", "[用户删除机器人] 用户=u-FriendDel"),
        ("""{"op":0,"t":"C2C_MSG_RECEIVE","id":"event-C2CMsgReceive","d":{"openid":"u-C2CMsgReceive"}}""",
            "[用户开启主动消息]", "[用户开启主动消息] 用户=u-C2CMsgReceive"),
        ("""{"op":0,"t":"C2C_MSG_REJECT","id":"event-C2CMsgReject","d":{"openid":"u-C2CMsgReject"}}""",
            "[用户关闭主动消息]", "[用户关闭主动消息] 用户=u-C2CMsgReject"),
        ("""{"op":0,"t":"GROUP_ADD_ROBOT","id":"event-GroupAddRobot","d":{"group_openid":"g-GroupAddRobot","op_member_openid":"op-GroupAddRobot"}}""",
            "[机器人进群]", "[机器人进群] 群=g-GroupAddRobot 操作者=op-GroupAddRobot"),
        ("""{"op":0,"t":"GROUP_DEL_ROBOT","id":"event-GroupDelRobot","d":{"group_openid":"g-GroupDelRobot","op_member_openid":"op-GroupDelRobot"}}""",
            "[机器人退群]", "[机器人退群] 群=g-GroupDelRobot 操作者=op-GroupDelRobot"),
        ("""{"op":0,"t":"GROUP_MSG_RECEIVE","id":"event-GroupMsgReceive","d":{"group_openid":"g-GroupMsgReceive","op_member_openid":"op-GroupMsgReceive"}}""",
            "[群开启主动消息]", "[群开启主动消息] 群=g-GroupMsgReceive 操作者=op-GroupMsgReceive"),
        ("""{"op":0,"t":"GROUP_MSG_REJECT","id":"event-GroupMsgReject","d":{"group_openid":"g-GroupMsgReject","op_member_openid":"op-GroupMsgReject"}}""",
            "[群关闭主动消息]", "[群关闭主动消息] 群=g-GroupMsgReject 操作者=op-GroupMsgReject"),
        ("""{"op":0,"t":"GROUP_MEMBER_ADD","id":"event-GroupMemberAdd","d":{"group_openid":"g-GroupMemberAdd","member_openid":"m-GroupMemberAdd"}}""",
            "[群成员加入]", "[群成员加入] 群=g-GroupMemberAdd 成员=m-GroupMemberAdd"),
        ("""{"op":0,"t":"GROUP_MEMBER_REMOVE","id":"event-GroupMemberRemove","d":{"group_openid":"g-GroupMemberRemove","member_openid":"m-GroupMemberRemove"}}""",
            "[群成员退出]", "[群成员退出] 群=g-GroupMemberRemove 成员=m-GroupMemberRemove"),
        ("""{"op":0,"t":"GROUP_JOIN_REQUEST","id":"event-GroupJoinRequest","d":{"group_openid":"approval-group","member_openid":"applicant","join_request_id":"request-1"}}""",
            "[入群申请]", "[入群申请] 群=approval-group 成员=applicant 申请=request-1"),
        ("""{"op":0,"t":"GUILD_CREATE","id":"event-GuildCreate","d":{"id":"g-GuildCreate","name":"频道-GuildCreate"}}""",
            "[机器人加入频道]", "[机器人加入频道] 频道=g-GuildCreate 名称=频道-GuildCreate"),
        ("""{"op":0,"t":"GUILD_UPDATE","id":"event-GuildUpdate","d":{"id":"g-GuildUpdate","name":"频道-GuildUpdate"}}""",
            "[频道资料更新]", "[频道资料更新] 频道=g-GuildUpdate 名称=频道-GuildUpdate"),
        ("""{"op":0,"t":"GUILD_DELETE","id":"event-GuildDelete","d":{"id":"g-GuildDelete","name":"频道-GuildDelete"}}""",
            "[机器人退出频道]", "[机器人退出频道] 频道=g-GuildDelete 名称=频道-GuildDelete"),
        ("""{"op":0,"t":"CHANNEL_CREATE","id":"event-ChannelCreate","d":{"guild_id":"g-ChannelCreate","id":"ch-ChannelCreate","name":"子频道-ChannelCreate"}}""",
            "[子频道创建]", "[子频道创建] 频道=g-ChannelCreate 子频道=ch-ChannelCreate 名称=子频道-ChannelCreate"),
        ("""{"op":0,"t":"CHANNEL_UPDATE","id":"event-ChannelUpdate","d":{"guild_id":"g-ChannelUpdate","id":"ch-ChannelUpdate","name":"子频道-ChannelUpdate"}}""",
            "[子频道更新]", "[子频道更新] 频道=g-ChannelUpdate 子频道=ch-ChannelUpdate 名称=子频道-ChannelUpdate"),
        ("""{"op":0,"t":"CHANNEL_DELETE","id":"event-ChannelDelete","d":{"guild_id":"g-ChannelDelete","id":"ch-ChannelDelete","name":"子频道-ChannelDelete"}}""",
            "[子频道删除]", "[子频道删除] 频道=g-ChannelDelete 子频道=ch-ChannelDelete 名称=子频道-ChannelDelete"),
    ];

    private const string ReadyLine = "网关鉴权成功（READY）。";
    private const string BotInfoLine = "[机器人详情] ID=bot-offline 名称=离线机器人";
    private const string QueryToken = "offline-query-token-not-for-console-";
    private static int exchanges;
    private static bool credentialsMatched;
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(15);

    // 顺序即测试区 Q04–Q35 的公开调用顺序。仅包含离线测试资源，列举独立期望路径与响应。
    private static readonly (string Name, string Path, string Body)[] Queries =
    [
        ("获取机器人频道列表", "/users/@me/guilds", """[]"""),
        ("获取用户基本信息", "/v2/users/105/info", """{"username":"demo"}"""),
        ("查询有效图片", "/v2/media-images", """{"images":[]}"""),
        ("查询全局自定义菜单", "/v2/menu", """{"version":1,"menu":{"items":[]}}"""),
        ("查询指令面板列表", "/v2/panels?scope=group", """{"records":[]}"""),
        ("查询指令面板详情", "/v2/panels/109", """{"panel_id":"109"}"""),
        ("获取群基本信息", "/v2/groups/110/info", """{"group_openid":"110"}"""),
        ("获取机器人群内状态", "/v2/groups/110/bot_state", """{"member_openid":"113"}"""),
        ("获取群成员列表", "/v2/groups/110/members", """{"members":[]}"""),
        ("获取群成员信息", "/v2/groups/110/members/113", """{"member_openid":"113"}"""),
        ("入群申请列表拉取", "/v2/groups/110/join_request_list", """{"list":[]}"""),
        ("查询入群自动审批策略列表", "/v2/groups/join_approval_strategy", """{"strategies":[]}"""),
        ("群黑名单查询", "/v2/groups/110/member_blacklist", """{"users":[]}"""),
        ("查询群禁言状态", "/v2/groups/110/restrict_chat_setting", """{"global_rule":{"mode":"none"},"members":[]}"""),
        ("获取子频道详情", "/channels/118", """{"id":"118"}"""),
        ("获取频道详情", "/guilds/119", """{"id":"119"}"""),
        ("获取子频道列表", "/guilds/119/channels", """[]"""),
        ("获取子频道在线成员数", "/channels/118/online_nums", """{"online_nums":0}"""),
        ("获取频道成员列表", "/guilds/119/members", """[]"""),
        ("获取频道成员详情", "/guilds/119/members/123", """{"user":{"id":"123"}}"""),
        ("获取频道身份组成员列表", "/guilds/119/roles/124/members", """{"data":[],"next":"0"}"""),
        ("获取频道身份组列表", "/guilds/119/roles", """{"guild_id":"119","roles":[]}"""),
        ("获取子频道用户权限", "/channels/118/members/123/permissions", """{"channel_id":"118","user_id":"123","permissions":"0"}"""),
        ("获取子频道身份组权限", "/channels/118/roles/124/permissions", """{"channel_id":"118","role_id":"124","permissions":"5"}"""),
        ("获取机器人在频道可用权限列表", "/guilds/119/api_permission", """{"apis":[]}"""),
        ("获取频道消息频率的设置详情", "/guilds/119/message/setting", """{"disable_create_dm":false,"disable_push_msg":false,"channel_ids":[],"channel_push_max_num":2}"""),
        ("获取消息表情表态的用户列表", "/channels/118/messages/130/reactions/1/203", """{"users":[],"is_end":true}"""),
        ("获取精华消息", "/channels/118/pins", """{"guild_id":"119","channel_id":"118","message_ids":[]}"""),
        ("获取频道日程列表", "/channels/118/schedules", """[]"""),
        ("获取日程详情", "/channels/118/schedules/133", """{"id":"133"}"""),
        ("获取帖子列表", "/channels/118/threads", """{"threads":[],"is_finish":1}"""),
        ("获取帖子详情", "/channels/118/threads/135", """{"thread":{"thread_info":{"thread_id":"135"}}}"""),
    ];
    private static Case scenario;
    private static TaskCompletionSource<ManualResetEvent> atPrompt = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static TaskCompletionSource<bool> atCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static uint? expectedPersonalMask;
    private static GatewayFixture? transport;

    /// <summary>模拟同一个无参入口的启动和测试区结果；每次均保留示例自己的最终 WaitOne。</summary>
    private enum Case
    {
        /// <summary>保持默认开关，不发出业务查询，仍收发网关报文直到正常断开。</summary>
        QueriesDisabled,
        /// <summary>开启测试区后查询成功，收到四种会话文本和两个心跳后由对端正常断开。</summary>
        RemoteClose,
        /// <summary>模拟网关令牌接口拒绝请求。</summary>
        StartupFailure,
        /// <summary>入口未填写应用 ID，由客户端构造器拒绝，不发出请求。</summary>
        MissingCredential,
        /// <summary>详情查询收到 HTTP 403，仍接收群消息直到对端断开。</summary>
        BotInfoFailure,
        /// <summary>测试区为查询单独交换令牌时收到 HTTP 401，已打开的网关继续监听。</summary>
        QueryTokenFailure
    }

    /// <summary>只在缺凭据场景提供空 ID；其他场景也仅使用测试凭据。</summary>
    internal static string AppId => scenario == Case.MissingCredential ? "" : GatewayFixture.AppId;

    /// <summary>用一项缺失的资源参数检验 SDK 在联网前拒绝该查询，但后续独立查询仍执行。</summary>
    internal static string UserOpenId => scenario == Case.BotInfoFailure ? "" : "105";

    /// <summary>在真实客户端构造前登记本场景的内存传输，即便凭据无效、构造器抛错也能核实调用次数。</summary>
    /// <returns>给本次示例构造使用的假传输。</returns>
    internal static GatewayFixture CreateTransport() => transport = new GatewayFixture();

    /// <summary>将每次换令牌的校验接入现有内存传输；不打开真实 HTTP 连接。</summary>
    /// <param name="gateway">当前场景的假 HTTP 与网关传输。</param>
    /// <returns>归示例验收入口释放的客户端。</returns>
    internal static HttpClient CreateHttpClient(GatewayFixture gateway) => new(new TokenExchangeHandler(gateway));

    /// <summary>检查每次请求的客户端凭据，并为每次成功的令牌交换生成不同的合成令牌。</summary>
    /// <param name="gateway">记录请求及返回本地响应的假传输。</param>
    private sealed class TokenExchangeHandler(GatewayFixture gateway) : DelegatingHandler(gateway)
    {
        /// <summary>模拟独立令牌交换（含指定次数的 401），由原传输记录实际 POST 与 GET 顺序。</summary>
        /// <param name="request">示例通过 SDK 构造的请求。</param>
        /// <param name="cancellationToken">原请求的取消信号。</param>
        /// <returns>假平台对本次请求的响应。</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri?.AbsoluteUri == GatewayFixture.TokenUrl)
            {
                ++exchanges;
                var expected = new JsonObject { ["appId"] = GatewayFixture.AppId, ["clientSecret"] = GatewayFixture.Secret };
                try
                {
                    credentialsMatched &= request.Method == HttpMethod.Post && request.Headers.Authorization == null &&
                        request.Content != null && JsonNode.DeepEquals(expected,
                            JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken)));
                }
                catch (JsonException) { credentialsMatched = false; }

                // 本场景 Q03 和 Q21 的令牌请求返回 401；下一次独立查询立即恢复。
                bool denied = scenario == Case.StartupFailure || (scenario == Case.QueryTokenFailure && exchanges is 2 or 20);
                gateway.TokenStatus = denied ? HttpStatusCode.Unauthorized : HttpStatusCode.OK;
                string token = exchanges == 1 ? GatewayFixture.Token : QueryToken + exchanges;
                gateway.TokenResponse = JsonSerializer.Serialize(new { access_token = token, expires_in = 120 });
            }
            return await base.SendAsync(request, cancellationToken);
        }
    }

    /// <summary>真实入口跳过或执行完测试区并开始等待 Completion，才允许假网关投递报文；不替示例等待。</summary>
    internal static void AtCompletion() => atCompletion.SetResult(true);

    /// <summary>在调用原始 WaitOne 前发布句柄。此处不设置句柄，不替示例等待。</summary>
    /// <param name="exit">示例自己创建的未设置事件。</param>
    internal static void AtExitPrompt(ManualResetEvent exit) => atPrompt.SetResult(exit);

    /// <summary>模拟<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">分片发现</see>与<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">网关协议</see>。成功时投递 ACK、反例、<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_message_create.html">单聊</see>、<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/event.html">子频道 @ 和频道私信</see>以及分片的<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 文本</see>后关闭，启动失败时拒绝令牌请求。</summary>
    /// <param name="bot">示例构造并负责释放的客户端，保留其真实的接入点选择。</param>
    /// <param name="gateway">只在内存中工作的假网关。</param>
    /// <param name="expectedMask">从该示例自己的个人订阅清单计算的期望掩码。</param>
    internal static void Prepare(BotClient bot, GatewayFixture gateway, uint expectedMask)
    {
        expectedPersonalMask = expectedMask;
        if (scenario == Case.StartupFailure) return;

        // 未使用的头像字段特意包含测试秘密，向控制台输出整条响应时验收必须失败。
        gateway.BotInfoResponse = JsonSerializer.Serialize(new
        {
            id = "bot-offline", username = "离线机器人", bot = true,
            avatar = $"https://example.invalid/avatar?key={GatewayFixture.Secret}"
        });
        if (scenario == Case.BotInfoFailure) gateway.BotInfoStatus = HttpStatusCode.Forbidden;
        gateway.HandleQuery = request =>
        {
            var uri = request.RequestUri!;
            if (uri.GetLeftPart(UriPartial.Authority) != "https://api.bot.qq.com" ||
                request.Method != HttpMethod.Get || request.Headers.Authorization?.ToString() != $"QQBot {QueryToken}{exchanges}")
                throw new InvalidOperationException("每项查询应使用刚换取的本次令牌。");
            var item = Queries.Single(x => x.Path == uri.PathAndQuery);
            var denied = scenario == Case.BotInfoFailure && item.Name == "获取子频道在线成员数";
            return new HttpResponseMessage(denied ? HttpStatusCode.Forbidden : HttpStatusCode.OK)
            {
                Content = new StringContent(denied ? GatewayFixture.Secret : item.Body, Encoding.UTF8, "application/json")
            };
        };

        gateway.GatewayResponse = JsonSerializer.Serialize(new
        {
            url = GatewayFixture.GatewayUrl,
            shards = 3,
            session_start_limit = new { total = 1000, remaining = 999, reset_after = 14400000, max_concurrency = 1 }
        });
        foreach (var frame in new[] { Hello, InvalidReady, Ready, RepeatedReady, Ack, UnknownEvent, AttachmentOnly, C2C, ChannelAt, Direct })
            gateway.Socket.EnqueueText(Encoding.UTF8.GetBytes(frame), true);
        var bytes = Encoding.UTF8.GetBytes(GroupAt);
        var split = Array.FindIndex(bytes, b => b >= 0x80) + 1; // 在“查”的 UTF-8 字节中间切开。
        gateway.Socket.EnqueueText(bytes[..split], false);
        gateway.Socket.EnqueueText(bytes[split..], true);
        foreach (var item in BusinessEvents)
            gateway.Socket.EnqueueText(Encoding.UTF8.GetBytes(item.Raw), true);
        gateway.Socket.EnqueueClose();
        var first = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        gateway.Socket.BeforeRead = (n, ct) => n switch
        {
            1 => atCompletion.Task.WaitAsync(Limit, ct),
            5 => first.Task.WaitAsync(Limit, ct),  // 收到首个心跳后才发 ACK。
            6 => second.Task.WaitAsync(Limit, ct), // 周期心跳仍应携带首次有效 READY 的序号。
            _ => Task.CompletedTask
        };
        bot.Events.RawMessageSent += (_, e) =>
        {
            using var json = JsonDocument.Parse(e.Text);
            if (json.RootElement.GetProperty("op").GetInt32() == 1 && !first.TrySetResult(true))
                second.TrySetResult(true);
        };
    }

    /// <summary>验证默认入口及打开测试区的副本均能监听网关，同时核对启动与查询失败分支，不发送 Ctrl+C。</summary>
    /// <param name="args">验收脚本选定的示例名，All 表示两个入口。</param>
    /// <returns>全部场景通过时正常完成；超时或不符使验收进程失败。</returns>
    private static async Task Main(string[] args)
    {
        (string name, Func<Task<int>> runDefault, Func<Task<int>> runQueries)[] demos =
            [("EventDemo", EventDemo.Program.Main, EventDemoQueriesEnabled.Program.Main),
             ("ObservableDemo", ObservableDemo.Program.Main, ObservableDemoQueriesEnabled.Program.Main)];
        var selected = args.Single();
        foreach (var (name, runDefault, runQueries) in demos.Where(d => selected.Equals("All", StringComparison.OrdinalIgnoreCase) ||
                     d.name.Equals(selected, StringComparison.OrdinalIgnoreCase)))
        foreach (var item in Enum.GetValues<Case>())
        {
            scenario = item;
            bool testQueries = item is Case.RemoteClose or Case.BotInfoFailure or Case.QueryTokenFailure;
            await VerifyAsync($"{name} / {item}", testQueries ? runQueries : runDefault);
        }
    }

    /// <summary>确认示例到达未设置的真实句柄，仍未返回；由测试 Set 放行后检查退出码及输出。</summary>
    /// <param name="name">供报告使用的示例名和场景。</param>
    /// <param name="run">除了凭据、传输与等待点通知外未经改写的示例入口。</param>
    /// <returns>本场景的驻留状态和输出核对完毕时完成。</returns>
    private static async Task VerifyAsync(string name, Func<Task<int>> run)
    {
        exchanges = 0;
        credentialsMatched = true;
        expectedPersonalMask = null;
        transport = null;
        atPrompt = new(TaskCreationOptions.RunContinuationsAsynchronously);
        atCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        // 文本只保留毫秒，允许起始时刻的小数毫秒被截去。
        var earliest = DateTime.Now.AddMilliseconds(-1);
        int code;
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            var running = Task.Run(run); // 缺凭据分支可能在 Main 首次异步让出前已经进入同步 WaitOne。
            var exit = await atPrompt.Task.WaitAsync(Limit);
            try
            {
                if (running.IsCompleted || exit.WaitOne(0))
                    throw new InvalidOperationException(name + "：入口未在未设置的事件上驻留。");
            }
            finally { exit.Set(); } // 仅验收端放行；正式示例中没有此操作。
            code = await running.WaitAsync(Limit);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }

        if (!credentialsMatched)
            throw new InvalidOperationException(name + "：换取令牌没有使用所属客户端的应用凭据。");
        var stdout = output.ToString();
        var stderr = error.ToString();
        if (new[] { stdout, stderr }.Any(s => s.Contains(GatewayFixture.Secret) || s.Contains(GatewayFixture.Token) || s.Contains(QueryToken)))
            throw new InvalidOperationException(name + "：控制台暴露假凭据；已隐藏输出。");
        var latest = DateTime.Now;
        var lines = ReadTimestampedLines(stdout, earliest, latest);
        var errors = ReadTimestampedLines(stderr, earliest, latest);
        if (scenario is Case.QueriesDisabled or Case.RemoteClose or Case.BotInfoFailure or Case.QueryTokenFailure)
        {
            string[] expectedErrors = scenario switch
            {
                Case.BotInfoFailure => ["获取机器人详情失败（HTTP 403）。", "[查询] 获取用户基本信息：请填写有效的查询参数。",
                    "[查询] 获取子频道在线成员数：失败。"],
                Case.QueryTokenFailure => ["令牌交换失败（HTTP 401）。", "[查询] 获取子频道在线成员数：失败。"],
                _ => []
            };
            if (code != 0 || !errors.SequenceEqual(expectedErrors) || !atCompletion.Task.IsCompletedSuccessfully)
                throw new InvalidOperationException(name + "：查询结果不符，或没有继续监听直至正常断开。");
            int details = Array.IndexOf(lines, BotInfoLine);
            if (scenario == Case.RemoteClose && (details <= Array.IndexOf(lines, "WebSocket 已连接（握手成功）。") ||
                details >= Array.IndexOf(lines, GroupLine)))
                throw new InvalidOperationException(name + "：应在握手提示后显示本次详情，随后仍能收到群消息。");
            // 逐项核对全部新增查询的实际输出，不把漏调或拒绝冒充成功。
            var successNames = Queries.Where(x => scenario switch
            {
                Case.QueriesDisabled => false,
                Case.BotInfoFailure => x.Name != "获取用户基本信息" && x.Name != "获取子频道在线成员数",
                Case.QueryTokenFailure => x.Name != "获取子频道在线成员数",
                _ => true
            }).Select(x => x.Name);
            var successes = successNames.Select(x => $"[查询] {x}：成功。").ToArray();
            if (!lines.Where(x => x.StartsWith("[查询] ", StringComparison.Ordinal)).SequenceEqual(successes) ||
                (successes.Length > 0 && (Array.IndexOf(lines, successes[0]) <= Array.IndexOf(lines, "WebSocket 已连接（握手成功）。") ||
                    Array.IndexOf(lines, successes[successes.Length - 1]) >= Array.IndexOf(lines, GroupLine))))
                throw new InvalidOperationException(name + "：测试区应按序报告每项结果，在原连接监听前完成。");
            VerifySession(lines, successes.Length);
            VerifyDiscovery();
            Console.WriteLine(scenario == Case.QueriesDisabled
                ? $"{name}：默认跳过测试区，首次有效 READY 提示一次，四种会话文本和 18 种业务事件各输出一次，正常断开。"
                : $"{name}：握手后执行一次测试区，首次有效 READY 提示一次，四种会话文本和 18 种业务事件各输出一次，正常断开。");
        }
        else
        {
            string expectedError = scenario switch
            {
                Case.StartupFailure => "令牌交换失败（HTTP 401）。",
                Case.MissingCredential => "操作失败，请检查应用配置。",
                _ => throw new InvalidOperationException("未定义的失败场景。")
            };
            if (code != 1 || atCompletion.Task.IsCompleted || !lines.SequenceEqual(new[] { "按 Ctrl+C 退出控制台。" }) ||
                !errors.SequenceEqual(new[] { expectedError }))
                throw new InvalidOperationException(name + "：未进入期望的错误分支或输出不符。");
            if (scenario == Case.StartupFailure)
            {
                if (transport is null || !transport.Calls.SequenceEqual(new[] { $"POST {GatewayFixture.TokenUrl}" }))
                    throw new InvalidOperationException(name + "：令牌请求被拒后应停止，不再发起请求或连接。");
            }
            else
            {
                if (transport is null || expectedPersonalMask is not null)
                    throw new InvalidOperationException(name + "：应由真实构造器拒绝空凭据。");
                if (transport.Calls.Count != 0)
                    throw new InvalidOperationException(name + "：本地拒绝时不应尝试 HTTP 或 WebSocket。");
                Console.WriteLine($"{name}：HTTP 请求和 WebSocket 连接均为 0 次。");
            }
        }
        Console.WriteLine($"{name}：已到达未设置的等待句柄，验收放行后返回 {code}。");
    }

    /// <summary>核对实际请求、唯一的握手及写入的 Identify；检查 33 项独立查询按各自的凭据交换结果决定是否发送 GET，均不随收到的报文重复。</summary>
    private static void VerifyDiscovery()
    {
        var fake = transport ?? throw new InvalidOperationException("示例未使用模拟传输。");
        var calls = fake.Calls;
        var expectedCalls = new List<string>
        {
            $"POST {GatewayFixture.TokenUrl}", $"GET {GatewayFixture.ShardedDiscoveryUrl}",
            $"CONNECT {GatewayFixture.GatewayUrl}"
        };
        for (int q = 3; scenario != Case.QueriesDisabled && q <= 35; q++)
        {
            if (scenario == Case.BotInfoFailure && q == 5) continue; // 仅这一项缺 ID，本地拒绝，无 POST、无 GET。
            expectedCalls.Add($"POST {GatewayFixture.TokenUrl}");
            if (scenario == Case.QueryTokenFailure && q is 3 or 21) continue; // 换令牌被拒只跳过当前 GET。
            expectedCalls.Add(q == 3 ? $"GET {GatewayFixture.BotInfoUrl}" : "GET https://api.bot.qq.com" + Queries[q - 4].Path);
        }
        if (!calls.SequenceEqual(expectedCalls) || fake.Socket.SentFrames.Count != 3 ||
            fake.GatewayAuthorization != $"QQBot {GatewayFixture.Token}" || fake.BotInfoHasBody ||
            fake.BotInfoAuthorization != (scenario is Case.QueriesDisabled or Case.QueryTokenFailure ? null : $"QQBot {QueryToken}2"))
            throw new InvalidOperationException("启动、测试区的查询顺序、请求数或令牌不符，或网关重复握手/发送。");

        using var identify = JsonDocument.Parse(fake.Socket.SentFrames[0].Text);
        var shard = identify.RootElement.GetProperty("d").GetProperty("shard");
        if (identify.RootElement.GetProperty("op").GetInt32() != 2 ||
            !shard.EnumerateArray().Select(x => x.GetInt32()).SequenceEqual(new[] { 0, 1 }))
            throw new InvalidOperationException("模拟网关未收到分片为 [0,1] 的 Identify。");
        var path = new Uri(calls[1]["GET ".Length..]).AbsolutePath;
        int businessGets = calls.Count(x => x.StartsWith("GET ", StringComparison.Ordinal)) - 1; // 不含网关发现。
        Console.WriteLine($"网关验收：GET {path}；1 条 WebSocket 连接；Identify shard={shard.GetRawText()}；含启动共 {exchanges} 次换令牌，{businessGets} 次业务 GET。");
    }

    /// <summary>逐行核对固定格式的本机时间，只剥离前缀，不修剪正文或跳过空行。</summary>
    /// <param name="text">本场景捕获的整个标准输出或标准错误。</param>
    /// <param name="earliest">允许的最早本地时刻，计入毫秒精度。</param>
    /// <param name="latest">场景结束后的本地时刻。</param>
    /// <returns>按原顺序排列、不含时间前缀的各行正文。</returns>
    private static string[] ReadTimestampedLines(string text, DateTime earliest, DateTime latest)
    {
        const string format = "yyyy-MM-dd HH:mm:ss.fff";
        int prefixLength = format.Length + 3; // 左方括号、右方括号和一个空格。
        using var reader = new StringReader(text);
        var lines = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length < prefixLength || line[0] != '[' || line[prefixLength - 2] != ']' ||
                line[prefixLength - 1] != ' ' || !DateTime.TryParseExact(line.AsSpan(1, format.Length), format,
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp) ||
                timestamp < earliest || timestamp > latest)
                throw new InvalidOperationException("示例输出行缺少有效的本机毫秒时间前缀；已隐藏原文。");
            lines.Add(line[prefixLength..]);
        }
        return lines.ToArray();
    }

    /// <summary>检查握手、原文、首次有效 READY、脱敏发送、心跳及断开；四种会话和十八项业务事件各展示一次必要字段，未知事件和仅附件的群 @ 仅输出原文。</summary>
    /// <param name="lines">同一示例产生的所有非空标准输出行。</param>
    /// <param name="successes">本次真实执行并报告成功的独立查询数，不含机器人详情。</param>
    private static void VerifySession(string[] lines, int successes)
    {
        var received = lines.Where(x => x.StartsWith("[接收] ")).Select(x => x[5..]);
        var sent = lines.Where(x => x.StartsWith("[发送] ")).Select(x => x[5..]).ToArray();
        string[] expectedRaw = [Hello, InvalidReady, Ready, RepeatedReady, Ack, UnknownEvent, AttachmentOnly, C2C, ChannelAt, Direct, GroupAt, .. BusinessEvents.Select(item => item.Raw)];
        int readyLine = Array.IndexOf(lines, ReadyLine);
        if (lines.Count(x => x == ReadyLine) != 1 || readyLine <= Array.IndexOf(lines, "[接收] " + Ready) ||
            readyLine >= Array.IndexOf(lines, "[接收] " + RepeatedReady))
            throw new InvalidOperationException("只有首次有效 READY 原文之后才应提示鉴权成功；无效和重复 READY 仅输出原文。");
        (string Raw, string Label, string Line)[] messages =
        [
            (C2C, "[单聊]", "[单聊] 用户=c2c-user 消息=c2c-message： 单聊文本 "),
            (ChannelAt, "[子频道@]", "[子频道@] 子频道=text-channel 作者=channel-author 消息=channel-message： 子频道文本 "),
            (Direct, "[频道私信]", "[频道私信] 会话=direct-session 作者=direct-author 消息=direct-message： 频道私信文本 "),
            (GroupAt, "[群@]", GroupLine),
            .. BusinessEvents
        ];
        foreach (var (raw, label, line) in messages)
        {
            int rawIndex = Array.IndexOf(lines, "[接收] " + raw);
            if (rawIndex < 0 || Array.IndexOf(lines, line) <= rawIndex ||
                lines.Count(x => x.StartsWith(label, StringComparison.Ordinal)) != 1)
                throw new InvalidOperationException($"{label} 原文之后应恰有一条必要字段完全匹配的业务日志。");
        }
        int detailCount = scenario == Case.RemoteClose ? 1 : 0;
        // 除预期原文、业务行和查询结果外，只有握手、READY、断开、退出四条提示和三个成功发送的网关帧。
        if (lines.Count(x => x == BotInfoLine) != detailCount || lines.Length != expectedRaw.Length + messages.Length + 7 + detailCount + successes ||
            lines.Count(x => x == "按 Ctrl+C 退出控制台。") != 1 ||
            lines.Count(x => x == "WebSocket 已连接（握手成功）。") != 1 ||
            lines.Count(x => x == "连接已断开（关闭码：1000）。") != 1 ||
            !received.SequenceEqual(expectedRaw) || sent.Length != 3)
            throw new InvalidOperationException("握手提示、收发方向、次数或断开提示不正确。");
        using var identify = JsonDocument.Parse(sent[0]);
        var d = identify.RootElement.GetProperty("d");
        uint intents = d.GetProperty("intents").GetUInt32();
        if (identify.RootElement.GetProperty("op").GetInt32() != 2 ||
            d.GetProperty("token").GetString() != "QQBot [REDACTED]" || intents != expectedPersonalMask ||
            (intents & Intent.GROUP_AND_C2C_EVENT.Mask) == 0 ||
            !d.GetProperty("shard").EnumerateArray().Select(x => x.GetInt32()).SequenceEqual(new[] { 0, 1 }))
            throw new InvalidOperationException("Identify 的脱敏字段、订阅掩码或分片不正确。");
        for (int index = 1; index < sent.Length; index++)
        {
            using var heartbeat = JsonDocument.Parse(sent[index]);
            var sequence = heartbeat.RootElement.GetProperty("d");
            if (heartbeat.RootElement.GetProperty("op").GetInt32() != 1 ||
                (index == 1 ? sequence.ValueKind != JsonValueKind.Null :
                    sequence.ValueKind != JsonValueKind.Number || !sequence.TryGetInt64(out long s) || s != 1))
                throw new InvalidOperationException("首个或后续心跳输出不正确。");
        }
    }
}
