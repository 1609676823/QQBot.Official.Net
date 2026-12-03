# QQBot.Official.Net

为 [QQ 开放平台机器人 API v2](https://bot.q.qq.com/wiki/develop/api-v2/) 提供的社区 .NET SDK，非腾讯官方出品。通过 `client.Api` 查询机器人资料或发送消息；需要实时接收事件时，再用 `BotClient` 连接 WebSocket 网关。

**项目版本：1.0.0** · [MIT 许可证](LICENSE.txt) · [使用手册](docs/usage.md) · [兼容性](docs/compatibility.md)

本文的示例和文档链接指向当前源码版本。从 NuGet 包页阅读时，请打开[在线使用手册](https://gitee.com/lnsyzjw/qqbot.-official.-net/blob/master/docs/usage.md)或[源码仓库](https://gitee.com/lnsyzjw/qqbot.-official.-net)。

## 快速开始

准备 .NET 10 SDK 和已在 QQ 开放平台创建的机器人应用。以下 PowerShell 命令从本仓库根目录运行：先在旁边创建一个**不属于本仓库**的应用，再引用 SDK 工程。

```powershell
dotnet new console --name MyBot --framework net10.0 --output ../MyBot --use-program-main
dotnet add ../MyBot/MyBot.csproj reference ./QQBot.Official.Net/QQBot.Official.Net.csproj
```

将应用的 `Program.cs` 替换为以下内容。两个 `xxx` 分别代表你自己应用的 AppID 和 ClientSecret，只在未共享的本地应用中填写；`xxx` 不能登录。不要把真实值、填过值的源码或其编译产物提交或分发。

```csharp
using System;
using System.Threading.Tasks;
using QQBot.Official.Net;

namespace MyBot;

internal static class Program
{
    private static async Task Main()
    {
        string appId = "xxx";
        string clientSecret = "xxx";
        await using var client = new BotClient(appId, clientSecret);

        await client.StartBot();           // WebSocket 已握手，接收任务已安排
        await client.SessionEstablished;   // 首次连接收到 READY，鉴权已确认
        Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] 机器人已就绪。");
        await client.Completion;           // 等待本次连接结束；不自动重连
    }
}
```

```powershell
dotnet run --project ../MyBot/MyBot.csproj
```

`StartBot()` 使用默认的频道订阅。要接收 QQ 群 @ 或单聊消息，需先开通相应权限，在启动前注册处理器，并指定 `Intent.GROUP_AND_C2C_EVENT`。见[接收群 @ 消息](docs/usage.md#group-at)。只需查资料时，创建客户端后直接调用 `await client.Api.GetBotInfoAsync()`，无需启动网关。

## 下一步

| 我想…… | 从哪里开始 |
| --- | --- |
| 运行完整的事件或 Observable 示例 | [示例运行命令](docs/usage.md#gateway) · [EventDemo](samples/EventDemo/Program.cs) · [ObservableDemo](samples/ObservableDemo/Program.cs) |
| 查询机器人、群和频道资源 | [HTTP 用法与分页](docs/usage.md#http) · [查询参数和响应字段](docs/official-api-queries.md) |
| 回复消息、组合图文或上传本地文件 | [四种会话的回复入口](docs/usage.md#replies) · [消息链](docs/usage.md#message-chains) · [上传文件](docs/usage.md#file-upload) |
| 停止、复用客户端或恢复连接 | [连接生命周期](docs/usage.md#lifecycle) |
| 查权限、协议或错误边界 | [接口记录与腾讯文档链接](docs/official-api.md) |

## 安装选择与兼容性

除工程引用外，也可在仅含公开文件和占位凭据的干净副本中自行打包。下面是**另一个安装选项**，用于还没有引用本 SDK 的应用，不依赖公共包源已发布本包：

```powershell
dotnet pack ./QQBot.Official.Net/QQBot.Official.Net.csproj -c Release -o ../qqbot-packages
dotnet add ../MyBot/MyBot.csproj package QQBot.Official.Net --version 1.0.0 --source (Resolve-Path ../qqbot-packages).Path
```

后续还原也需能访问该本地源及依赖所在的 NuGet 源。SDK 声明支持 .NET 5–10、.NET Framework 4.6.2 及若干后续版本，并提供 .NET Standard 2.0、2.1 类库。旧目标用于既有应用，不代表其运行时仍在微软支持期。详见[完整框架矩阵和 Windows 离线验收](docs/compatibility.md)。

## 报告问题与安全

报告问题时请提供目标框架、所调方法、可复现步骤及脱敏错误。不要附 ClientSecret、访问令牌、会话标识、签名上传地址或原始聊天日志。如果真实密钥曾进入提交、日志或发布物，应先到 QQ 开放平台轮换密钥；改成 `xxx` 或添加 Git 忽略规则都不会清除历史副本。
