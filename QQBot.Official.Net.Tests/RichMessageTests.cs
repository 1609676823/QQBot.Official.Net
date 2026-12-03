using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using QQBot.Official.Net.Models.Messages;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>离线验证四个既有发送端点的扩展能力：不把主动、被动、审核与发送成功混为一谈。</summary>
public sealed class RichMessageTests
{
    /// <summary>单聊及群发出与 msg_type 匹配的正文，不自动补成被动消息或串用单聊字段。</summary>
    /// <param name="kind">平台规定的消息种类。</param>
    /// <param name="key">对应的实际 JSON 业务字段。</param>
    /// <returns>检查合成 HTTP 请求及其回执后完成。</returns>
    [Theory]
    [InlineData(0, "content")]
    [InlineData(2, "markdown")]
    [InlineData(6, "input_notify")]
    [InlineData(7, "media")]
    [InlineData(8, "card")]
    public async Task QQContentAndReplyContextsAreSentOnTheSelectedRoute(int kind, string key)
    {
        foreach (var single in kind == 6 ? new[] { true } : new[] { false, true })
        {
            var server = new QueryServer();
            using var http = new HttpClient(server);
            await using var client = new BotClient("fixture", "offline-only", http);
            var m = new QQMessageRequest { msg_type = kind };
            switch (kind)
            {
                case 0: m.content = "你好"; if (single) m.is_wakeup = true; break;
                case 2:
                    m.markdown = new() { content = "# title" }; m.keyboard = new() { id = "registered" };
                    m.event_id = "event-1"; break;
                case 6: m.input_notify = new() { input_type = 1, input_second = 60 }; break;
                case 7: m.media = new() { file_info = "upload-receipt" }; m.msg_id = "original"; m.msg_seq = 2; break;
                case 8: m.card = new() { type = "tuwen", content = new() { title = "T", description = "D",
                    url = "https://example.invalid/card", pic_url = "https://example.invalid/image" } };
                    m.message_reference = new() { message_id = "REFIDX_1" }; break;
            }
            const string response = """{ "id":"created", "ext_info":{"ref_idx":"r"} }""";
            server.Enqueue(response);
            var receipt = single ? await client.Api.ReplyToUserAsync("one", m, "stub") : client.Api.ReplyToGroup("one", m, "stub");
            Assert.Equal("created", receipt.Id); Assert.Equal("r", receipt.ExtInfo!.RefIdx); Assert.Equal(response, receipt.realJsonstring);
            var call = Assert.Single(server.Calls);
            Assert.Equal("POST", call.Method); Assert.Equal("QQBot stub", call.Authorization);
            Assert.Equal("https://api.bot.qq.com/v2/" + (single ? "users" : "groups") + "/one/messages", call.Url);
            using var json = JsonDocument.Parse(call.Body!);
            var root = json.RootElement;
            Assert.Equal(kind, root.GetProperty("msg_type").GetInt32());
            Assert.True(root.TryGetProperty(key, out _));
            Assert.Equal(kind == 2, root.TryGetProperty("event_id", out _));
            Assert.Equal(kind == 7, root.TryGetProperty("msg_id", out _));
            Assert.Equal(kind == 0 && single, root.TryGetProperty("is_wakeup", out _));
            if (kind == 2) Assert.Equal("registered", root.GetProperty("keyboard").GetProperty("id").GetString());
            if (kind == 8) Assert.Equal("REFIDX_1", root.GetProperty("message_reference").GetProperty("message_id").GetString());
        }
    }

    /// <summary>输入状态持续时间可省略；不写 0，不把输入提示变成普通文本。</summary>
    /// <returns>离线一次请求返回并检查字段省略。</returns>
    [Fact]
    public async Task OptionalInputDurationIsNotSerializedAsZero()
    {
        var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var client = new BotClient("fixture", "offline-only", http);
        server.Enqueue("""{"id":"typing"}""");
        await client.Api.ReplyToUserAsync("one", new QQMessageRequest { msg_type = 6, input_notify = new() { input_type = 1 } }, "stub");
        using var posted = JsonDocument.Parse(Assert.Single(server.Calls).Body!);
        Assert.False(posted.RootElement.GetProperty("input_notify").TryGetProperty("input_second", out _));
    }

    /// <summary>无效上下文或内容组合必须在换凭证之前失败，不能意外执行主动推送。</summary>
    /// <returns>完成并确认假服务器未收到请求。</returns>
    [Fact]
    public async Task InvalidDraftNeverExchangesOrSends()
    {
        var server = new QueryServer(); using var http = new HttpClient(server);
        await using var client = new BotClient("fixture", "offline-only", http);
        foreach (var m in new[] {
            new QQMessageRequest { msg_type = 6, input_notify = new() {input_type = 1, input_second = 61} },
            new QQMessageRequest { msg_type = 0, content = "x", event_id = "e", msg_id = "m" },
            new QQMessageRequest { msg_type = 2, markdown = new() {content = "x"}, content = "conflict" },
            new QQMessageRequest { msg_type = 7, media = new() },
            new QQMessageRequest { msg_type = 2, markdown = new() {content = "body", @params = []} },
            new QQMessageRequest { content = "x", event_id = "e", is_wakeup = true },
            new QQMessageRequest { content = "x", msg_id = " " } })
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Api.ReplyToUserAsync("one", m));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Api.ReplyToGroupAsync("one", new() { content = "x", is_wakeup = true }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Api.ReplyToChannelAsync("one", new ChannelMessageRequest()));
        Assert.Empty(server.Calls);
    }

    /// <summary>频道 JSON 支持主动图片和按事件回复的 Markdown；单聊自定义键盘保留嵌套的布局。</summary>
    /// <returns>核对请求实际正文及三个离线回执后完成。</returns>
    [Fact]
    public async Task ChannelImageAndMarkdownAndCustomKeyboardPreserveWireFields()
    {
        var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var client = new BotClient("fixture", "offline-only", http);
        for (int i = 0; i < 3; i++) server.Enqueue("""{"id":"sent"}""");
        client.Api.ReplyToChannel("c", new ChannelMessageRequest { image = "https://example.invalid/p" }, token: "stub");
        await client.Api.ReplyToDirectMessageAsync("dm", new ChannelMessageRequest {
            event_id = "evt", markdown = new() { custom_template_id = "template",
                @params = [new JsonObject { ["key"] = "x", ["values"] = new JsonArray("caption") }] }
        }, "stub");
        await client.Api.ReplyToUserAsync("u", new QQMessageRequest { msg_type = 2, markdown = new() { content = "md" },
            keyboard = new() { content = JsonNode.Parse("""{"rows":[{"buttons":[{"id":"view","render_data":{"label":"打开","visited_label":"已打开","style":1},"action":{"type":0,"permission":{"type":2},"data":"https://example.invalid/view","unsupport_tips":"请升级客户端"}}]}]}""")!.AsObject() }
        }, "stub");
        using var image = JsonDocument.Parse(server.Calls[0].Body!);
        Assert.Equal("https://example.invalid/p", image.RootElement.GetProperty("image").GetString());
        Assert.False(image.RootElement.TryGetProperty("msg_id",out _));
        using var dm = JsonDocument.Parse(server.Calls[1].Body!);
        Assert.Equal("caption", dm.RootElement.GetProperty("markdown").GetProperty("params")[0].GetProperty("values")[0].GetString());
        Assert.Equal("evt",dm.RootElement.GetProperty("event_id").GetString());
        using var user = JsonDocument.Parse(server.Calls[2].Body!);
        Assert.Equal("view",user.RootElement.GetProperty("keyboard").GetProperty("content").GetProperty("rows")[0]
            .GetProperty("buttons")[0].GetProperty("id").GetString());
        Assert.All(server.Calls, c => Assert.Equal("application/json", c.ContentType));
    }

    /// <summary>频道返回待审核时必须有真实审核 ID，不能交付消息 ID；普通失败不刷新令牌。</summary>
    /// <param name="status">模拟平台 HTTP 状态码。</param>
    /// <param name="code">两个官方审核状态。</param>
    /// <returns>校验一次有效回执与后续拒绝。</returns>
    [Theory]
    [InlineData(200, 304023)]
    [InlineData(400, 304024)]
    public async Task AuditResultIsNotASentMessage(int status, int code)
    {
        var server = new QueryServer(); using var http = new HttpClient(server);
        await using var client = new BotClient("fixture", "offline-only", http);
        var json = JsonSerializer.Serialize(new { code, id = "not-a-sent-message", data = new { message_audit = new { audit_id = "audit" } } });
        server.Enqueue(json, (HttpStatusCode)status);
        var request = new ChannelMessageRequest { embed = new JsonObject { ["title"] = "t" }, event_id = "e" };
        var result = await client.Api.ReplyToDirectMessageAsync("dm-session", request, "stub");
        Assert.Equal("audit",result.Data?.MessageAudit?.AuditId);
        Assert.True(result.IsPendingAudit); Assert.Null(result.Id); Assert.Equal("audit", result.AuditId); Assert.Equal(json, result.realJsonstring);
        Assert.EndsWith("/dms/dm-session/messages", Assert.Single(server.Calls).Url);
        Assert.Equal("application/json", server.Calls[0].ContentType);
        server.Enqueue("""{"code":304023,"id":"fake"}""", (HttpStatusCode)status);
        await Assert.ThrowsAsync<BotApiException>(() => client.Api.ReplyToDirectMessageAsync("dm-session",request,"stub"));
        server.Enqueue(json, HttpStatusCode.Forbidden);
        await Assert.ThrowsAsync<BotApiException>(() => client.Api.ReplyToDirectMessageAsync("dm-session",request,"stub"));
        Assert.Equal(3,server.Calls.Count);
    }

    /// <summary>子频道 multipart 含二进制和嵌套 JSON 文本，使用同一目标且只换一次令牌。</summary>
    /// <returns>完成一次本地图片发送并核对表单。</returns>
    [Fact]
    public async Task ChannelUsesMultipartOnlyForBinaryUpload()
    {
        var server = new QueryServer(); using var http = new HttpClient(server);
        await using var client = new BotClient("fixture","offline-only",http);
        server.Enqueue("""{"access_token":"test-only","expires_in":90}""");
        server.Enqueue("""{"id":"sent"}""");
        var m = new ChannelMessageRequest { content = "caption", ark = new JsonObject { ["template_id"] = 1 },
            message_reference = new() { message_id = "prior", ignore_get_message_error = true } };
        var result = await client.Api.ReplyToChannelAsync("room", m, file_image: new byte[] { 65, 66, 67 });
        Assert.False(result.IsPendingAudit); Assert.Equal("sent",result.Id);
        Assert.Equal(2,server.Calls.Count);
        var call = server.Calls[1]; Assert.EndsWith("/channels/room/messages",call.Url);
        Assert.Equal("multipart/form-data",call.ContentType); Assert.Contains("file_image",call.Body);
        Assert.Contains("ABC",call.Body); Assert.Contains("""{"template_id":1}""",call.Body);
        Assert.Contains("\"ignore_get_message_error\":true",call.Body);
        Assert.DoesNotContain("msg_type",call.Body);
    }
}
