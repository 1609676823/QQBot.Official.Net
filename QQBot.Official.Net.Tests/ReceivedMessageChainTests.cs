using System.Text.Json;
using QQBot.Official.Net.Models.Events;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>按完整离线网关报文核对 QQ/频道消息和独立表态的只读视图；不订阅额外权限、不发起 HTTP。</summary>
public sealed class ReceivedMessageChainTests
{
    /// <summary>无正文的消息仍可按需读取；模式来自精确事件名而不是猜测字段。</summary>
    /// <param name="kind">来自 QQ/频道的准确派发类型。</param>
    [Theory]
    [InlineData("C2C_MESSAGE_CREATE")]
    [InlineData("GROUP_AT_MESSAGE_CREATE")]
    [InlineData("GROUP_MESSAGE_CREATE")]
    [InlineData("AT_MESSAGE_CREATE")]
    [InlineData("DIRECT_MESSAGE_CREATE")]
    [InlineData("MESSAGE_CREATE")]
    public void RecognizesAttachmentOnlyAcrossAllMessageDispatches(string kind)
    {
        var source = JsonSerializer.Serialize(new { op = 0, s = 5, id = "event", t = kind, d = new
        {
            id = "message", attachments = new[] { new { url = "https://example.test/photo.png?sig=synthetic" } }
        } });
        var raw = new RawMessageEventArgs(source);
        var chain = Assert.IsType<ReceivedMessageChain>(raw.ParseMessageChain());
        Assert.Equal(source, chain.realJsonstring);
        Assert.Equal(kind, chain.T);
        Assert.Equal("message", chain.Data?.Id);
        Assert.Equal("event", chain.EventId);
        Assert.Equal(5L, chain.S);
        Assert.Null(chain.Content);
        var only = Assert.Single(chain.Attachments!);
        Assert.Equal(ReceivedAttachmentKind.Unknown, only.Kind); // URL 后缀不是类型信息。
        Assert.Contains("?sig=", only.Url);
        Assert.Null(raw.ParseReaction());
        Assert.DoesNotContain("synthetic", JsonSerializer.Serialize(chain));
    }

    /// <summary>QQ 附件、提及、正文和嵌套记录各自有序，不将引用内容混入原正文；坏元素跳过、未知类型保留。</summary>
    [Fact]
    public void KeepsSeparateArraysAndNestedTypesWithoutLeakingSensitiveFields()
    {
        const string source = """
        {"t":"GROUP_MESSAGE_CREATE","op":0,"d":{
          "id":"m","message_type":101,"content":"前 <@member> 后","unknown_body":{"x":"unknown-secret"},
          "message_scene":{"ext":["auth_token=auth-secret","msg_idx=idx"]},
          "mentions":[{"member_openid":"member","scope":"single","avatar":"https://example.test/?avatar-secret"}],
          "attachments":[{"content_type":"image/jpeg","url":"https://example.test/?image-secret"},
             12,{"content_type":"video/mp4"},{"content_type":"voice","voice_wav_url":"https://example.test/?voice-secret"},
             {"content_type":"file"},{"content_type":"new/custom","filename":"name.bin"},{"content_type":"audio/wav"}],
          "msg_elements":[{"message_type":0,"content":"第1项"},{"message_type":102,"msg_elements":[
             {"message_type":103,"msg_idx":"reference","msg_elements":[{"message_type":3,"ark_data":{
                "ark_type":"future-template","fields":{"jump_url":"https://example.test/?card-secret","new":"unknown-secret"}}}]}]},
            null,{"message_type":997,"content":"未来类型"}]}}
        """;
        var chain = Assert.IsType<ReceivedMessageChain>(ReceivedMessageChain.Parse(source));
        Assert.Equal(ReceivedMessageKind.Parallel, chain.Kind);
        Assert.Equal("前 <@member> 后", chain.Content);
        Assert.Contains("unknown_body", chain.Data!.FieldNames);
        Assert.Equal("member", Assert.Single(chain.Mentions!).MemberOpenId);
        Assert.Equal(new[] { "msg_idx=idx" }, chain.Data.MessageScene!.Ext);
        Assert.Equal(new[] { ReceivedAttachmentKind.Image, ReceivedAttachmentKind.Video, ReceivedAttachmentKind.Voice,
            ReceivedAttachmentKind.File, ReceivedAttachmentKind.Unknown, ReceivedAttachmentKind.Voice },
            chain.Attachments!.Select(part => part.Kind));
        Assert.Equal("new/custom", chain.Attachments![4].ContentType);
        var items = chain.MsgElements!;
        Assert.Equal(3, items.Count);
        Assert.Equal(ReceivedMessageKind.Ordinary, items[0].Kind);
        Assert.Equal("第1项", items[0].Content);
        Assert.Equal(ReceivedMessageKind.ChatHistory, items[1].Kind);
        var reference = Assert.Single(items[1].MsgElements!);
        Assert.Equal("reference", reference.MsgIdx);
        Assert.Equal(ReceivedMessageKind.Reference, reference.Kind);
        var card = Assert.Single(reference.MsgElements!);
        Assert.Equal(ReceivedMessageKind.Ark, card.Kind);
        Assert.Equal("future-template", card.ArkData!.ArkType);
        Assert.Contains("card-secret", card.ArkData.Fields!["jump_url"]);
        Assert.Equal(ReceivedMessageKind.Unknown, items[2].Kind);
        Assert.Equal(997L, items[2].MessageType);
        Assert.Equal(source, chain.realJsonstring);
        Assert.DoesNotContain("secret", JsonSerializer.Serialize(chain));
        Assert.DoesNotContain("secret", JsonSerializer.Serialize(card));
    }

    /// <summary>频道表情正文、Embed、Ark、提及和引用按频道字段读取；不凭 QQ 独有键假设频道有嵌套消息链。</summary>
    [Fact]
    public void ReadsChannelObjectsAndDoesNotTreatReactionAsContent()
    {
        const string source = """
        {"t":"DIRECT_MESSAGE_CREATE","op":0,"d":{"content":"<emoji:7> <@!person>",
          "channel_id":"ch","guild_id":"dm","mention_everyone":true,"mentions":[{"id":"person","username":"甲"}],
          "embeds":[{"title":"t","thumbnail":{"url":"https://example.test/?secret"},"fields":[{"name":"a"},{"name":"b"}]}],
          "ark":{"template_id":13,"kv":[{"key":"link","obj":[{"obj_kv":[{"key":"url","value":"https://example.test/?secret"}]}]}]},
          "message_reference":{"message_id":"old","ignore_get_message_error":true},"msg_elements":[]}}
        """;
        var chain = Assert.IsType<ReceivedMessageChain>(ReceivedMessageChain.Parse(source));
        Assert.Equal("<emoji:7> <@!person>", chain.Content);
        Assert.True(chain.Data!.MentionEveryone);
        Assert.Equal("dm", chain.Data.GuildId);
        Assert.Equal("person", Assert.Single(chain.Mentions!).Id);
        var embed = Assert.Single(chain.Embeds!);
        Assert.Equal(new[] { "a", "b" }, embed.Fields!.Select(f => f.Name));
        Assert.Contains("secret", embed.Thumbnail!.Url);
        Assert.Equal(13L, chain.Ark!.TemplateId);
        var value = Assert.Single(Assert.Single(Assert.Single(chain.Ark.Kv!).Obj!).ObjKv!);
        Assert.Contains("secret", value.Value);
        Assert.Equal("old", chain.MessageReference!.MessageId);
        Assert.True(chain.MessageReference.IgnoreGetMessageError);
        Assert.Null(chain.MsgElements);
        Assert.Null(ReceivedMessageReaction.Parse(source));
        Assert.DoesNotContain("secret", JsonSerializer.Serialize(chain));
    }

    /// <summary>好友单聊的卡片、记录和引用不会被旧文本门槛丢弃；错误字段只影响自己，重赋后没有旧字段残留。</summary>
    [Fact]
    public void StandaloneParseResetsAndIsolatesMalformedFields()
    {
        var model = new ReceivedMessageChain { realJsonstring = """
        {"op":0,"t":"C2C_MESSAGE_CREATE","d":{"content":3,"message_type":103,"attachments":{},"author":{"user_openid":"u"},
          "ark_data":{"ark_type":"map"},"msg_elements":[{"msg_idx":"old","content":"引用正文"}]}}
        """ };
        Assert.Null(model.Content);
        Assert.Null(model.Attachments);
        Assert.Equal("u", model.Data?.Author?.UserOpenId);
        Assert.Equal("map", model.ArkData?.ArkType);
        Assert.Equal("引用正文", Assert.Single(model.MsgElements!).Content);
        model.realJsonstring = """{"op":0,"t":"GROUP_AT_MESSAGE_CREATE","d":{"content":"另一条","msg_elements":[]}}""";
        Assert.Empty(model.MsgElements!);
        Assert.Equal("另一条", model.Content);
        Assert.Null(model.Data?.Author);
        Assert.Null(model.ArkData);
        model.DeserializeRequest("{invalid");
        Assert.Equal("{invalid", model.realJsonstring);
        Assert.Null(model.Data);
        Assert.Null(model.T);
        Assert.Null(model.Op);
    }

    /// <summary>仅正确操作码、完整对象事件体和已知事件名才能创建视图；控制帧和非消息始终保持原文。</summary>
    /// <param name="source">非可识别消息的输入。</param>
    [Theory]
    [InlineData("""{"op":10,"t":"C2C_MESSAGE_CREATE","d":{"content":"x"}}""")]
    [InlineData("""{"op":"0","t":"C2C_MESSAGE_CREATE","d":{"content":"x"}}""")]
    [InlineData("""{"op":0,"t":"c2c_message_create","d":{}}""")]
    [InlineData("""{"op":0,"t":"C2C_MESSAGE_CREATE","d":[]}""")]
    [InlineData("""{"op":0,"t":"READY","d":{}}""")]
    [InlineData("""{"op":0,"t":"FRIEND_ADD","d":{}}""")]
    [InlineData("""{"op":0,"op":1,"t":"GROUP_MESSAGE_CREATE","d":{}}""")]
    public void InvalidOrUnrelatedDispatchIsNotAMessage(string source)
    {
        var raw = new RawMessageEventArgs(source);
        Assert.Equal(source, raw.Text);
        Assert.Null(raw.ParseMessageChain());
        Assert.Null(raw.ParseReaction());
    }

    /// <summary>添加与移除表态均保留正确的用户、表情和目标；不转换成来信或发起操作。</summary>
    /// <param name="type">表态事件名。</param>
    /// <param name="added">是否添加。</param>
    [Theory]
    [InlineData("MESSAGE_REACTION_ADD", true)]
    [InlineData("MESSAGE_REACTION_REMOVE", false)]
    public void ReactionsHaveTheirOwnView(string type, bool added)
    {
        var text = JsonSerializer.Serialize(new { op = 0, t = type, id = "envelope", d = new
        {
            user_id = "who", channel_id = "ch", guild_id = "guild", target = new { id = "target", type = 2 },
            emoji = new { id = "277", type = 1 }, extra = "raw-secret"
        } });
        var raw = new RawMessageEventArgs(text);
        Assert.Null(raw.ParseMessageChain());
        var reaction = Assert.IsType<ReceivedMessageReaction>(raw.ParseReaction());
        Assert.Equal(added, reaction.IsAdded);
        Assert.Equal("who", reaction.Data!.UserId);
        Assert.Equal("target", reaction.Data.Target!.Id);
        Assert.Equal(2L, reaction.Data.Target.Type);
        Assert.Equal("277", reaction.Data.Emoji!.Id);
        Assert.Equal(1L, reaction.Data.Emoji.Type);
        Assert.Equal(text, reaction.realJsonstring);
        Assert.DoesNotContain("raw-secret", JsonSerializer.Serialize(reaction));
        reaction.realJsonstring = """{"op":0,"t":"MESSAGE_REACTION_ADD","d":{"emoji":{"id":5,"type":99},"target":null}}""";
        Assert.Null(reaction.Data?.Target);
        Assert.Equal(99L, reaction.Data?.Emoji?.Type);
        Assert.Null(reaction.Data?.Emoji?.Id);
        reaction.realJsonstring = """{"op":0,"t":"C2C_MESSAGE_CREATE","d":{}}""";
        Assert.Null(reaction.Data);
        Assert.Null(reaction.IsAdded);
    }
}
