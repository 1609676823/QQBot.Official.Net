using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_files.post.html">群聊或单聊的富媒体上传与分片合并请求</see>。仅序列化要发送的官方字段。</summary>
public sealed class ConversationMediaRequest
{
    /// <summary>设置并校验本次操作的业务参数，不联网。</summary>
    /// <param name="file_type">媒体类型：1 图片、2 视频、3 语音、4 文件。</param>
    /// <param name="url">由平台获取的 HTTP 或 HTTPS 资源地址；三种上传方式只能选一种。</param>
    /// <param name="upload_id">预上传获得的任务 ID，用于在本接口合并已确认的分片。</param>
    /// <param name="file_data">直接上传的 Base64 数据，解码后的大小不能超过 5 MiB。</param>
    /// <param name="file_name">合并分片或直接上传时必填的文件名。</param>
    /// <param name="srv_send_msg">true 时要求同时发送；false 时只取得 file_info。</param>
    /// <exception cref="ArgumentException">业务参数或组合无效。</exception>
    public ConversationMediaRequest(int file_type, string? url = null, string? upload_id = null, string? file_data = null, string? file_name = null, bool? srv_send_msg = null)
    {
        if (file_type is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(file_type));
        int modes = (url is null ? 0 : 1) + (upload_id is null ? 0 : 1) + (file_data is null ? 0 : 1);
        if (modes != 1) throw new ArgumentException("请只选资源 URL、分片合并或 Base64 直传的一种。");
        if (url is not null && (!Uri.TryCreate(url, UriKind.Absolute, out var source) || source.Scheme is not ("http" or "https") || string.IsNullOrEmpty(source.Host)))
            throw new ArgumentException("资源地址须为 HTTP 或 HTTPS。", nameof(url));
        if (url is null && string.IsNullOrWhiteSpace(file_name)) throw new ArgumentException("分片合并和直传需要文件名。", nameof(file_name));
        if (upload_id is not null && string.IsNullOrWhiteSpace(upload_id)) throw new ArgumentException("无效上传任务 ID。", nameof(upload_id));
        if (file_data is not null)
        {
            if (file_data.Length > ((5 * 1024 * 1024 + 2) / 3) * 4) throw new ArgumentOutOfRangeException(nameof(file_data));
            int size;
            try { size = Convert.FromBase64String(file_data).Length; }
            catch (FormatException) { throw new ArgumentException("直传数据须为有效的 Base64。", nameof(file_data)); }
            if (size == 0 || size > 5 * 1024 * 1024) throw new ArgumentOutOfRangeException(nameof(file_data));
        }
        this.file_type = file_type;
        this.url = url;
        this.upload_id = upload_id;
        this.file_data = file_data;
        this.file_name = file_name;
        this.srv_send_msg = srv_send_msg;
    }

    /// <summary>媒体类型：1 图片、2 视频、3 语音、4 文件。</summary>
    public int file_type { get; }

    /// <summary>由平台获取的 HTTP 或 HTTPS 资源地址；三种上传方式只能选一种。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? url { get; }

    /// <summary>预上传获得的任务 ID，用于在本接口合并已确认的分片。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? upload_id { get; }

    /// <summary>直接上传的 Base64 数据，解码后的大小不能超过 5 MiB。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? file_data { get; }

    /// <summary>合并分片或直接上传时必填的文件名。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? file_name { get; }

    /// <summary>true 时要求同时发送；false 时只取得 file_info。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? srv_send_msg { get; }
}
