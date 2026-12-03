using System.Net;
using System.Net.Http;
using QQBot.Official.Net.Models.Operations;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/audio_control.html">控制子频道音频</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="status">播放状态：开始 0、暂停 1、继续 2、停止 3。</param>
    /// <param name="audio_url">开始播放时的音频地址。</param>
    /// <param name="text">开始播放时可选状态文本。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<ChannelAudioAcknowledgement> ControlChannelAudioAsync(string channel_id, int status, string? audio_url = null, string? text = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (status is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(status));
        if (status == 0 && string.IsNullOrWhiteSpace(audio_url)) throw new ArgumentException("开始播放必须指定音频地址。", nameof(audio_url));
        if (status != 0 && (text is not null || audio_url is not null))
            throw new ArgumentException("暂停、继续和停止不接受音频地址或状态文本。", nameof(status));
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/audio";
        return SendOperationAsync<ChannelAudioAcknowledgement>(HttpMethod.Post, endpoint,
            new ChannelAudioControlRequest { status = status, audio_url = audio_url, text = text }, token, "控制子频道音频");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/audio_control.html">控制子频道音频</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="ControlChannelAudioAsync"/>
    public ChannelAudioAcknowledgement ControlChannelAudio(string channel_id, int status, string? audio_url = null, string? text = null, string? token = null) =>
        ControlChannelAudioAsync(channel_id, status, audio_url, text, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/put_mic.html">机器人上麦</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<ChannelAudioAcknowledgement> JoinChannelMicrophoneAsync(string channel_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/mic";
        return SendOperationAsync<ChannelAudioAcknowledgement>(HttpMethod.Put, endpoint,
            new ChannelMicrophoneRequest(), token, "机器人上麦");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/put_mic.html">机器人上麦</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="JoinChannelMicrophoneAsync"/>
    public ChannelAudioAcknowledgement JoinChannelMicrophone(string channel_id, string? token = null) =>
        JoinChannelMicrophoneAsync(channel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/delete_mic.html">机器人下麦</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<ChannelAudioAcknowledgement> LeaveChannelMicrophoneAsync(string channel_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/mic";
        return SendOperationAsync<ChannelAudioAcknowledgement>(HttpMethod.Delete, endpoint,
            new ChannelMicrophoneRequest(), token, "机器人下麦");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/delete_mic.html">机器人下麦</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="LeaveChannelMicrophoneAsync"/>
    public ChannelAudioAcknowledgement LeaveChannelMicrophone(string channel_id, string? token = null) =>
        LeaveChannelMicrophoneAsync(channel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/put_thread.html">发表帖子</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="title">帖子标题。</param>
    /// <param name="content">与 format 对应的帖子正文。</param>
    /// <param name="format">文本 1、HTML 2、Markdown 3、JSON 4。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在回执通过校验后完成；保留完整响应。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task<ForumThreadTaskResponse> PublishForumThreadAsync(string channel_id, string title, string content, uint format, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("帖子标题不能为空。", nameof(title));
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("帖子正文不能为空。", nameof(content));
        if (format is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(format));
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/threads";
        return SendOperationAsync<ForumThreadTaskResponse>(HttpMethod.Put, endpoint,
            new ForumThreadRequest { title = title, content = content, format = format }, token, "发表帖子");
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/put_thread.html">发表帖子</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="PublishForumThreadAsync"/>
    public ForumThreadTaskResponse PublishForumThread(string channel_id, string title, string content, uint format, string? token = null) =>
        PublishForumThreadAsync(channel_id, title, content, format, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/delete_thread.html">删除帖子</see>；不改变 SDK 管理的网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="thread_id">帖子 ID（不是发表任务 ID）。</param>
    /// <param name="token">原始令牌；缺省或空白时使用本实例凭据换取一次，不重试。</param>
    /// <returns>任务在平台确认成功后完成，无业务结果。不单独取消，HTTP 资源由 SDK 释放。</returns>
    /// <exception cref="ArgumentException">请求参数无效；未联网。</exception>
    /// <exception cref="BotAuthenticationException">申请访问令牌失败。</exception>
    /// <exception cref="BotApiException">平台拒绝请求、传输失败或响应形状无效。</exception>
    /// <exception cref="ObjectDisposedException">客户端已释放。</exception>
    public Task DeleteForumThreadAsync(string channel_id, string thread_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var endpoint = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/threads/{PathSegment(thread_id, nameof(thread_id))}";
        return SendNoContentOperationAsync(HttpMethod.Delete, endpoint,
            null, token, "删除帖子", HttpStatusCode.NoContent);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/delete_thread.html">删除帖子</see>，与异步入口使用同一套校验和通信流程。</summary>
    /// <inheritdoc cref="DeleteForumThreadAsync"/>
    public void DeleteForumThread(string channel_id, string thread_id, string? token = null) =>
        DeleteForumThreadAsync(channel_id, thread_id, token).GetAwaiter().GetResult();
}
