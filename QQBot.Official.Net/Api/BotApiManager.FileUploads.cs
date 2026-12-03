using System.Net.Http;
using QQBot.Official.Net.Models.Messages;

namespace QQBot.Official.Net.Api;

public sealed partial class BotApiManager
{
    // 签名 URL 的目标不是 QQBot API：即使调用方给后者设置了默认请求头，也不能带入文件传输。
    private static readonly HttpClient DefaultMediaUploadClient = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseDefaultCredentials = false
    });
    private readonly HttpClient mediaUploadClient;

    /// <summary>从本地路径完成<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_files.post.html">群聊富媒体分片上传和合并</see>。只上传，不发送群消息。</summary>
    /// <param name="group_openid">最终要发送媒体的群 OpenID。</param>
    /// <param name="filePath">可读本地文件的路径；仅文件名会随 QQBot API 请求提交。</param>
    /// <param name="kind">媒体用途，默认普通文件；不会根据扩展名猜测或转码。</param>
    /// <param name="token">本次操作使用的 QQBot 原始令牌；省略或空白时只换取一次，不传给文件服务器。</param>
    /// <returns>全部分片成功且合并回执通过校验后返回，其中 FileInfo 可用于本次群聊。不接受外部取消参数；SDK 释放文件和请求资源。</returns>
    /// <exception cref="ArgumentException">标识、路径、大小或媒体类型无效，或者无法打开文件。</exception>
    /// <exception cref="BotApiException">摘要读取、分片传输或平台操作失败，或者回执无效；不自动重试或发送消息。</exception>
    /// <exception cref="BotAuthenticationException">获取本次令牌失败。</exception>
    /// <exception cref="ObjectDisposedException">客户端已经释放。</exception>
    public Task<UploadedConversationMedia> UploadGroupFileAsync(string group_openid, string filePath,
        MessageMediaKind kind = MessageMediaKind.File, string? token = null) =>
        UploadLocalFileAsync(group_openid, filePath, kind, token, group: true);

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_files.post.html">群文件上传合并</see>结果。</summary>
    /// <inheritdoc cref="UploadGroupFileAsync"/>
    public UploadedConversationMedia UploadGroupFile(string group_openid, string filePath,
        MessageMediaKind kind = MessageMediaKind.File, string? token = null) =>
        UploadGroupFileAsync(group_openid, filePath, kind, token).GetAwaiter().GetResult();

    /// <summary>从本地路径完成<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_files.post.html">单聊富媒体分片上传和合并</see>。只上传，不发送消息。</summary>
    /// <param name="user_openid">最终要发送媒体的单聊用户 OpenID。</param>
    /// <param name="filePath">可读本地文件的路径；仅文件名会随 QQBot API 请求提交。</param>
    /// <param name="kind">媒体用途，默认普通文件；不会根据扩展名猜测或转码。</param>
    /// <param name="token">本次操作的原始令牌；省略或空白时只换取一次，不传给文件服务器。</param>
    /// <returns>合并回执通过校验后返回，其中 FileInfo 可用于本次单聊。不接受外部取消参数；SDK 释放文件和请求资源。</returns>
    /// <exception cref="ArgumentException">标识、路径、大小或媒体类型无效，或者无法打开文件。</exception>
    /// <exception cref="BotApiException">摘要读取、分片传输或平台操作失败，或者回执无效；不自动重试或发送消息。</exception>
    /// <exception cref="BotAuthenticationException">获取本次令牌失败。</exception>
    /// <exception cref="ObjectDisposedException">客户端已经释放。</exception>
    public Task<UploadedConversationMedia> UploadUserFileAsync(string user_openid, string filePath,
        MessageMediaKind kind = MessageMediaKind.File, string? token = null) =>
        UploadLocalFileAsync(user_openid, filePath, kind, token, group: false);

    /// <summary>同步等待<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_files.post.html">单聊文件上传合并</see>结果。</summary>
    /// <inheritdoc cref="UploadUserFileAsync"/>
    public UploadedConversationMedia UploadUserFile(string user_openid, string filePath,
        MessageMediaKind kind = MessageMediaKind.File, string? token = null) =>
        UploadUserFileAsync(user_openid, filePath, kind, token).GetAwaiter().GetResult();

    /// <summary>使用同一文件句柄、同一会话和本次令牌完成<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">准备分片</see>、逐片 PUT、<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_part_finish.post.html">确认</see>和合并。</summary>
    /// <param name="id">当前群或用户的 OpenID。</param><param name="filePath">本地文件路径。</param>
    /// <param name="kind">上传类型。</param><param name="token">本次原始令牌，可省略。</param>
    /// <param name="group">使用群聊而非单聊的准备、确认和合并端点。</param>
    /// <returns>仅在全部阶段成功后返回会话媒体，不自动转送或重试。</returns>
    private async Task<UploadedConversationMedia> UploadLocalFileAsync(string id, string filePath, MessageMediaKind kind,
        string? token, bool group)
    {
        owner.ThrowIfDisposed();
        _ = PathSegment(id, group ? "group_openid" : "user_openid");
        using var file = LocalMediaUpload.Open(filePath, kind);
        var descriptor = await file.PrepareRequestAsync().ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(token)) token = (await getAppAccessToken().ConfigureAwait(false)).access_token;

        var plan = group
            ? await PrepareGroupMediaUploadAsync(id, descriptor, token).ConfigureAwait(false)
            : await PrepareUserMediaUploadAsync(id, descriptor, token).ConfigureAwait(false);
        foreach (var part in plan.Parts.OrderBy(p => p.Index))
        {
            var confirmation = await file.PutPartAsync(mediaUploadClient, plan.UploadId, part).ConfigureAwait(false);
            if (group) await FinishGroupMediaPartAsync(id, confirmation, token).ConfigureAwait(false);
            else await FinishUserMediaPartAsync(id, confirmation, token).ConfigureAwait(false);
        }

        var merge = new ConversationMediaRequest((int)kind, upload_id: plan.UploadId, file_name: file.FileName, srv_send_msg: false);
        return group
            ? await UploadGroupMediaAsync(id, merge, token).ConfigureAwait(false)
            : await UploadUserMediaAsync(id, merge, token).ConfigureAwait(false);
    }
}
