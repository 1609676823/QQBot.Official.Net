namespace QQBot.Official.Net;

/// <summary>令牌交换失败。消息不含请求或响应正文、密钥和访问令牌。</summary>
/// <remarks>官方文档：<see href="https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html">获取访问凭证</see>。</remarks>
public sealed class BotAuthenticationException : Exception
{
    /// <summary>从本地诊断信息创建令牌交换异常，不附带远端正文。</summary>
    /// <param name="message">调用处准备的不含密钥或令牌的错误说明。</param>
    internal BotAuthenticationException(string message) : base(message) { }
}
