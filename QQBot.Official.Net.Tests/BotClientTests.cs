using System.Net;
using System.Text.Json;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>以模拟 HTTP 响应检查客户端构造和<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>的请求、有效期及错误脱敏，不访问线上接口。</summary>
public class BotClientTests
{
    private const string AppId = "offline-test-app";
    private const string Secret = "dummy-secret-not-for-network";
    private const string Token = "dummy-token-not-for-network";

    /// <summary>确认构造器接受非空测试凭据，但不在构造时发送请求。</summary>
    [Fact]
    public void ConstructorAcceptsValidCredentialsWithoutSendingARequest()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "{}");
        using var http = new HttpClient(handler);
        _ = new BotClient(AppId, Secret, http);
        Assert.Equal(0, handler.Calls);
    }

    /// <summary>确认空凭据的异常指出参数名，且不包含测试凭据的值。</summary>
    /// <param name="appId">待校验的模拟应用 ID，可为空。</param>
    /// <param name="clientSecret">待校验的模拟应用密钥，可为空。</param>
    /// <param name="parameter">预期被拒绝的参数名。</param>
    [Theory]
    [InlineData(null, Secret, "appId")]
    [InlineData("", Secret, "appId")]
    [InlineData("  ", Secret, "appId")]
    [InlineData(AppId, null, "clientSecret")]
    [InlineData(AppId, "", "clientSecret")]
    [InlineData(AppId, " \t", "clientSecret")]
    public void InvalidCredentialsIdentifyOnlyTheParameter(string? appId, string? clientSecret, string parameter)
    {
        var handler = new StubHandler(HttpStatusCode.OK, "{}");
        using var http = new HttpClient(handler);
        var error = Assert.ThrowsAny<ArgumentException>(() => new BotClient(appId!, clientSecret!, http));
        Assert.Equal(parameter, error.ParamName);
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.DoesNotContain(AppId, error.ToString());
        Assert.Equal(0, handler.Calls);
    }

    /// <summary>核对本地截获的<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>请求，并验证 SDK 能读取数字或数字字符串形式的有效期。</summary>
    /// <param name="expiryJson">模拟响应中 expires_in 的 JSON 字面量。</param>
    /// <param name="expectedSeconds">预期解析出的有效秒数。</param>
    /// <returns>在令牌交换及请求、响应断言完成时结束的测试任务。</returns>
    [Theory]
    [InlineData("7200", 7200)]
    [InlineData("\"7200\"", 7200)]
    [InlineData("31", 31)]
    public async Task ExchangeUsesTheOfficialProtocolAndReadsExpiry(string expiryJson, long expectedSeconds)
    {
        using var expiry = JsonDocument.Parse(expiryJson);
        var handler = new StubHandler(HttpStatusCode.OK, JsonSerializer.Serialize(new { access_token = Token, expires_in = expiry.RootElement }));
        using var http = new HttpClient(handler);
        var client = new BotClient(AppId, Secret, http);

        var result = await client.Api.getAppAccessToken();

        Assert.Equal(1, handler.Calls);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("https://api.bot.qq.com/app/getAppAccessToken", handler.Url);
        Assert.Equal("application/json", handler.MediaType);
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal(2, body.RootElement.EnumerateObject().Count());
        Assert.Equal(AppId, body.RootElement.GetProperty("appId").GetString());
        Assert.Equal(Secret, body.RootElement.GetProperty("clientSecret").GetString());
        Assert.Equal(Token, result.access_token);
        Assert.Equal(expectedSeconds, result.expires_in);
    }

    /// <summary>为<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>构造无效响应，确认异常不包含测试密钥、令牌或响应正文。</summary>
    /// <param name="status">模拟服务器返回的 HTTP 状态码。</param>
    /// <param name="responseBody">含假令牌或假密钥的固定离线响应原文，也可以是故意损坏的非 JSON。</param>
    /// <returns>在模拟请求失败并检查异常内容后完成的测试任务。</returns>
    [Theory]
    [InlineData(401, """{"access_token":"dummy-token-not-for-network","expires_in":7200,"message":"dummy-secret-not-for-network"}""")]
    [InlineData(200, """{"code":123,"message":"dummy-secret-not-for-network","access_token":"dummy-token-not-for-network","expires_in":7200}""")]
    [InlineData(200, """{"expires_in":7200,"message":"dummy-secret-not-for-network"}""")]
    [InlineData(200, """{"code":null,"access_token":"offline-only","expires_in":7200}""")]
    [InlineData(200, """{"access_token":123,"expires_in":7200}""")]
    [InlineData(200, """{"Access_token":"offline-only","expires_in":7200}""")]
    [InlineData(200, """{"access_token":" ","expires_in":7200}""")]
    [InlineData(200, """{"access_token":"dummy-token-not-for-network"}""")]
    [InlineData(200, """{"access_token":"dummy-token-not-for-network","expires_in":0}""")]
    [InlineData(200, """{"access_token":"dummy-token-not-for-network","expires_in":"-1"}""")]
    [InlineData(200, """{"access_token":"dummy-token-not-for-network","expires_in":"invalid"}""")]
    [InlineData(200, "dummy-secret-not-for-network:not-json")]
    public async Task InvalidResponseFailsWithoutLeakingSensitiveData(int status, string responseBody)
    {
        var handler = new StubHandler((HttpStatusCode)status, responseBody);
        using var http = new HttpClient(handler);
        var client = new BotClient(AppId, Secret, http);

        var error = await Assert.ThrowsAsync<BotAuthenticationException>(() => client.Api.getAppAccessToken());

        Assert.Equal(1, handler.Calls);
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.DoesNotContain(Token, error.ToString());
        Assert.DoesNotContain(responseBody, error.ToString());
    }

}
