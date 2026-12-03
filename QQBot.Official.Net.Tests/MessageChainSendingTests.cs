using System.Net;
using System.Text.Json;
using QQBot.Official.Net.Models.Messages;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>从公开 List/流式构造器入口到本机 HTTP 替身的契约；不连接网关、不使用真实凭据。</summary>
public sealed class MessageChainSendingTests
{
    /// <summary>同一图文链用 List、数组或构造器、同步或异步均只发送一个 Markdown 请求。</summary>
    /// <param name="style">输入形态。</param>
    /// <returns>核对真实序列化正文、消息引用与路由后完成。</returns>
    [Theory]
    [InlineData("list")]
    [InlineData("array")]
    [InlineData("chain")]
    public async Task EquivalentInputsProduceOneOrderedMarkdownMessage(string style)
    {
        var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("fixture", "offline", http);
        const string image = "https://example.invalid/map.png";
        var parts = new List<MessageSegment> { MessageSegment.Text("开头"), MessageSegment.InlineImage(image, "地图"),
            MessageSegment.Text("结尾"), MessageSegment.Reference("REFIDX_1"), MessageSegment.Keyboard(new() { id = "btn" }) };
        server.Enqueue("""{"id":"created"}""");
        if (style == "chain")
        {
            IReadOnlyList<MessageSegment> chain = MessageChain.Markdown().Text("开头").InlineImage(image, "地图")
                .Text("结尾").Reference("REFIDX_1").Keyboard(new() { id = "btn" });
            Assert.Equal("created", (await bot.Api.ReplyToGroupAsync("room", "incoming", chain, msg_seq: 2, token: "stub")).Id);
        }
        else if (style == "array")
            Assert.Equal("created", bot.Api.ReplyToGroup("room", "incoming", parts.ToArray(), MessageFormat.Markdown, msg_seq: 2, token: "stub").Id);
        else await bot.Api.ReplyToGroupAsync("room", "incoming", parts, MessageFormat.Markdown, msg_seq: 2, token: "stub");
        var call = Assert.Single(server.Calls); Assert.Equal("POST", call.Method);
        Assert.Equal("https://api.bot.qq.com/v2/groups/room/messages", call.Url); Assert.Equal("QQBot stub", call.Authorization);
        using var doc = JsonDocument.Parse(call.Body!); var o = doc.RootElement;
        Assert.Equal(2,o.GetProperty("msg_type").GetInt32()); Assert.Equal("incoming",o.GetProperty("msg_id").GetString());
        Assert.Equal(2,o.GetProperty("msg_seq").GetInt32());
        Assert.Equal("开头![地图](" + image + ")结尾",o.GetProperty("markdown").GetProperty("content").GetString());
        Assert.Equal("REFIDX_1",o.GetProperty("message_reference").GetProperty("message_id").GetString());
        Assert.Equal("btn",o.GetProperty("keyboard").GetProperty("id").GetString()); Assert.False(o.TryGetProperty("content",out _));
    }

    /// <summary>四种已上传富媒体共用 msg_type 7；不额外上传，不把种类码当成发送 msg_type。</summary>
    /// <param name="kind">上传时的真实种类。</param>
    /// <returns>同时验证单聊主动和群事件回复。</returns>
    [Theory]
    [InlineData(MessageMediaKind.Image)]
    [InlineData(MessageMediaKind.Video)]
    [InlineData(MessageMediaKind.Voice)]
    [InlineData(MessageMediaKind.File)]
    public async Task EveryUploadedMediaKindUsesOneBusinessPost(MessageMediaKind kind)
    {
        var server = new QueryServer(); using var http = new HttpClient(server);
        await using var bot = new BotClient("fixture", "offline", http);
        var chain = new MessageChain { MessageSegment.Media(kind, "opaque") };
        server.Enqueue("""{"id":"u"}"""); server.Enqueue("""{"id":"g"}""");
        await bot.Api.ReplyToUserAsync("friend", null, chain, is_wakeup: true, token: "stub");
        bot.Api.ReplyToGroup("room", null, chain, event_id: "evt", token: "stub");
        Assert.Equal(2,server.Calls.Count);
        foreach (var c in server.Calls)
        {
            using var d = JsonDocument.Parse(c.Body!); var o = d.RootElement;
            Assert.Equal(7,o.GetProperty("msg_type").GetInt32()); Assert.Equal("opaque",o.GetProperty("media").GetProperty("file_info").GetString());
            Assert.False(o.TryGetProperty("file_type",out _)); Assert.False(o.TryGetProperty("msg_id",out _));
            if (c.Url.EndsWith("/friend/messages")) Assert.True(o.GetProperty("is_wakeup").GetBoolean());
            else Assert.Equal("evt",o.GetProperty("event_id").GetString());
        }
    }

    /// <summary>验证输入状态和图文卡片在实际 JSON 中分别是 6 和 8，不引入文本或重复业务请求。</summary>
    /// <returns>两个模拟响应均返回后完成。</returns>
    [Fact]
    public async Task TypingAndCardChooseTheirOwnBody()
    {
        var server = new QueryServer(); using var http = new HttpClient(server);
        await using var bot = new BotClient("fixture", "offline", http);
        server.Enqueue("""{"id":"t"}"""); server.Enqueue("""{"id":"c"}""");
        await bot.Api.ReplyToUserAsync("friend","m",new MessageChain().InputStatus(2),token:"t");
        bot.Api.ReplyToGroup("group","m",new MessageChain().Card(new()
        {
            type = "tuwen", content = new() { title="t",description="d",url="https://example.invalid/t",pic_url="https://example.invalid/p" }
        }),token:"t");
        using var typing = JsonDocument.Parse(server.Calls[0].Body!);
        Assert.Equal(6, typing.RootElement.GetProperty("msg_type").GetInt32());
        Assert.Equal(2, typing.RootElement.GetProperty("input_notify").GetProperty("input_second").GetInt32());
        using var card = JsonDocument.Parse(server.Calls[1].Body!);
        Assert.Equal(8,card.RootElement.GetProperty("msg_type").GetInt32());
        Assert.Equal("tuwen",card.RootElement.GetProperty("card").GetProperty("type").GetString());
    }

    /// <summary>频道按字段发送，待审核仍只报告审核 ID；私信 URL 图片不走 multipart。</summary>
    /// <returns>验证 JSON 形态、路由和审核回执。</returns>
    [Fact]
    public async Task ChannelKeyboardAndDirectImageStayOnTheirRoutes()
    {
        var server = new QueryServer(); using var http = new HttpClient(server);
        await using var bot = new BotClient("fixture","offline",http);
        server.Enqueue("""{"code":304023,"data":{"message_audit":{"audit_id":"audit"}}}""", HttpStatusCode.BadRequest);
        var r = await bot.Api.ReplyToChannelAsync("c",null,MessageChain.Markdown().RawMarkdown("**ok**")
            .Keyboard(new() {id="tpl"}),event_id:"evt",token:"t");
        Assert.True(r.IsPendingAudit); Assert.Null(r.Id); Assert.Equal("audit",r.AuditId);
        using var ch = JsonDocument.Parse(server.Calls[0].Body!);
        Assert.False(ch.RootElement.TryGetProperty("msg_type",out _));
        Assert.Equal("tpl",ch.RootElement.GetProperty("keyboard").GetProperty("id").GetString());
        server.Enqueue("""{"id":"dm"}""");
        bot.Api.ReplyToDirectMessage("conversation","m",new MessageChain().ImageUrl("https://example.invalid/p")
            .Reference("prior", true),token:"t");
        Assert.EndsWith("/dms/conversation/messages",server.Calls[1].Url); Assert.Equal("application/json",server.Calls[1].ContentType);
        using var dm = JsonDocument.Parse(server.Calls[1].Body!);
        Assert.True(dm.RootElement.GetProperty("message_reference").GetProperty("ignore_get_message_error").GetBoolean());
    }

    /// <summary>流式 text/markdown 正文写入 content_raw；续片/结束只发调用方指定的一片。</summary>
    /// <param name="markdown">这次是否使用 Markdown。</param>
    /// <returns>核对两个实际请求及其独立回执。</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StreamDoesNotSilentlySendASecondFragment(bool markdown)
    {
        var server = new QueryServer(); using var http = new HttpClient(server);
        await using var bot = new BotClient("fixture","offline",http);
        server.Enqueue("""{"id":"stream-1"}"""); server.Enqueue("""{"id":"stream-end"}""");
        var chain = markdown ? MessageChain.Markdown().RawMarkdown("**ok**") : new MessageChain().Text("first").Text("last");
        var result = await bot.Api.SendStreamMessageAsync("user",chain,index:0,input_mode:"append",input_state:1,msg_id:"m",is_wakeup:true,token:"t");
        Assert.Equal("stream-1",result.Id);
        Assert.Single(server.Calls); using var doc=JsonDocument.Parse(server.Calls[0].Body!);
        var o=doc.RootElement; Assert.Equal(markdown ? "markdown" : "text",o.GetProperty("content_type").GetString());
        Assert.Equal(markdown ? "**ok**" : "firstlast",o.GetProperty("content_raw").GetString()); Assert.True(o.GetProperty("is_wakeup").GetBoolean());
        bot.Api.SendStreamMessage("user",Array.Empty<MessageSegment>(),index:1,stream_msg_id:result.Id,input_state:10,token:"t");
        using var end=JsonDocument.Parse(server.Calls[1].Body!); Assert.False(end.RootElement.TryGetProperty("content_raw",out _));
        Assert.Equal(10,end.RootElement.GetProperty("input_state").GetInt32());
    }

    /// <summary>拒绝有损组合或没有协议表示的场景，并证明连换令牌也未发生。</summary>
    /// <returns>所有拒绝分支完成后检查空的假服务器调用记录。</returns>
    [Fact]
    public async Task InvalidInputsFailBeforeCredentialExchange()
    {
        var server = new QueryServer(); using var http = new HttpClient(server);
        await using var bot = new BotClient("fixture","offline",http);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.ReplyToGroupAsync("group","m",new List<MessageSegment>(),token:null));
        await Assert.ThrowsAsync<NotSupportedException>(() => bot.Api.ReplyToGroupAsync("group",null,new MessageChain().Text("prefix").Media(MessageMediaKind.File,"opaque")));
        await Assert.ThrowsAsync<NotSupportedException>(() => bot.Api.ReplyToGroupAsync("group",null,new MessageChain().InputStatus()));
        await Assert.ThrowsAsync<NotSupportedException>(() => bot.Api.ReplyToDirectMessageAsync("dm","m",new MessageChain().ImageFile([65])));
        await Assert.ThrowsAsync<NotSupportedException>(() => bot.Api.SendStreamMessageAsync("u",MessageChain.Markdown().Text("x").Keyboard(new() {id="kbd"})));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => bot.Api.ReplyToGroupAsync("g","m",new MessageChain().Text("ok"),event_id:"both"));
        Assert.Empty(server.Calls);
    }
}
