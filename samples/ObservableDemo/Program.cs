using static System.FormattableString;
using QQBot.Official.Net;
using QQBot.Official.Net.Models.Events;

namespace ObservableDemo;

/// <summary>用可观察序列在控制台显示网关收发原文、群 @ 文本及断开通知。</summary>
internal static class Program
{
    /// <summary>订阅网关通知，握手后按顺序查询机器人及已配置的资源，再等待连接结束。</summary>
    /// <returns>控制台放行后，正常断开返回 0，配置或连接失败返回 1。单项查询被拒绝不影响监听。</returns>
    /// <remarks>SDK <see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取令牌</see>后，
    /// 查询<see href="https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html">分片接入点</see>并建立一条连接。
    /// 握手不等于鉴权成功；<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html">READY</see> 才表示鉴权成功。
    /// 订阅获准后可接收<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html">群 @ 机器人消息</see>。
    /// 测试区通过 HTTP <see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">获取机器人详情</see>；各查询省略 token，由当前客户端按需换取，不另建连接。
    /// </remarks>
    private static async Task<int> Main()
    {
        // 凭据只在本机填写，不要提交或分发。
        string appId = "xxx";
        string clientSecret = "xxx";

        // 两份清单独立配置；本例使用个人版订阅。
        List<Intent> personalIntents =
            [Intent.GUILDS, Intent.GUILD_MEMBERS, Intent.PUBLIC_GUILD_MESSAGES, Intent.GROUP_AND_C2C_EVENT];
        List<Intent> enterpriseIntents =
            [Intent.GUILDS, Intent.GUILD_MEMBERS, Intent.PUBLIC_GUILD_MESSAGES, Intent.GROUP_AND_C2C_EVENT];

        using var exit = new ManualResetEvent(false);
        Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] 按 Ctrl+C 退出控制台。"));

        try
        {
            // await using var client = new BotClient(appId, clientSecret);
            await using var client = new BotClient(appId, clientSecret, useShardedEndpoint: true); // GET /gateway/bot

            // 先订阅，再启动，避免错过首条网关报文。
            client.RawMessageReceived.Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [接收] {message.Text}")));

            client.MessageReceived.OfType<ReadyEventArgs>().Subscribe(_ =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] 网关鉴权成功（READY）。")));

            client.MessageReceived.OfType<GroupAtMessageEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [群@] 群={message.GroupOpenId} 成员={message.MemberOpenId} 消息={message.Id}：{message.Content}")));

            // 群全量消息与群 @ 是两种事件；收到全量消息还需平台授权。
            client.MessageReceived.OfType<GroupMessageEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [群全量消息] 群={message.Data?.GroupOpenId} 成员={message.Data?.Author?.MemberOpenId} 消息={message.Data?.Id}：{message.Data?.Content}")));

            client.MessageReceived.OfType<FriendAddEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [用户添加机器人] 用户={message.Data?.OpenId}")));

            client.MessageReceived.OfType<FriendDelEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [用户删除机器人] 用户={message.Data?.OpenId}")));

            client.MessageReceived.OfType<C2CMsgReceiveEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [用户开启主动消息] 用户={message.Data?.OpenId}")));

            client.MessageReceived.OfType<C2CMsgRejectEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [用户关闭主动消息] 用户={message.Data?.OpenId}")));

            client.MessageReceived.OfType<GroupAddRobotEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [机器人进群] 群={message.Data?.GroupOpenId} 操作者={message.Data?.OpMemberOpenId}")));

            client.MessageReceived.OfType<GroupDelRobotEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [机器人退群] 群={message.Data?.GroupOpenId} 操作者={message.Data?.OpMemberOpenId}")));

            client.MessageReceived.OfType<GroupMsgReceiveEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [群开启主动消息] 群={message.Data?.GroupOpenId} 操作者={message.Data?.OpMemberOpenId}")));

            client.MessageReceived.OfType<GroupMsgRejectEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [群关闭主动消息] 群={message.Data?.GroupOpenId} 操作者={message.Data?.OpMemberOpenId}")));

            // 以下三个群成员事件需按应用实际权限另选 Intent.GROUP_MEMBER_EVENT；本例不自动扩订。
            client.MessageReceived.OfType<GroupMemberAddEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [群成员加入] 群={message.Data?.GroupOpenId} 成员={message.Data?.MemberOpenId}")));

            client.MessageReceived.OfType<GroupMemberRemoveEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [群成员退出] 群={message.Data?.GroupOpenId} 成员={message.Data?.MemberOpenId}")));

            client.MessageReceived.OfType<GroupJoinRequestEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [入群申请] 群={message.Data?.GroupOpenId} 成员={message.Data?.MemberOpenId} 申请={message.Data?.JoinRequestId}")));

            client.MessageReceived.OfType<GuildCreateEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [机器人加入频道] 频道={message.Data?.Id} 名称={message.Data?.Name}")));

            client.MessageReceived.OfType<GuildUpdateEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [频道资料更新] 频道={message.Data?.Id} 名称={message.Data?.Name}")));

            client.MessageReceived.OfType<GuildDeleteEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [机器人退出频道] 频道={message.Data?.Id} 名称={message.Data?.Name}")));

            client.MessageReceived.OfType<ChannelCreateEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [子频道创建] 频道={message.Data?.GuildId} 子频道={message.Data?.Id} 名称={message.Data?.Name}")));

            client.MessageReceived.OfType<ChannelUpdateEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [子频道更新] 频道={message.Data?.GuildId} 子频道={message.Data?.Id} 名称={message.Data?.Name}")));

            client.MessageReceived.OfType<ChannelDeleteEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [子频道删除] 频道={message.Data?.GuildId} 子频道={message.Data?.Id} 名称={message.Data?.Name}")));

            client.MessageReceived.OfType<C2CMessageEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [单聊] 用户={message.UserOpenId} 消息={message.Id}：{message.Content}")));

            client.MessageReceived.OfType<ChannelAtMessageEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [子频道@] 子频道={message.ChannelId} 作者={message.AuthorId} 消息={message.Id}：{message.Content}")));

            client.MessageReceived.OfType<DirectMessageEventArgs>().Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [频道私信] 会话={message.GuildId} 作者={message.AuthorId} 消息={message.Id}：{message.Content}")));

            client.RawMessageSent.Subscribe(message =>
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [发送] {message.Text}")));

            client.DisconnectionHappened.Subscribe(connection =>
            {
                string text = connection.CloseStatus is { } status
                    ? $"连接已断开（关闭码：{(int)status}）。"
                    : connection.ReceivedCloseFrame ? "连接已断开（关闭帧未提供关闭码）。" : "连接已结束（未收到关闭帧）。";
                Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {text}"));
            });

            await client.StartBot(personalIntents);
            Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] WebSocket 已连接（握手成功）。"));
            bool exectest = false;
            if (exectest)
            {
                #region 测试区
                #region 获取机器人详情（GetBotInfoAsync）
                try
                {
                    var bot = await client.Api.GetBotInfoAsync();
                    Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [机器人详情] ID={bot.Id} 名称={bot.Username}"));
                }
                catch (Exception ex) when (ex is BotAuthenticationException or BotApiException)
                {
                    // 查询失败也继续监听已经建立的网关连接。
                    Console.Error.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {ex.Message}"));
                }
                #endregion

                // 需要资源 ID 时，在对应调用的空字符串中填写。
                #region 获取机器人频道列表（GetBotGuildsAsync）
                await ShowQueryAsync("获取机器人频道列表", () => client.Api.GetBotGuildsAsync());
                #endregion

                #region 获取用户基本信息（GetUserInfoAsync）
                await ShowQueryAsync("获取用户基本信息", () => client.Api.GetUserInfoAsync(user_openid: ""));
                #endregion

                #region 查询有效图片（GetMediaImagesAsync）
                await ShowQueryAsync("查询有效图片", () => client.Api.GetMediaImagesAsync());
                #endregion

                #region 查询全局自定义菜单（GetGlobalMenuAsync）
                await ShowQueryAsync("查询全局自定义菜单", () => client.Api.GetGlobalMenuAsync());
                #endregion

                #region 查询指令面板列表（GetCommandPanelsAsync）
                await ShowQueryAsync("查询指令面板列表", () => client.Api.GetCommandPanelsAsync(scope: "group"));
                #endregion

                #region 查询指令面板详情（GetCommandPanelAsync）
                await ShowQueryAsync("查询指令面板详情", () => client.Api.GetCommandPanelAsync(panel_id: ""));
                #endregion

                #region 获取群基本信息（GetGroupInfoAsync）
                await ShowQueryAsync("获取群基本信息", () => client.Api.GetGroupInfoAsync(group_openid: ""));
                #endregion

                #region 获取机器人群内状态（GetGroupBotStateAsync）
                await ShowQueryAsync("获取机器人群内状态", () => client.Api.GetGroupBotStateAsync(group_openid: ""));
                #endregion

                #region 获取群成员列表（GetGroupMembersAsync）
                await ShowQueryAsync("获取群成员列表", () => client.Api.GetGroupMembersAsync(group_openid: ""));
                #endregion

                #region 获取群成员信息（GetGroupMemberAsync）
                await ShowQueryAsync("获取群成员信息", () => client.Api.GetGroupMemberAsync(group_openid: "", member_openid: ""));
                #endregion

                #region 入群申请列表拉取（GetGroupJoinRequestsAsync）
                await ShowQueryAsync("入群申请列表拉取", () => client.Api.GetGroupJoinRequestsAsync(group_openid: ""));
                #endregion

                #region 查询入群自动审批策略列表（GetGroupJoinApprovalStrategiesAsync）
                await ShowQueryAsync("查询入群自动审批策略列表", () => client.Api.GetGroupJoinApprovalStrategiesAsync());
                #endregion

                #region 群黑名单查询（GetGroupMemberBlacklistAsync）
                await ShowQueryAsync("群黑名单查询", () => client.Api.GetGroupMemberBlacklistAsync(group_openid: ""));
                #endregion

                #region 查询群禁言状态（GetGroupRestrictChatSettingAsync）
                await ShowQueryAsync("查询群禁言状态", () => client.Api.GetGroupRestrictChatSettingAsync(group_openid: ""));
                #endregion

                #region 获取子频道详情（GetChannelAsync）
                await ShowQueryAsync("获取子频道详情", () => client.Api.GetChannelAsync(channel_id: ""));
                #endregion

                #region 获取频道详情（GetGuildAsync）
                await ShowQueryAsync("获取频道详情", () => client.Api.GetGuildAsync(guild_id: ""));
                #endregion

                #region 获取子频道列表（GetGuildChannelsAsync）
                await ShowQueryAsync("获取子频道列表", () => client.Api.GetGuildChannelsAsync(guild_id: ""));
                #endregion

                #region 获取子频道在线成员数（GetChannelOnlineMemberCountAsync）
                await ShowQueryAsync("获取子频道在线成员数", () => client.Api.GetChannelOnlineMemberCountAsync(channel_id: ""));
                #endregion

                #region 获取频道成员列表（GetGuildMembersAsync）
                await ShowQueryAsync("获取频道成员列表", () => client.Api.GetGuildMembersAsync(guild_id: ""));
                #endregion

                #region 获取频道成员详情（GetGuildMemberAsync）
                await ShowQueryAsync("获取频道成员详情", () => client.Api.GetGuildMemberAsync(guild_id: "", user_id: ""));
                #endregion

                #region 获取频道身份组成员列表（GetGuildRoleMembersAsync）
                await ShowQueryAsync("获取频道身份组成员列表", () => client.Api.GetGuildRoleMembersAsync(guild_id: "", role_id: ""));
                #endregion

                #region 获取频道身份组列表（GetGuildRolesAsync）
                await ShowQueryAsync("获取频道身份组列表", () => client.Api.GetGuildRolesAsync(guild_id: ""));
                #endregion

                #region 获取子频道用户权限（GetChannelMemberPermissionsAsync）
                await ShowQueryAsync("获取子频道用户权限", () => client.Api.GetChannelMemberPermissionsAsync(channel_id: "", user_id: ""));
                #endregion

                #region 获取子频道身份组权限（GetChannelRolePermissionsAsync）
                await ShowQueryAsync("获取子频道身份组权限", () => client.Api.GetChannelRolePermissionsAsync(channel_id: "", role_id: ""));
                #endregion

                #region 获取机器人在频道可用权限列表（GetGuildApiPermissionsAsync）
                await ShowQueryAsync("获取机器人在频道可用权限列表", () => client.Api.GetGuildApiPermissionsAsync(guild_id: ""));
                #endregion

                #region 获取频道消息频率的设置详情（GetGuildMessageSettingAsync）
                await ShowQueryAsync("获取频道消息频率的设置详情", () => client.Api.GetGuildMessageSettingAsync(guild_id: ""));
                #endregion

                #region 获取消息表情表态的用户列表（GetMessageReactionUsersAsync）
                await ShowQueryAsync("获取消息表情表态的用户列表", () => client.Api.GetMessageReactionUsersAsync(channel_id: "", message_id: "", type: 1, id: ""));
                #endregion

                #region 获取精华消息（GetPinnedMessagesAsync）
                await ShowQueryAsync("获取精华消息", () => client.Api.GetPinnedMessagesAsync(channel_id: ""));
                #endregion

                #region 获取频道日程列表（GetSchedulesAsync）
                await ShowQueryAsync("获取频道日程列表", () => client.Api.GetSchedulesAsync(channel_id: ""));
                #endregion

                #region 获取日程详情（GetScheduleAsync）
                await ShowQueryAsync("获取日程详情", () => client.Api.GetScheduleAsync(channel_id: "", schedule_id: ""));
                #endregion

                #region 获取帖子列表（GetThreadsAsync）
                await ShowQueryAsync("获取帖子列表", () => client.Api.GetThreadsAsync(channel_id: ""));
                #endregion

                #region 获取帖子详情（GetThreadAsync）
                await ShowQueryAsync("获取帖子详情", () => client.Api.GetThreadAsync(channel_id: "", thread_id: ""));
                #endregion
                #endregion
            }


            await client.Completion;

            return 0;
        }
        catch (Exception ex)
        {
            // 只展示 SDK 已脱敏的消息，不直接输出未知异常。
            string message = ex is BotAuthenticationException or BotGatewayException
                ? ex.Message : "操作失败，请检查应用配置。";
            Console.Error.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}"));
            return 1;
        }
        finally
        {
            exit.WaitOne();
        }
    }

    /// <summary>逐项执行测试查询并报告是否成功。参数未填写或查询失败时仍继续下一项，不打印响应或敏感标识。</summary>
    /// <param name="name">要在控制台显示的功能名称。</param>
    /// <param name="query">调用这一项 SDK 查询的委托；返回的业务数据不在此示例中公开。</param>
    /// <returns>本项的成功或失败已经报告后完成。</returns>
    private static async Task ShowQueryAsync(string name, Func<Task> query)
    {
        try
        {
            await query();
            Console.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [查询] {name}：成功。"));
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [查询] {name}：请填写有效的查询参数。"));
        }
        catch (Exception)
        {
            Console.Error.WriteLine(Invariant($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [查询] {name}：失败。"));
        }
    }
}
