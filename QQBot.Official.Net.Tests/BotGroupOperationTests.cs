using System.Net;
using System.Text.Json;
using QQBot.Official.Net.Api;
using QQBot.Official.Net.Models.Operations;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>模拟机器人和群管理的官方 HTTP 请求；从不使用真实群、凭据或修改生产配置。</summary>
public sealed class BotGroupOperationTests
{
    /// <summary>自动审批策略与群禁言不接受无时区、伪造日期或错格式的显式到期时间；拒绝发生在换令牌之前。</summary>
    /// <param name="value">与 RFC3339 语法或日历冲突的输入。</param>
    /// <returns>所有入口均抛出参数异常且模拟 HTTP 收到零请求后完成。</returns>
    [Theory]
    [InlineData("tomorrow")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("2030-02-29T12:00:00Z")]
    [InlineData("2032-02-29T24:00:00Z")]
    [InlineData("2032-02-29T01:02:03")]
    [InlineData("2032-02-29T01:02:03.12+0800")]
    [InlineData("2032-02-29T01:02:03+00:60")]
    [InlineData("2032-02-29T01:02:03.Z")]
    public async Task InvalidGroupExpirationSendsNoRequest(string value)
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var client = new BotClient("offline-app", "offline-secret", http);
        var api = client.Api;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateGroupJoinStrategyAsync(new() { group_ids = [42], expire_at = value }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateGroupJoinStrategyAsync("s", new() { expire_at = value }));
        foreach (string op in new[] { "add", "update", "del" })
        {
            if (op == "del" && value.Length == 0) continue;
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.SetGroupMemberMuteAsync("g", new()
            {
                members = [new() { member_openid = "m", op = op, mute_expire_at = value }]
            }));
        }
        Assert.Empty(server.Calls);
    }

    /// <summary>正确的显式到期时间原样发送，不丢失高精度小数、偏移或可选字段的区别；解除禁言可传空串。</summary>
    /// <returns>在模拟 HTTP 正文中核对各入口保留的时间值后完成。</returns>
    [Fact]
    public async Task GroupExpirationPreservesFractionOffsetsAndUnmuteOptions()
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var client = new BotClient("offline-app", "offline-secret", http);
        var api = client.Api;
        const string create = "2032-02-29T01:02:03.123456789+08:30", update = "2032-02-29T01:02:03-05:00";
        server.Enqueue("""{"strategy_id":"s","is_enable":"on"}""");
        await api.CreateGroupJoinStrategyAsync(new() { group_ids = [42], expire_at = create }, "offline-token");
        server.Enqueue("""{"is_enable":"on"}""");
        await api.UpdateGroupJoinStrategyAsync("s", new() { expire_at = update }, "offline-token");
        server.Enqueue("{}");
        await api.SetGroupMemberMuteAsync("g", new() { members = [
            new() { member_openid = "a", op = "add", mute_expire_at = "2032-02-29T00:00:00Z" },
            new() { member_openid = "b", op = "update", mute_expire_at = create },
            new() { member_openid = "c", op = "del", mute_expire_at = "" },
            new() { member_openid = "d", op = "del" }] }, "offline-token");
        Assert.Equal(3, server.Calls.Count);
        using var createBody = JsonDocument.Parse(server.Calls[0].Body!);
        using var updateBody = JsonDocument.Parse(server.Calls[1].Body!);
        using var muteBody = JsonDocument.Parse(server.Calls[2].Body!);
        Assert.Equal(create, createBody.RootElement.GetProperty("expire_at").GetString());
        Assert.Equal(update, updateBody.RootElement.GetProperty("expire_at").GetString());
        var members = muteBody.RootElement.GetProperty("members");
        Assert.Equal("2032-02-29T00:00:00Z", members[0].GetProperty("mute_expire_at").GetString());
        Assert.Equal(create, members[1].GetProperty("mute_expire_at").GetString());
        Assert.Equal("", members[2].GetProperty("mute_expire_at").GetString());
        Assert.False(members[3].TryGetProperty("mute_expire_at", out _));
    }

    /// <summary>逐端点比较同步/异步的协议约定；空白令牌换取一次，显式令牌不换取，错误不重试。</summary>
    /// <param name="id">本期 W 编号。</param>
    /// <param name="method">预期 HTTP 方法。</param>
    /// <param name="path">用测试标识发出的路径。</param>
    /// <param name="body">预期完整 JSON 正文；null 表示无正文。</param>
    /// <param name="reply">平台文档的成功形状。</param>
    /// <returns>两种入口的传输和回执均检查后完成。</returns>
    [Theory]
    [InlineData(10, "PUT", "/v2/menu", """{"menu":{"items":[{"name":"Flag","type":"switch","switch":{"switch_id":"a","default":false}}]}}""", """{"version":2}""")]
    [InlineData(11, "POST", "/v2/panels", """{"scope":"group","target_type":"specific","group_openids":["g"],"panel":{"items":[{"type":"command","only_admin":true}]}}""", """{"panel_id":"new-p"}""")]
    [InlineData(12, "PUT", "/v2/panels/panel/target", """{"op":"del","user_openids":["u"]}""", """{}""")]
    [InlineData(13, "PUT", "/v2/panels/panel", """{"panel":{"remark":"r"}}""", """{"version":4}""")]
    [InlineData(14, "DELETE", "/v2/panels/panel", null, """{}""")]
    [InlineData(19, "POST", "/v2/generate_url_link", """{"callback_data":"tag"}""", """{"data":{"url":"https://example.invalid/app"}}""")]
    [InlineData(20, "POST", "/v2/groups/group/batch_remove_members", """{"member_openids":["m"]}""", """{"remove_members_result":"success"}""")]
    [InlineData(21, "POST", "/v2/groups/group/approval_join_request/member", """{"op":"decline","join_request_id":"j","reject_reason":"r","add_to_member_blacklist":true}""", """{}""")]
    [InlineData(22, "POST", "/v2/groups/join_approval_strategy", """{"group_ids":[18446744073709551615],"is_enable":"on"}""", """{"strategy_id":"s","is_enable":"on","expire_at":"2030-01-01T01:01:00Z"}""")]
    [InlineData(23, "PATCH", "/v2/groups/join_approval_strategy/strategy", """{"is_enable":"off","group_action":{"op":"add","group_openids":["g"]}}""", """{"is_enable":"off","expire_at":"2030-01-01T01:01:00Z"}""")]
    [InlineData(24, "POST", "/v2/groups/join_approval_strategy/strategy/execute", """{}""", """{}""")]
    [InlineData(25, "POST", "/v2/groups/join_approval_strategy/strategy/whitelist_users", """{"op":"add","whitelist_users":["123456"]}""", """{"strategy_id":"s","whitelist_user_count":1,"updated_at":"2030-01-01T01:01:00Z"}""")]
    [InlineData(26, "DELETE", "/v2/groups/join_approval_strategy/strategy", """{}""", """{}""")]
    [InlineData(27, "POST", "/v2/groups/group/member_blacklist", """{"op":"del","member_openids":["m"]}""", """{"fail_openids":["m"]}""")]
    [InlineData(28, "POST", "/v2/groups/group/restrict_chat_setting", """{"members":[{"op":"del","member_openid":"m","mute_expire_at":""}]}""", """{}""")]
    public async Task OperationContracts(int id, string method, string path, string? body, string reply)
    {
        foreach (bool sync in new[] { false, true })
        {
            using var server = new QueryServer();
            using var http = new HttpClient(server);
            await using var client = new BotClient("offline-app", "offline-secret", http);
            foreach (string token in new[] { "explicit-token", " " })
            {
                int count = server.Calls.Count;
                if (token == " ") server.Enqueue("""{"access_token":"fresh-token","expires_in":60}""");
                server.Enqueue(reply);
                var receipt = await CallAsync(client.Api, id, sync, token);
                Assert.Equal(count + (token == " " ? 2 : 1), server.Calls.Count);
                if (token == " ") Assert.Equal(GatewayFixture.TokenUrl, server.Calls[count].Url);
                var call = server.Calls.Last();
                Assert.Equal(method, call.Method);
                Assert.Equal("https://api.bot.qq.com" + path, call.Url);
                Assert.Equal(token == " " ? "QQBot fresh-token" : "QQBot explicit-token", call.Authorization);
                if (body is null) Assert.Null(call.Body);
                else
                {
                    Assert.Equal("application/json", call.ContentType);
                    using var expected = JsonDocument.Parse(body);
                    using var actual = JsonDocument.Parse(call.Body!);
                    Assert.Equal(JsonSerializer.Serialize(expected.RootElement), JsonSerializer.Serialize(actual.RootElement));
                }
                if (receipt != null) Assert.Equal(reply, receipt.realJsonstring);
                if (id == 27) Assert.Equal("m", Assert.Single(Assert.IsType<GroupBlacklistUpdatedResponse>(receipt).FailOpenIds!));
            }

            int before = server.Calls.Count;
            server.Enqueue("""{"message":"must-not-log"}""", HttpStatusCode.Forbidden);
            var denied = await Assert.ThrowsAsync<BotApiException>(() => CallAsync(client.Api, id, sync, "token"));
            Assert.DoesNotContain("must-not-log", denied.ToString());
            server.Enqueue("""{"code":40030006}""");
            await Assert.ThrowsAsync<BotApiException>(() => CallAsync(client.Api, id, sync, "token"));
            if (reply != "{}")
            {
                server.Enqueue("{}");
                await Assert.ThrowsAsync<BotApiException>(() => CallAsync(client.Api, id, sync, "token"));
            }
            Assert.Equal(before + (reply == "{}" ? 2 : 3), server.Calls.Count);
        }
    }

    /// <summary>空 ID、冲突的目标、越界名单、无效操作等不会先换令牌或修改状态。</summary>
    /// <returns>全部本地参数拒绝均已观察时完成。</returns>
    [Fact]
    public async Task InvalidOperationArgumentsSendNothing()
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var client = new BotClient("offline-app", "offline-secret", http);
        var api = client.Api;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateGlobalMenuAsync(new() { menu = new() { items = [new() { type = "link", link = "http://example.invalid" }] } }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateCommandPanelAsync(new() { scope = "channel", target_type = "specific", panel = new() }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateCommandPanelTargetsAsync("panel", new() { op = "add", group_openids = ["g"], user_openids = ["u"] }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateCommandPanelAsync("", new() { panel = new() }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.DeleteCommandPanelAsync(" "));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GenerateBotShareLinkAsync(new() { callback_data = new string('a', 33) }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.RemoveGroupMembersAsync("g", new() { member_openids = Enumerable.Repeat("m", 21).ToArray() }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.ReviewGroupJoinRequestAsync("g", "m", new() { op = "approve", reject_reason = "declined" }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateGroupJoinStrategyAsync(new() { group_ids = [1], group_openids = ["g"] }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateGroupJoinStrategyAsync("s", new() { is_enable = "yes" }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.ExecuteGroupJoinStrategyAsync(" "));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateGroupStrategyWhitelistAsync("s", new() { op = "del", whitelist_users = [] }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.DeleteGroupJoinStrategyAsync(""));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateGroupBlacklistAsync("g", new() { op = "all", member_openids = ["m"] }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.SetGroupMemberMuteAsync("g", new() { members = [new() { op = "del", member_openid = " " }] }));
        Assert.Empty(server.Calls);
    }

    /// <summary>检查部分失败、成功标志、嵌套数据和重复赋值不继承旧字段。</summary>
    [Fact]
    public void ReusedOperationResponsesClearPreviousFields()
    {
        var blacklist = new GroupBlacklistUpdatedResponse { realJsonstring = """{"fail_openids":["a",false,"b"]}""" };
        Assert.Equal(new[] { "a", "b" }, blacklist.FailOpenIds);
        Assert.False(blacklist.IsSuccess);
        blacklist.realJsonstring = """{"fail_openids":[]}""";
        Assert.True(blacklist.IsSuccess);
        Assert.Empty(blacklist.FailOpenIds!);
        var removed = new GroupMembersRemovedResponse { realJsonstring = """{"remove_members_result":"failed"}""" };
        Assert.False(removed.IsSuccess);
        var shared = new BotShareLinkResponse { realJsonstring = """{"data":{"url":"https://example.invalid/a"}}""" };
        Assert.Equal("https://example.invalid/a", shared.Data?.Url);
        shared.realJsonstring = """{"data":{"url":7}}""";
        Assert.Null(shared.Data?.Url);
        Assert.False(shared.IsSuccess);
    }

    /// <summary>用同一批合成业务参数调用真实的公开同步或异步入口。</summary>
    /// <param name="api">由模拟客户端持有的管理器。</param>
    /// <param name="id">操作编号。</param>
    /// <param name="sync">是否实际阻塞调用同步入口。</param>
    /// <param name="token">本次调用的原始令牌或空白。</param>
    /// <returns>平台回执；不返回业务数据时为 null。</returns>
    private static async Task<OperationResponse?> CallAsync(BotApiManager api, int id, bool sync, string token)
    {
        switch (id)
        {
            case 10:
            {
                var body = new BotMenuRequest { menu = new() { items = [new() { name = "Flag", type = "switch", @switch = new() { switch_id = "a", @default = false } }] } };
                return sync ? api.UpdateGlobalMenu(body, token) : await api.UpdateGlobalMenuAsync(body, token);
            }
            case 11:
            {
                var body = new CreatePanelRequest { scope = "group", target_type = "specific", group_openids = ["g"], panel = new() { items = [new() { type = "command", only_admin = true }] } };
                return sync ? api.CreateCommandPanel(body, token) : await api.CreateCommandPanelAsync(body, token);
            }
            case 12:
            {
                var body = new PanelTargetsRequest { op = "del", user_openids = ["u"] };
                if (sync) api.UpdateCommandPanelTargets("panel", body, token); else await api.UpdateCommandPanelTargetsAsync("panel", body, token);
                return null;
            }
            case 13:
            {
                var body = new UpdatePanelRequest { panel = new() { remark = "r" } };
                return sync ? api.UpdateCommandPanel("panel", body, token) : await api.UpdateCommandPanelAsync("panel", body, token);
            }
            case 14:
            {
                if (sync) api.DeleteCommandPanel("panel", token); else await api.DeleteCommandPanelAsync("panel", token);
                return null;
            }
            case 19:
            {
                var body = new BotShareLinkRequest { callback_data = "tag" };
                return sync ? api.GenerateBotShareLink(body, token) : await api.GenerateBotShareLinkAsync(body, token);
            }
            case 20:
            {
                var body = new RemoveGroupMembersRequest { member_openids = ["m"] };
                return sync ? api.RemoveGroupMembers("group", body, token) : await api.RemoveGroupMembersAsync("group", body, token);
            }
            case 21:
            {
                var body = new GroupJoinReviewRequest { op = "decline", join_request_id = "j", reject_reason = "r", add_to_member_blacklist = true };
                if (sync) api.ReviewGroupJoinRequest("group", "member", body, token); else await api.ReviewGroupJoinRequestAsync("group", "member", body, token);
                return null;
            }
            case 22:
            {
                var body = new CreateGroupStrategyRequest { group_ids = [18446744073709551615ul], is_enable = "on" };
                return sync ? api.CreateGroupJoinStrategy(body, token) : await api.CreateGroupJoinStrategyAsync(body, token);
            }
            case 23:
            {
                var body = new UpdateGroupStrategyRequest { is_enable = "off", group_action = new() { op = "add", group_openids = ["g"] } };
                return sync ? api.UpdateGroupJoinStrategy("strategy", body, token) : await api.UpdateGroupJoinStrategyAsync("strategy", body, token);
            }
            case 24:
            {
                if (sync) api.ExecuteGroupJoinStrategy("strategy", token); else await api.ExecuteGroupJoinStrategyAsync("strategy", token);
                return null;
            }
            case 25:
            {
                var body = new StrategyWhitelistRequest { op = "add", whitelist_users = ["123456"] };
                return sync ? api.UpdateGroupStrategyWhitelist("strategy", body, token) : await api.UpdateGroupStrategyWhitelistAsync("strategy", body, token);
            }
            case 26:
            {
                if (sync) api.DeleteGroupJoinStrategy("strategy", token); else await api.DeleteGroupJoinStrategyAsync("strategy", token);
                return null;
            }
            case 27:
            {
                var body = new GroupBlacklistRequest { op = "del", member_openids = ["m"] };
                return sync ? api.UpdateGroupBlacklist("group", body, token) : await api.UpdateGroupBlacklistAsync("group", body, token);
            }
            case 28:
            {
                var body = new GroupMuteRequest { members = [new() { op = "del", member_openid = "m", mute_expire_at = "" }] };
                if (sync) api.SetGroupMemberMute("group", body, token); else await api.SetGroupMemberMuteAsync("group", body, token);
                return null;
            }
            default: throw new ArgumentOutOfRangeException(nameof(id));
        }
    }
}
