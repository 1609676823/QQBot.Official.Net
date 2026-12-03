using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using QQBot.Official.Net.Models.Messages;

namespace QQBot.Official.Net.Api;

/// <summary>持有一次本地富媒体上传的文件句柄和读取进度；生成摘要、按网关清单顺序直传分片，不拥有客户端、不访问 QQ 业务接口。</summary>
internal sealed class LocalMediaUpload : IDisposable
{
    private const int BufferSize = 64 * 1024;
    private const int PrefixBytes = 10002432;
    private const long MaxFileBytes = 200L * 1024 * 1024;

    private readonly FileStream file;
    private readonly long length;
    private readonly MessageMediaKind kind;
    private string? originalSha1;
    private SHA1? sentSha1;
    private int nextIndex;
    private bool unusable;

    /// <summary>接管已验证的单个普通文件。不保存完整路径用于后续重新打开。</summary>
    /// <param name="file">已打开且不共享写入的只读文件句柄，归本对象释放。</param>
    /// <param name="length">打开时核实的字节数。</param><param name="fileName">提交给平台的文件名，不含路径。</param>
    /// <param name="kind">调用方指定的富媒体类型。</param>
    private LocalMediaUpload(FileStream file, long length, string fileName, MessageMediaKind kind)
    {
        this.file = file;
        this.length = length;
        this.kind = kind;
        FileName = fileName;
    }

    /// <summary>发给平台的文件名，仅含最后一个路径段。</summary>
    internal string FileName { get; }

    /// <summary>在换令牌前打开文件，拒绝空文件、非普通文件及超过本地上传安全上限的文件。允许多个只读者，不共享写入或删除。</summary>
    /// <param name="filePath">本机文件系统路径，不接收 URL 或 UNC 网络位置。</param>
    /// <param name="kind">图片、视频、语音或文件。</param>
    /// <returns>持有同一文件句柄的上传任务，调用方必须释放。</returns>
    /// <exception cref="ArgumentException">路径、类型或文件大小无效，或文件不能打开读取。</exception>
    internal static LocalMediaUpload Open(string filePath, MessageMediaKind kind)
    {
        if (kind is not (MessageMediaKind.Image or MessageMediaKind.Video or MessageMediaKind.Voice or MessageMediaKind.File))
            throw new ArgumentOutOfRangeException(nameof(kind));
        if (string.IsNullOrWhiteSpace(filePath) || filePath.StartsWith(@"\\", StringComparison.Ordinal) ||
            filePath.StartsWith("//", StringComparison.Ordinal) || filePath.IndexOf("://", StringComparison.Ordinal) >= 0)
            throw new ArgumentException("需要可读的本地文件路径。", nameof(filePath));

        FileStream? handle = null;
        try
        {
            var path = Path.GetFullPath(filePath);
            var name = Path.GetFileName(path);
            var info = new FileInfo(path);
            if (string.IsNullOrWhiteSpace(name) || !info.Exists || (info.Attributes & (FileAttributes.Directory | FileAttributes.Device)) != 0)
                throw new ArgumentException("需要可读的普通文件。", nameof(filePath));
            // 先用元数据排除空文件（包括可能阻塞打开的零长 FIFO），再以句柄上的长度为准。
            if (info.Length == 0) throw new ArgumentOutOfRangeException(nameof(filePath), "本地上传文件不能为空。");

            handle = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            long bytes = handle.Length;
            if (bytes <= 0 || bytes > MaxFileBytes)
                throw new ArgumentOutOfRangeException(nameof(filePath), "本地文件上传接受 1 字节至 200 MiB 的文件。");
            var upload = new LocalMediaUpload(handle, bytes, name, kind);
            handle = null; // 成功移交所有权，异常时由 finally 收尾。
            return upload;
        }
        catch (ArgumentOutOfRangeException) { throw; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            throw new ArgumentException("无法打开本地媒体文件。", nameof(filePath));
        }
        finally { handle?.Dispose(); }
    }

    /// <summary>为<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_id_upload_prepare.post.html">单聊</see>或<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html">群聊预上传</see>一次前向计算完整 MD5/SHA1 及前 10002432 字节的 MD5，并将文件位置复位。</summary>
    /// <returns>能直接提交给本场景预上传操作的 JSON 请求模型；不执行 HTTP。</returns>
    /// <exception cref="InvalidOperationException">本次文件已经准备或已不能继续使用。</exception>
    /// <exception cref="BotApiException">文件读取、内容稳定性或摘要计算失败。</exception>
    internal async Task<MediaUploadPrepareRequest> PrepareRequestAsync()
    {
        if (unusable || originalSha1 != null) throw new InvalidOperationException("本次文件已准备或不能继续使用。");
        try
        {
            using var md5 = MD5.Create();
            using var sha1 = SHA1.Create();
            using var prefix = MD5.Create();
            var buffer = new byte[BufferSize];
            long read = 0;
            while (read < length)
            {
                int n = await file.ReadAsync(buffer, 0, (int)Math.Min(buffer.Length, length - read)).ConfigureAwait(false);
                if (n == 0) throw new IOException("读取本地媒体时提早到达文件末尾。");
                md5.TransformBlock(buffer, 0, n, buffer, 0);
                sha1.TransformBlock(buffer, 0, n, buffer, 0);
                if (read < PrefixBytes)
                    prefix.TransformBlock(buffer, 0, (int)Math.Min(n, PrefixBytes - read), buffer, 0);
                read += n;
            }
            if (file.Length != length) throw new IOException("读取期间文件长度改变。");
            var wholeMd5 = FinishDigest(md5);
            originalSha1 = FinishDigest(sha1);
            var prefixMd5 = FinishDigest(prefix);
            file.Position = 0;
            sentSha1 = SHA1.Create();
            return new MediaUploadPrepareRequest((int)kind, length.ToString(CultureInfo.InvariantCulture), FileName, wholeMd5, originalSha1, prefixMd5);
        }
        catch (Exception)
        {
            unusable = true;
            throw new BotApiException("无法读取本地媒体或准备文件摘要。");
        }
    }

    /// <summary>对<see href="https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/rich-media.html">当前分片的预签名地址</see>执行一次原始 HTTPS PUT，仅成功且客户端已写完全部字节时才返回可用于<see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_part_finish.post.html">分片完成确认</see>的参数。</summary>
    /// <param name="isolatedClient">仅用于 COS、不含默认头/凭据/Cookie 且禁止重定向的专用客户端。</param>
    /// <param name="uploadId">本次通过预上传取得的任务号。</param><param name="part">从零递增的本次分片目标。</param>
    /// <returns>本片的实际大小和 MD5（十六进制）；不自动重试、确认或合并。</returns>
    /// <exception cref="BotApiException">清单、文件或 COS 响应无效。本次上传不可继续，不暴露签名 URL、完整路径或远端正文。</exception>
    internal async Task<MediaUploadPartFinishRequest> PutPartAsync(HttpClient isolatedClient, string uploadId, MediaPartDestination part)
    {
        if (unusable || sentSha1 == null || originalSha1 == null) throw new InvalidOperationException("本次文件未就绪或不能继续使用。");
        try
        {
            if (isolatedClient is null || isolatedClient.DefaultRequestHeaders.Any() || string.IsNullOrWhiteSpace(uploadId) || part == null ||
                part.Index != nextIndex || !long.TryParse(part.BlockSize, NumberStyles.None, CultureInfo.InvariantCulture, out var bytes) ||
                bytes <= 0 || file.Length != length || bytes > length - file.Position ||
                !Uri.TryCreate(part.PresignedUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
                string.IsNullOrEmpty(uri.Host) || uri.UserInfo.Length != 0 || uri.Fragment.Length != 0)
                throw new InvalidOperationException("上传客户端、文件或分片目标无效。");

            using var request = new HttpRequestMessage(HttpMethod.Put, uri);
            var content = new PartContent(file, bytes, sentSha1);
            request.Content = content;
            using var response = await isolatedClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.OK || content.SentMd5 == null)
                throw new IOException("分片未获得完整上传确认。");
            if (file.Length != length || (file.Position == length && FinishDigest(sentSha1) != originalSha1))
                throw new IOException("上传字节与原文件不一致。");

            return new MediaUploadPartFinishRequest(uploadId, nextIndex++, part.BlockSize, content.SentMd5);
        }
        catch (Exception)
        {
            unusable = true;
            throw new BotApiException("当前媒体分片上传失败；未提交本片完成确认。");
        }
    }

    /// <summary>结束本次摘要计算，以无分隔符的小写十六进制返回；兼容旧框架。</summary>
    /// <param name="algorithm">已接收所有目标字节的摘要算法。</param><returns>完整的十六进制摘要。</returns>
    private static string FinishDigest(HashAlgorithm algorithm)
    {
        algorithm.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return BitConverter.ToString(algorithm.Hash!).Replace("-", "").ToLowerInvariant();
    }

    /// <summary>只在 COS 传输索取正文时读取并写出指定片段；不拥有源句柄，也不缓冲整个分片。</summary>
    private sealed class PartContent : HttpContent
    {
        private readonly FileStream source;
        private readonly long size;
        private readonly SHA1 fullHash;
        private int started;

        /// <summary>使用当前文件位置作为本片起点，只允许序列化一次。</summary>
        /// <param name="source">上传任务持有的句柄。</param><param name="size">本片实际字节数。</param><param name="fullHash">整个 PUT 序列共用的文件完整性校验。</param>
        internal PartContent(FileStream source, long size, SHA1 fullHash)
        {
            this.source = source;
            this.size = size;
            this.fullHash = fullHash;
        }

        /// <summary>只有全部数据真正交给传输后才有值；从不从 ETag 猜测摘要。</summary>
        internal string? SentMd5 { get; private set; }

        /// <inheritdoc/>
        protected override bool TryComputeLength(out long length)
        {
            length = size;
            return true;
        }

        /// <inheritdoc/>
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
            WritePartAsync(stream, CancellationToken.None);

#if NET5_0_OR_GREATER
        /// <inheritdoc/>
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken) =>
            WritePartAsync(stream, cancellationToken);
#endif

        /// <summary>边供给 COS 边记录实际传输的本片 MD5 和全文件 SHA1；拒绝重复写入同一请求。</summary>
        /// <param name="target">传输提供的输出流。</param><param name="token">宿主传输的取消信号。</param><returns>这次定长写入结束时完成。</returns>
        private async Task WritePartAsync(Stream target, CancellationToken token)
        {
            if (Interlocked.Exchange(ref started, 1) != 0) throw new InvalidOperationException("不重发分片正文。");
            using var md5 = MD5.Create();
            var buffer = new byte[BufferSize];
            for (long remaining = size; remaining > 0;)
            {
                int n = await source.ReadAsync(buffer, 0, (int)Math.Min(buffer.Length, remaining), token).ConfigureAwait(false);
                if (n == 0) throw new IOException("分片读取未得到足够字节。");
                await target.WriteAsync(buffer, 0, n, token).ConfigureAwait(false);
                md5.TransformBlock(buffer, 0, n, buffer, 0);
                fullHash.TransformBlock(buffer, 0, n, buffer, 0);
                remaining -= n;
            }
            SentMd5 = FinishDigest(md5);
        }
    }

    /// <summary>释放文件和累计校验，不再允许读取或上传。</summary>
    public void Dispose()
    {
        unusable = true;
        sentSha1?.Dispose();
        file.Dispose();
    }
}
