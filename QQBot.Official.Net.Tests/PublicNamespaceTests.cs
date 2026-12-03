using QQBot.Official.Net.Api;
using QQBot.Official.Net.Models.Connection;
using QQBot.Official.Net.Models.Events;
using QQBot.Official.Net.Models.Queries;
using Xunit;

namespace QQBot.Official.Net.Tests;

/// <summary>验证调用方从同一 SDK 程序集引用客户端、接口管理器和三类模型时使用的完整类型名。</summary>
public sealed class PublicNamespaceTests
{
    /// <summary>根空间仅保留客户端等基础类型；管理器和模型在新位置可见，不再从根空间重复导出。</summary>
    [Fact]
    public void ApiAndModelsAreExportedFromTheirOwnNamespacesInTheSameAssembly()
    {
        const string root = "QQBot.Official.Net";
        var sdk = typeof(BotClient).Assembly;
        Assert.Equal(root, sdk.GetName().Name);
        var core = new[] { typeof(BotClient), typeof(Intent), typeof(GatewayEvents), typeof(ReceivedMessageStream),
            typeof(ObservableExtensions), typeof(BotApiException), typeof(BotAuthenticationException), typeof(BotGatewayException) };
        Assert.Equal(core.OrderBy(t => t.Name), sdk.GetExportedTypes().Where(t => t.Namespace == root).OrderBy(t => t.Name));

        foreach (var (type, name) in new[]
        {
            (typeof(BotApiManager), "Api.BotApiManager"),
            (typeof(AppAccessToken), "Models.Connection.AppAccessToken"),
            (typeof(GroupAtMessageEventArgs), "Models.Events.GroupAtMessageEventArgs"),
            (typeof(BotInfoResponse), "Models.Queries.BotInfoResponse")
        })
        {
            Assert.Same(type, sdk.GetType(root + "." + name));
            Assert.Null(sdk.GetType(root + "." + type.Name));
        }
    }
}
