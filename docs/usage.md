# QQBot.Official.Net 使用手册

[快速开始](../README.md#快速开始)给出了创建应用和引用 SDK 的完整命令。下文除创建客户端的示例外，均假定 `client` 是本应用的 `BotClient`，资源 ID 来自本应用有权访问的会话。命令从源码仓库根目录运行。

[只调用 HTTP](#http) · [运行网关示例](#gateway) · [接收群 @](#group-at) · [回复文本](#replies) · [消息链](#message-chains) · [上传文件](#file-upload) · [断开与恢复](#lifecycle)

<a id="http"></a>

## 只调用 HTTP：获取机器人资料

查询不要求 WebSocket 在线，也不需要先手动获取令牌。以下代码放在异步方法中；`using` 放在文件顶部。

```csharp
using QQBot.Official.Net;
using QQBot.Official.Net.Models.Queries;

// xxx 是占位符，只在未共享的本地应用中填写。
string appId = "xxx";
string clientSecret = "xxx";
await using var client = new BotClient(appId, clientSecret);
BotInfoResponse bot = await client.Api.GetBotInfoAsync();
```

返回的 `bot.Id`、`bot.Username` 等属性对应平台资料。可选字段缺失时可能为 `null`。`realJsonstring` 是完整 HTTP 响应，不是安全日志，不应打印。`client.Api` 使用这个实例的凭据，与进程中的其他机器人无关。

- **使用默认凭据：** SDK 用本实例的 AppID 和 ClientSecret 换取令牌。独立查询省略 `token` 或传空白时每次都会换取，不会复用上一次的令牌。
- **使用已有令牌：** 例如 `await client.Api.GetBotInfoAsync(token: existingAccessToken)`。传不带 `QQBot ` 前缀的原始令牌；401 不会触发自动刷新或重试。
- **只为一次请求覆盖凭据：** `await client.Api.getAppAccessToken(appId: otherAppId, clientSecret: otherSecret)`。省略某个参数或传 `null` 时沿用该字段的实例值，不更改客户端；显式空串或空白不合法。
- **失败和取消：** 必填 ID、分页参数不合法时不发送请求。自动换令牌失败抛出 `BotAuthenticationException`；资料查询被拒绝或缺少有效 ID 时抛出 `BotApiException`。独立查询不接受取消参数，也不由 `StopAsync()` 取消。
- **同步入口：** 例如 `client.Api.GetBotInfo()`，换令牌为 `GetAppAccessTokenSync()`。这些方法会阻塞调用线程；UI 和服务端应用优先使用异步方法。

查询频道列表时，调用者决定是否继续翻页。例如，把第一页最后一个频道 ID 作为下一页的游标：

```csharp
using System.Linq;
using QQBot.Official.Net.Models.Queries;

BotGuildsResponse page = await client.Api.GetBotGuildsAsync(limit: 20);
if (page.Guilds?.LastOrDefault()?.Id is string lastId)
{
    BotGuildsResponse next = await client.Api.GetBotGuildsAsync(after: lastId, limit: 20);
}
```

其他接口的参数、分页和返回模型请查[只读查询参考](official-api-queries.md)；消息、机器人、群聊和频道管理写入请查[业务操作参考](official-api.md#http-operations)。资源 ID 不通用，已获群权限也不等于获准访问频道。SDK 不自动重试有副作用的写请求。

<a id="gateway"></a>

## 运行网关示例

| 示例 | 入口 | 适合谁 |
| --- | --- | --- |
| EventDemo | [Program.cs](../samples/EventDemo/Program.cs) | 习惯用 `client.Events.GroupAtMessageReceived += …` 注册 .NET 事件 |
| ObservableDemo | [Program.cs](../samples/ObservableDemo/Program.cs) | 希望用 `client.MessageReceived.OfType<T>().Subscribe(…)` 筛选事件，或按需取消某个订阅 |

在**私有的本地副本**中，打开所选示例的 `Program.cs`，将 `Main` 内 `appId` 和 `clientSecret` 的 `xxx` 改为同一应用的实际值。这两个示例不读取环境变量或凭据文件；不要编辑共享副本、提交填过值的源码或分发从它构建的 DLL。任选一条命令：

```powershell
dotnet run --project samples/EventDemo -f net10.0
dotnet run --project samples/ObservableDemo -f net10.0
```

1. **先注册监听，再启动。** 网关可能在握手后立即发送 Hello，事件及观察序列不会回放。示例同时显示下行原文、成功发送的报文、业务通知和断开；不要把包含原始消息、用户标识或会话信息的控制台输出发到公共渠道。
2. **握手不等于鉴权成功。** `StartBot` 换令牌、查接入点、完成握手并安排后台接收后返回。后台收到 Hello 后发送 Identify，首次确认 READY 后启用心跳并发布 `Ready`。业务需要确认鉴权时，在启动后等待 `client.SessionEstablished`。独立查询 `client.Api.GetGatewayAsync()` 只返回地址，不会握手。
3. **按权限选择订阅。** 无参 `StartBot()` 使用 `GUILDS`、`GUILD_MEMBERS`、`PUBLIC_GUILD_MESSAGES`。两个示例还显式选择 `GROUP_AND_C2C_EVENT`；调整传给 `StartBot` 的清单以匹配本应用实际权限。声明事件处理器不会申请权限。
4. **选择接入点与分片。** 默认查询 `/gateway`；示例用 `useShardedEndpoint: true` 查询 `/gateway/bot`，可读 `client.ShardedGatewayInfo` 查看建议片数和额度，但只建立一条连接。默认 Identify 分片为 `[0,1]`；显式传 `shard: new[] { 2, 4 }` 表示本连接只负责四片中的第 2 号（从 0 起算）。
5. **等待本次连接结束。** 示例等待 `client.Completion`，断开后不重连，保留控制台直至按 Ctrl+C。查询演示默认关闭；需运行时在所选入口内开启 `exectest`，并在各调用行填写获授权的资源 ID。用完恢复 `xxx`，不分发旧产物。

<a id="group-at"></a>

## 接收 QQ 群 @ 文本

在平台为应用开通对应权限后，于 `Main` 中创建客户端，在 `StartBot` **之前**注册事件。这里仅提示收到了文本，不显示正文或用户 ID。应用可在处理器中通过 `message.Content` 读取正文，用 `message.GroupOpenId` 与 `message.Id` 标识群及来信。

```csharp
client.Events.GroupAtMessageReceived += (_, message) =>
    Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] 收到群 @ 文本。");

await client.StartBot(new[] { Intent.GROUP_AND_C2C_EVENT });
await client.Completion;
```

如果更熟悉 Observable，在文件顶部加 `using QQBot.Official.Net.Models.Events;`，用下面的订阅**替换**上例的事件注册；两种方式无需同时使用。`Dispose()` 订阅只停止接收该订阅的通知，不会断开连接。

```csharp
using var subscription = client.MessageReceived.OfType<GroupAtMessageEventArgs>()
    .Subscribe(message => Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] 收到群 @ 文本。"));
```

群 @ 文本与群全量消息是不同的事件和权限。没有文本的群 @ 不触发上述文本事件；需要查看附件等内容时可从 `RawMessageReceived` 解析[入站消息链](#message-chains)。群全量用 `GroupMessageReceived` 或 `OfType<GroupMessageEventArgs>()`，群成员变更及入群申请另需 `Intent.GROUP_MEMBER_EVENT`。SDK 不会根据事件自动回复或审批。

<a id="replies"></a>

## 回复四种会话的文本

| 会话 | 来信事件（位于 `client.Events`） | 回复目标 | 异步入口（位于 `client.Api`） |
| --- | --- | --- | --- |
| QQ 单聊 | `C2CMessageReceived` | `UserOpenId` | `ReplyToUserAsync` |
| QQ 群 @ | `GroupAtMessageReceived` | `GroupOpenId` | `ReplyToGroupAsync` |
| 文字子频道 @ | `ChannelAtMessageReceived` | `ChannelId` | `ReplyToChannelAsync` |
| 频道私信 | `DirectMessageReceived` | `GuildId`（来信的私信会话） | `ReplyToDirectMessageAsync` |

例如在自己的异步业务处理中回复群消息。下例的 `message` 是本次群 @ 事件的 `GroupAtMessageEventArgs`。回复用来信的 **`Id`（消息 ID），不是 `EventId`（事件 ID）**。

```csharp
if (message.GroupOpenId is string groupOpenId && message.Id is string incomingId)
{
    await client.Api.ReplyToGroupAsync(groupOpenId, incomingId, "收到，谢谢！");
}
```

每个方法也有去掉 `Async` 后缀的同步版本。文字子频道发消息还须按平台要求保持网关在线；若平台返回待审核，不能视为已送达。请求字段、回复次数和序号约束详见[被动文本回复协议](official-api.md#四种会话的被动文本回复)。

<a id="message-chains"></a>

## 用消息链组合图文

一条链按添加顺序表达**一条**消息。下例回复群内一条已知消息；`groupOpenId`、`incomingId` 取自该来信，`imageUrl` 为应用有权使用且可访问的图片地址。Markdown 能否使用取决于平台授权。

```csharp
using QQBot.Official.Net.Models.Messages;

var chain = MessageChain.Markdown()
    .Text("本次统计：")
    .InlineImage(imageUrl, "统计图");
await client.Api.ReplyToGroupAsync(groupOpenId, incomingId, chain);
```

已有片段列表时，可传入 `List<MessageSegment>` 并指定 `format: MessageFormat.Markdown`，效果与按相同顺序构造链一致。不能无损表示的组合会在联网前失败，SDK 不丢弃片段也不自动拆条。普通文本、Markdown 内联图片和已上传的文件不是同一种消息；各会话可组合的内容见[消息类型对照](official-api.md#message-kinds)。

要读来信的结构而非发送消息，在 `RawMessageReceived` 回调中调用 `args.ParseMessageChain()`。它返回只读视图，网关控制帧和非消息事件返回 `null`；表态事件另用 `args.ParseReaction()`。不要将原始报文或接收模型的 `realJsonstring` 转发给非可信代码。

<a id="file-upload"></a>

## 上传并发送本地文件

上传和发送是两次独立操作。以下是将本地文件作为群消息回复的完整调用；`filePath` 是你允许上传的可读文件，不能直接使用聊天消息给出的任意路径。

```csharp
using QQBot.Official.Net.Models.Messages;

var upload = await client.Api.UploadGroupFileAsync(groupOpenId, filePath);
var content = new MessageChain().Media(MessageMediaKind.File, upload.FileInfo);
await client.Api.ReplyToGroupAsync(groupOpenId, incomingId, content);
```

- 只上传时执行第一行即可。单聊改用 `UploadUserFileAsync(userOpenId, filePath)` 和 `ReplyToUserAsync`；文件凭据应在对应会话使用。`FileInfo` 是发送凭据，不是下载地址，`Ttl` 为有效秒数。
- 默认类型为普通文件；图片、语音、视频须在上传和发送时使用对应的 `MessageMediaKind`。SDK 不根据扩展名猜类型，也不转码。
- SDK 在联网前拒绝空文件和大于 200 MiB 的文件，平台另有按媒体类型区分的大小或格式限制。上传失败后不会自动重试、续传或发消息；不要记录文件凭据或分片签名地址。

<a id="lifecycle"></a>

## 停止、复用和恢复连接

| 目的 | 用法 |
| --- | --- |
| 等待业务会话可用 | `await client.StartBot(...)` 后 `await client.SessionEstablished`；后者在收到 READY 或 RESUMED 时完成。 |
| 观察连接何时结束 | 等待 `client.Completion`；网络错误或主动停止引起的取消由该任务报告。不会自动重连。 |
| 停止并稍后复用 | `await client.StopAsync()` 等待本次启动、接收和心跳收尾，然后可再 `StartBot`，不必重建客户端或重新订阅。 |
| 显式恢复 | 旧连接结束且同一实例 `client.CanResume` 为真时，调用 `await client.ResumeBot()`，随后等待 `client.SessionEstablished`。一次调用只尝试一次，不会自动退回 Identify。 |
| 不再使用 | `await using` 或 `await client.DisposeAsync()` 最终释放资源；无需先 Stop，释放后不能再启动。不要在同步事件回调中阻塞等待 Stop 或 Dispose。 |

多机器人应用应保存各自的 `BotClient` 引用。`BotClient.Instance` 只是最近被指定的客户端：替换引用不会切换活动连接，也不会改变其他实例的凭据。

## 常见问题

- **能握手却收不到群 @？** 握手并非鉴权成功。先等待 `SessionEstablished`，再确认启动前已注册处理器，传入的 Intent 与平台授予的权限一致，并确认消息确实为带正文的群 @。
- **发送通知里只有 `QQBot [REDACTED]`？** 这是 `RawMessageSent` 对 Identify 令牌的固定脱敏，不影响实际鉴权。下行原文不是脱敏日志，不能据此认为所有报文都可安全分享。
- **在旧框架上使用或运行离线测试？** 见[目标框架与验收命令](compatibility.md)。手动引用 DLL 时，将同名 XML 文档保留在旁边，IDE 即可显示 API 说明和协议链接。
