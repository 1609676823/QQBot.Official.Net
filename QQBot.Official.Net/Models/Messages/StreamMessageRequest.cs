using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Messages;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_stream_messages.post.html">单聊流式消息的一个分片</see>。仅序列化要发送的官方字段。</summary>
public sealed class StreamMessageRequest
{
    /// <summary>设置并校验本次操作的业务参数，不联网。</summary>
    /// <param name="content_raw">此片内容，结束片可不携带正文。</param>
    /// <param name="index">从零起的分片序号。</param>
    /// <param name="stream_msg_id">上一片回执的 ID；首片省略。</param>
    /// <param name="input_mode">append 追加或 replace 替换。</param>
    /// <param name="input_state">1 生成中，10 生成结束。</param>
    /// <param name="content_type">text 或 markdown。</param>
    /// <param name="event_id">被动回复的事件 ID，不能与 msg_id 同传。</param>
    /// <param name="msg_id">被动回复的消息 ID，不能与 event_id 同传。</param>
    /// <param name="msg_seq">同一条被动回复的去重序号。</param>
    /// <param name="is_wakeup">是否为召回消息。</param>
    /// <exception cref="ArgumentException">业务参数或组合无效。</exception>
    public StreamMessageRequest(string? content_raw = null, int? index = null, string? stream_msg_id = null, string? input_mode = null, int? input_state = null, string? content_type = null, string? event_id = null, string? msg_id = null, int? msg_seq = null, bool? is_wakeup = null)
    {
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
        if (input_mode is not (null or "replace" or "append")) throw new ArgumentException("未知的流式输入模式。", nameof(input_mode));
        if (input_state is not (null or 1 or 10)) throw new ArgumentOutOfRangeException(nameof(input_state));
        if (content_type is not (null or "text" or "markdown")) throw new ArgumentException("未知的流式内容格式。", nameof(content_type));
        if (msg_id is not null && event_id is not null) throw new ArgumentException("消息 ID 和事件 ID 不得同时指定。");
        if (index > 0 && string.IsNullOrWhiteSpace(stream_msg_id)) throw new ArgumentException("续片需要先前的流式消息 ID。", nameof(stream_msg_id));
        this.content_raw = content_raw;
        this.index = index;
        this.stream_msg_id = stream_msg_id;
        this.input_mode = input_mode;
        this.input_state = input_state;
        this.content_type = content_type;
        this.event_id = event_id;
        this.msg_id = msg_id;
        this.msg_seq = msg_seq;
        this.is_wakeup = is_wakeup;
    }

    /// <summary>此片内容，结束片可不携带正文。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? content_raw { get; }

    /// <summary>从零起的分片序号。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? index { get; }

    /// <summary>上一片回执的 ID；首片省略。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? stream_msg_id { get; }

    /// <summary>append 追加或 replace 替换。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? input_mode { get; }

    /// <summary>1 生成中，10 生成结束。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? input_state { get; }

    /// <summary>text 或 markdown。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? content_type { get; }

    /// <summary>被动回复的事件 ID，不能与 msg_id 同传。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? event_id { get; }

    /// <summary>被动回复的消息 ID，不能与 event_id 同传。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? msg_id { get; }

    /// <summary>同一条被动回复的去重序号。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? msg_seq { get; }

    /// <summary>是否为召回消息。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? is_wakeup { get; }
}
