using System.Text.Json;
using System.Text.Json.Nodes;
using QQBot.Official.Net.Models.Messages;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>用同一套真实入口验证自定义键盘的形状和场景权限，非法布局在交换令牌前终止。</summary>
public sealed class KeyboardContractTests
{
    /// <summary>构造不填可选 id 的最小有效按钮；返回新节点供每个测试独立改动。</summary>
    /// <returns>包含 render_data 和 action 的单个出站按钮。</returns>
    private static JsonObject NewButton() => JsonNode.Parse("""{"render_data":{"label":"试试","visited_label":"已试","style":1},"action":{"type":2,"permission":{"type":2},"data":"/demo","unsupport_tips":"请升级"}}""")!.AsObject();

    /// <summary>将一个按钮放到第一行第一列，不依赖真实键盘模板。</summary>
    /// <param name="button">归新布局所有的节点。</param><returns>待发送键盘。</returns>
    private static OutboundKeyboard Layout(JsonObject button) => new()
    {
        content = new JsonObject { ["rows"] = new JsonArray(new JsonObject { ["buttons"] = new JsonArray(button) }) }
    };

    /// <summary>必要字段不能缺失，也不能用错误的 JSON 类型传入。直接给转换器同样拒绝，不依赖后续传输。</summary>
    /// <param name="scope">字段所在子对象。</param><param name="name">要移除或破坏的字段。</param>
    [Theory]
    [InlineData("render_data", "label")]
    [InlineData("render_data", "visited_label")]
    [InlineData("render_data", "style")]
    [InlineData("action", "type")]
    [InlineData("permission", "type")]
    [InlineData("action", "data")]
    [InlineData("action", "unsupport_tips")]
    public void MissingOrWrongTypeIsNotAnOperableButton(string scope, string name)
    {
        foreach (bool omit in new[] { true, false })
        {
            var button = NewButton();
            var fields = scope == "permission" ? button["action"]!["permission"]!.AsObject() : button[scope]!.AsObject();
            if (omit) fields.Remove(name); else fields[name] = true;
            var parts = new[] { MessageSegment.RawMarkdown("md"), MessageSegment.Keyboard(Layout(button)) };
            Assert.Throws<ArgumentException>(() => MessageChainCompiler.ToQQ(parts, MessageFormat.Auto, true));
            Assert.Throws<ArgumentException>(() => MessageChainCompiler.ToChannel(parts, MessageFormat.Auto, false, out _));
        }
    }

    /// <summary>在公开链入口和原生 DTO 入口检查相同的场景规则：身份组只限子频道，选图器仅限单聊指令，扩展样式只用于 QQ。</summary>
    /// <returns>确定正确请求实际发送一次，而不合法项不联网后结束。</returns>
    [Fact]
    public async Task PublicEntrypointsEnforceSceneBeforeTokenExchange()
    {
        using var server = new QueryServer();
        using var http = new HttpClient(server);
        await using var bot = new BotClient("offline-app", "offline-secret", http);
        var role = NewButton();
        role["action"]!["permission"] = new JsonObject { ["type"] = 3, ["specify_role_ids"] = new JsonArray("offline-role") };
        var roleKey = Layout(role);
        var roleChain = MessageChain.Markdown().Text("正文").Keyboard(roleKey);
        var roleRequest = new QQMessageRequest { msg_type = 2, markdown = new() { content = "正文" }, keyboard = roleKey };
        await Assert.ThrowsAsync<ArgumentException>(() => bot.Api.ReplyToUserAsync("u", roleRequest));
        await Assert.ThrowsAsync<ArgumentException>(() => bot.Api.ReplyToGroupAsync("g", "origin", roleChain));
        var disguised = NewButton();
        disguised["action"]!["permission"]!["specify_role_ids"] = new JsonArray("offline-role");
        await Assert.ThrowsAsync<ArgumentException>(() => bot.Api.ReplyToGroupAsync("g", new QQMessageRequest
            { msg_type = 2, markdown = new() { content = "正文" }, keyboard = Layout(disguised) }));

        var picker = NewButton();
        picker["action"]!["anchor"] = 1;
        var pickerKey = Layout(picker);
        var pickerChain = MessageChain.Markdown().Text("图片").Keyboard(pickerKey);
        await Assert.ThrowsAsync<ArgumentException>(() => bot.Api.ReplyToGroupAsync("g", "origin", pickerChain));
        await Assert.ThrowsAsync<ArgumentException>(() => bot.Api.ReplyToChannelAsync("c", new ChannelMessageRequest
            { markdown = new() { content = "图片" }, keyboard = pickerKey }));
        picker["action"]!["type"] = 1;
        await Assert.ThrowsAsync<ArgumentException>(() => bot.Api.ReplyToUserAsync("u", "origin", pickerChain));
        picker["action"]!["type"] = 2;
        var extended = NewButton();
        extended["render_data"]!["style"] = 4;
        var extendedChain = MessageChain.Markdown().Text("正文").Keyboard(Layout(extended));
        await Assert.ThrowsAsync<ArgumentException>(() => bot.Api.ReplyToChannelAsync("c", "origin", extendedChain));
        Assert.Empty(server.Calls);

        for (int i = 0; i < 4; i++) server.Enqueue("""{"id":"sent"}""");
        await bot.Api.ReplyToChannelAsync("c", "origin", roleChain, token: "t");
        await bot.Api.ReplyToUserAsync("u", "origin", pickerChain, token: "t");
        await bot.Api.ReplyToGroupAsync("g", "origin", extendedChain, token: "t");
        await bot.Api.ReplyToUserAsync("u", "origin", MessageChain.Markdown().Text("正文").Keyboard(Layout(NewButton())), token: "t");
        Assert.Equal(4, server.Calls.Count);
        using var payload = JsonDocument.Parse(server.Calls[3].Body!);
        var button = payload.RootElement.GetProperty("keyboard").GetProperty("content").GetProperty("rows")[0].GetProperty("buttons")[0];
        Assert.False(button.TryGetProperty("id", out _));
        Assert.Equal("/demo", button.GetProperty("action").GetProperty("data").GetString());
    }
}
