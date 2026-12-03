using System.Net;
using System.Text.Json;
using QQBot.Official.Net.Models.Queries;
using Xunit;
using static QQBot.Official.Net.Tests.GatewayFixture;

namespace QQBot.Official.Net.Tests;

/// <summary>以离线输入检查<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">获取机器人详情</see>的 HTTP 调用、响应映射和错误边界。</summary>
public sealed class BotInfoTests
{
    // 保留不同的空白、转义、未知键，以区别实际响应原文与重新序列化的文本。
    private const string Details = """
        { "id":"robot-003", "username":" 假\u673a器人 ", "avatar":"https://example.invalid/avatar",
          "bot":false, "union_openid":"test-union", "union_user_account":"test-account",
          "share_url":"https://example.invalid/share", "welcome_msg":" 欢迎\n使用 ",
          "fixture_extension":"NOT-FOR-SERIALIZATION" }
        """;

    /// <summary>检查<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html">详情查询</see>只用传入令牌发一次无正文 GET；调用方取得本次的具名字段及完整原文。</summary>
    /// <returns>在核对模拟请求、公开结果和二次序列化的边界后完成。</returns>
    [Fact]
    public async Task QueryUsesOnlySuppliedTokenAndReturnsTheOriginalResponse()
    {
        var gateway = new GatewayFixture { BotInfoResponse = Details };
        using var http = new HttpClient(gateway);
        await using var client = new BotClient(AppId, Secret, http, gateway.Connect);
        BotInfoResponse details = await client.Api.GetBotInfoAsync(Token);

        Assert.Equal(new[] { "GET https://api.bot.qq.com/users/@me" }, gateway.Calls);
        Assert.Equal($"QQBot {Token}", gateway.BotInfoAuthorization);
        Assert.Null(http.DefaultRequestHeaders.Authorization);
        Assert.False(gateway.BotInfoHasBody);
        Assert.Equal(Details, details.realJsonstring);
        Assert.Equal("robot-003", details.Id);
        Assert.Equal(" 假机器人 ", details.Username);
        Assert.Equal("https://example.invalid/avatar", details.Avatar);
        Assert.False(details.Bot);
        Assert.Equal("test-union", details.UnionOpenId);
        Assert.Equal("test-account", details.UnionUserAccount);
        Assert.Equal("https://example.invalid/share", details.ShareUrl);
        Assert.Equal(" 欢迎\n使用 ", details.WelcomeMsg);

        var serialized = JsonSerializer.Serialize(details);
        using var json = JsonDocument.Parse(serialized);
        var root = json.RootElement;
        Assert.Equal(details.Id, root.GetProperty("id").GetString());
        Assert.Equal(details.Username, root.GetProperty("username").GetString());
        Assert.Equal(details.Avatar, root.GetProperty("avatar").GetString());
        Assert.False(root.GetProperty("bot").GetBoolean());
        Assert.Equal(details.UnionOpenId, root.GetProperty("union_openid").GetString());
        Assert.Equal(details.UnionUserAccount, root.GetProperty("union_user_account").GetString());
        Assert.Equal(details.ShareUrl, root.GetProperty("share_url").GetString());
        Assert.Equal(details.WelcomeMsg, root.GetProperty("welcome_msg").GetString());
        Assert.False(root.TryGetProperty("realJsonstring", out _));
        Assert.DoesNotContain("NOT-FOR-SERIALIZATION", serialized);
    }

    /// <summary>区分无权限、平台错误、无效错误码与无有效身份的正常 HTTP 响应；错误消息和异常链不能包含响应原文或假凭据。</summary>
    /// <param name="status">模拟 HTTP 状态码。</param>
    /// <param name="body">离线响应正文，可故意不符合协议。</param>
    /// <returns>在本次查询失败且未重试或建立网关连接后完成。</returns>
    [Theory]
    [InlineData(403, """{"id":"fake","message":"fixture-secret-never-log"}""")]
    [InlineData(200, """{"id":"fake","code":502,"message":"fixture-token-never-log"}""")]
    [InlineData(200, """{"id":"fake","code":0,"err_code":7,"message":"fixture-secret-never-log"}""")]
    [InlineData(200, """{"id":"fake","code":null}""")]
    [InlineData(200, """{"id":"fake","err_code":true}""")]
    [InlineData(200, """{"id":"fake","code":"not-a-code"}""")]
    [InlineData(200, """{"id":"fake","err_code":0.25}""")]
    [InlineData(200, """{"id":"fake","code":18446744073709551617}""")]
    [InlineData(200, """{"username":"fixture-secret-never-log"}""")]
    [InlineData(200, """{"id":null}""")]
    [InlineData(200, """{"id":42}""")]
    [InlineData(200, """{"id":" \t"}""")]
    [InlineData(200, """[{"id":"fake"}]""")]
    [InlineData(200, "not-json:fixture-secret-never-log")]
    public async Task InvalidResponseFailsWithoutLeakingDetails(int status, string body)
    {
        var gateway = new GatewayFixture { BotInfoStatus = (HttpStatusCode)status, BotInfoResponse = body };
        using var http = new HttpClient(gateway);
        await using var client = new BotClient(AppId, Secret, http, gateway.Connect);

        var error = await Assert.ThrowsAsync<BotApiException>(() => client.Api.GetBotInfoAsync(Token));

        Assert.Equal(new[] { $"GET {BotInfoUrl}" }, gateway.Calls);
        Assert.Equal($"QQBot {Token}", gateway.BotInfoAuthorization);
        Assert.DoesNotContain(Token, error.ToString());
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.DoesNotContain(body, error.ToString());
    }

    /// <summary>复用同一接收模型时，每个可选字段独立映射；赋值或直接解析仅保留本次输入，错误文本不覆盖后续有效输入。</summary>
    [Fact]
    public void ReceiverParsesFieldsIndependentlyAndNeverKeepsStaleValues()
    {
        var model = new BotInfoResponse { realJsonstring = Details };
        const string partial = """
            {"id":"second","username":19,"avatar":null,"bot":"false","union_openid":[],
             "union_user_account":{},"share_url":false,"welcome_msg":" 仍可用 "}
            """;
        model.DeserializeRequest(partial);
        Assert.Equal(partial, model.realJsonstring);
        Assert.Equal("second", model.Id);
        Assert.Null(model.Username);
        Assert.Null(model.Avatar);
        Assert.Null(model.Bot);
        Assert.Null(model.UnionOpenId);
        Assert.Null(model.UnionUserAccount);
        Assert.Null(model.ShareUrl);
        Assert.Equal(" 仍可用 ", model.WelcomeMsg);

        // 某个字符串转义无法解码时，同一份响应的其他字段仍可读取。
        const string badName = """{"id":"next","username":"\uD800","bot":true}""";
        model.realJsonstring = badName;
        Assert.Equal(badName, model.realJsonstring);
        Assert.Equal("next", model.Id);
        Assert.Null(model.Username);
        Assert.True(model.Bot);

        string?[] invalid = [null, "", " \t ", "null", "[]", "{broken"];
        foreach (var input in invalid)
        {
            model.realJsonstring = Details;
            Assert.Equal("robot-003", model.Id);
            model.DeserializeRequest(input);
            if (input is null) Assert.True(string.IsNullOrEmpty(model.realJsonstring));
            else Assert.Equal(input, model.realJsonstring);
            Assert.Null(model.Id);
            Assert.Null(model.Username);
            Assert.Null(model.Avatar);
            Assert.Null(model.Bot);
            Assert.Null(model.UnionOpenId);
            Assert.Null(model.UnionUserAccount);
            Assert.Null(model.ShareUrl);
            Assert.Null(model.WelcomeMsg);
        }
    }

    /// <summary>缺少可选字段时仍可查询；错误类型只影响该字段，错误码显式为零不应视为失败。</summary>
    /// <returns>解析完最小详情并核对可空字段后完成。</returns>
    [Fact]
    public async Task OptionalFieldsDoNotDetermineQuerySuccess()
    {
        const string input = """{ "id":"only-id", "code":0, "err_code":"0", "bot":1, "username":{} }""";
        var gateway = new GatewayFixture { BotInfoResponse = input };
        using var http = new HttpClient(gateway);
        await using var client = new BotClient(AppId, Secret, http, gateway.Connect);

        var details = await client.Api.GetBotInfoAsync(Token);

        Assert.Equal(input, details.realJsonstring);
        Assert.Equal("only-id", details.Id);
        Assert.Null(details.Bot);
        Assert.Null(details.Username);
        Assert.Null(details.Avatar);
        Assert.Equal(new[] { $"GET {BotInfoUrl}" }, gateway.Calls);
    }

    /// <summary>客户端释放后，无论是否需要先交换令牌，均不发送详情请求或建立 WebSocket。</summary>
    /// <returns>在各个本地拒绝分支及两种传输均经核对后完成。</returns>
    [Fact]
    public async Task DisposedClientDoesNotFetchTokenOrDetails()
    {
        var gateway = new GatewayFixture();
        using var http = new HttpClient(gateway);
        await using var client = new BotClient(AppId, Secret, http, gateway.Connect);
        var api = client.Api;

        await client.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => api.GetBotInfoAsync(Token));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => api.GetBotInfoAsync());
        Assert.Empty(gateway.Calls);
    }
}
