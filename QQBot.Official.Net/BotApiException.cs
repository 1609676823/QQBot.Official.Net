namespace QQBot.Official.Net;

/// <summary>官方 HTTP 业务接口调用失败。不包含令牌、完整响应或远端错误消息。</summary>
public sealed class BotApiException : Exception
{
    /// <summary>使用 SDK 准备的诊断信息创建异常。</summary>
    /// <param name="message">不含令牌、密钥、远端正文的本地说明。</param>
    internal BotApiException(string message) : base(message) { }
}
