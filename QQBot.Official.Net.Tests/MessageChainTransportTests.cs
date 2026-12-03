using System.Net.Http.Headers;
using System.Text.Json;
using QQBot.Official.Net.Models.Messages;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>验证公开消息链入口实际提交的传输，而非仅检查编译后的请求模型；所有响应来自内存替身。</summary>
public sealed class MessageChainTransportTests
{
    /// <summary>子频道链的说明与本地图片位于同一个 multipart，保留图片字节和被动回复标识，不另发文本或上传。</summary>
    /// <returns>逐项核对表单的名字、内容与唯一业务请求后完成。</returns>
    [Fact]
    public async Task ChannelChainSendsCaptionAndFileInOneMultipart()
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", "offline-secret", http);
        server.Enqueue("""{"id":"channel-receipt"}""");
        // QueryServer 用 UTF-8 记录整个表单；这组含 NUL 的测试字节可无损回读。
        byte[] fileBytes = [0, 1, 65, 127];
        var chain = new MessageChain().Text("图片说明").ImageFile(fileBytes);
        var receipt = await bot.Api.ReplyToChannelAsync("text room", "incoming", chain, token: "explicit-token");
        Assert.False(receipt.IsPendingAudit);
        Assert.Equal("channel-receipt", receipt.Id);
        var call = Assert.Single(server.Calls);
        Assert.Equal("POST", call.Method);
        Assert.Equal("https://api.bot.qq.com/channels/text%20room/messages", call.Url);
        Assert.Equal("QQBot explicit-token", call.Authorization);
        Assert.Equal("multipart/form-data", call.ContentType);

        string body = call.Body!;
        var boundary = body.Substring(0, body.IndexOf("\r\n", StringComparison.Ordinal));
        Assert.StartsWith("--", boundary);
        var fields = new Dictionary<string, (string? FileName, string Payload)>();
        foreach (var raw in body.Split(new[] { boundary }, StringSplitOptions.None).Skip(1).TakeWhile(s => !s.StartsWith("--", StringComparison.Ordinal)))
        {
            Assert.StartsWith("\r\n", raw);
            Assert.EndsWith("\r\n", raw);
            var split = raw.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            Assert.True(split > 2);
            var headers = raw.Substring(2, split - 2).Split(new[] { "\r\n" }, StringSplitOptions.None);
            const string prefix = "Content-Disposition:";
            string line = Assert.Single(headers, s => s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            var disposition = ContentDispositionHeaderValue.Parse(line.Substring(prefix.Length).Trim());
            Assert.Equal("form-data", disposition.DispositionType);
            string payload = raw.Substring(split + 4, raw.Length - (split + 4) - 2);
            fields.Add(disposition.Name!.Trim('"'), (disposition.FileName?.Trim('"'), payload));
        }
        Assert.Equal(3, fields.Count);
        Assert.Equal("图片说明", fields["content"].Payload);
        Assert.Equal("incoming", fields["msg_id"].Payload);
        Assert.False(string.IsNullOrWhiteSpace(fields["file_image"].FileName));
        Assert.Equal(fileBytes, System.Text.Encoding.UTF8.GetBytes(fields["file_image"].Payload));
    }

    /// <summary>直接传 List 且省略 token：先以所属客户端凭据换取一次令牌，再用该令牌提交一次完整单聊回复。</summary>
    /// <returns>两个按序请求、业务正文与最终消息标识均检查后完成。</returns>
    [Fact]
    public async Task UserMessageListExchangesTokenThenSendsExactlyOnce()
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", "offline-secret", http);
        server.Enqueue("""{"access_token":"issued-once","expires_in":120}""");
        server.Enqueue("""{"id":"sent-once"}""");
        var parts = new List<MessageSegment> { MessageSegment.Text("前"), MessageSegment.Text("后") };
        var result = await bot.Api.ReplyToUserAsync("user", "incoming", parts);
        Assert.Equal("sent-once", result.Id);
        Assert.Equal(2, server.Calls.Count);
        var exchange = server.Calls[0];
        Assert.Equal("POST", exchange.Method);
        Assert.Equal(GatewayFixture.TokenUrl, exchange.Url);
        Assert.Null(exchange.Authorization);
        using var credentials = JsonDocument.Parse(exchange.Body!);
        Assert.Equal("offline-app", credentials.RootElement.GetProperty("appId").GetString());
        Assert.Equal("offline-secret", credentials.RootElement.GetProperty("clientSecret").GetString());
        var send = server.Calls[1];
        Assert.Equal("POST", send.Method);
        Assert.Equal("https://api.bot.qq.com/v2/users/user/messages", send.Url);
        Assert.Equal("QQBot issued-once", send.Authorization);
        Assert.Equal("application/json", send.ContentType);
        using var json = JsonDocument.Parse(send.Body!);
        Assert.Equal(0, json.RootElement.GetProperty("msg_type").GetInt32());
        Assert.Equal("前后", json.RootElement.GetProperty("content").GetString());
        Assert.Equal("incoming", json.RootElement.GetProperty("msg_id").GetString());
    }
}
