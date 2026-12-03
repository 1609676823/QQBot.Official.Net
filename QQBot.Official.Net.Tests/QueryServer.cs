using System.Net;
using System.Text;

namespace QQBot.Official.Net.Tests;

/// <summary>只为只读查询测试记录实际请求并按顺序回放内存响应，不解析协议数据，不允许真实网络。</summary>
internal sealed class QueryServer : HttpMessageHandler
{
    private readonly Queue<(HttpStatusCode Status, string Body)> responses = new();
    internal List<(string Method, string Url, string? Authorization, string? ContentType, string? Body)> Calls { get; } = [];

    /// <summary>放入下一条固定 HTTP 响应。顺序由测试显式控制。</summary>
    /// <param name="body">假平台返回的完整成功或错误正文。</param>
    /// <param name="status">HTTP 状态。</param>
    internal void Enqueue(string body, HttpStatusCode status = HttpStatusCode.OK) => responses.Enqueue((status, body));

    /// <summary>记录方法、完整地址、认证及正文；无预期响应时立即报错，不转发。</summary>
    /// <param name="request">SDK 发送的离线请求。</param>
    /// <param name="cancellationToken">本次操作的取消信号。</param>
    /// <returns>与本次调用对应的合成响应。</returns>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Calls.Add((request.Method.Method, request.RequestUri!.AbsoluteUri, request.Headers.Authorization?.ToString(),
            request.Content?.Headers.ContentType?.MediaType, request.Content is null ? null : await request.Content.ReadAsStringAsync()));
        var response = responses.Dequeue();
        return new HttpResponseMessage(response.Status) { Content = new StringContent(response.Body, Encoding.UTF8, "application/json") };
    }
}
