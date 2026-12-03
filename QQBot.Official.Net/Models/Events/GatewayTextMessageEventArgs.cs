using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Events;

/// <summary>单聊、群 @、子频道 @ 和频道私信的文本通知；只有非空白正文才发布。</summary>
public abstract class GatewayTextMessageEventArgs : GatewayDispatchEventArgs
{
    /// <summary>固定该文本模型对应的官方事件名称。</summary>
    /// <param name="eventType">本模型唯一接受的事件名。</param>
    private protected GatewayTextMessageEventArgs(string eventType) : base(eventType) { }

    /// <summary>接收的原样正文；缺失或类型不符时为 null。</summary>
    [JsonIgnore] public abstract string? Content { get; }
}
