using System.Globalization;
using QQBot.Official.Net.Models.Queries;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#获取消息表情表态的用户列表">获取消息表情表态的用户列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="message_id">消息 ID。</param>
    /// <param name="type">表情类型：1 为系统表情、2 为 emoji。</param>
    /// <param name="id">表情 ID；可为系统表情数字字符串或 emoji 字符。</param>
    /// <param name="cookie">上一页的不透明 cookie；首次不传。</param>
    /// <param name="limit">每页数量，仅首次设置；官方默认 20，最多 50。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    /// <exception cref="ArgumentOutOfRangeException">参数超出本端点支持的范围；未发送请求。</exception>
    public async Task<MessageReactionUsersResponse> GetMessageReactionUsersAsync(string channel_id, string message_id, int type, string id, string? cookie = null, int? limit = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (limit.HasValue && (limit.Value < 1 || limit.Value > 50)) throw new ArgumentOutOfRangeException(nameof(limit));
        if (!string.IsNullOrEmpty(cookie) && limit.HasValue) throw new ArgumentException("limit 仅用于第一页。", nameof(limit));
        var path = WithQuery($"/channels/{PathSegment(channel_id, nameof(channel_id))}/messages/{PathSegment(message_id, nameof(message_id))}/reactions/{type.ToString(CultureInfo.InvariantCulture)}/{PathSegment(id, nameof(id))}", ("cookie", cookie), ("limit", limit));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<MessageReactionUsersResponse>(path, token!, "获取消息表情表态的用户列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#获取消息表情表态的用户列表">获取消息表情表态的用户列表</see>。</summary>
    /// <inheritdoc cref="GetMessageReactionUsersAsync"/>
    public MessageReactionUsersResponse GetMessageReactionUsers(string channel_id, string message_id, int type, string id, string? cookie = null, int? limit = null, string? token = null) =>
        GetMessageReactionUsersAsync(channel_id, message_id, type, id, cookie, limit, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/get_pins_message.html">获取精华消息</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<PinnedMessagesResponse> GetPinnedMessagesAsync(string channel_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/pins";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<PinnedMessagesResponse>(path, token!, "获取精华消息").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/get_pins_message.html">获取精华消息</see>。</summary>
    /// <inheritdoc cref="GetPinnedMessagesAsync"/>
    public PinnedMessagesResponse GetPinnedMessages(string channel_id, string? token = null) =>
        GetPinnedMessagesAsync(channel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedules.html">获取频道日程列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="since">起始 Unix 毫秒时间戳，可省略；不传时返回当天日程，传入时返回结束时间在该值之后的日程。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    /// <exception cref="ArgumentOutOfRangeException">参数超出本端点支持的范围；未发送请求。</exception>
    public async Task<SchedulesResponse> GetSchedulesAsync(string channel_id, long? since = null, string? token = null)
    {
        owner.ThrowIfDisposed();
        if (since.HasValue && since.Value < 0) throw new ArgumentOutOfRangeException(nameof(since));
        var path = WithQuery($"/channels/{PathSegment(channel_id, nameof(channel_id))}/schedules", ("since", since));
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<SchedulesResponse>(path, token!, "获取频道日程列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedules.html">获取频道日程列表</see>。</summary>
    /// <inheritdoc cref="GetSchedulesAsync"/>
    public SchedulesResponse GetSchedules(string channel_id, long? since = null, string? token = null) =>
        GetSchedulesAsync(channel_id, since, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedule.html">获取日程详情</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="schedule_id">日程 ID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<ScheduleResponse> GetScheduleAsync(string channel_id, string schedule_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/schedules/{PathSegment(schedule_id, nameof(schedule_id))}";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<ScheduleResponse>(path, token!, "获取日程详情").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedule.html">获取日程详情</see>。</summary>
    /// <inheritdoc cref="GetScheduleAsync"/>
    public ScheduleResponse GetSchedule(string channel_id, string schedule_id, string? token = null) =>
        GetScheduleAsync(channel_id, schedule_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_threads_list.html">获取帖子列表</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<ThreadsResponse> GetThreadsAsync(string channel_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/threads";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<ThreadsResponse>(path, token!, "获取帖子列表").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_threads_list.html">获取帖子列表</see>。</summary>
    /// <inheritdoc cref="GetThreadsAsync"/>
    public ThreadsResponse GetThreads(string channel_id, string? token = null) =>
        GetThreadsAsync(channel_id, token).GetAwaiter().GetResult();

    /// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_thread.html">获取帖子详情</see>。查询一次，不建立网关连接。</summary>
    /// <param name="channel_id">子频道 ID。</param>
    /// <param name="thread_id">帖子（主题）ID。</param>
    /// <param name="token">原始访问令牌；省略或空白时使用本客户端的凭据换取一次。</param>
    /// <returns>通过协议校验的查询结果及完整原文。分页由调用方控制。</returns>
    /// <exception cref="BotAuthenticationException">换取令牌失败；不继续查询。</exception>
    /// <exception cref="BotApiException">查询被拒、无法完成或正文不满足成功条件。</exception>
    /// <exception cref="ObjectDisposedException">所属客户端正在释放或已释放。</exception>
    /// <exception cref="ArgumentException">本次资源标识或参数组合无效；未发送请求。</exception>
    public async Task<ThreadResponse> GetThreadAsync(string channel_id, string thread_id, string? token = null)
    {
        owner.ThrowIfDisposed();
        var path = $"/channels/{PathSegment(channel_id, nameof(channel_id))}/threads/{PathSegment(thread_id, nameof(thread_id))}";
        if (string.IsNullOrWhiteSpace(token))
            token = (await getAppAccessToken().ConfigureAwait(false)).access_token;
        return await SendQueryAsync<ThreadResponse>(path, token!, "获取帖子详情").ConfigureAwait(false);
    }

    /// <summary>同步<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_thread.html">获取帖子详情</see>。</summary>
    /// <inheritdoc cref="GetThreadAsync"/>
    public ThreadResponse GetThread(string channel_id, string thread_id, string? token = null) =>
        GetThreadAsync(channel_id, thread_id, token).GetAwaiter().GetResult();
}
