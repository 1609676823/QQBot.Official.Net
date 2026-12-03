using System.Net;
using System.Text.Json;
using QQBot.Official.Net.Api;
using QQBot.Official.Net.Models.Messages;
using QQBot.Official.Net.Models.Operations;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>18 个消息业务操作的离线协议测试；不使用生产凭据，不对预签名主机发起上传。</summary>
public sealed class MessageOperationTests
{
    private const string Md5 = "00000000000000000000000000000001", Sha1 = "0000000000000000000000000000000000000002";

    /// <summary>同步与异步都按指定端点发出同一请求；自动换令牌只换一次；拒绝时不重试、不泄露正文。</summary>
    /// <param name="w">阶段清单的操作编号。</param>
    /// <param name="method">预期 HTTP 方法。</param>
    /// <param name="path">编码后的路径与查询串。</param>
    /// <param name="body">符合协议的 JSON 正文；null 表示不能发正文。</param>
    /// <param name="response">该操作的成功回执。</param>
    /// <param name="status">官方成功状态。</param>
    /// <returns>模拟请求和错误分支全部完成后结束的任务。</returns>
    [Theory]
    [InlineData(1, "POST", "/v2/users/user%20id/stream_messages", """{"content_raw":"hi","index":0,"msg_id":"incoming","content_type":"markdown"}""", """{"id":"stream","remain_msg_len":91,"ext_info":{"ref_idx":"idx"}}""", 200)]
    [InlineData(2, "DELETE", "/v2/users/user%20id/messages/message", null, "{}", 200)]
    [InlineData(3, "DELETE", "/v2/groups/group%20id/messages/message", null, "{}", 200)]
    [InlineData(4, "POST", "/v2/groups/group%20id/files", """{"file_type":1,"url":"https://example.test/img","srv_send_msg":true}""", """{"file_uuid":"uuid","file_info":"fi","ttl":600,"id":"delivered"}""", 200)]
    [InlineData(5, "POST", "/v2/users/user%20id/files", """{"file_type":4,"file_name":"x.txt","upload_id":"upload"}""", """{"file_uuid":"uuid","file_info":"fi","ttl":0}""", 200)]
    [InlineData(6, "POST", "/v2/groups/group%20id/upload_prepare", """{"file_type":2,"file_size":"1234","file_name":"x.mp4","md5":"00000000000000000000000000000001","sha1":"0000000000000000000000000000000000000002","md5_10m":"00000000000000000000000000000001"}""", """{"upload_id":"upload","block_size":"1234","parts":[{"index":0,"presigned_url":"https://cos.example.test/part","block_size":"1234"}],"upload_config":{"retry_delay":1}}""", 200)]
    [InlineData(7, "POST", "/v2/groups/group%20id/upload_part_finish", """{"upload_id":"task","part_index":0,"block_size":"1234","md5":"00000000000000000000000000000001"}""", "{}", 200)]
    [InlineData(8, "POST", "/v2/users/user%20id/upload_prepare", """{"file_type":2,"file_size":"1234","file_name":"x.mp4","md5":"00000000000000000000000000000001","sha1":"0000000000000000000000000000000000000002","md5_10m":"00000000000000000000000000000001"}""", """{"upload_id":"u","block_size":"987","parts":[{"index":0,"presigned_url":"https://cos.example.test/part0","block_size":"987"},{"index":1,"presigned_url":"https://cos.example.test/part1","block_size":"247"}]}""", 200)]
    [InlineData(9, "POST", "/v2/users/user%20id/upload_part_finish", """{"upload_id":"task","part_index":0,"block_size":"1234","md5":"00000000000000000000000000000001"}""", "{}", 200)]
    [InlineData(15, "PUT", "/interactions/interaction", """{"code":4}""", "{}", 200)]
    [InlineData(29, "DELETE", "/channels/channel/messages/m?hidetip=true", null, "{}", 200)]
    [InlineData(30, "POST", "/users/@me/dms", """{"recipient_id":"recipient","source_guild_id":"source"}""", """{"guild_id":"dm","channel_id":"dmch","create_time":"123"}""", 200)]
    [InlineData(31, "DELETE", "/dms/dm/messages/m?hidetip=false", null, "{}", 200)]
    [InlineData(32, "PUT", "/channels/channel/messages/m/reactions/2/wave", null, "", 204)]
    [InlineData(33, "DELETE", "/channels/channel/messages/m/reactions/2/wave", null, "", 204)]
    [InlineData(34, "POST", "/v2/media-images/prepare", """{"file_name":"x.png","file_size":1234,"content_type":"image/png","md5":"00000000000000000000000000000001","sha1":"0000000000000000000000000000000000000002"}""", """{"upload_id":"upload","presigned_url":"https://cos.example.test/post","expires_in":3600}""", 200)]
    [InlineData(35, "POST", "/v2/media-images/complete", """{"upload_id":"upload","md5":"00000000000000000000000000000001"}""", """{"image_id":"image","url":"qqbot-media://image/v1/ref","ttl":5400}""", 200)]
    [InlineData(36, "DELETE", "/v2/media-images/image/delete", null, "{}", 200)]
    public async Task ExecutesOnlyTheSelectedOperation(int w, string method, string path, string? body, string response, int status)
    {
        foreach (bool sync in new[] { false, true })
        {
            var server = new QueryServer();
            using var http = new HttpClient(server);
            await using var bot = new BotClient("mock-app", "test-app-secret", http);
            string? token = sync ? null : "explicit";
            if (sync) server.Enqueue("""{"access_token":"exchange","expires_in":600}""");
            server.Enqueue(response, (HttpStatusCode)status);
            var result = await Invoke(bot.Api, w, sync, token);
            Assert.Equal(sync ? 2 : 1, server.Calls.Count);
            if (sync) Assert.Equal(GatewayFixture.TokenUrl, server.Calls[0].Url);
            var call = server.Calls.Last();
            Assert.Equal(method, call.Method);
            Assert.Equal("https://api.bot.qq.com" + path, call.Url);
            Assert.Equal(sync ? "QQBot exchange" : "QQBot explicit", call.Authorization);
            if (body is null) Assert.Null(call.Body);
            else
            {
                Assert.Equal("application/json", call.ContentType);
                using var sent = JsonDocument.Parse(call.Body!);
                using var expected = JsonDocument.Parse(body);
                Assert.Equal(expected.RootElement.EnumerateObject().Count(), sent.RootElement.EnumerateObject().Count());
                foreach (var field in expected.RootElement.EnumerateObject())
                    Assert.Equal(field.Value.GetRawText(), sent.RootElement.GetProperty(field.Name).GetRawText());
            }
            if (w is 1 or 30) Assert.Equal(response, Assert.IsAssignableFrom<OperationResponse>(result).realJsonstring);
            else if (w is 4 or 5) Assert.IsType<UploadedConversationMedia>(result);
            else if (w is 6 or 8) Assert.IsType<MediaUploadPlan>(result);
            else if (w == 34) Assert.IsType<MaterialImageUpload>(result);
            else if (w == 35) Assert.IsType<MaterialImageResult>(result);
            else Assert.Null(result);

            int before = server.Calls.Count;
            server.Enqueue("""{"code":12345,"message":"do-not-expose"}""", HttpStatusCode.Forbidden);
            var rejected = await Assert.ThrowsAsync<BotApiException>(() => Invoke(bot.Api, w, sync, "explicit"));
            Assert.Equal(before + 1, server.Calls.Count);
            Assert.DoesNotContain("do-not-expose", rejected.ToString());
            server.Enqueue("""{"code":12345,"message":"do-not-expose"}""", (HttpStatusCode)status);
            await Assert.ThrowsAsync<BotApiException>(() => Invoke(bot.Api, w, sync, "explicit"));
            if (result is not null)
            {
                server.Enqueue("{}");
                await Assert.ThrowsAsync<BotApiException>(() => Invoke(bot.Api, w, sync, "explicit"));
            }
        }
    }

    /// <summary>所有含签名或文件凭证的上传端点只返回白名单结果；未知字段、凭证与签名不会再被序列化。</summary>
    /// <returns>六次 QQBot HTTP 操作分别完成且没有自动访问任何预签名地址后完成。</returns>
    [Fact]
    public async Task MediaUploadSecretsAreExplicitAndRawResponseStaysInsideSdk()
    {
        const string file = """{"file_uuid":"f","file_info":"credential-file","ttl":2,"raw_url":"https://cos.example.test/?sign=credential-download","secret_extension":"secrets-from-server"}""";
        const string plan = """{"upload_id":"credential-plan","block_size":"1","parts":[{"index":0,"block_size":"1","presigned_url":"https://cos.example.test/?sign=credential-part","other":"secrets-from-server"}],"upload_config":{"concurrency":2,"extension":"secrets-from-server"},"secret_extension":"secrets-from-server"}""";
        const string prepare = """{"upload_id":"credential-task","expires_in":20,"presigned_url":"https://cos.example.test/?sign=credential-image","secret_extension":"secrets-from-server"}""";
        const string complete = """{"image_id":"image","url":"qqbot-media://image/v1/credential-ref","preview_url":"https://cos.example.test/?sign=credential-preview","secret_extension":"secrets-from-server"}""";
        Assert.Equal(file, new ConversationMediaResponse { realJsonstring = file }.realJsonstring);
        Assert.Equal(plan, new MediaUploadPlanResponse { realJsonstring = plan }.realJsonstring);
        Assert.Equal(prepare, new PrepareMaterialImageResponse { realJsonstring = prepare }.realJsonstring);
        Assert.Equal(complete, new CompleteMaterialImageResponse { realJsonstring = complete }.realJsonstring);

        var server = new QueryServer();
        foreach (var body in new[] { file, file, plan, plan, prepare, complete }) server.Enqueue(body);
        using var http = new HttpClient(server);
        await using var bot = new BotClient("mock-app", "mock-secret", http);
        var mediaRequest = new ConversationMediaRequest(1, url: "https://example.test/image");
        var planRequest = new MediaUploadPrepareRequest(1, "1", "x.png", Md5, Sha1, Md5);
        var media = await bot.Api.UploadUserMediaAsync("u", mediaRequest, "t");
        var groupMedia = bot.Api.UploadGroupMedia("g", mediaRequest, "t");
        var upload = await bot.Api.PrepareUserMediaUploadAsync("u", planRequest, "t");
        var groupUpload = bot.Api.PrepareGroupMediaUpload("g", planRequest, "t");
        var image = await bot.Api.PrepareMaterialImageUploadAsync(new PrepareMaterialImageRequest("x.png", 1, "image/png", Md5, Sha1), "t");
        var done = bot.Api.CompleteMaterialImageUpload("task", Md5, "t");
        Assert.Equal("credential-file", media.FileInfo);
        Assert.Equal("https://cos.example.test/?sign=credential-download", groupMedia.RawUrl);
        Assert.Equal("credential-plan", upload.UploadId);
        Assert.Equal("https://cos.example.test/?sign=credential-part", Assert.Single(groupUpload.Parts).PresignedUrl);
        Assert.Equal(2L, groupUpload.UploadConfig?.Concurrency);
        Assert.Equal("image/png", image.ContentType);
        Assert.Equal("https://cos.example.test/?sign=credential-image", image.PresignedUrl);
        Assert.Equal("https://cos.example.test/?sign=credential-preview", done.PreviewUrl);
        Assert.Equal("qqbot-media://image/v1/credential-ref", done.Url);

        foreach (object item in new object[] { media, groupMedia, upload, groupUpload, upload.Parts[0], image, done })
        {
            Assert.False(item is OperationResponse);
            Assert.Null(item.GetType().GetProperty("realJsonstring"));
            Assert.Null(item.GetType().GetMethod("DeserializeRequest"));
            string json = JsonSerializer.Serialize(item, item.GetType());
            Assert.DoesNotContain("credential-", json);
            Assert.DoesNotContain("secrets-from-server", json);
        }
        Assert.Equal(6, server.Calls.Count);
        Assert.All(server.Calls, call => Assert.StartsWith("https://api.bot.qq.com/", call.Url));
    }

    /// <summary>业务约束、路径与文件校验不应触发令牌交换或业务操作；成功上传但没有应有的发信回执仍报错。</summary>
    /// <returns>本地及模拟服务器的边界断言完成后结束。</returns>
    [Fact]
    public async Task ChecksMessageAndUploadBoundariesBeforeNetworking()
    {
        var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("mock-app", "mock-secret", http);
        Assert.Throws<ArgumentException>(() => new StreamMessageRequest("hi", index: 1));
        Assert.Throws<ArgumentException>(() => new StreamMessageRequest(msg_id: "m", event_id: "e"));
        Assert.Throws<ArgumentException>(() => new ConversationMediaRequest(1, url: "file:///tmp/test"));
        Assert.Throws<ArgumentException>(() => new ConversationMediaRequest(1, url: "https://example.test/img", upload_id: "u"));
        Assert.Throws<ArgumentException>(() => new ConversationMediaRequest(1, file_data: "!!!!", file_name: "x.png"));
        Assert.Throws<ArgumentException>(() => new PrepareMaterialImageRequest("x.png", 1, "image/jpeg", Md5, Sha1));
        Assert.Throws<ArgumentException>(() => new MediaUploadPrepareRequest(1, "1", "x.png", Md5, "not-sha1", Md5));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.RecallChannelMessageAsync("..", "m"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.RespondToInteractionAsync("id", 6));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.RespondToInteractionAsync("INTERACTION_CREATE:synthetic", 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.CompleteMaterialImageUploadAsync("u", "invalid"));
        Assert.Empty(server.Calls);
        server.Enqueue("""{"file_info":"valid-file"}""");
        await Assert.ThrowsAsync<BotApiException>(() => bot.Api.UploadGroupMediaAsync("g", new ConversationMediaRequest(1, file_data: "YQ==", file_name: "a", srv_send_msg: true), "t"));
        Assert.Single(server.Calls);
        server.Enqueue("""{"upload_id":"u","block_size":"9","parts":[{"index":0,"block_size":"9","presigned_url":"https://cos.example.test/one"},false]}""");
        await Assert.ThrowsAsync<BotApiException>(() => bot.Api.PrepareUserMediaUploadAsync("u", new MediaUploadPrepareRequest(1,"9","x",Md5,Sha1,Md5), "t"));
        Assert.Equal(2, server.Calls.Count);
    }

    /// <summary>对回执反复赋原文时，正确清理旧嵌套字段，坏的可选字段不会损害同级有效数据。</summary>
    [Fact]
    public void ReusingStreamReceiptReplacesOnlyCurrentFields()
    {
        var receipt = new StreamMessageResponse { realJsonstring = """{ "id":"s","ext_info":{"ref_idx":"r"},"remain_msg_len":9 }""" };
        Assert.Equal("s", receipt.Id);
        Assert.Equal("r", receipt.ExtInfo?.RefIdx);
        Assert.Equal(9L, receipt.RemainMsgLen);
        receipt.realJsonstring = """{"id":"s2","ext_info":false,"remain_msg_len":"bad"}""";
        Assert.Equal("s2", receipt.Id);
        Assert.Null(receipt.ExtInfo);
        Assert.Null(receipt.RemainMsgLen);
        Assert.DoesNotContain("realJsonstring", JsonSerializer.Serialize(receipt));
        receipt.realJsonstring = "{invalid";
        Assert.Null(receipt.Id);
    }

    /// <summary>同样的分片协议应用于群和单聊：缺首块、缺中间块、重复编号或字节数不对均不能报告预上传成功。</summary>
    /// <param name="indexes">平台回执中的实际块号。</param>
    /// <param name="sizes">各签名地址对应的字节数。</param>
    /// <param name="valid">预期能否覆盖九字节文件（四字节一块）。</param>
    /// <returns>两个操作均向内存平台请求一次且按预期接受或拒绝后结束。</returns>
    [Theory]
    [InlineData(new[] { 1, 2, 3 }, new[] { 4, 4, 1 }, false)]
    [InlineData(new[] { 0, 2 }, new[] { 4, 1 }, false)]
    [InlineData(new[] { 0, 1, 1 }, new[] { 4, 4, 1 }, false)]
    [InlineData(new[] { 0, 1 }, new[] { 4, 4 }, false)]
    [InlineData(new[] { 0, 1, 2 }, new[] { 4, 4, 2 }, false)]
    [InlineData(new[] { 0, 1, 2 }, new[] { 3, 4, 2 }, false)]
    [InlineData(new[] { 2, 0, 1 }, new[] { 1, 4, 4 }, true)]
    public async Task UploadPlanMustCoverRequestedFile(int[] indexes, int[] sizes, bool valid)
    {
        var response = JsonSerializer.Serialize(new
        {
            upload_id = "task", block_size = "4",
            parts = indexes.Select((index, i) => new { index, presigned_url = $"https://cos.example.test/{index}",
                block_size = sizes[i].ToString(System.Globalization.CultureInfo.InvariantCulture) })
        });
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("app", "secret", http);
        var request = new MediaUploadPrepareRequest(4, "9", "example.dat", Md5, Sha1, Md5);
        foreach (bool group in new[] { true, false })
        {
            server.Enqueue(response);
            var pending = group ? bot.Api.PrepareGroupMediaUploadAsync("group", request, "t") :
                bot.Api.PrepareUserMediaUploadAsync("user", request, "t");
            if (valid) Assert.Equal(3, (await pending).Parts!.Count);
            else await Assert.ThrowsAsync<BotApiException>(() => pending);
        }
        Assert.Equal(2, server.Calls.Count);
    }

    /// <summary>只在群预上传端点按其详情中的 200 MB 硬限额本地拒绝；单聊详情未声明该上限。</summary>
    /// <returns>不分配真实文件，仅核对模拟传输的调用次数和字节范围。</returns>
    [Fact]
    public async Task GroupUploadLimitIsNotImposedOnUserUpload()
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("app", "secret", http);
        var request = new MediaUploadPrepareRequest(4, "209715201", "example.dat", Md5, Sha1, Md5);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => bot.Api.PrepareGroupMediaUploadAsync("g", request));
        Assert.Empty(server.Calls);
        server.Enqueue("""{"upload_id":"task","block_size":"209715201","parts":[{"index":0,"presigned_url":"https://cos.example.test/0","block_size":"209715201"}]}""");
        Assert.Single((await bot.Api.PrepareUserMediaUploadAsync("u", request, "t")).Parts!);
        Assert.Single(server.Calls);
    }

    /// <summary>删除素材图片必须获得空对象；缺正文、仅受理、不同形状或错误码都不是删除确认。</summary>
    /// <param name="status">模拟 HTTP 状态。</param>
    /// <param name="json">模拟收到的准确正文。</param>
    /// <returns>检查不会报告成功也不会重试后结束。</returns>
    [Theory]
    [InlineData(200, "")]
    [InlineData(200, " ")]
    [InlineData(200, "null")]
    [InlineData(200, "[]")]
    [InlineData(200, """{"code":0}""")]
    [InlineData(202, "{}")]
    [InlineData(204, "")]
    public async Task DeleteMaterialImageRequiresConfirmedEmptyObject(int status, string json)
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("app", "secret", http);
        server.Enqueue(json, (HttpStatusCode)status);
        await Assert.ThrowsAsync<BotApiException>(() => bot.Api.DeleteMaterialImageAsync("image", "t"));
        Assert.Single(server.Calls);
    }

    /// <summary>每个 W 项显式调用其对应 SDK 入口，保持固定输入，没有动态路由或反射调用。</summary>
    /// <param name="api">绑定内存传输的 SDK。</param>
    /// <param name="w">清单序号。</param>
    /// <param name="sync">使用同步或异步入口。</param>
    /// <param name="token">模拟令牌或要求自动交换。</param>
    /// <returns>具名回执或完成无内容操作后的 null。</returns>
    private static async Task<object?> Invoke(BotApiManager api, int w, bool sync, string? token)
    {
        var prepare = new MediaUploadPrepareRequest(2, "1234", "x.mp4", Md5, Sha1, Md5);
        var finish = new MediaUploadPartFinishRequest("task", 0, "1234", Md5);
        switch (w)
        {
            case 1: return sync ? api.SendStreamMessage("user id", new StreamMessageRequest(content_raw: "hi", index: 0, msg_id: "incoming", content_type: "markdown"), token) : await api.SendStreamMessageAsync("user id", new StreamMessageRequest(content_raw: "hi", index: 0, msg_id: "incoming", content_type: "markdown"), token);
            case 2: if (sync) api.RecallUserMessage("user id", "message", token); else await api.RecallUserMessageAsync("user id", "message", token); return null;
            case 3: if (sync) api.RecallGroupMessage("group id", "message", token); else await api.RecallGroupMessageAsync("group id", "message", token); return null;
            case 4: return sync ? api.UploadGroupMedia("group id", new ConversationMediaRequest(file_type: 1, url: "https://example.test/img", srv_send_msg: true), token) : await api.UploadGroupMediaAsync("group id", new ConversationMediaRequest(file_type: 1, url: "https://example.test/img", srv_send_msg: true), token);
            case 5: return sync ? api.UploadUserMedia("user id", new ConversationMediaRequest(file_type: 4, file_name: "x.txt", upload_id: "upload"), token) : await api.UploadUserMediaAsync("user id", new ConversationMediaRequest(file_type: 4, file_name: "x.txt", upload_id: "upload"), token);
            case 6: return sync ? api.PrepareGroupMediaUpload("group id", prepare, token) : await api.PrepareGroupMediaUploadAsync("group id", prepare, token);
            case 7: if (sync) api.FinishGroupMediaPart("group id", finish, token); else await api.FinishGroupMediaPartAsync("group id", finish, token); return null;
            case 8: return sync ? api.PrepareUserMediaUpload("user id", prepare, token) : await api.PrepareUserMediaUploadAsync("user id", prepare, token);
            case 9: if (sync) api.FinishUserMediaPart("user id", finish, token); else await api.FinishUserMediaPartAsync("user id", finish, token); return null;
            case 15: if (sync) api.RespondToInteraction("interaction", 4, token); else await api.RespondToInteractionAsync("interaction", 4, token); return null;
            case 29: if (sync) api.RecallChannelMessage("channel", "m", true, token); else await api.RecallChannelMessageAsync("channel", "m", true, token); return null;
            case 30: return sync ? api.CreateDirectMessageSession("recipient", "source", token) : await api.CreateDirectMessageSessionAsync("recipient", "source", token);
            case 31: if (sync) api.RecallDirectMessage("dm", "m", false, token); else await api.RecallDirectMessageAsync("dm", "m", false, token); return null;
            case 32: if (sync) api.AddMessageReaction("channel", "m", 2, "wave", token); else await api.AddMessageReactionAsync("channel", "m", 2, "wave", token); return null;
            case 33: if (sync) api.RemoveMessageReaction("channel", "m", 2, "wave", token); else await api.RemoveMessageReactionAsync("channel", "m", 2, "wave", token); return null;
            case 34: return sync ? api.PrepareMaterialImageUpload(new PrepareMaterialImageRequest("x.png", 1234, "image/png", Md5, Sha1), token) : await api.PrepareMaterialImageUploadAsync(new PrepareMaterialImageRequest("x.png", 1234, "image/png", Md5, Sha1), token);
            case 35: return sync ? api.CompleteMaterialImageUpload("upload", Md5, token) : await api.CompleteMaterialImageUploadAsync("upload", Md5, token);
            case 36: if (sync) api.DeleteMaterialImage("image", token); else await api.DeleteMaterialImageAsync("image", token); return null;
            default: throw new ArgumentOutOfRangeException(nameof(w));
        }
    }
}
