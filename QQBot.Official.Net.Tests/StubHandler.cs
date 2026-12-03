using System.Net;
using System.Text;

namespace QQBot.Official.Net.Tests;

/// <summary>在内存中截获 SDK 的<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>请求并返回预设响应，不发送任何 HTTP 流量。</summary>
/// <param name="status">模拟服务器返回的 HTTP 状态码。</param>
/// <param name="responseBody">作为 UTF-8 JSON 返回的测试响应文本。</param>
internal sealed class StubHandler(HttpStatusCode status, string responseBody) : HttpMessageHandler
{
    public int Calls { get; private set; }
    public HttpMethod? Method { get; private set; }
    public string? Url { get; private set; }
    public string? MediaType { get; private set; }
    public string? Body { get; private set; }
    /// <summary>可选的离线门闩：只暂停首次请求的响应，以便在同一客户端上交错发起下一次请求。</summary>
    public TestGate? BeforeFirstResponse { get; set; }

    /// <summary>记录最近一次请求的方法、地址、媒体类型和正文，返回预设的本地响应。</summary>
    /// <param name="request">SDK 传入的测试请求，字段可在测试结束前检查。</param>
    /// <param name="cancellationToken">请求已取消时，不记录这次调用。</param>
    /// <returns>包含构造时指定状态码和正文的模拟响应。</returns>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Calls++;
        Method = request.Method;
        Url = request.RequestUri?.AbsoluteUri;
        MediaType = request.Content?.Headers.ContentType?.MediaType;
        Body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
        if (Calls == 1 && BeforeFirstResponse is { } gate) await gate.Wait(cancellationToken);
        return new HttpResponseMessage(status) { Content = new StringContent(responseBody, Encoding.UTF8, "application/json") };
    }
}
