using System.Net;
using System.Text.Json;
using QQBot.Official.Net.Api;
using QQBot.Official.Net.Models.Queries;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>使用独立的官方方法、路由及合成响应验证 P1 的 32 个查询。只连接内存 HTTP 替身，无真实凭据。</summary>
public sealed class ReadOnlyQueryTests
{
    private const string Host = "https://api.bot.qq.com";
    private const string TokenUrl = "https://api.bot.qq.com/app/getAppAccessToken";
    private const string Token = "offline-provided-token";
    private const string Secret = "offline-never-display-secret";
    private const string Exchange = """{"access_token":"offline-exchanged-token","expires_in":3600}""";

    /// <summary>未配置菜单不是失败，但不能把缺字段、错型或平台错误解释成空菜单。</summary>
    [Fact]
    public void ExplicitlyUnsetMenuIsDistinctFromMissingOrRejectedMenu()
    {
        var menu = new GlobalMenuResponse { realJsonstring = """{"menu":null}""" };
        Assert.True(menu.IsSuccess);
        Assert.Null(menu.Menu);
        foreach (string json in new[] { "{}", """{"menu":false}""", """{"menu":null,"code":403}""" })
        {
            menu.realJsonstring = json;
            Assert.False(menu.IsSuccess);
        }
    }

    /// <summary>频道开关同时接收官网示例的布尔和模型表的布尔字符串；坏字段不污染同级属性。</summary>
    [Fact]
    public void MessageSettingAcceptsBooleanTextWithoutGuessingUnknownValues()
    {
        var settings = new GuildMessageSettingResponse { realJsonstring = """{"disable_create_dm":"false","disable_push_msg":"true"}""" };
        Assert.False(settings.DisableCreateDm);
        Assert.True(settings.DisablePushMsg);
        settings.realJsonstring = """{"disable_create_dm":"not-a-flag","disable_push_msg":true}""";
        Assert.Null(settings.DisableCreateDm);
        Assert.True(settings.DisablePushMsg);
    }

    /// <summary>Q04：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me_guilds.get.html">获取机器人频道列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetBotGuildsMatchesProtocol() =>
        CheckOneAsync(api => api.GetBotGuildsAsync(before: "90", after: "10", limit: 2, token: Token),
            api => api.GetBotGuildsAsync(before: "90", after: "10", limit: 2),
            (api, token) => api.GetBotGuilds(before: "90", after: "10", limit: 2, token: token),
            "/users/@me/guilds?before=90&after=10&limit=2", null,
            """[{"id":"42","name":"离线频道","owner":false,"member_count":2}]""", "guilds");

    /// <summary>Q05：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_info.get.html">获取用户基本信息</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetUserInfoMatchesProtocol() =>
        CheckOneAsync(api => api.GetUserInfoAsync(user_openid: "u-test", token: Token),
            api => api.GetUserInfoAsync(user_openid: "u-test"),
            (api, token) => api.GetUserInfo(user_openid: "u-test", token: token),
            "/v2/users/u-test/info", null,
            """{"username":"离线用户","allow_proactive_msg":false,"avatar":"https://example.invalid/avatar"}""");

    /// <summary>Q06：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#查询有效图片">查询有效图片</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetMediaImagesMatchesProtocol() =>
        CheckOneAsync(api => api.GetMediaImagesAsync(cursor: "page-2", token: Token),
            api => api.GetMediaImagesAsync(cursor: "page-2"),
            (api, token) => api.GetMediaImages(cursor: "page-2", token: token),
            "/v2/media-images?cursor=page-2", null,
            """{"images":[{"image_id":"img-test","url":"qqbot-media://image/v1/test","file_name":"test.png","created_at":120,"expires_at":140}],"next_cursor":"","total":1}""");

    /// <summary>Q07：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html">查询全局自定义菜单</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGlobalMenuMatchesProtocol() =>
        CheckOneAsync(api => api.GetGlobalMenuAsync(token: Token),
            api => api.GetGlobalMenuAsync(),
            (api, token) => api.GetGlobalMenu(token: token),
            "/v2/menu", null,
            """{"version":1,"menu":{"items":[{"name":"测试","type":"switch","switch":{"switch_id":"switch-test","default":false}}]}}""");

    /// <summary>Q08：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html">查询指令面板列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetCommandPanelsMatchesProtocol() =>
        CheckOneAsync(api => api.GetCommandPanelsAsync(scope: "group", cursor: "page-2", limit: 2, token: Token),
            api => api.GetCommandPanelsAsync(scope: "group", cursor: "page-2", limit: 2),
            (api, token) => api.GetCommandPanels(scope: "group", cursor: "page-2", limit: 2, token: token),
            "/v2/panels?scope=group&cursor=page-2&limit=2", null,
            """
            {
             "records": [
              {
               "panel_id": "p-test",
               "scope": "group",
               "target_type": "all",
               "panel": {
                "items": [
                 {
                  "type": "command",
                  "name": "查询",
                  "only_admin": false
                 }
                ]
               },
               "version": 1
              }
             ],
             "next_cursor": "",
             "is_end": true
            }
            """);

    /// <summary>Q09：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.get.html">查询指令面板详情</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetCommandPanelMatchesProtocol() =>
        CheckOneAsync(api => api.GetCommandPanelAsync(panel_id: "p-test", token: Token),
            api => api.GetCommandPanelAsync(panel_id: "p-test"),
            (api, token) => api.GetCommandPanel(panel_id: "p-test", token: token),
            "/v2/panels/p-test", null,
            """{"panel_id":"p-test","scope":"group","target_type":"specific","panel":{"items":[]},"group_openids":["g-test"]}""");

    /// <summary>Q10：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_info.get.html">获取群基本信息</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGroupInfoMatchesProtocol() =>
        CheckOneAsync(api => api.GetGroupInfoAsync(group_openid: "g-test", token: Token),
            api => api.GetGroupInfoAsync(group_openid: "g-test"),
            (api, token) => api.GetGroupInfo(group_openid: "g-test", token: token),
            "/v2/groups/g-test/info", null,
            """{"group_openid":"g-test","group_name":"离线群","group_tags":["样例"],"group_member_num":3}""");

    /// <summary>Q11：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_bot_state.get.html">获取机器人群内状态</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGroupBotStateMatchesProtocol() =>
        CheckOneAsync(api => api.GetGroupBotStateAsync(group_openid: "g-test", token: Token),
            api => api.GetGroupBotStateAsync(group_openid: "g-test"),
            (api, token) => api.GetGroupBotState(group_openid: "g-test", token: token),
            "/v2/groups/g-test/bot_state", null,
            """{"member_openid":"m-test","allow_proactive_msg":false,"recv_msg_setting":"only_mention","member_role":"member"}""");

    /// <summary>Q12：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members.get.html">获取群成员列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGroupMembersMatchesProtocol() =>
        CheckOneAsync(api => api.GetGroupMembersAsync(group_openid: "g-test", cursor: "page-2", token: Token),
            api => api.GetGroupMembersAsync(group_openid: "g-test", cursor: "page-2"),
            (api, token) => api.GetGroupMembers(group_openid: "g-test", cursor: "page-2", token: token),
            "/v2/groups/g-test/members?cursor=page-2", null,
            """{"members":[{"member_openid":"m-test","username":"样例","bot":false}],"next_cursor":""}""");

    /// <summary>Q13：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members_member_openid.get.html">获取群成员信息</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGroupMemberMatchesProtocol() =>
        CheckOneAsync(api => api.GetGroupMemberAsync(group_openid: "g-test", member_openid: "m-test", token: Token),
            api => api.GetGroupMemberAsync(group_openid: "g-test", member_openid: "m-test"),
            (api, token) => api.GetGroupMember(group_openid: "g-test", member_openid: "m-test", token: token),
            "/v2/groups/g-test/members/m-test", null,
            """{"member_openid":"m-test","username":"样例","member_role":"admin","bot":false}""");

    /// <summary>Q14：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html">入群申请列表拉取</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGroupJoinRequestsMatchesProtocol() =>
        CheckOneAsync(api => api.GetGroupJoinRequestsAsync(group_openid: "g-test", cursor: "page-2", limit: 2, token: Token),
            api => api.GetGroupJoinRequestsAsync(group_openid: "g-test", cursor: "page-2", limit: 2),
            (api, token) => api.GetGroupJoinRequests(group_openid: "g-test", cursor: "page-2", limit: 2, token: token),
            "/v2/groups/g-test/join_request_list", """{"cursor":"page-2","limit":2}""",
            """
            {
             "list": [
              {
               "join_request_id": "req-test",
               "member_openid": "m-test",
               "verify_info": {
                "method": "admin_review_qa",
                "review_qa_list": [
                 {
                  "question": "测试",
                  "answer": "是"
                 }
                ]
               }
              }
             ],
             "next_cursor": ""
            }
            """);

    /// <summary>Q15：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.get.html">查询入群自动审批策略列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGroupJoinApprovalStrategiesMatchesProtocol() =>
        CheckOneAsync(api => api.GetGroupJoinApprovalStrategiesAsync(cursor: "page-2", limit: 2, token: Token),
            api => api.GetGroupJoinApprovalStrategiesAsync(cursor: "page-2", limit: 2),
            (api, token) => api.GetGroupJoinApprovalStrategies(cursor: "page-2", limit: 2, token: token),
            "/v2/groups/join_approval_strategy", """{"cursor":"page-2","limit":2}""",
            """{"strategies":[{"strategy_id":"st-test","group_openids":[],"group_ids":["10****499"],"is_enable":"on","whitelist_user_count":2}],"next_cursor":""}""");

    /// <summary>Q16：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.get.html">群黑名单查询</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGroupMemberBlacklistMatchesProtocol() =>
        CheckOneAsync(api => api.GetGroupMemberBlacklistAsync(group_openid: "g-test", cursor: "page-2", limit: 2, token: Token),
            api => api.GetGroupMemberBlacklistAsync(group_openid: "g-test", cursor: "page-2", limit: 2),
            (api, token) => api.GetGroupMemberBlacklist(group_openid: "g-test", cursor: "page-2", limit: 2, token: token),
            "/v2/groups/g-test/member_blacklist", """{"cursor":"page-2","limit":2}""",
            """{"users":[{"member_openid":"m-test","username":"样例","bot":false}],"next_cursor":""}""");

    /// <summary>Q17：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html">查询群禁言状态</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGroupRestrictChatSettingMatchesProtocol() =>
        CheckOneAsync(api => api.GetGroupRestrictChatSettingAsync(group_openid: "g-test", token: Token),
            api => api.GetGroupRestrictChatSettingAsync(group_openid: "g-test"),
            (api, token) => api.GetGroupRestrictChatSetting(group_openid: "g-test", token: token),
            "/v2/groups/g-test/restrict_chat_setting", null,
            """
            {
             "global_rule": {
              "mode": "none",
              "schedule_rules": [],
              "recurring_rules": [
               {
                "task_id": "t",
                "weekdays": [
                 1,
                 3,
                 5
                ],
                "start_time": "09:00",
                "end_time": "09:10",
                "enabled": false
               }
              ]
             },
             "members": []
            }
            """);

    /// <summary>Q18：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.get.html">获取子频道详情</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetChannelMatchesProtocol() =>
        CheckOneAsync(api => api.GetChannelAsync(channel_id: "12", token: Token),
            api => api.GetChannelAsync(channel_id: "12"),
            (api, token) => api.GetChannel(channel_id: "12", token: token),
            "/channels/12", null,
            """
            {
             "id": "12",
             "guild_id": "42",
             "name": "文字交流区",
             "type": 0,
             "sub_type": 1,
             "position": 2,
             "parent_id": "0",
             "owner_id": "10",
             "private_type": 0,
             "speak_permission": 1,
             "application_id": "7",
             "permissions": "0"
            }
            """);

    /// <summary>Q19：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id.get.html">获取频道详情</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGuildMatchesProtocol() =>
        CheckOneAsync(api => api.GetGuildAsync(guild_id: "42", token: Token),
            api => api.GetGuildAsync(guild_id: "42"),
            (api, token) => api.GetGuild(guild_id: "42", token: token),
            "/guilds/42", null,
            """{"id":"42","name":"示例频道","owner":false,"member_count":2,"max_members":100,"joined_at":"2026-01-01T00:00:00+08:00"}""");

    /// <summary>Q20：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.get.html">获取子频道列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGuildChannelsMatchesProtocol() =>
        CheckOneAsync(api => api.GetGuildChannelsAsync(guild_id: "42", token: Token),
            api => api.GetGuildChannelsAsync(guild_id: "42"),
            (api, token) => api.GetGuildChannels(guild_id: "42", token: token),
            "/guilds/42/channels", null,
            """
            [
             {
              "id": "12",
              "guild_id": "42",
              "name": "文字交流区",
              "type": 0,
              "sub_type": 1,
              "position": 2,
              "parent_id": "0",
              "owner_id": "10",
              "private_type": 0,
              "speak_permission": 1,
              "application_id": "7",
              "permissions": "0"
             }
            ]
            """, "channels");

    /// <summary>Q21：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/get_online_nums.html">获取子频道在线成员数</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetChannelOnlineMemberCountMatchesProtocol() =>
        CheckOneAsync(api => api.GetChannelOnlineMemberCountAsync(channel_id: "12", token: Token),
            api => api.GetChannelOnlineMemberCountAsync(channel_id: "12"),
            (api, token) => api.GetChannelOnlineMemberCount(channel_id: "12", token: token),
            "/channels/12/online_nums", null,
            """{"online_nums":0}""");

    /// <summary>Q22：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_members.html">获取频道成员列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGuildMembersMatchesProtocol() =>
        CheckOneAsync(api => api.GetGuildMembersAsync(guild_id: "42", after: "19", limit: 2, token: Token),
            api => api.GetGuildMembersAsync(guild_id: "42", after: "19", limit: 2),
            (api, token) => api.GetGuildMembers(guild_id: "42", after: "19", limit: 2, token: token),
            "/guilds/42/members?after=19&limit=2", null,
            """
            [
             {
              "user": {
               "id": "24",
               "username": "示例成员",
               "bot": false,
               "public_flags": 0,
               "system": false
              },
              "nick": "成员",
              "roles": [
               "1",
               "4"
              ],
              "joined_at": "2026-01-01T00:00:00+08:00",
              "deaf": false,
              "mute": false,
              "pending": false
             }
            ]
            """, "members");

    /// <summary>Q23：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_member.html">获取频道成员详情</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGuildMemberMatchesProtocol() =>
        CheckOneAsync(api => api.GetGuildMemberAsync(guild_id: "42", user_id: "24", token: Token),
            api => api.GetGuildMemberAsync(guild_id: "42", user_id: "24"),
            (api, token) => api.GetGuildMember(guild_id: "42", user_id: "24", token: token),
            "/guilds/42/members/24", null,
            """
            {
             "user": {
              "id": "24",
              "username": "示例成员",
              "bot": false,
              "public_flags": 0,
              "system": false
             },
             "nick": "成员",
             "roles": [
              "1",
              "4"
             ],
             "joined_at": "2026-01-01T00:00:00+08:00",
             "deaf": false,
             "mute": false,
             "pending": false
            }
            """);

    /// <summary>Q24：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_role_members.html">获取频道身份组成员列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGuildRoleMembersMatchesProtocol() =>
        CheckOneAsync(api => api.GetGuildRoleMembersAsync(guild_id: "42", role_id: "4", start_index: "2", limit: 2, token: Token),
            api => api.GetGuildRoleMembersAsync(guild_id: "42", role_id: "4", start_index: "2", limit: 2),
            (api, token) => api.GetGuildRoleMembers(guild_id: "42", role_id: "4", start_index: "2", limit: 2, token: token),
            "/guilds/42/roles/4/members?start_index=2&limit=2", null,
            """
            {
             "data": [
              {
               "user": {
                "id": "24",
                "username": "示例成员",
                "bot": false,
                "public_flags": 0,
                "system": false
               },
               "nick": "成员",
               "roles": [
                "1",
                "4"
               ],
               "joined_at": "2026-01-01T00:00:00+08:00",
               "deaf": false,
               "mute": false,
               "pending": false
              }
             ],
             "next": "2"
            }
            """);

    /// <summary>Q25：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/get_guild_roles.html">获取频道身份组列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGuildRolesMatchesProtocol() =>
        CheckOneAsync(api => api.GetGuildRolesAsync(guild_id: "42", token: Token),
            api => api.GetGuildRolesAsync(guild_id: "42"),
            (api, token) => api.GetGuildRoles(guild_id: "42", token: token),
            "/guilds/42/roles", null,
            """{"guild_id":"42","roles":[{"id":"4","name":"创建者","color":4294927682,"hoist":1,"number":1,"member_limit":1}],"role_num_limit":"30"}""");

    /// <summary>Q26：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/get_channel_permissions.html">获取子频道用户权限</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetChannelMemberPermissionsMatchesProtocol() =>
        CheckOneAsync(api => api.GetChannelMemberPermissionsAsync(channel_id: "12", user_id: "24", token: Token),
            api => api.GetChannelMemberPermissionsAsync(channel_id: "12", user_id: "24"),
            (api, token) => api.GetChannelMemberPermissions(channel_id: "12", user_id: "24", token: token),
            "/channels/12/members/24/permissions", null,
            """{"channel_id":"12","user_id":"24","permissions":"0"}""");

    /// <summary>Q27：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/get_channel_roles_permissions.html">获取子频道身份组权限</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetChannelRolePermissionsMatchesProtocol() =>
        CheckOneAsync(api => api.GetChannelRolePermissionsAsync(channel_id: "12", role_id: "4", token: Token),
            api => api.GetChannelRolePermissionsAsync(channel_id: "12", role_id: "4"),
            (api, token) => api.GetChannelRolePermissions(channel_id: "12", role_id: "4", token: token),
            "/channels/12/roles/4/permissions", null,
            """{"channel_id":"12","role_id":"4","permissions":"5"}""");

    /// <summary>Q28：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/get_guild_api_permission.html">获取机器人在频道可用权限列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGuildApiPermissionsMatchesProtocol() =>
        CheckOneAsync(api => api.GetGuildApiPermissionsAsync(guild_id: "42", token: Token),
            api => api.GetGuildApiPermissionsAsync(guild_id: "42"),
            (api, token) => api.GetGuildApiPermissions(guild_id: "42", token: token),
            "/guilds/42/api_permission", null,
            """{"apis":[{"path":"/guilds/{guild_id}/members/{user_id}","method":"GET","desc":"获取频道成员","auth_status":0}]}""");

    /// <summary>Q29：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/setting/message_setting.html">获取频道消息频率的设置详情</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetGuildMessageSettingMatchesProtocol() =>
        CheckOneAsync(api => api.GetGuildMessageSettingAsync(guild_id: "guild-29", token: Token),
            api => api.GetGuildMessageSettingAsync(guild_id: "guild-29"),
            (api, token) => api.GetGuildMessageSetting(guild_id: "guild-29", token: token),
            "/guilds/guild-29/message/setting", null,
            """{"disable_create_dm":true,"disable_push_msg":false,"channel_ids":["c29"],"channel_push_max_num":12}""");

    /// <summary>Q30：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#获取消息表情表态的用户列表">获取消息表情表态的用户列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetMessageReactionUsersMatchesProtocol() =>
        CheckOneAsync(api => api.GetMessageReactionUsersAsync(channel_id: "channel-30", message_id: "message-30", type: 1, id: "203", cookie: null, limit: 20, token: Token),
            api => api.GetMessageReactionUsersAsync(channel_id: "channel-30", message_id: "message-30", type: 1, id: "203", cookie: null, limit: 20),
            (api, token) => api.GetMessageReactionUsers(channel_id: "channel-30", message_id: "message-30", type: 1, id: "203", cookie: null, limit: 20, token: token),
            "/channels/channel-30/messages/message-30/reactions/1/203?limit=20", null,
            """{"users":[{"id":"u30","username":"示例用户","avatar":"https://example.invalid/user"}],"cookie":"page-2","is_end":false}""");

    /// <summary>Q31：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/get_pins_message.html">获取精华消息</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetPinnedMessagesMatchesProtocol() =>
        CheckOneAsync(api => api.GetPinnedMessagesAsync(channel_id: "channel-31", token: Token),
            api => api.GetPinnedMessagesAsync(channel_id: "channel-31"),
            (api, token) => api.GetPinnedMessages(channel_id: "channel-31", token: token),
            "/channels/channel-31/pins", null,
            """{"guild_id":"g31","channel_id":"c31","message_ids":["m31"]}""");

    /// <summary>Q32：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedules.html">获取频道日程列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetSchedulesMatchesProtocol() =>
        CheckOneAsync(api => api.GetSchedulesAsync(channel_id: "channel-32", since: 1642076400000L, token: Token),
            api => api.GetSchedulesAsync(channel_id: "channel-32", since: 1642076400000L),
            (api, token) => api.GetSchedules(channel_id: "channel-32", since: 1642076400000L, token: token),
            "/channels/channel-32/schedules?since=1642076400000", null,
            """
            [
             {
              "id": "schedule-sample",
              "name": "离线日程",
              "description": "示例议程",
              "start_timestamp": "1642076400000",
              "end_timestamp": "1642083600000",
              "creator": {
               "user": {
                "id": "user-demo",
                "username": "example",
                "avatar": "https://example.invalid/avatar",
                "bot": false
               },
               "nick": "示例",
               "roles": [
                "r1"
               ],
               "joined_at": "2022-01-11T10:24:13+08:00"
              },
              "jump_channel_id": "jump-demo",
              "remind_type": "0"
             }
            ]
            """, "schedules");

    /// <summary>Q33：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedule.html">获取日程详情</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetScheduleMatchesProtocol() =>
        CheckOneAsync(api => api.GetScheduleAsync(channel_id: "channel-33", schedule_id: "schedule-33", token: Token),
            api => api.GetScheduleAsync(channel_id: "channel-33", schedule_id: "schedule-33"),
            (api, token) => api.GetSchedule(channel_id: "channel-33", schedule_id: "schedule-33", token: token),
            "/channels/channel-33/schedules/schedule-33", null,
            """
            {
             "id": "schedule-sample",
             "name": "离线日程",
             "description": "示例议程",
             "start_timestamp": "1642076400000",
             "end_timestamp": "1642083600000",
             "creator": {
              "user": {
               "id": "user-demo",
               "username": "example",
               "avatar": "https://example.invalid/avatar",
               "bot": false
              },
              "nick": "示例",
              "roles": [
               "r1"
              ],
              "joined_at": "2022-01-11T10:24:13+08:00"
             },
             "jump_channel_id": "jump-demo",
             "remind_type": "0"
            }
            """);

    /// <summary>Q34：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_threads_list.html">获取帖子列表</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetThreadsMatchesProtocol() =>
        CheckOneAsync(api => api.GetThreadsAsync(channel_id: "channel-34", token: Token),
            api => api.GetThreadsAsync(channel_id: "channel-34"),
            (api, token) => api.GetThreads(channel_id: "channel-34", token: token),
            "/channels/channel-34/threads", null,
            """
            {
             "threads": [
              {
               "guild_id": "guild-sample",
               "channel_id": "channel-sample",
               "author_id": "author-sample",
               "thread_info": {
                "thread_id": "thread-sample",
                "title": "离线帖子",
                "content": "{\"paragraphs\":[]}",
                "date_time": "2022-02-21T12:08:57+08:00"
               }
              }
             ],
             "is_finish": 1
            }
            """);

    /// <summary>Q35：按<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_thread.html">获取帖子详情</see>核对请求和响应。</summary>
    /// <returns>在一次离线请求的路由、正文、鉴权及字段均已核对后完成。</returns>
    [Fact]
    public Task GetThreadMatchesProtocol() =>
        CheckOneAsync(api => api.GetThreadAsync(channel_id: "channel-35", thread_id: "thread-35", token: Token),
            api => api.GetThreadAsync(channel_id: "channel-35", thread_id: "thread-35"),
            (api, token) => api.GetThread(channel_id: "channel-35", thread_id: "thread-35", token: token),
            "/channels/channel-35/threads/thread-35", null,
            """
            {
             "thread": {
              "guild_id": "guild-sample",
              "channel_id": "channel-sample",
              "author_id": "author-sample",
              "thread_info": {
               "thread_id": "thread-sample",
               "title": "离线帖子",
               "content": "{\"paragraphs\":[]}",
               "date_time": "2022-02-21T12:08:57+08:00"
              }
             }
            }
            """);

    /// <summary>34 个公开查询均是所属客户端的实例方法，仅令牌及协议中的可选项可省略。普通/分片接入点共享一个入口。</summary>
    [Fact]
    public void OnlyDocumentedBusinessInputsAreRequiredByQuerySignatures()
    {
        var contracts = new (string Required, string[] Methods)[]
        {
            ("", new[] { nameof(BotApiManager.GetGatewayAsync),
                nameof(BotApiManager.GetBotInfoAsync),
                nameof(BotApiManager.GetBotGuildsAsync),
                nameof(BotApiManager.GetMediaImagesAsync),
                nameof(BotApiManager.GetGlobalMenuAsync),
                nameof(BotApiManager.GetGroupJoinApprovalStrategiesAsync) }),
            ("user_openid", new[] { nameof(BotApiManager.GetUserInfoAsync) }),
            ("scope", new[] { nameof(BotApiManager.GetCommandPanelsAsync) }),
            ("panel_id", new[] { nameof(BotApiManager.GetCommandPanelAsync) }),
            ("group_openid", new[] { nameof(BotApiManager.GetGroupInfoAsync),
                nameof(BotApiManager.GetGroupBotStateAsync),
                nameof(BotApiManager.GetGroupMembersAsync),
                nameof(BotApiManager.GetGroupJoinRequestsAsync),
                nameof(BotApiManager.GetGroupMemberBlacklistAsync),
                nameof(BotApiManager.GetGroupRestrictChatSettingAsync) }),
            ("group_openid member_openid", new[] { nameof(BotApiManager.GetGroupMemberAsync) }),
            ("channel_id", new[] { nameof(BotApiManager.GetChannelAsync),
                nameof(BotApiManager.GetChannelOnlineMemberCountAsync),
                nameof(BotApiManager.GetPinnedMessagesAsync),
                nameof(BotApiManager.GetSchedulesAsync),
                nameof(BotApiManager.GetThreadsAsync) }),
            ("guild_id", new[] { nameof(BotApiManager.GetGuildAsync),
                nameof(BotApiManager.GetGuildChannelsAsync),
                nameof(BotApiManager.GetGuildMembersAsync),
                nameof(BotApiManager.GetGuildRolesAsync),
                nameof(BotApiManager.GetGuildApiPermissionsAsync),
                nameof(BotApiManager.GetGuildMessageSettingAsync) }),
            ("guild_id user_id", new[] { nameof(BotApiManager.GetGuildMemberAsync) }),
            ("guild_id role_id", new[] { nameof(BotApiManager.GetGuildRoleMembersAsync) }),
            ("channel_id user_id", new[] { nameof(BotApiManager.GetChannelMemberPermissionsAsync) }),
            ("channel_id role_id", new[] { nameof(BotApiManager.GetChannelRolePermissionsAsync) }),
            ("channel_id message_id type id", new[] { nameof(BotApiManager.GetMessageReactionUsersAsync) }),
            ("channel_id schedule_id", new[] { nameof(BotApiManager.GetScheduleAsync) }),
            ("channel_id thread_id", new[] { nameof(BotApiManager.GetThreadAsync) })
        };
        var queries = typeof(BotApiManager).GetMethods().Where(m => m.DeclaringType == typeof(BotApiManager) &&
            m.Name.StartsWith("Get", StringComparison.Ordinal) && m.Name.EndsWith("Async", StringComparison.Ordinal)).ToArray();
        Assert.Equal(34, queries.Length);
        foreach (var (required, methods) in contracts)
        {
            foreach (string name in methods)
            {
                var method = Assert.Single(queries, m => m.Name == name);
                Assert.False(method.IsStatic);
                var parameters = method.GetParameters();
                var token = Assert.Single(parameters, p => p.Name == "token");
                Assert.Equal(typeof(string), token.ParameterType);
                Assert.True(token.IsOptional);
                Assert.Null(token.DefaultValue);
                Assert.Equal(required, string.Join(" ", parameters.Where(p => !p.IsOptional).Select(p => p.Name)));
            }
        }
    }

    /// <summary>检查可选令牌行为：未传与空白均先独立换取；不把第一次换得的令牌缓存给另一个接口。</summary>
    /// <returns>核对两套真实调用的先后顺序、请求数量和实际鉴权头。</returns>
    [Fact]
    public async Task MissingAndBlankTokensExchangeSeparatelyForEachOperation()
    {
        var server = new QueryServer();
        server.Enqueue(Exchange);
        server.Enqueue("""{"online_nums":0}""");
        server.Enqueue(Exchange);
        server.Enqueue("""{"version":0}""");
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);

        Assert.Equal(0L, (await bot.Api.GetChannelOnlineMemberCountAsync("c")).OnlineNums);
        Assert.Equal(0L, (await bot.Api.GetGlobalMenuAsync(token: " \t ")).Version);
        Assert.Equal(new[] { TokenUrl, Host + "/channels/c/online_nums", TokenUrl, Host + "/v2/menu" }, server.Calls.Select(c => c.Url));
        Assert.Equal(new[] { "POST", "GET", "POST", "GET" }, server.Calls.Select(c => c.Method));
        Assert.Equal(new string?[] { null, "QQBot offline-exchanged-token", null, "QQBot offline-exchanged-token" },
            server.Calls.Select(c => c.Authorization));
    }

    /// <summary>令牌交换失败则不查询，不泄漏远端错误正文或本地密钥。</summary>
    /// <returns>验证只访问过令牌端点且鉴权错误已脱敏。</returns>
    [Fact]
    public async Task FailedTokenExchangeDoesNotReachQuery()
    {
        var server = new QueryServer();
        server.Enqueue("""{"message":"remote-sensitive-reason"}""", HttpStatusCode.Unauthorized);
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);

        var error = await Assert.ThrowsAsync<BotAuthenticationException>(() => bot.Api.GetGroupMembersAsync("g"));
        Assert.Equal(TokenUrl, Assert.Single(server.Calls).Url);
        Assert.DoesNotContain("remote-sensitive-reason", error.ToString());
        Assert.DoesNotContain(Secret, error.ToString());
    }

    /// <summary>HTTP 拒绝、无效错误码或错型响应不是有效空页，不把错误内容放进异常。</summary>
    /// <param name="status">离线 HTTP 状态。</param>
    /// <param name="input">待交付给查询的 JSON 文本。</param>
    /// <returns>核对异常和唯一的 GET 请求。</returns>
    [Theory]
    [InlineData(403, """{"users":[],"message":"sensitive-remote-marker"}""")]
    [InlineData(200, """{"users":[],"code":11253,"message":"sensitive-remote-marker"}""")]
    [InlineData(200, """{"users":[],"err_code":null}""")]
    [InlineData(200, """{"users":[],"code":0.25}""")]
    [InlineData(200, """{"users":[],"code":"garbage"}""")]
    [InlineData(200, """{"users":{},"code":0}""")]
    [InlineData(200, """{"cursor":"not-a-page"}""")]
    [InlineData(200, "broken-sensitive-remote-marker")]
    public async Task QueryFailureIsNotAnEmptyList(int status, string input)
    {
        var server = new QueryServer();
        server.Enqueue(input, (HttpStatusCode)status);
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);

        var error = await Assert.ThrowsAsync<BotApiException>(() => bot.Api.GetGroupMemberBlacklistAsync("g", token: Token));
        Assert.Equal("GET", Assert.Single(server.Calls).Method);
        Assert.DoesNotContain("sensitive-remote-marker", error.ToString());
        Assert.DoesNotContain(Token, error.ToString());
        Assert.DoesNotContain(Secret, error.ToString());
    }

    /// <summary>路径标识与不透明游标分别转义；不允许斜线、问号或与号意外改变端点或追加参数。</summary>
    /// <returns>比较完整转义后的 HTTP URI。</returns>
    [Fact]
    public async Task OpaqueIdsAndCursorsAreEncodedAsSingleValues()
    {
        var server = new QueryServer();
        server.Enqueue("""{"members":[]}""");
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);
        await bot.Api.GetGroupMembersAsync(group_openid: "a/b?c", cursor: "x +/&=", token: Token);
        Assert.Equal(Host + "/v2/groups/a%2Fb%3Fc/members?cursor=x%20%2B%2F%26%3D", Assert.Single(server.Calls).Url);
    }

    /// <summary>路径点段或空标识在换令牌前拒绝，不允许路径规范化成另一个资源。</summary>
    /// <param name="segment">不能作为单个资源 ID 的输入。</param>
    /// <returns>断言参数异常并确认未向替身发出任何请求。</returns>
    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("")]
    [InlineData("  ")]
    public async Task InvalidPathNeverReachesEitherEndpoint(string segment)
    {
        var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.GetGuildMemberAsync(guild_id: "g", user_id: segment));
        Assert.Empty(server.Calls);
    }

    /// <summary>检查公开的场景和条数校验；无令牌时也不为非法参数发出交换请求。</summary>
    /// <returns>全部本地校验结束时完成。</returns>
    [Fact]
    public async Task InvalidPageArgumentsAreRejectedLocally()
    {
        var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.GetBotGuildsAsync(limit: 101));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.GetCommandPanelsAsync(scope: "unknown"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.GetGuildRoleMembersAsync("g", "r", limit: 401));
        Assert.Empty(server.Calls);
    }

    /// <summary>分别按 next_cursor、成员 ID、身份组 next、表情 cookie 读取两页；不把有游标的短页误判为结束。</summary>
    /// <returns>逐项核对下一页请求和末页响应。</returns>
    [Fact]
    public async Task PagingUsesTheCursorOfEachProtocolAndPreservesEmptyFinalPages()
    {
        var server = new QueryServer();
        foreach (var body in new[] {
            """{"records":[],"next_cursor":"panel-next","is_end":false}""", """{"records":[],"next_cursor":"","is_end":true}""",
            """[{"user":{"id":"17"}}]""", "[]",
            """{"data":[],"next":"role-next"}""", """{"data":[],"next":"0"}""",
            """{"users":[],"cookie":"reaction-next","is_end":false}""", """{"users":[],"cookie":"","is_end":true}""" })
            server.Enqueue(body);
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);

        var panels = await bot.Api.GetCommandPanelsAsync("group", token: Token);
        var lastPanels = await bot.Api.GetCommandPanelsAsync("group", cursor: panels.NextCursor, token: Token);
        Assert.True(lastPanels.IsEnd);
        Assert.Empty(lastPanels.Records!);

        var members = await bot.Api.GetGuildMembersAsync("g", after: "0", token: Token);
        var lastMembers = await bot.Api.GetGuildMembersAsync("g", after: Assert.Single(members.Members!).User!.Id, token: Token);
        Assert.Empty(lastMembers.Members!);

        var role = await bot.Api.GetGuildRoleMembersAsync("g", "r", start_index: "0", token: Token);
        var lastRole = await bot.Api.GetGuildRoleMembersAsync("g", "r", start_index: role.Next, token: Token);
        Assert.Equal("0", lastRole.Next);
        Assert.Empty(lastRole.Data!);

        var reactions = await bot.Api.GetMessageReactionUsersAsync("c", "m", 1, "1", limit: 2, token: Token);
        var lastReactions = await bot.Api.GetMessageReactionUsersAsync("c", "m", 1, "1", cookie: reactions.Cookie, token: Token);
        Assert.True(lastReactions.IsEnd);
        Assert.Empty(lastReactions.Users!);
        Assert.Equal(new[] { "/v2/panels?scope=group", "/v2/panels?scope=group&cursor=panel-next",
            "/guilds/g/members?after=0", "/guilds/g/members?after=17",
            "/guilds/g/roles/r/members?start_index=0", "/guilds/g/roles/r/members?start_index=role-next",
            "/channels/c/messages/m/reactions/1/1?limit=2", "/channels/c/messages/m/reactions/1/1?cookie=reaction-next" },
            server.Calls.Select(c => c.Url.Substring(Host.Length)));
    }

    /// <summary>频道列表由调用方传相邻频道 ID；图片与群成员使用各自的 next_cursor，空页可正常返回。</summary>
    /// <returns>核实首个请求不附加游标，且后续请求按正确位置传递。</returns>
    [Fact]
    public async Task GuildIdsAndUrlCursorsLeadToTheNextPage()
    {
        var server = new QueryServer();
        foreach (var raw in new[] { """[{"id":"last-guild"}]""", "[]",
            """{"images":[],"next_cursor":"next-image"}""", """{"images":[],"next_cursor":""}""",
            """{"members":[],"next_cursor":"next-member"}""", """{"members":[],"next_cursor":""}""" })
            server.Enqueue(raw);
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);
        var guilds = await bot.Api.GetBotGuildsAsync(token: Token);
        var lastGuilds = await bot.Api.GetBotGuildsAsync(after: Assert.Single(guilds.Guilds!).Id, token: Token);
        Assert.Empty(lastGuilds.Guilds!);
        var images = await bot.Api.GetMediaImagesAsync(token: Token);
        var lastImages = await bot.Api.GetMediaImagesAsync(cursor: images.NextCursor, token: Token);
        Assert.Equal("", lastImages.NextCursor);
        Assert.Empty(lastImages.Images!);
        var members = await bot.Api.GetGroupMembersAsync("g", token: Token);
        var lastMembers = await bot.Api.GetGroupMembersAsync("g", cursor: members.NextCursor, token: Token);
        Assert.Equal("", lastMembers.NextCursor);
        Assert.Empty(lastMembers.Members!);
        Assert.Equal(new[] { "/users/@me/guilds", "/users/@me/guilds?after=last-guild",
            "/v2/media-images", "/v2/media-images?cursor=next-image",
            "/v2/groups/g/members", "/v2/groups/g/members?cursor=next-member" },
            server.Calls.Select(c => c.Url.Substring(Host.Length)));
    }

    /// <summary>这三个 GET 以 JSON 而非 URL 查询串传递翻页参数。首页省略参数，分页响应允许空集合。</summary>
    /// <returns>核实每一组首末两页的请求正文与返回游标。</returns>
    [Fact]
    public async Task GroupManagementUsesTheResponseCursorInGetJson()
    {
        var server = new QueryServer();
        foreach (var raw in new[] { """{"list":[],"next_cursor":"next"}""", """{"list":[],"next_cursor":""}""",
            """{"strategies":[],"next_cursor":"next"}""", """{"strategies":[],"next_cursor":""}""",
            """{"users":[],"next_cursor":"next"}""", """{"users":[],"next_cursor":""}""" })
            server.Enqueue(raw);
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);
        var requests = await bot.Api.GetGroupJoinRequestsAsync("g", token: Token);
        var lastRequests = await bot.Api.GetGroupJoinRequestsAsync("g", cursor: requests.NextCursor, token: Token);
        Assert.Equal("", lastRequests.NextCursor);
        Assert.Empty(lastRequests.List!);
        var strategies = await bot.Api.GetGroupJoinApprovalStrategiesAsync(token: Token);
        var lastStrategies = await bot.Api.GetGroupJoinApprovalStrategiesAsync(cursor: strategies.NextCursor, token: Token);
        Assert.Equal("", lastStrategies.NextCursor);
        Assert.Empty(lastStrategies.Strategies!);
        var blacklist = await bot.Api.GetGroupMemberBlacklistAsync("g", token: Token);
        var lastBlacklist = await bot.Api.GetGroupMemberBlacklistAsync("g", cursor: blacklist.NextCursor, token: Token);
        Assert.Equal("", lastBlacklist.NextCursor);
        Assert.Empty(lastBlacklist.Users!);
        Assert.Equal(6, server.Calls.Count);
        for (int i = 0; i < server.Calls.Count; i += 2)
        {
            var first = server.Calls[i];
            var next = server.Calls[i + 1];
            Assert.DoesNotContain("?", first.Url);
            Assert.Equal(first.Url, next.Url);
            if (first.Body is not null)
            {
                using var empty = JsonDocument.Parse(first.Body);
                Assert.Empty(empty.RootElement.EnumerateObject());
            }
            using var page = JsonDocument.Parse(next.Body!);
            Assert.Equal("next", page.RootElement.GetProperty("cursor").GetString());
            Assert.False(page.RootElement.TryGetProperty("limit", out _));
        }
    }

    /// <summary>对同一模型再赋值时不保留历史页；错型元素和错型字段不覆盖相邻有效值，显式 false 与零原样解析。</summary>
    [Fact]
    public void ReusingAResponseResetsAllFieldsAndIsolatesInvalidElements()
    {
        var model = new CommandPanelsResponse { realJsonstring = """{"records":[{"panel_id":"old"}],"next_cursor":"old","is_end":true}""" };
        const string partial = """{ "records":[17,{"panel_id":"new","scope":{},"version":0}],"is_end":false,"extension":"ignore" }""";
        model.DeserializeRequest(partial);
        var only = Assert.Single(model.Records!);
        Assert.Equal("new", only.PanelId);
        Assert.Null(only.Scope);
        Assert.Equal(0L, only.Version);
        Assert.False(model.IsEnd);
        Assert.Null(model.NextCursor);
        Assert.Equal(partial, model.realJsonstring);

        model.realJsonstring = "{bad";
        Assert.Equal("{bad", model.realJsonstring);
        Assert.Null(model.Records);
        Assert.Null(model.IsEnd);
        model.realJsonstring = """{"records":[],"is_end":true}""";
        Assert.Empty(model.Records!);
        Assert.True(model.IsEnd);
    }

    /// <summary>使用一份真实文档形状的合成输入，断言每个已给业务字段的可序列化结果、原文字节对应的文本，以及请求契约。</summary>
    /// <typeparam name="T">被调用接口的具体公开响应。</typeparam>
    /// <param name="invoke">使用同一个调用方令牌查询。</param>
    /// <param name="withoutToken">使用相同业务参数，但调用时省略 token，使 SDK 使用所属客户端的应用凭据。</param>
    /// <param name="sync">同步调用同一业务函数，分别传入显式令牌和 null。</param>
    /// <param name="target">独立从官方文档确定的路径与查询串。</param>
    /// <param name="expectedBody">预期 GET JSON 正文，通常为 null。</param>
    /// <param name="example">合成的成功响应，不含真实资料。</param>
    /// <param name="arrayProperty">当官方响应根为数组时，模型承载该业务列表的属性名。</param>
    /// <returns>依次验证显式令牌、HTTP 失败、畸形响应与省略令牌的调用，不访问网络。</returns>
    private static async Task CheckOneAsync<T>(Func<BotApiManager, Task<T>> invoke, Func<BotApiManager, Task<T>> withoutToken,
        Func<BotApiManager, string?, T> sync, string target, string? expectedBody,
        string example, string? arrayProperty = null) where T : QueryResponse
    {
        await CheckQueryContractAsync(invoke, withoutToken, target, expectedBody, example, arrayProperty);
        await CheckQueryContractAsync(api => Task.FromResult(sync(api, Token)), api => Task.FromResult(sync(api, null)),
            target, expectedBody, example, arrayProperty);
    }

    /// <summary>为一种调用方式新建传输并回放成功、失败及自动换令牌场景；同步和异步共用相同的协议期望。</summary>
    /// <typeparam name="T">查询响应的实际类型。</typeparam>
    /// <param name="invoke">使用显式令牌的入口。</param>
    /// <param name="withoutToken">不提供有效令牌的入口。</param>
    /// <param name="target">请求的预期路径和查询串。</param>
    /// <param name="expectedBody">预期的 GET 请求正文。</param>
    /// <param name="example">合成的成功响应。</param>
    /// <param name="arrayProperty">承载根数组的模型属性，非数组时为 null。</param>
    /// <returns>验证 HTTP 契约、原文及错误边界后完成。</returns>
    private static async Task CheckQueryContractAsync<T>(Func<BotApiManager, Task<T>> invoke, Func<BotApiManager, Task<T>> withoutToken,
        string target, string? expectedBody, string example, string? arrayProperty) where T : QueryResponse
    {
        string raw = "\n " + example + "\t\n"; // 保留边界空白，排除用重序列化冒充原始正文。
        var server = new QueryServer();
        server.Enqueue(raw);
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", Secret, http);
        T result = await invoke(bot.Api);

        var call = Assert.Single(server.Calls);
        Assert.Equal("GET", call.Method);
        Assert.Equal(Host + target, call.Url);
        Assert.Equal("QQBot " + Token, call.Authorization);
        Assert.Null(http.DefaultRequestHeaders.Authorization);
        if (expectedBody is null)
            Assert.Null(call.Body);
        else
        {
            Assert.Equal("application/json", call.ContentType);
            Assert.NotNull(call.Body);
            using var body = JsonDocument.Parse(call.Body!);
            using var expected = JsonDocument.Parse(expectedBody);
            Assert.Equal(expected.RootElement.EnumerateObject().Count(), body.RootElement.EnumerateObject().Count());
            AssertFields(expected.RootElement, body.RootElement);
        }

        Assert.Equal(raw, result.realJsonstring);
        using var sample = JsonDocument.Parse(example);
        using var output = JsonDocument.Parse(JsonSerializer.Serialize(result));
        Assert.False(output.RootElement.TryGetProperty("realJsonstring", out _));
        AssertFields(sample.RootElement, arrayProperty is null ? output.RootElement : output.RootElement.GetProperty(arrayProperty));

        // 每个入口都应拒绝非成功 HTTP 以及畸形响应，而不是返回上一条资料或空集合。
        server.Enqueue(raw, HttpStatusCode.Forbidden);
        await Assert.ThrowsAsync<BotApiException>(() => invoke(bot.Api));
        server.Enqueue("bad-json-offline-marker");
        var error = await Assert.ThrowsAsync<BotApiException>(() => invoke(bot.Api));
        Assert.DoesNotContain("bad-json-offline-marker", error.ToString());
        Assert.Equal(3, server.Calls.Count);

        // 留住原实例的 Api 后再构造另一个客户端：空令牌也不能借用最近实例的凭据或传输。
        var originalApi = bot.Api;
        var otherServer = new QueryServer();
        using var otherHttp = new HttpClient(otherServer);
        await using var other = new BotClient("other-offline-app", "other-offline-secret", otherHttp);
        server.Enqueue(Exchange);
        server.Enqueue(raw);
        var fetched = await withoutToken(originalApi);
        Assert.Equal(raw, fetched.realJsonstring);
        Assert.Empty(otherServer.Calls);
        Assert.Equal(5, server.Calls.Count);
        var exchange = server.Calls[3];
        Assert.Equal("POST", exchange.Method);
        Assert.Equal(TokenUrl, exchange.Url);
        Assert.Null(exchange.Authorization);
        using var credentials = JsonDocument.Parse(exchange.Body!);
        Assert.Equal("offline-app", credentials.RootElement.GetProperty("appId").GetString());
        Assert.Equal(Secret, credentials.RootElement.GetProperty("clientSecret").GetString());
        var authenticated = server.Calls[4];
        Assert.Equal(call.Method, authenticated.Method);
        Assert.Equal(call.Url, authenticated.Url);
        Assert.Equal(call.Body, authenticated.Body);
        Assert.Equal("QQBot offline-exchanged-token", authenticated.Authorization);
    }

    /// <summary>递归比较样例列出的所有字段，覆盖嵌套模型、集合、数字、布尔值与空集合，不要求 SDK 丢弃其余可空属性。</summary>
    /// <param name="expected">独立的测试样例或预期请求正文。</param>
    /// <param name="actual">序列化后的公开字段或实际请求正文。</param>
    private static void AssertFields(JsonElement expected, JsonElement actual)
    {
        Assert.Equal(expected.ValueKind, actual.ValueKind);
        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var field in expected.EnumerateObject())
                    AssertFields(field.Value, actual.GetProperty(field.Name));
                break;
            case JsonValueKind.Array:
                Assert.Equal(expected.GetArrayLength(), actual.GetArrayLength());
                for (int i = 0; i < expected.GetArrayLength(); i++) AssertFields(expected[i], actual[i]);
                break;
            case JsonValueKind.String:
                Assert.Equal(expected.GetString(), actual.GetString());
                break;
            case JsonValueKind.Number:
                Assert.Equal(expected.GetDecimal(), actual.GetDecimal());
                break;
        }
    }
}
