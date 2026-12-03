using System.Net;
using System.Text.Json;
using QQBot.Official.Net.Api;
using QQBot.Official.Net.Models.Operations;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>在内存 HTTP 上核对阶段 05 频道管理的 27 个业务入口；绝不撤回、禁言或变更实际成员的权限。</summary>
public sealed class GuildOperationTests
{
    // 刻意在每个 ID 中加入斜杠，保证 SDK 对路径段单独编码而不是直接拼接资源名。
    private const string c = "c/1", g = "g/2", u = "u/3", r = "r/4", m = "m/5", s = "s/6", t = "t/7";
    private const string Supplied = "offline-supplied", Exchanged = "offline-exchanged";
    private const string Exchange = """{"access_token":"offline-exchanged","expires_in":3600}""";

    /// <summary>W16：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.patch.html">修改子频道</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task UpdateChannelMatchesProtocol() =>
        CheckResultAsync((api, token) => api.UpdateChannelAsync(c, new ChannelUpdateRequest { name = "new", position = 5 }, token),
            (api, token) => api.UpdateChannel(c, new ChannelUpdateRequest { name = "new", position = 5 }, token),
            "PATCH", "/channels/c%2F1", """{"name":"new","position":5}""", """{"id":"channel-A","name":"new"}""");

    /// <summary>W17：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.delete.html">删除子频道</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task DeleteChannelMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.DeleteChannelAsync(c, token),
            (api, token) => api.DeleteChannel(c, token),
            "DELETE", "/channels/c%2F1", null, HttpStatusCode.OK);

    /// <summary>W18：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.post.html">创建子频道</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task CreateChannelMatchesProtocol() =>
        CheckResultAsync((api, token) => api.CreateChannelAsync(g, new ChannelCreateRequest { name = "new", type = 0, private_user_ids = ["user-X"] }, token),
            (api, token) => api.CreateChannel(g, new ChannelCreateRequest { name = "new", type = 0, private_user_ids = ["user-X"] }, token),
            "POST", "/guilds/g%2F2/channels", """{"name":"new","type":0,"private_user_ids":["user-X"]}""", """{"id":"new-channel"}""");

    /// <summary>W37：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/delete_member.html">删除频道成员</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task RemoveGuildMemberMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.RemoveGuildMemberAsync(g, u, true, -1, token),
            (api, token) => api.RemoveGuildMember(g, u, true, -1, token),
            "DELETE", "/guilds/g%2F2/members/u%2F3", """{"add_blacklist":true,"delete_history_msg_days":-1}""", HttpStatusCode.NoContent);

    /// <summary>W38：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/post_guild_role.html">创建频道身份组</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task CreateGuildRoleMatchesProtocol() =>
        CheckResultAsync((api, token) => api.CreateGuildRoleAsync(g, new GuildRoleChangeRequest { color = 4294967295u, hoist = 1 }, token),
            (api, token) => api.CreateGuildRole(g, new GuildRoleChangeRequest { color = 4294967295u, hoist = 1 }, token),
            "POST", "/guilds/g%2F2/roles", """{"color":4294967295,"hoist":1}""", """{"role_id":"r1","role":{"id":"r1","name":"role"}}""");

    /// <summary>W39：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/patch_guild_role.html">修改频道身份组</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task UpdateGuildRoleMatchesProtocol() =>
        CheckResultAsync((api, token) => api.UpdateGuildRoleAsync(g, r, new GuildRoleChangeRequest { name = "role" }, token),
            (api, token) => api.UpdateGuildRole(g, r, new GuildRoleChangeRequest { name = "role" }, token),
            "PATCH", "/guilds/g%2F2/roles/r%2F4", """{"name":"role"}""", """{"guild_id":"g2","role_id":"r1","role":{"id":"r1","name":"role"}}""");

    /// <summary>W40：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/delete_guild_role.html">删除频道身份组</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task DeleteGuildRoleMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.DeleteGuildRoleAsync(g, r, token),
            (api, token) => api.DeleteGuildRole(g, r, token),
            "DELETE", "/guilds/g%2F2/roles/r%2F4", null, HttpStatusCode.NoContent);

    /// <summary>W41：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/put_guild_member_role.html">添加频道身份组成员</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task AddGuildMemberRoleMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.AddGuildMemberRoleAsync(g, u, "5", c, token),
            (api, token) => api.AddGuildMemberRole(g, u, "5", c, token),
            "PUT", "/guilds/g%2F2/members/u%2F3/roles/5", """{"channel":{"id":"c/1"}}""", HttpStatusCode.NoContent);

    /// <summary>W42：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/delete_guild_member_role.html">删除频道身份组成员</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task RemoveGuildMemberRoleMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.RemoveGuildMemberRoleAsync(g, u, r, token: token),
            (api, token) => api.RemoveGuildMemberRole(g, u, r, token: token),
            "DELETE", "/guilds/g%2F2/members/u%2F3/roles/r%2F4", null, HttpStatusCode.NoContent);

    /// <summary>W43：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/put_channel_permissions.html">修改子频道用户权限</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task SetChannelMemberPermissionsMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.SetChannelMemberPermissionsAsync(c, u, "1", "4", token),
            (api, token) => api.SetChannelMemberPermissions(c, u, "1", "4", token),
            "PUT", "/channels/c%2F1/members/u%2F3/permissions", """{"add":"1","remove":"4"}""", HttpStatusCode.NoContent);

    /// <summary>W44：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/put_channel_roles_permissions.html">修改子频道身份组权限</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task SetChannelRolePermissionsMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.SetChannelRolePermissionsAsync(c, r, "1", null, token),
            (api, token) => api.SetChannelRolePermissions(c, r, "1", null, token),
            "PUT", "/channels/c%2F1/roles/r%2F4/permissions", """{"add":"1"}""", HttpStatusCode.NoContent);

    /// <summary>W45：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/post_api_permission_demand.html">发送频道接口授权链接</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task RequestGuildApiPermissionMatchesProtocol() =>
        CheckResultAsync((api, token) => api.RequestGuildApiPermissionAsync(g, c, "/guilds/{guild_id}", "GET", "fixture", token),
            (api, token) => api.RequestGuildApiPermission(g, c, "/guilds/{guild_id}", "GET", "fixture", token),
            "POST", "/guilds/g%2F2/api_permission/demand", """{"channel_id":"c/1","api_identify":{"path":"/guilds/{guild_id}","method":"GET"},"desc":"fixture"}""", """{"guild_id":"g2","channel_id":"c1","api_identify":{"path":"/guilds/{guild_id}","method":"GET"},"title":"grant","desc":"fixture"}""");

    /// <summary>W46：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute.html">设置频道全员禁言</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task SetGuildMuteMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.SetGuildMuteAsync(g, null, "0", token),
            (api, token) => api.SetGuildMute(g, null, "0", token),
            "PATCH", "/guilds/g%2F2/mute", """{"mute_seconds":"0"}""", HttpStatusCode.NoContent);

    /// <summary>W47：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_member_mute.html">设置频道成员禁言</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task SetGuildMemberMuteMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.SetGuildMemberMuteAsync(g, u, "1893456000", "60", token),
            (api, token) => api.SetGuildMemberMute(g, u, "1893456000", "60", token),
            "PATCH", "/guilds/g%2F2/members/u%2F3/mute", """{"mute_end_timestamp":"1893456000","mute_seconds":"60"}""", HttpStatusCode.NoContent);

    /// <summary>W48：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute_multi_member.html">批量设置频道成员禁言</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task SetGuildMembersMuteMatchesProtocol() =>
        CheckResultAsync((api, token) => api.SetGuildMembersMuteAsync(g, ["user-X", "user-Y"], null, "120", token),
            (api, token) => api.SetGuildMembersMute(g, ["user-X", "user-Y"], null, "120", token),
            "PATCH", "/guilds/g%2F2/mute", """{"mute_seconds":"120","user_ids":["user-X","user-Y"]}""", """{"user_ids":["user-Y"]}""");

    /// <summary>W49：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/post_guild_announces.html">创建频道公告</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task CreateGuildAnnouncementMatchesProtocol() =>
        CheckResultAsync((api, token) => api.CreateGuildAnnouncementAsync(g, new GuildAnnouncementRequest { announces_type = 1, recommend_channels = [new GuildRecommendedChannel { channel_id = c, introduce = "welcome" }] }, token),
            (api, token) => api.CreateGuildAnnouncement(g, new GuildAnnouncementRequest { announces_type = 1, recommend_channels = [new GuildRecommendedChannel { channel_id = c, introduce = "welcome" }] }, token),
            "POST", "/guilds/g%2F2/announces", """{"announces_type":1,"recommend_channels":[{"channel_id":"c/1","introduce":"welcome"}]}""", """{"guild_id":"g2","channel_id":"c1","message_id":"","announces_type":1,"recommend_channels":[{"channel_id":"c1","introduce":"welcome"}]}""");

    /// <summary>W50：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/delete_guild_announces.html">删除频道公告</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task DeleteGuildAnnouncementMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.DeleteGuildAnnouncementAsync(g, "all", token),
            (api, token) => api.DeleteGuildAnnouncement(g, "all", token),
            "DELETE", "/guilds/g%2F2/announces/all", null, HttpStatusCode.NoContent);

    /// <summary>W51：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/put_pins_message.html">添加子频道精华消息</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task PinChannelMessageMatchesProtocol() =>
        CheckResultAsync((api, token) => api.PinChannelMessageAsync(c, m, token),
            (api, token) => api.PinChannelMessage(c, m, token),
            "PUT", "/channels/c%2F1/pins/m%2F5", null, """{"guild_id":"g2","channel_id":"c1","message_ids":["some-message"]}""");

    /// <summary>W52：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/delete_pins_message.html">删除子频道精华消息</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task UnpinChannelMessageMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.UnpinChannelMessageAsync(c, "all", token),
            (api, token) => api.UnpinChannelMessage(c, "all", token),
            "DELETE", "/channels/c%2F1/pins/all", null, HttpStatusCode.NoContent);

    /// <summary>W53：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/post_schedule.html">创建日程</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task CreateScheduleMatchesProtocol() =>
        CheckResultAsync((api, token) => api.CreateScheduleAsync(c, new GuildScheduleInput { name = "today", start_timestamp = "1893456000000", remind_type = "2" }, token),
            (api, token) => api.CreateSchedule(c, new GuildScheduleInput { name = "today", start_timestamp = "1893456000000", remind_type = "2" }, token),
            "POST", "/channels/c%2F1/schedules", """{"schedule":{"name":"today","start_timestamp":"1893456000000","remind_type":"2"}}""", """{"id":"schedule-1","name":"today"}""");

    /// <summary>W54：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/patch_schedule.html">修改日程</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task UpdateScheduleMatchesProtocol() =>
        CheckResultAsync((api, token) => api.UpdateScheduleAsync(c, s, new GuildScheduleInput { end_timestamp = "1893459600000" }, token),
            (api, token) => api.UpdateSchedule(c, s, new GuildScheduleInput { end_timestamp = "1893459600000" }, token),
            "PATCH", "/channels/c%2F1/schedules/s%2F6", """{"schedule":{"end_timestamp":"1893459600000"}}""", """{"id":"schedule-1","end_timestamp":"1893459600000"}""");

    /// <summary>W55：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/delete_schedule.html">删除日程</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task DeleteScheduleMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.DeleteScheduleAsync(c, s, token),
            (api, token) => api.DeleteSchedule(c, s, token),
            "DELETE", "/channels/c%2F1/schedules/s%2F6", null, HttpStatusCode.NoContent);

    /// <summary>W56：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/audio_control.html">控制子频道音频</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task ControlChannelAudioMatchesProtocol() =>
        CheckResultAsync((api, token) => api.ControlChannelAudioAsync(c, 0, "https://fixture.invalid/song", "title", token),
            (api, token) => api.ControlChannelAudio(c, 0, "https://fixture.invalid/song", "title", token),
            "POST", "/channels/c%2F1/audio", """{"audio_url":"https://fixture.invalid/song","text":"title","status":0}""", """{}""");

    /// <summary>W57：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/put_mic.html">机器人上麦</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task JoinChannelMicrophoneMatchesProtocol() =>
        CheckResultAsync((api, token) => api.JoinChannelMicrophoneAsync(c, token),
            (api, token) => api.JoinChannelMicrophone(c, token),
            "PUT", "/channels/c%2F1/mic", """{}""", """{}""");

    /// <summary>W58：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/delete_mic.html">机器人下麦</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task LeaveChannelMicrophoneMatchesProtocol() =>
        CheckResultAsync((api, token) => api.LeaveChannelMicrophoneAsync(c, token),
            (api, token) => api.LeaveChannelMicrophone(c, token),
            "DELETE", "/channels/c%2F1/mic", """{}""", """{}""");

    /// <summary>W59：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/put_thread.html">发表帖子</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task PublishForumThreadMatchesProtocol() =>
        CheckResultAsync((api, token) => api.PublishForumThreadAsync(c, "title", "body", 3, token),
            (api, token) => api.PublishForumThread(c, "title", "body", 3, token),
            "PUT", "/channels/c%2F1/threads", """{"title":"title","content":"body","format":3}""", """{"task_id":"task-1","create_time":"1893456000"}""");

    /// <summary>W60：验证<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/delete_thread.html">删除帖子</see>的请求、成功响应和失败边界。</summary>
    /// <returns>在两个同参入口和完整离线 HTTP 记录核对后完成。</returns>
    [Fact]
    public Task DeleteForumThreadMatchesProtocol() =>
        CheckEmptyAsync((api, token) => api.DeleteForumThreadAsync(c, t, token),
            (api, token) => api.DeleteForumThread(c, t, token),
            "DELETE", "/channels/c%2F1/threads/t%2F7", null, HttpStatusCode.NoContent);

    /// <summary>失败的本地业务约束必须在换令牌前返回；不能因为忘了指定批量成员就退化为全员禁言。</summary>
    /// <returns>模拟 HTTP 的请求数仍为零时完成。</returns>
    [Fact]
    public async Task InvalidConfigurationDoesNotExchangeTokenOrSendBusinessRequest()
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", "offline-secret", http);
        var api = bot.Api;
        Func<Task>[] invalid =
        [
            () => api.CreateChannelAsync(g, new ChannelCreateRequest { type = 4, position = 1 }),
            () => api.UpdateChannelAsync(c, new ChannelUpdateRequest()), () => api.DeleteChannelAsync(".."),
            () => api.RemoveGuildMemberAsync(g, u, delete_history_msg_days: 1),
            () => api.CreateGuildRoleAsync(g, new GuildRoleChangeRequest()),
            () => api.UpdateGuildRoleAsync(g, r, new GuildRoleChangeRequest { hoist = 2 }),
            () => api.AddGuildMemberRoleAsync(g, u, "5"), () => api.RemoveGuildMemberRoleAsync(g, u, "5", " "),
            () => api.SetChannelMemberPermissionsAsync(c, u), () => api.SetChannelRolePermissionsAsync(c, r, add: "-1"),
            () => api.RequestGuildApiPermissionAsync(g, c, "/users/@me", "GET", " "),
            () => api.SetGuildMemberMuteAsync(g, u), () => api.SetGuildMuteAsync(g, mute_seconds: "-1"),
            () => api.SetGuildMembersMuteAsync(g, [], mute_seconds: "60"),
            () => api.CreateGuildAnnouncementAsync(g, new GuildAnnouncementRequest { message_id = m }),
            () => api.CreateScheduleAsync(c, new GuildScheduleInput { start_timestamp = "tomorrow" }),
            () => api.UpdateScheduleAsync(c, s, new GuildScheduleInput { remind_type = "6" }),
            () => api.ControlChannelAudioAsync(c, 3, audio_url: "https://fixture.invalid/song"),
            () => api.ControlChannelAudioAsync(c, 0), () => api.PublishForumThreadAsync(c, "title", "body", 5)
        ];
        foreach (var invoke in invalid) await Assert.ThrowsAnyAsync<ArgumentException>(invoke);
        Assert.Empty(server.Calls);
    }

    /// <summary>核对回执逐字段容错，区分部分禁言成功、频道身份组回执与发帖任务 ID；模型复用时不沿用旧字段。</summary>
    [Fact]
    public void TypedReceiptsDoNotInventOperationResults()
    {
        var muted = new GuildMuteMembersResponse { realJsonstring = """{"user_ids":["u1",4,null,"u3"]}""" };
        Assert.True(muted.IsSuccess);
        Assert.Equal(new[] { "u1", "u3" }, muted.UserIds);
        muted.DeserializeRequest("""{"user_ids":null}""");
        Assert.False(muted.IsSuccess);
        Assert.Null(muted.UserIds);
        var role = new GuildRoleUpdatedResponse { realJsonstring = """{"role_id":"r","role":{"id":"r","name":"name","color":"wrong"}}""" };
        Assert.False(role.IsSuccess); // 更新必须有 guild_id；创建可以没有。
        Assert.Equal("name", role.Role!.Name);
        Assert.Null(role.Role.Color);
        var forum = new ForumThreadTaskResponse { realJsonstring = """{"id":"not-a-task","create_time":"1870000000"}""" };
        Assert.False(forum.IsSuccess);
        Assert.Null(forum.TaskId);
    }

    /// <summary>频道操作里的三类特殊确认：HTTP 200 才是批量禁言成功，消息公告兼容带消息 ID 的返回，音频业务要求空 JSON 对象而非空正文。</summary>
    /// <returns>逐一核对成功状态、不同请求分支以及未发生额外调用后完成。</returns>
    [Fact]
    public async Task DistinguishesConfirmedBatchMuteAndEmptyAudioAcknowledgement()
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", "offline-secret", http);
        server.Enqueue("""{"user_ids":["fixture"]}""", HttpStatusCode.Accepted);
        await Assert.ThrowsAsync<BotApiException>(() => bot.Api.SetGuildMembersMuteAsync(g, ["fixture"], mute_seconds: "0", token: Supplied));
        server.Enqueue("""{"user_ids":[]}""");
        var partial = await bot.Api.SetGuildMembersMuteAsync(g, ["fixture"], mute_seconds: "0", token: Supplied);
        Assert.Empty(partial.UserIds!); // 不擅自把目标填成已成功成员。
        server.Enqueue("""{"guild_id":"g","channel_id":"c","message_id":"m","announces_type":0}""");
        var announcement = await bot.Api.CreateGuildAnnouncementAsync(g, new GuildAnnouncementRequest { message_id = "m", channel_id = "c" }, Supplied);
        Assert.Equal("m", announcement.MessageId);
        server.Enqueue("");
        await Assert.ThrowsAsync<BotApiException>(() => bot.Api.ControlChannelAudioAsync(c, 1, token: Supplied));
        server.Enqueue("{}");
        var paused = await bot.Api.ControlChannelAudioAsync(c, 1, token: Supplied);
        Assert.Equal("{}", paused.realJsonstring);
        using var pauseBody = JsonDocument.Parse(server.Calls[4].Body!);
        Assert.Equal(1, pauseBody.RootElement.GetProperty("status").GetInt32());
        Assert.False(pauseBody.RootElement.TryGetProperty("audio_url", out _));
        Assert.False(pauseBody.RootElement.TryGetProperty("text", out _));
        Assert.Equal(5, server.Calls.Count);
    }

    /// <summary>对有返回对象的接口分别调用异步和同步入口，并读取具名接收模型保存的实际响应。</summary>
    /// <typeparam name="T">本端点的响应模型。</typeparam>
    /// <param name="call">异步入口。</param>
    /// <param name="sync">同步入口。</param>
    /// <param name="verb">独立于 SDK 断言的 HTTP 方法。</param>
    /// <param name="path">独立于 SDK 断言的相对路径。</param>
    /// <param name="body">预期 JSON 请求体，没有正文时为 null。</param>
    /// <param name="receipt">符合当前端点的回执正文。</param>
    /// <returns>当前端点模拟收发检查结束时完成。</returns>
    private static Task CheckResultAsync<T>(Func<BotApiManager, string?, Task<T>> call, Func<BotApiManager, string?, T> sync,
        string verb, string path, string? body, string receipt) where T : OperationResponse =>
        CheckAsync(async (api, token) => (await call(api, token)).realJsonstring, (api, token) => sync(api, token).realJsonstring,
            verb, path, body, receipt, HttpStatusCode.OK, returnsJson: true);

    /// <summary>对无业务响应的端点实际等待同步、异步入口完成，避免将其他端点的 JSON 形状误算成功。</summary>
    /// <param name="call">异步入口。</param>
    /// <param name="sync">同步入口。</param>
    /// <param name="verb">HTTP 方法。</param>
    /// <param name="path">请求路径。</param>
    /// <param name="body">预期正文或 null。</param>
    /// <param name="status">官方确认成功的状态码。</param>
    /// <returns>当前端点成功和失败场景的检查任务。</returns>
    private static Task CheckEmptyAsync(Func<BotApiManager, string?, Task> call, Action<BotApiManager, string?> sync,
        string verb, string path, string? body, HttpStatusCode status) =>
        CheckAsync(async (api, token) => { await call(api, token); return null; }, (api, token) => { sync(api, token); return null; },
            verb, path, body, "", status, returnsJson: false);

    /// <summary>模拟已有令牌与即时换取令牌、平台拒绝、畸形或错误形状回包；令牌及写操作绝不自动重放。</summary>
    /// <param name="call">异步调用并返回原文（无业务响应则为 null）。</param>
    /// <param name="sync">阻塞调用的同义入口。</param>
    /// <param name="verb">HTTP 请求方法。</param>
    /// <param name="path">预期的路径及已转义的资源标识。</param>
    /// <param name="body">预期请求正文或 null。</param>
    /// <param name="receipt">平台正常返回的正文。</param>
    /// <param name="status">平台正常返回的状态。</param>
    /// <param name="returnsJson">端点是否要求回执 JSON。</param>
    /// <returns>该接口的模拟记录经断言后完成。</returns>
    private static async Task CheckAsync(Func<BotApiManager, string?, Task<string?>> call, Func<BotApiManager, string?, string?> sync,
        string verb, string path, string? body, string receipt, HttpStatusCode status, bool returnsJson)
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", "offline-secret", http);
        var expected = returnsJson ? receipt : null;
        server.Enqueue(receipt, status);
        Assert.Equal(expected, await call(bot.Api, Supplied));
        server.Enqueue(Exchange);
        server.Enqueue(receipt, status);
        Assert.Equal(expected, sync(bot.Api, " "));
        Assert.Equal(3, server.Calls.Count);
        Assert.Equal("POST", server.Calls[1].Method);
        Assert.Equal("https://api.bot.qq.com/app/getAppAccessToken", server.Calls[1].Url);
        foreach (var index in new[] { 0, 2 })
        {
            var request = server.Calls[index];
            Assert.Equal(verb, request.Method);
            Assert.Equal("https://api.bot.qq.com" + path, request.Url);
            Assert.Equal("QQBot " + (index == 0 ? Supplied : Exchanged), request.Authorization);
            if (body is null) Assert.Null(request.Body);
            else
            {
                Assert.Equal("application/json", request.ContentType);
                using var received = JsonDocument.Parse(request.Body!);
                using var expectedBody = JsonDocument.Parse(body);
                AssertJsonFields(expectedBody.RootElement, received.RootElement);
            }
        }
        server.Enqueue("""{"code":401,"message":"private-error-marker"}""", HttpStatusCode.Forbidden);
        var denied = await Assert.ThrowsAsync<BotApiException>(() => call(bot.Api, Supplied));
        Assert.DoesNotContain("private-error-marker", denied.Message);
        Assert.Equal(4, server.Calls.Count);
        server.Enqueue("""{"code":9}""", status);
        await Assert.ThrowsAsync<BotApiException>(() => call(bot.Api, Supplied));
        server.Enqueue(returnsJson ? "[]" : """{"unexpected":"result"}""", status);
        await Assert.ThrowsAsync<BotApiException>(() => call(bot.Api, Supplied));
        Assert.Equal(6, server.Calls.Count);
        if (returnsJson)
        {
            server.Enqueue("""{"unrelated":"not-a-confirmation"}""", status);
            await Assert.ThrowsAsync<BotApiException>(() => call(bot.Api, Supplied));
        }
        else
        {
            server.Enqueue("", HttpStatusCode.Accepted);
            await Assert.ThrowsAsync<BotApiException>(() => call(bot.Api, Supplied));
        }
        Assert.Equal(7, server.Calls.Count);
    }

    /// <summary>递归核对 JSON 类型、对象实际键集合与值，不要求序列化属性的出现顺序。</summary>
    /// <param name="expected">从官方示例独立编写的请求字段。</param>
    /// <param name="actual">从 HTTP 替身读取的真实请求正文。</param>
    private static void AssertJsonFields(JsonElement expected, JsonElement actual)
    {
        Assert.Equal(expected.ValueKind, actual.ValueKind);
        if (expected.ValueKind == JsonValueKind.Object)
        {
            Assert.Equal(expected.EnumerateObject().Count(), actual.EnumerateObject().Count());
            foreach (var field in expected.EnumerateObject())
                AssertJsonFields(field.Value, actual.GetProperty(field.Name));
        }
        else if (expected.ValueKind == JsonValueKind.Array)
        {
            Assert.Equal(expected.GetArrayLength(), actual.GetArrayLength());
            for (int i = 0; i < expected.GetArrayLength(); i++) AssertJsonFields(expected[i], actual[i]);
        }
        else Assert.Equal(expected.ToString(), actual.ToString());
    }
}
