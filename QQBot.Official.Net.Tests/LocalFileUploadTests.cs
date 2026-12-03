using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using QQBot.Official.Net.Api;
using QQBot.Official.Net.Models.Messages;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>以真实临时文件及两个相互隔离的内存 HTTP 传输核对本地文件上传，不访问平台或对象存储。</summary>
public sealed class LocalFileUploadTests
{
    private const int PrefixBytes = 10002432;
    private const string UploadId = "mock-upload-id";

    /// <summary>乱序清单下核对整文件、前缀和每片的指纹与真实 PUT 字节；只有全部确认后才能合并，不发消息。</summary>
    /// <param name="group">群聊异步使用一次交换的令牌；单聊同步使用显式令牌。</param>
    /// <returns>各场景完成最终合并并释放本地文件后的任务。</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LocalPathUploadsActualSlicesAndMergesInTheSameConversation(bool group)
    {
        using var fixture = new UploadFixture();
        int blockSize = group ? 4 * 1024 * 1024 : 7;
        byte[] source = new byte[group ? PrefixBytes + 17 : 14];
        new Random(322).NextBytes(source);
        File.WriteAllBytes(fixture.FilePath, source);
        int count = (source.Length - 1) / blockSize + 1;
        if (group) fixture.Platform.Enqueue("""{"access_token":"group-token","expires_in":300}""");
        fixture.Platform.Enqueue(Plan(source.Length, blockSize));
        for (int index = 0; index < count; index++) fixture.Platform.Enqueue("{}");
        fixture.Platform.Enqueue("""{"file_uuid":"mock-uuid","file_info":"merged-file","ttl":3600}""");

        UploadedConversationMedia result = group
            ? await fixture.Api.UploadGroupFileAsync("example id", fixture.FilePath)
            : fixture.Api.UploadUserFile("example id", fixture.FilePath, MessageMediaKind.Image, "user-token");

        Assert.Equal("merged-file", result.FileInfo);
        Assert.Null(result.Id);
        int first = group ? 1 : 0;
        var requests = fixture.Platform.Calls;
        Assert.Equal(first + count + 2, requests.Count);
        if (group) Assert.Equal(GatewayFixture.TokenUrl, requests[0].Url);
        string url = "https://api.bot.qq.com/v2/" + (group ? "groups" : "users") + "/example%20id/";
        Assert.All(requests.Skip(first), call =>
        {
            Assert.Equal("POST", call.Method);
            Assert.Equal(group ? "QQBot group-token" : "QQBot user-token", call.Authorization);
        });
        Assert.Equal(url + "upload_prepare", requests[first].Url);
        using var prepare = JsonDocument.Parse(requests[first].Body!);
        var fields = prepare.RootElement;
        Assert.Equal(group ? 4 : 1, fields.GetProperty("file_type").GetInt32());
        Assert.Equal(Path.GetFileName(fixture.FilePath), fields.GetProperty("file_name").GetString());
        Assert.Equal(source.Length.ToString(CultureInfo.InvariantCulture), fields.GetProperty("file_size").GetString());
        using var md5 = MD5.Create();
        using var sha1 = SHA1.Create();
        Assert.Equal(Digest(md5, source, 0, source.Length), fields.GetProperty("md5").GetString(), ignoreCase: true);
        Assert.Equal(Digest(sha1, source, 0, source.Length), fields.GetProperty("sha1").GetString(), ignoreCase: true);
        Assert.Equal(Digest(md5, source, 0, Math.Min(PrefixBytes, source.Length)), fields.GetProperty("md5_10m").GetString(), ignoreCase: true);

        Assert.Equal(count, fixture.Storage.Puts.Count);
        var seen = new HashSet<int>();
        for (int i = 0; i < count; i++)
        {
            var put = fixture.Storage.Puts[i];
            Assert.Equal(first + 1 + i, put.PlatformCalls); // 这片 PUT 发生时，上一片已确认，这一片尚未确认。
            Assert.Equal("PUT", put.Method);
            Assert.False(put.CarriedPrivateHeaders);
            var finish = requests[first + 1 + i];
            Assert.Equal(url + "upload_part_finish", finish.Url);
            using var confirmed = JsonDocument.Parse(finish.Body!);
            var part = confirmed.RootElement;
            Assert.Equal(UploadId, part.GetProperty("upload_id").GetString());
            int index = part.GetProperty("part_index").GetInt32();
            Assert.InRange(index, 0, count - 1);
            Assert.True(seen.Add(index));
            Assert.Equal(SignedUrl(index), put.Uri);
            int offset = index * blockSize;
            int length = Math.Min(blockSize, source.Length - offset);
            Assert.Equal((long?)length, put.ContentLength);
            Assert.Equal(length, put.Bytes.Length);
            Assert.True(new ArraySegment<byte>(source, offset, length).SequenceEqual(put.Bytes), "预签名 URL 的序号必须对应源文件中的实际字节。");
            Assert.Equal(length.ToString(CultureInfo.InvariantCulture), part.GetProperty("block_size").GetString());
            Assert.Equal(Digest(md5, source, offset, length), part.GetProperty("md5").GetString(), ignoreCase: true);
        }

        var final = requests.Last();
        Assert.Equal(url + "files", final.Url);
        using var merge = JsonDocument.Parse(final.Body!);
        var merged = merge.RootElement;
        Assert.Equal(UploadId, merged.GetProperty("upload_id").GetString());
        Assert.Equal(group ? 4 : 1, merged.GetProperty("file_type").GetInt32());
        Assert.Equal(Path.GetFileName(fixture.FilePath), merged.GetProperty("file_name").GetString());
        Assert.False(merged.TryGetProperty("srv_send_msg", out var send) && send.GetBoolean());
        Assert.False(merged.TryGetProperty("url", out _));
        Assert.False(merged.TryGetProperty("file_data", out _));
        fixture.AssertFileReleased();
    }

    /// <summary>群与单聊对空文件和大于 200 MiB 的文件在换令牌前拒绝；不尝试替用户发送消息。</summary>
    /// <param name="group">选择群或单聊。</param>
    /// <param name="length">写入的文件长度；只设置长度，不生成同样大小的内存对象。</param>
    /// <returns>检查没有网络请求且可独占重新打开文件后完成。</returns>
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 0)]
    [InlineData(true, 209715201)]
    [InlineData(false, 209715201)]
    public async Task InvalidFileSizeNeverStartsAnUpload(bool group, int length)
    {
        using var fixture = new UploadFixture();
        using (var file = File.Create(fixture.FilePath)) file.SetLength(length);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => group
            ? fixture.Api.UploadGroupFileAsync("g", fixture.FilePath)
            : fixture.Api.UploadUserFileAsync("u", fixture.FilePath));
        Assert.Empty(fixture.Platform.Calls);
        Assert.Empty(fixture.Storage.Puts);
        fixture.AssertFileReleased();
    }

    /// <summary>必填会话、类型、路径及不存在的文件不会换令牌或泄漏文件句柄。</summary>
    /// <returns>核对所有不合法的调用均未到达内存传输后完成。</returns>
    [Fact]
    public async Task InvalidArgumentsAreRejectedBeforeAnyHttp()
    {
        using var fixture = new UploadFixture();
        File.WriteAllBytes(fixture.FilePath, [1]);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => fixture.Api.UploadGroupFileAsync(" ", fixture.FilePath));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => fixture.Api.UploadUserFileAsync("u", fixture.FilePath, (MessageMediaKind)17));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => fixture.Api.UploadGroupFileAsync("g", ""));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => fixture.Api.UploadGroupFileAsync("g", fixture.FilePath + ".missing"));
        Assert.Empty(fixture.Platform.Calls);
        Assert.Empty(fixture.Storage.Puts);
        fixture.AssertFileReleased();
    }

    /// <summary>令牌、清单、存储、确认或合并失败时止于本步，不重试、不发送、不把敏感 URL 或远端正文写入异常。</summary>
    /// <param name="stage">模拟失败环节。</param><param name="qqCalls">允许的 QQ 请求总数。</param>
    /// <param name="puts">允许的对象存储请求总数。</param>
    /// <returns>失败可观察且文件已释放后完成。</returns>
    [Theory]
    [InlineData("auth", 1, 0)]
    [InlineData("plan", 1, 0)]
    [InlineData("put", 1, 1)]
    [InlineData("redirect", 1, 1)]
    [InlineData("unconsumed", 1, 1)]
    [InlineData("finish", 2, 1)]
    [InlineData("second-put", 2, 2)]
    [InlineData("second-finish", 3, 2)]
    [InlineData("merge", 3, 1)]
    public async Task FailureStopsBeforeAnyLaterAction(string stage, int qqCalls, int puts)
    {
        using var fixture = new UploadFixture();
        File.WriteAllBytes(fixture.FilePath, [1, 2, 3]);
        if (stage == "auth") fixture.Platform.Enqueue("private-remote-error", HttpStatusCode.Forbidden);
        else
        {
            bool threeParts = stage == "second-put" || stage == "second-finish";
            fixture.Platform.Enqueue(Plan(stage == "plan" ? 2 : 3, threeParts ? 1 : 3));
            if (threeParts) fixture.Platform.Enqueue("{}");
            if (stage == "finish") fixture.Platform.Enqueue("private-remote-error", HttpStatusCode.Forbidden);
            if (stage == "second-finish") fixture.Platform.Enqueue("private-remote-error", HttpStatusCode.Forbidden);
            else if (stage == "merge")
            {
                fixture.Platform.Enqueue("{}");
                fixture.Platform.Enqueue("""{"ttl":100}"""); // 2xx 但缺 file_info，不算合并成功。
            }
            fixture.Storage.ApplyStatusAtPut = stage == "second-put" ? 2 : 1;
            fixture.Storage.ResponseStatus = stage == "put" || stage == "second-put" ? HttpStatusCode.Forbidden :
                stage == "redirect" ? HttpStatusCode.TemporaryRedirect : HttpStatusCode.OK;
            fixture.Storage.ConsumeRequestBody = stage != "unconsumed";
        }
        var error = await Record.ExceptionAsync(() =>
            fixture.Api.UploadGroupFileAsync("g", fixture.FilePath, token: stage == "auth" ? null : "supplied"));
        if (stage == "auth") Assert.IsType<BotAuthenticationException>(error);
        else Assert.IsType<BotApiException>(error);
        Assert.DoesNotContain("signature-not-for-logs", error!.ToString());
        Assert.DoesNotContain("private-remote-error", error.ToString());
        Assert.DoesNotContain("cos.example.test", error.ToString());
        Assert.Equal(qqCalls, fixture.Platform.Calls.Count);
        Assert.Equal(puts, fixture.Storage.Puts.Count);
        fixture.AssertFileReleased();
    }

    /// <summary>第二片的签名地址无效时，整份清单在第一片传输前就应被拒绝。</summary>
    /// <param name="badUrl">不允许用于文件上传的地址。</param>
    /// <returns>验证没有发送任何文件字节或确认请求。</returns>
    [Theory]
    [InlineData("http://cos.example.test/two")]
    [InlineData("https://name@cos.example.test/two")]
    [InlineData("https://cos.example.test/two#fragment")]
    public async Task InvalidLaterDestinationRejectsEntirePlan(string badUrl)
    {
        using var fixture = new UploadFixture();
        File.WriteAllBytes(fixture.FilePath, [1, 2]);
        fixture.Platform.Enqueue(JsonSerializer.Serialize(new
        {
            upload_id = UploadId, block_size = "1", parts = new[]
            {
                new { index = 0, block_size = "1", presigned_url = SignedUrl(0) },
                new { index = 1, block_size = "1", presigned_url = badUrl }
            }
        }));
        await Assert.ThrowsAsync<BotApiException>(() => fixture.Api.UploadGroupFileAsync("g", fixture.FilePath, token: "stub"));
        Assert.Single(fixture.Platform.Calls);
        Assert.Empty(fixture.Storage.Puts);
        fixture.AssertFileReleased();
    }

    /// <summary>构造明显逆序的内存分片清单，给每片不同的签名 URL。</summary>
    /// <param name="length">完整文件的字节数。</param><param name="blockSize">平台分配的常规分块大小。</param>
    /// <returns>序列化的预上传成功回执。</returns>
    private static string Plan(int length, int blockSize)
    {
        var parts = Enumerable.Range(0, (length - 1) / blockSize + 1).Reverse().Select(index => new
        {
            index,
            block_size = Math.Min(blockSize, length - index * blockSize).ToString(CultureInfo.InvariantCulture),
            presigned_url = SignedUrl(index)
        });
        return JsonSerializer.Serialize(new { upload_id = UploadId, block_size = blockSize.ToString(CultureInfo.InvariantCulture), parts });
    }

    /// <summary>用于检查宿主、路径与查询均未被改变的假签名地址。</summary>
    /// <param name="index">分片索引。</param><returns>合成 HTTPS 地址。</returns>
    private static string SignedUrl(int index) => $"https://cos.example.test/part/{index}?sign=signature-not-for-logs";

    /// <summary>独立计算指定字节区间的期望摘要，兼容 .NET Framework。</summary>
    /// <param name="algorithm">预期使用的摘要算法。</param><param name="bytes">源文件的字节。</param>
    /// <param name="offset">起始位置。</param><param name="length">此次计入摘要的字节数。</param>
    /// <returns>不含分隔符的十六进制字符串。</returns>
    private static string Digest(HashAlgorithm algorithm, byte[] bytes, int offset, int length) =>
        BitConverter.ToString(algorithm.ComputeHash(bytes, offset, length)).Replace("-", "");

    /// <summary>拥有一次测试使用的临时文件、客户端和两个离线传输；替身不能回退到真实网络。</summary>
    private sealed class UploadFixture : IDisposable
    {
        internal readonly string FilePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".bin");
        internal readonly QueryServer Platform = new();
        internal readonly StorageHandler Storage;
        internal readonly BotApiManager Api;
        private readonly HttpClient qq;
        private readonly HttpClient cos;
        private readonly BotClient bot;

        /// <summary>QQ 客户端故意带调用者私有头；COS 传输必须独立，不能继承它。</summary>
        internal UploadFixture()
        {
            Storage = new StorageHandler(Platform);
            qq = new HttpClient(Platform);
            qq.DefaultRequestHeaders.Add("X-Caller-Private", "qq-only");
            qq.DefaultRequestHeaders.Add("Cookie", "qq=private");
            cos = new HttpClient(Storage);
            bot = new BotClient("mock-app", "mock-secret", qq);
            Api = new BotApiManager(bot, "mock-app", "mock-secret", qq, false, cos);
        }

        /// <summary>独占读写成功，证明 SDK 在成功和失败路径都没有持有文件句柄。</summary>
        internal void AssertFileReleased()
        {
            using var exclusive = File.Open(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Assert.True(exclusive.CanWrite);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            bot.DisposeAsync().AsTask().GetAwaiter().GetResult();
            cos.Dispose();
            qq.Dispose();
            File.Delete(FilePath);
        }
    }

    /// <summary>在内存中实际消费 PUT 的二进制内容，只记录可验证的请求；从不处理 QQ 请求。</summary>
    /// <param name="platform">用于核对确认与发送的相对顺序。</param>
    private sealed class StorageHandler(QueryServer platform) : HttpMessageHandler
    {
        internal readonly List<(string Method, string Uri, long? ContentLength, bool CarriedPrivateHeaders, byte[] Bytes, int PlatformCalls)> Puts = [];
        internal HttpStatusCode ResponseStatus = HttpStatusCode.OK;
        internal int ApplyStatusAtPut = 1;
        internal bool ConsumeRequestBody = true;

        /// <summary>成功时消费整个请求；可模拟服务端未消费正文就提前答复或返回重定向。</summary>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = request.Content!;
            byte[] bytes = ConsumeRequestBody ? await content.ReadAsByteArrayAsync().ConfigureAwait(false) : [];
            Puts.Add((request.Method.Method, request.RequestUri!.AbsoluteUri, content.Headers.ContentLength,
                request.Headers.Contains("Authorization") || request.Headers.Contains("Cookie") || request.Headers.Contains("X-Caller-Private"),
                bytes, platform.Calls.Count));
            var status = Puts.Count == ApplyStatusAtPut ? ResponseStatus : HttpStatusCode.OK;
            var response = new HttpResponseMessage(status) { Content = new StringContent("private-remote-error") };
            if (status == HttpStatusCode.TemporaryRedirect) response.Headers.Location = new Uri("https://other.example.test/");
            return response;
        }
    }
}
