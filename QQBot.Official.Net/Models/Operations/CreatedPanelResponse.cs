using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.post.html">创建指令面板</see>的回执；保留原始 JSON。</summary>
public sealed class CreatedPanelResponse : OperationResponse
{
    /// <summary>新创建的面板 ID。缺失或错型为 null。</summary>
    [JsonPropertyName("panel_id")] public string? PanelId { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        PanelId = null;
        var fields = root as JsonObject;
        try
        {
            if (fields?["panel_id"] is JsonValue field && field.TryGetValue<string>(out var value))
                PanelId = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        return !string.IsNullOrWhiteSpace(PanelId);
    }
}
