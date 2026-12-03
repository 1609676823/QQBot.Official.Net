using System.Net;
using System.Text.Json;
using QQBot.Official.Net.Api;
using QQBot.Official.Net.Models.Messages;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>对照普通文本被动回复的四个 HTTP 路由检查同步和异步契约；只使用合成令牌和本地 HTTP 替身。</summary>
public sealed class TextReplyTests
{
    /// <summary>逐场景验证显式令牌、空白令牌、业务参数与失败边界：不误报成功，不后台重试，不在异常里泄露回复或凭据。</summary>
    /// <param name="scene">用户、群、文字子频道或频道私信。</param>
    /// <param name="path">该场景的官方路径，直接断言实际 POST 请求。</param>
    /// <returns>同步和异步两种调用均按同一输入执行完后完成的任务。</returns>
    [Theory]
    [InlineData("user", "/v2/users/dest/messages")]
    [InlineData("group", "/v2/groups/dest/messages")]
    [InlineData("channel", "/channels/dest/messages")]
    [InlineData("dm", "/dms/dest/messages")]
    public async Task ReplyValidatesBeforeAuthenticationAndRejectsFailureWithoutRetry(string scene, string path)
    {
        foreach (var sync in new[] { false, true })
        {
            const string token = "reply-test-token", secret = "reply-test-secret", text = "only-for-the-destination";
            const string exchange = """{"access_token":"reply-exchanged","expires_in":3600}""";
            const string success = """{ "id":"new-message" }""";
            var server = new QueryServer();
            using var http = new HttpClient(server);
            await using var client = new BotClient("reply-test-app", secret, http);
            var api = client.Api;
            await Assert.ThrowsAnyAsync<ArgumentException>(() => ReplyAsync(api, scene, sync, " ", "source-id", text, null));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => ReplyAsync(api, scene, sync, "dest", "", text, null));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => ReplyAsync(api, scene, sync, "dest", "source-id", " \t", null));
            if (scene is "user" or "group")
                await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => ReplyAsync(api, scene, sync, "dest", "source-id", text, null, 0));
            Assert.Empty(server.Calls);

            server.Enqueue(success);
            await ReplyAsync(api, scene, sync, "dest", "source-id", text, token);
            var call = Assert.Single(server.Calls);
            Assert.Equal("POST", call.Method);
            Assert.Equal("https://api.bot.qq.com" + path, call.Url);
            Assert.Equal("QQBot " + token, call.Authorization);
            Assert.Null(http.DefaultRequestHeaders.Authorization);
            using var posted = JsonDocument.Parse(call.Body!);
            Assert.Equal(text, posted.RootElement.GetProperty("content").GetString());
            Assert.Equal("source-id", posted.RootElement.GetProperty("msg_id").GetString());
            if (scene is "user" or "group") Assert.Equal(7, posted.RootElement.GetProperty("msg_seq").GetInt32());
            else Assert.False(posted.RootElement.TryGetProperty("msg_seq", out _));

            server.Enqueue(exchange);
            server.Enqueue(success);
            await ReplyAsync(api, scene, sync, "dest", "source-id", text, " \t");
            Assert.Equal(3, server.Calls.Count);
            Assert.Equal(GatewayFixture.TokenUrl, server.Calls[1].Url);
            Assert.Null(server.Calls[1].Authorization);
            using var credentials = JsonDocument.Parse(server.Calls[1].Body!);
            Assert.Equal("reply-test-app", credentials.RootElement.GetProperty("appId").GetString());
            Assert.Equal(secret, credentials.RootElement.GetProperty("clientSecret").GetString());
            Assert.Equal(call.Url, server.Calls[2].Url);
            Assert.Equal("QQBot reply-exchanged", server.Calls[2].Authorization);

            foreach (var (status, response) in new[]
            {
                (HttpStatusCode.Forbidden, """{"message":"response-secret","id":"not-sent"}"""),
                (HttpStatusCode.OK, """{"id":"not-sent","code":304023,"message":"response-secret"}"""),
                (HttpStatusCode.OK, """{"id":"not-sent","code":"invalid","message":"response-secret"}"""),
                (HttpStatusCode.OK, """{"ID":"wrong-case","message":"response-secret"}"""),
                (HttpStatusCode.OK, """{"id":123}"""), (HttpStatusCode.OK, """{"id":"  "}"""),
                (HttpStatusCode.OK, "{invalid-json"), (HttpStatusCode.OK, "[]")
            })
            {
                int before = server.Calls.Count;
                server.Enqueue(response, status);
                var error = await Assert.ThrowsAsync<BotApiException>(() => ReplyAsync(api, scene, sync, "dest", "source-id", text, token));
                Assert.Equal(before + 1, server.Calls.Count);
                Assert.Equal(call.Url, server.Calls.Last().Url);
                foreach (var sensitive in new[] { token, secret, text, "response-secret" })
                    Assert.DoesNotContain(sensitive, error.ToString());
            }
            int beforeExchange = server.Calls.Count;
            server.Enqueue("{}", HttpStatusCode.Unauthorized);
            await Assert.ThrowsAsync<BotAuthenticationException>(() => ReplyAsync(api, scene, sync, "dest", "source-id", text, null));
            Assert.Equal(beforeExchange + 1, server.Calls.Count);
            Assert.Equal(GatewayFixture.TokenUrl, server.Calls.Last().Url);
        }
    }

    /// <summary>读取真实回执字段，保留包含扩展键的原文，不将原文重新发布为可序列化字段；复用模型时清除上次响应。</summary>
    [Fact]
    public void ReceiptModelsSeparateRawTextFromTypedFieldsAndResetOnReuse()
    {
        const string qqJson = """{ "id":"qq-id", "timestamp":"2026-11-30", "ext_info":{"ref_idx":"ref-1"}, "extension":"only-in-input" }""";
        var qq = new QQTextReplyResponse { realJsonstring = qqJson };
        Assert.Equal(qqJson, qq.realJsonstring);
        Assert.Equal("qq-id", qq.Id);
        Assert.Equal("ref-1", qq.ExtInfo?.RefIdx);
        var serialized = JsonSerializer.Serialize(qq);
        Assert.DoesNotContain("realJsonstring", serialized);
        Assert.DoesNotContain("only-in-input", serialized);
        using var json = JsonDocument.Parse(serialized);
        Assert.Equal("ref-1", json.RootElement.GetProperty("ext_info").GetProperty("ref_idx").GetString());
        qq.DeserializeRequest("""{"id":"again","ext_info":false}""");
        Assert.Null(qq.ExtInfo);
        Assert.Equal("again", qq.Id);
        qq.realJsonstring = "{invalid";
        Assert.Equal("{invalid", qq.realJsonstring);
        Assert.Null(qq.Id);

        const string channelJson = """{ "id":"dm-id", "guild_id":"guild", "channel_id":"channel", "timestamp":"2026-11-30", "content":"原文", "extension":"only-in-input" }""";
        var channel = new ChannelTextReplyResponse { realJsonstring = channelJson };
        Assert.Equal(channelJson, channel.realJsonstring);
        Assert.Equal("channel", channel.ChannelId);
        Assert.Equal("guild", channel.GuildId);
        Assert.Equal("dm-id", channel.Id);
        Assert.Equal("原文", channel.Content);
        var channelOut = JsonSerializer.Serialize(channel);
        Assert.DoesNotContain("realJsonstring", channelOut);
        Assert.DoesNotContain("only-in-input", channelOut);
        channel.DeserializeRequest("""{"id":"another","content":{},"ChannelId":"wrong-case"}""");
        Assert.Equal("another", channel.Id);
        Assert.Null(channel.ChannelId);
        Assert.Null(channel.GuildId);
        Assert.Null(channel.Content);
    }

    /// <summary>用同一组业务值显式调用每个接口的一对公开签名，不通过反射生成路径或请求正文。</summary>
    /// <param name="api">使用内存传输的本实例 API。</param>
    /// <param name="scene">被测回复场景。</param>
    /// <param name="sync">是否阻塞调用同步入口。</param>
    /// <param name="destination">被动回复的会话标识。</param>
    /// <param name="id">入站消息 ID。</param>
    /// <param name="content">调用者发送的普通文本。</param>
    /// <param name="token">原始令牌或留空以单次换取。</param>
    /// <param name="sequence">QQ 用户和群的回复序号；频道不传。</param>
    /// <returns>本次调用结束时完成，保留 SDK 成功或异常结果。</returns>
    private static async Task ReplyAsync(BotApiManager api, string scene, bool sync, string destination, string id,
        string content, string? token, int sequence = 7)
    {
        switch (scene)
        {
            case "user":
                if (sync) api.ReplyToUser(destination, id, content, sequence, token);
                else await api.ReplyToUserAsync(destination, id, content, sequence, token);
                break;
            case "group":
                if (sync) api.ReplyToGroup(destination, id, content, sequence, token);
                else await api.ReplyToGroupAsync(destination, id, content, sequence, token);
                break;
            case "channel":
                if (sync) api.ReplyToChannel(destination, id, content, token);
                else await api.ReplyToChannelAsync(destination, id, content, token);
                break;
            case "dm":
                if (sync) api.ReplyToDirectMessage(destination, id, content, token);
                else await api.ReplyToDirectMessageAsync(destination, id, content, token);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(scene));
        }
    }
}
