using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace QQBot.Official.Net.Models.Operations;

/// <summary><see href="https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.put.html">修改全局自定义菜单</see>或修改指令面板的回执；保留原始 JSON。</summary>
public sealed class BotConfigurationVersionResponse : OperationResponse
{
    /// <summary>修改后的版本号。缺失或错型为 null。</summary>
    [JsonPropertyName("version")] public long? Version { get; private set; }

    /// <inheritdoc/>
    internal override bool ReadFields(JsonNode? root)
    {
        Version = null;
        var fields = root as JsonObject;
        try
        {
            if (fields?["version"] is JsonValue field && field.TryGetValue<long>(out var value))
                Version = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (IsFieldError(ex)) { }
        return Version >= 0;
    }
}
