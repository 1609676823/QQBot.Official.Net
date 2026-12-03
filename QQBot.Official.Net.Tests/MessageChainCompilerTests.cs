using System.Text.Json.Nodes;
using QQBot.Official.Net.Models.Messages;
using Xunit;
using C = QQBot.Official.Net.Models.Messages.MessageChainCompiler;
using S = QQBot.Official.Net.Models.Messages.MessageSegment;

namespace QQBot.Official.Net.Tests;

/// <summary>直接检查四种场景的链式转换结果；不需客户端、网络、真实成员或上传资源。</summary>
public sealed class MessageChainCompilerTests
{
    /// <summary>保留有序字面文本、明确的原生 Markdown 与内联图片；不把字面语法或附件改造成交互/上传。</summary>
    [Fact]
    public void MarkdownOnlyEscapesLiteralSegmentsAndPreservesImagePositions()
    {
        S[] parts = [S.Text("A[B]&<x>"), S.InlineImage("https://example.invalid/image?a=1&b=2", "p]"),
            S.RawMarkdown("**middle**"), S.InlineImage("qqbot-media://image/v1/token"), S.Text("尾")];
        const string expected = @"A\[B\]&amp;&lt;x&gt;![p\]](https://example.invalid/image?a=1&b=2)**middle**![](qqbot-media://image/v1/token)尾";
        foreach (bool single in new[] { true, false })
        {
            var msg = C.ToQQ(parts, MessageFormat.Auto, single);
            Assert.Equal(2, msg.msg_type);
            Assert.Equal(expected, msg.markdown!.content);
            Assert.Null(msg.media);
            Assert.Throws<NotSupportedException>(() => C.ToQQ(parts, MessageFormat.Text, single));
        }
        foreach (bool direct in new[] { true, false })
        {
            var msg = C.ToChannel(parts, MessageFormat.Markdown, direct, out var file);
            Assert.Equal(expected, msg.markdown!.content);
            Assert.Null(file);
            Assert.Null(msg.image);
        }
        foreach (var bad in new[] { "file:///private/a", "https://example.invalid/escape)extra", "qqbot-media://wrong/v1/abc" })
            Assert.Throws<ArgumentException>(() => C.ToQQ([S.InlineImage(bad)], MessageFormat.Auto, true));
    }

    /// <summary>群 @ 用户只编译到 Markdown；子频道使用新标签，私信或单聊不冒充已支持。</summary>
    [Fact]
    public void MentionCapabilitiesAreSpecificToTheSceneAndFormat()
    {
        S[] member = [S.Text("你好"), S.Mention("openid"), S.Text("!")];
        Assert.Equal("你好<qqbot-at-user id=\"openid\" />\\!", C.ToQQ(member, MessageFormat.Auto, false).markdown!.content);
        Assert.Throws<NotSupportedException>(() => C.ToQQ(member, MessageFormat.Text, false));
        Assert.Throws<NotSupportedException>(() => C.ToQQ(member, MessageFormat.Auto, true));
        Assert.Throws<NotSupportedException>(() => C.ToChannel(member, MessageFormat.Auto, true, out _));
        Assert.Equal("你好<qqbot-at-user id=\"openid\" />!", C.ToChannel(member, MessageFormat.Text, false, out _).content);
        Assert.Equal("<qqbot-at-everyone />", C.ToQQ([S.Everyone()], MessageFormat.Text, false).content);
        Assert.Equal("<qqbot-at-everyone />", C.ToChannel([S.Everyone()], MessageFormat.Markdown, false, out _).markdown!.content);
        Assert.Throws<ArgumentException>(() => C.ToQQ([S.Mention("x\" bad")], MessageFormat.Auto, false));
    }

    /// <summary>频道字面尖括号与标签区别编码；拆段不绕过旧 @everyone 或 QQ 保留标签检查。</summary>
    [Fact]
    public void LiteralFragmentsDoNotAccidentallyMentionPeople()
    {
        S[] tag = [S.Text("<qqbot-at-"), S.Text("everyone />")];
        Assert.Equal("&lt;qqbot-at-everyone /&gt;", C.ToChannel(tag, MessageFormat.Auto, false, out _).content);
        Assert.Throws<ArgumentException>(() => C.ToQQ(tag, MessageFormat.Auto, false));
        foreach (var parts in new S[][] { [S.Text("@everyone")], [S.Text("A@eve"), S.Text("ryone!")] })
        {
            Assert.Throws<ArgumentException>(() => C.ToChannel(parts, MessageFormat.Text, false, out _));
            Assert.Throws<ArgumentException>(() => C.ToQQ(parts, MessageFormat.Text, false));
        }
        Assert.Equal("&lt;@x&gt;&amp;<#channel><emoji:4>🌱",
            C.ToChannel([S.Text("<@x>&"), S.ChannelLink("channel"), S.Emoji("4"), S.Text("🌱")], MessageFormat.Text, false, out _).content);
        Assert.Throws<NotSupportedException>(() => C.ToChannel([S.Emoji("4")], MessageFormat.Markdown, false, out _));
    }

    /// <summary>指令按属性独立 URL 编码，保留显式 false，不把回车指令发送到群或频道。</summary>
    [Fact]
    public void CommandsEncodeParametersAndRespectInteractionMode()
    {
        var input = S.InputCommand("/查 天气&", "A\"", false);
        string rendered = "<qqbot-cmd-input text=\"" + Uri.EscapeDataString("/查 天气&") + "\" show=\"A%22\" reference=\"false\" />";
        Assert.Equal(rendered, C.ToQQ([input], MessageFormat.Auto, false).markdown!.content);
        Assert.Equal(rendered, C.ToChannel([input], MessageFormat.Markdown, false, out _).markdown!.content);
        Assert.Equal("<qqbot-cmd-enter text=\"%2Fsend%20now\" />", C.ToQQ([S.EnterCommand("/send now")], MessageFormat.Auto, true).markdown!.content);
        Assert.Throws<NotSupportedException>(() => C.ToQQ([S.EnterCommand("x")], MessageFormat.Auto, false));
        Assert.Throws<NotSupportedException>(() => C.ToChannel([S.EnterCommand("x")], MessageFormat.Auto, false, out _));
        Assert.Throws<ArgumentException>(() => C.ToQQ([S.InputCommand(new string('x', 101))], MessageFormat.Auto, true));
        Assert.Throws<NotSupportedException>(() => C.ToQQ([input], MessageFormat.Text, true));
    }

    /// <summary>四种富媒体共享平台的 file_info 载体；不同类型、多个媒体、文字说明不能被静默拼装成一次 QQ 发送。</summary>
    /// <param name="kind">已上传的图片、视频、语音或文件。</param>
    [Theory]
    [InlineData(MessageMediaKind.Image)]
    [InlineData(MessageMediaKind.Video)]
    [InlineData(MessageMediaKind.Voice)]
    [InlineData(MessageMediaKind.File)]
    public void QQMediaIsAnExclusiveNativeBody(MessageMediaKind kind)
    {
        var media = S.Media(kind, "offline-file-info");
        var msg = C.ToQQ([S.Reference("origin"), media], MessageFormat.Auto, true);
        Assert.Equal(7, msg.msg_type);
        Assert.Equal("offline-file-info", msg.media!.file_info);
        Assert.Equal("origin", msg.message_reference!.message_id);
        Assert.Throws<NotSupportedException>(() => C.ToQQ([media, S.Text("caption")], MessageFormat.Auto, false));
        Assert.Throws<NotSupportedException>(() => C.ToQQ([S.Text("caption"), media], MessageFormat.Auto, true));
        Assert.Throws<NotSupportedException>(() => C.ToQQ([media, media], MessageFormat.Auto, true));
        Assert.Throws<NotSupportedException>(() => C.ToChannel([media], MessageFormat.Auto, false, out _));
    }

    /// <summary>支持一张原生图片及完整说明；二进制仅子频道支持，不能假装成私信 JSON 或内联图片。</summary>
    [Fact]
    public void NativeChannelImageDoesNotConsumeInterleavedText()
    {
        var file = S.ImageFile([1, 2]);
        var url = S.ImageUrl("https://example.invalid/i");
        var text = S.Text("说明");
        var msg = C.ToChannel([text, file], MessageFormat.Auto, false, out var bytes);
        Assert.Equal(new byte[] { 1, 2 }, bytes);
        Assert.Equal("说明", msg.content);
        Assert.Equal("https://example.invalid/i", C.ToChannel([text, url], MessageFormat.Auto, true, out _).image);
        Assert.Throws<NotSupportedException>(() => C.ToChannel([file], MessageFormat.Auto, true, out _));
        Assert.Throws<NotSupportedException>(() => C.ToChannel([text, file, text], MessageFormat.Auto, false, out _));
        Assert.Throws<NotSupportedException>(() => C.ToChannel([url, file], MessageFormat.Auto, false, out _));
        Assert.Throws<NotSupportedException>(() => C.ToQQ([url], MessageFormat.Auto, true));
    }

    /// <summary>模板独占正文，引用与键盘是附属字段；频道键盘仅挂到文字子频道 Markdown，私信不推断。</summary>
    [Fact]
    public void TemplateKeyboardAndReferenceRemainDistinctFields()
    {
        var md = new OutboundMarkdown { custom_template_id = "template", @params = [JsonNode.Parse("""{"key":"a","values":["v"]}""")!.AsObject()] };
        var key = new OutboundKeyboard { id = "keyboard" };
        var keyboard = S.Keyboard(key);
        var template = S.MarkdownBody(md);
        var qq = C.ToQQ([template, keyboard, S.Reference("origin")], MessageFormat.Auto, true);
        var emptyParam = S.MarkdownBody(new() { custom_template_id = "t",
            @params = [JsonNode.Parse("""{"key":"a","values":[""]}""")!.AsObject()] });
        Assert.Throws<ArgumentException>(() => C.ToQQ([emptyParam], MessageFormat.Auto, true));
        Assert.Throws<ArgumentException>(() => C.ToQQ([emptyParam], MessageFormat.Auto, false));
        Assert.Equal("template", qq.markdown!.custom_template_id);
        Assert.Equal("keyboard", qq.keyboard!.id);
        Assert.Equal("origin", qq.message_reference!.message_id);
        Assert.Null(qq.msg_id);
        var channel = C.ToChannel([keyboard, template, S.Reference("ref", false)], MessageFormat.Auto, false, out _);
        Assert.Equal("keyboard", channel.keyboard!.id);
        Assert.False(channel.message_reference!.ignore_get_message_error);
        Assert.Throws<NotSupportedException>(() => C.ToChannel([keyboard, template], MessageFormat.Auto, true, out _));
        Assert.Throws<NotSupportedException>(() => C.ToQQ([S.Text("a"), keyboard], MessageFormat.Auto, false));
        Assert.Throws<NotSupportedException>(() => C.ToQQ([template, S.Text("b")], MessageFormat.Auto, false));
        Assert.Throws<NotSupportedException>(() => C.ToQQ([template, S.Reference("x", false)], MessageFormat.Auto, false));
        Assert.Throws<ArgumentException>(() => C.ToQQ([template, keyboard, keyboard], MessageFormat.Auto, false));
        Assert.Throws<ArgumentException>(() => C.ToQQ([S.MarkdownBody(new() { content = "x", custom_template_id = "dup" })], MessageFormat.Auto, false));
    }

    /// <summary>自定义按键拒绝空行、空对象、重复按钮 ID 或超过五行五列，不能丢弃不合法的行。</summary>
    [Fact]
    public void CustomKeyboardEnforcesWholeLayoutLimits()
    {
        foreach (var (height, width, valid) in new[] { (5, 5, true), (6, 1, false), (1, 6, false), (1, 0, false), (0, 1, false) })
        {
            var rows = new JsonArray();
            for (int y = 0; y < height; y++)
            {
                var buttons = new JsonArray();
                for (int x = 0; x < width; x++)
                {
                    var button = JsonNode.Parse("""{"render_data":{"label":"click","visited_label":"clicked","style":1},"action":{"type":2,"permission":{"type":2},"data":"/run","unsupport_tips":"upgrade"}}""")!.AsObject();
                    button["id"] = y + "-" + x;
                    buttons.Add(button);
                }
                rows.Add(new JsonObject { ["buttons"] = buttons });
            }
            var keyboard = new OutboundKeyboard { content = new JsonObject { ["rows"] = rows } };
            S[] parts = [S.RawMarkdown("正文"), S.Keyboard(keyboard)];
            if (valid) Assert.NotNull(C.ToChannel(parts, MessageFormat.Auto, false, out _).keyboard);
            else Assert.Throws<ArgumentException>(() => C.ToChannel(parts, MessageFormat.Auto, false, out _));
        }
    }

    /// <summary>区分频道 Ark/Embed、QQ 图文卡片与单聊输入状态；不把任何一种降级为另一种消息。</summary>
    [Fact]
    public void CardsAndInputStatesAreEndpointSpecific()
    {
        var ark = S.Ark(JsonNode.Parse("""{"template_id":23,"kv":[{"key":"#TITLE#","value":"sample"},{"key":"#LIST#","obj":[{"obj_kv":[{"key":"desc","value":"text"}]}]}]}""")!.AsObject());
        var embed = S.Embed(JsonNode.Parse("""{"title":"summary","prompt":"notification","fields":[{"name":"details"}]}""")!.AsObject());
        Assert.NotNull(C.ToChannel([ark], MessageFormat.Auto, false, out _).ark);
        Assert.NotNull(C.ToChannel([embed], MessageFormat.Auto, true, out _).embed);
        Assert.Throws<NotSupportedException>(() => C.ToQQ([ark], MessageFormat.Auto, true));
        Assert.Throws<NotSupportedException>(() => C.ToChannel([embed, ark], MessageFormat.Auto, false, out _));
        Assert.Throws<ArgumentException>(() => C.ToChannel([S.Embed(new JsonObject { ["unexpected"] = 1 })], MessageFormat.Auto, false, out _));
        Assert.Throws<ArgumentException>(() => C.ToChannel([S.Ark(new JsonObject { ["unexpected"] = 1 })], MessageFormat.Auto, false, out _));
        Assert.Throws<ArgumentException>(() => C.ToChannel([S.Embed(JsonNode.Parse("""{"fields":[{"name":3}]}""")!.AsObject())], MessageFormat.Auto, false, out _));
        Assert.Throws<ArgumentException>(() => C.ToChannel([S.Ark(JsonNode.Parse("""{"template_id":23,"kv":[{"key":"#C#","obj":[1]}]}""")!.AsObject())], MessageFormat.Auto, false, out _));
        var card = S.Card(new() { type = "tuwen", content = new() { title = "标题", description = "说明",
            url = "https://example.invalid/link", pic_url = "https://example.invalid/pic" } });
        Assert.Equal(8, C.ToQQ([card], MessageFormat.Auto, false).msg_type);
        Assert.Throws<NotSupportedException>(() => C.ToChannel([card], MessageFormat.Auto, false, out _));
        Assert.Equal(4, C.ToQQ([S.InputStatus(4)], MessageFormat.Auto, true).input_notify!.input_second);
        Assert.Throws<NotSupportedException>(() => C.ToQQ([S.InputStatus()], MessageFormat.Auto, false));
        Assert.Throws<ArgumentOutOfRangeException>(() => C.ToQQ([S.InputStatus(61)], MessageFormat.Auto, true));
    }
}
