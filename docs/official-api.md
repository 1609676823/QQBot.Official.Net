# QQ 机器人接口与网关协议参考

本页说明 SDK 已接入的 QQ 机器人协议，区分腾讯规定的报文字段与 SDK 自己的处理方式。协议以[腾讯 QQ 机器人官方文档 v2](https://bot.q.qq.com/wiki/develop/api-v2/)及各条目所列详情页为准。第一次接入请先看 [SDK 使用手册](usage.md)。

| 想了解什么 | 从哪里开始 |
| --- | --- |
| 登录及连接网关 | [换取访问令牌](#getappaccesstoken) → [发现网关地址](#网关地址发现) → [鉴权与心跳](#websocket-会话鉴权与心跳) |
| 查询机器人或会话资源 | [机器人详情（Q03）](#获取机器人详情q03)；[机器人、群、频道等只读查询（Q04–Q35）](official-api-queries.md) |
| 接收事件、选择订阅 | [Identify 的订阅与权限](#identify-的订阅与权限)；[群、好友与频道管理事件](#gateway-events) |
| 发送消息或管理资源 | [按目的地选择消息类型](#message-kinds)；[被动文本回复](#四种会话的被动文本回复)；[HTTP 业务操作](#http-operations) |

<a id="message-kinds"></a>
## 官方消息类型（核对：2026-12-01）

**“QQ 有多少种消息”取决于统计对象。** 下面按腾讯当日官网的协议字段分别计数。前两张表给出发送与接收的口径；要从 C# 组合并发送这些消息，请看[消息链用法](usage.md#message-chains)。消息链不是一个新端点，也不改变消息数、审核状态、账号权限或频控。

### 发送端：按目的地选协议，不把所有种类塞进一个枚举

| 来源／范围 | 按该协议计数 | 内容字段与边界 |
| --- | --- | --- |
| [消息类型总览](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/overview.html) | 场景表 **10 行** | 文本、Markdown、图片、视频、语音、文件、结构化卡片、Embed、表情表态、引用消息。它混列消息体、附件、操作和修饰信息；不是 10 种能发往所有目的地的消息段。 |
| [QQ 单聊发送](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html) | 请求表 **5 个 `msg_type`** | `0 → content` 纯文本，`2 → markdown`，`6 → input_notify` 输入状态，`7 → media`，`8 → card` 图文卡片。输入状态是状态通知，不是可排在正文中的字符。 |
| [QQ 群聊发送](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html) | 请求表 **4 个 `msg_type`** | 同上 **0、2、7、8**，无 6。键盘、引用、被动回复上下文都不是额外的主类型。 |
| [富媒体](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/rich-media.html) | 在 7 内分 **4 个 `file_type`** | 1 图片、2 视频、3 语音、4 文件。先用对应会话的上传接口取得未过期的 `file_info`，再发一个 `media.file_info`。不能将文件路径、图片 URL 或另一场景的标识当成这个值。 |
| [文字子频道](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html)／[频道私信](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信) | **5 类主内容**，不使用上述 `msg_type` | 文本 `content`、`embed`、`ark`、图片、`markdown`。子频道的图片有 `image`（URL）和 `file_image`（multipart 二进制）两种传法，数物理字段是 6，不是第六类内容。端点要求至少一种内容，并未保证任意字段可自由排列混搭。私信用会话的 `guild_id`，参数/回执引用子频道页，但其 Content-Type 只列 JSON，SDK 不把子频道的本地文件发送能力套给私信。 |
| [流式发送](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_stream_messages.post.html) | 独立的单聊端点，**2 类 `content_type`** | `text`、`markdown`；一次请求提交一个分片。首片从 index=0 开始，后续携带平台返回的流式消息 ID。append/replace、生成中/结束是流的操作和状态，不另算消息类型。没有群流式端点。 |

**如何处理官网差异：** [收发概述](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/overview.html)和类型总览的发送码表只列 0、2、7；类型总览页尾又写 0/2/3/7。单聊／群聊发送详情明确列出 8，单聊还列 6，但均没有给出发送 `msg_type=3` 的请求体，不能据页尾一行把任意收到的 ARK 转发。频道发送详情**另有** `ark`，不要和单群的出站图文卡片或入站结构化卡片混同。总览勾选“频道视频、语音收发”，频道发送详情却没有独立视频或语音上传字段；不将群聊的 `media` 移植到频道。

### 接收端：事件名、消息结构和附件是三层

| 来源 | 线上形状 | 读取时的注意点 |
| --- | --- | --- |
| [单聊](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_message_create.html)、[群 @](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html)、[群全量](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html) | 对应三个不同事件名，事件/元素详情列出的 `message_type` 合集 **5 个**：0 普通内容、3 结构化卡片、101 并行消息、102 聊天记录、103 引用消息。总览仅列 0、3、103。 | `content` 是正文，`attachments` 是另一数组，图片、视频、语音和文件按附件自己的 `content_type` 识别，**不**是收到的四种独立 `message_type`。群里的被提及用户列表用 `mentions`；`msg_elements` 可再含子元素。不能从相互独立的字段反推出文字与附件逐段交错的原始排版。 |
| 同上三页的 `ark_data` | `ark_type` 列举 **8 个名称**：tuwen、feed、miniapp、map、contact_card、video_share、music_together、picture。 | 是收到的卡片载荷的子类，不是出站模板准入清单。遇到新类型时应保留原文，不拼装发送 requests。 |
| [频道消息事件](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/event.html)和[频道 Message 对象](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html#message) | 三个消息 Dispatch：AT_MESSAGE_CREATE、MESSAGE_CREATE（私域全量）、DIRECT_MESSAGE_CREATE；另有两种审核事件，不是聊天正文。 | 模型字段包括 content、attachments、embeds、mentions、mention_everyone、ark、message_reference 等；不要硬套单群的数字 message_type。可读取模型中的字段，不等于某种内容必定可以在该场景接收或还原。 |

总览的场景表把群 Markdown 标为“收发”，收发概述又把 Markdown 接收标作“–”。上述单群事件没有独立的入站 Markdown 模型；不能承诺反向恢复发送时的 Markdown 字段、模板、键盘和完整排版。原始网关文本才是未知字段的依据。

### 组合和交互：只有协议能表达的才作为一条发送

- **图文混排。** [Markdown](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/markdown.html) 可把文字、图片、文字放进同一个 `markdown.content`。图片可用公网可访问的 URL，或用[素材管理](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html)返回的本机器人 `qqbot-media://image/v1/…`；两种 URL 可混用。它们都不是 `file_info`。宽、高可选；`force_verify_image_resource` 可要求转存失败则不发。2026-04-23 的能力说明明确单聊与群聊自定义 Markdown 无需单独申请模板，频道需内邀；发送详情已标记 Markdown 模板 ID 过时。这不替代单个账号、图片或链接的实际平台校验。
- **原生富媒体不是图注容器。** 单群发送页均只声明一个 `media`，其内只有 `file_info`；未定义 caption、媒体数组或图文交错顺序。不要把同传顶层 `content + media` 当作平台承诺。同传 Markdown 时，其顶层 `content`／`ark` 应为空。单群图文卡片 `msg_type=8` 为固定 `tuwen` 结构，需要 title、description、url、pic_url（后两者为 HTTPS）；不能代替任意列表。
- **频道专属载荷。** [Embed](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/embed.html) 的 title、prompt、thumbnail、fields 有固定布局；[频道 ARK 模板](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/type/ark.html) 列举 23（链接＋文本列表）、24（文本＋缩略图）、37（大图），须相应权限。不是将任意 JSON 作为卡片转发的接口。发送成功、生成审核记录和最终通过审核是不同结果。
- **按钮。** [消息按钮](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/msg-btn.html) 是 Markdown 底部附加的 `keyboard`，不是链中任意位置的一条消息。短形式用已申请的模板 ID；自定义布局受邀开通，最多 5 行、每行 5 个按钮。按按钮专题，通用样式是 0、1；单聊和群聊发送详情还列出样式 3、4，不能照搬到文字子频道。按钮可跳转、回调、下发输入指令；它与消息互动产生的事件、互动事件响应不是同一操作。单群发送详情列了 `keyboard`。文字子频道的通用参数表没有列它，但该按钮专题明确“指定身份组”限频道；[腾讯 Node SDK 的子频道说明](https://bot.q.qq.com/wiki/develop/nodesdk/message/post_keyboard_message.html)和[腾讯 Python SDK 用例](https://bot.q.qq.com/wiki/develop/pythonsdk/api/message/post_keyboard_message.html)明确用对应权限发送频道 Markdown＋键盘。两份 SDK 文档仅作补充交叉核实，不作项目代码风格样板。未据此推断私信也可发送键盘。
- **@、频道跳转、内联表情。** [文本交互](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/text-chain.html)给出的新格式是 `<qqbot-at-user id="…" />` 与 `<qqbot-at-everyone />`。群 @ 用户只列 Markdown，填群的 member_openid；群 @ 全体可发文本或 Markdown，须群管理员，每群每自然日一次。文字子频道 @ 用户填 user_openid，@ 全体需权限。不要拿某人的 QQ 号猜 OpenID。[频道内嵌格式](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/format.html)还列出旧 @ 语法；新页已提醒旧写法将弃用。`<#channel_id>` 只能指向当前频道的子频道；`<emoji:id>` 是频道系统表情，Unicode emoji 则可作为普通文字。独立的[频道表情表态](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html)作用于已存在的消息，不是一种正文段。
- **其他 Markdown 文字交互。** 文本交互页还列出 `qqbot-cmd-enter`（回车指令，群与文字子频道不支持）和 `qqbot-cmd-input`（将指令放入输入框）；有各自的转义、长度与客户端限制。属于绑定了语义的 Markdown 标记，不另计发送码。
- **引用／回复。** 被动回复的 `msg_id`、回复事件的 `event_id`、用于客户端展示的 `message_reference` 各司其职。单群详情要求引用标识从用户消息的 `message_scene.ext` 的 `msg_idx` 或机器人消息回执的 `ext_info.ref_idx` 取得；不要拿顶层事件 ID 或猜测的消息 ID 代替。协议层没有通用 OneBot 消息段数组。

## getAppAccessToken

**用途**：用机器人应用凭据换取 `access_token`，用于后续以机器人身份调用 OpenAPI；获取令牌不代表已连接网关。

**官方来源**：[获取访问凭证](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/access-token.html) · 核对日期：2026-11-30

**请求**：`POST https://api.bot.qq.com/app/getAppAccessToken`，`Content-Type: application/json`。本次交换使用请求体中的应用凭据，不需要已有的 `access_token`。

| 方向 | 字段 | 官方类型 | 含义 |
| --- | --- | --- | --- |
| 请求 | `appId` | string，必填 | 开放平台管理端提供的应用 ID。 |
| 请求 | `clientSecret` | string，必填 | 开放平台管理端提供的应用密钥。 |
| 成功响应 | `access_token` | string | 机器人访问凭证。 |
| 成功响应 | `expires_in` | number | 有效时间，单位为秒。参数表标为数字，官方响应示例写作 `"7200"`。 |
| 失败响应 | `code` | number | 业务错误码。即使 HTTP 状态为 200，也可能返回业务错误。 |
| 失败响应 | `message` | string | 排查错误时的提示，不用它判断错误类型。 |

**错误判定**：检查 HTTP 状态和响应体的 `code`。例如 `100016` 表示应用 ID 或密钥不正确；`100001` 表示请求过于频繁。

**本 SDK 的处理**：公开方法是 `getAppAccessToken(string? appId = null, string? clientSecret = null)`，通过 `client.Api` 调用。两个参数在 SDK 调用时可选，在腾讯请求体中仍然必填。每个参数省略或为 `null` 时取所属客户端的对应凭据；显式空串或空白抛出 `ArgumentException`，不发请求。覆盖值仅供本次交换，不写回客户端。

本次交换只 POST 一次，不查询网关或握手。只有响应包含非空白的 `access_token` 和正数 `expires_in` 才返回 `AppAccessToken`；有效期兼容整数与数字字符串，不固定为 7200 秒。示例不打印密钥、令牌或原始响应。

## 获取机器人详情（Q03）

**用途与来源**：查询令牌所代表的机器人本身，不是根据传入的用户 ID 查资料。[获取机器人详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me.get.html) · [API 调用与鉴权](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/api-use.html) · [通用错误码](https://bot.q.qq.com/wiki/develop/api-v2/openapi/error/error.html) · 核对日期：2026-11-30。

**请求**：`GET https://api.bot.qq.com/users/@me`，请求头 `Authorization: QQBot <access_token>`，无查询参数、无请求体、不分页。详情页标注接口频率限制为 50 QPS。

| 响应键 | 官方类型 | 含义 |
| --- | --- | --- |
| `id` / `username` | string | 用户 ID / 用户名；ID 是字符串，不转成整数。 |
| `avatar` / `bot` | string / boolean | 头像 URL / 是否为机器人。 |
| `union_openid` / `union_user_account` | string | 跨应用统一用户 OpenID / 账号。官方说明需特殊申请配置，不以它们是否返回作为成功条件。 |
| `share_url` / `welcome_msg` | 官方示例中为 string | 分享地址 / 欢迎语；这两个键见成功示例而非字段表，SDK 按可选扩展读取。 |

**SDK 策略**：`client.Api.GetBotInfoAsync()` 使用本实例的凭据先换令牌，成功后查询详情；已传非空白原始令牌字符串时只发这一次 GET。空串、纯空白与省略或 `null` 相同。两条路径均不续期、不因 401 重试、不连接网关。2xx 响应须有非空白字符串 `id`；若有 `err_code` 或兼容键 `code`，必须能解释为零整数（也接受十进制整数字符串）。HTTP 非 2xx、错误码无效或非零、无有效 ID 均报错，不能把 403 当成空资料；不回显平台消息或正文。其他字段独立解析，坏字段为 null，合法的 `false` 和字符串空白不被强转或猜测。成功时 `BotInfoResponse.realJsonstring` 保留完整响应文本而不参与序列化；可能含标识、链接或未知扩展，不要记录或转发原文。

## 网关地址发现

[WebSocket 连接流程](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发起连接到-gateway)说明，建连前调用**通用接入点或带分片接入点**取得地址：二选一，不是先后两步。两者都是 HTTPS 查询；拿到 `url` 不等于已建立 WebSocket 连接，也不等于已取得 Session。

**SDK 调用入口**：`await client.Api.GetGatewayAsync()` 使用本实例的凭据换令牌后查询接入点；传入非空白的令牌字符串（如 `token.access_token`）时跳过令牌交换。`null`、空串或纯空白按省略处理；取令牌失败不查网关，网关返回 401 不刷新或重试。成功只返回有效的 WSS `Uri`，不打开套接字。这一方法名是 SDK 入口，不是新的官方接口。

**两个接口共用的请求与错误规则**（核对日期：2026-11-30）：

- 生产环境基址为 `https://api.bot.qq.com`。两个详情页均标明 `Content-Type: application/json`，未列查询参数或请求体；分片编号不在 GET 请求中传递。
- 按[接口调用与鉴权](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/api-use.html)，请求头使用 `Authorization: QQBot <access_token>`，不是 `clientSecret`；令牌不放在 URL 里。
- 两页均引用[OpenAPI 错误码](https://bot.q.qq.com/wiki/develop/api-v2/openapi/error/error.html)，未列接口专属错误码。检查 HTTP 状态和错误响应体的 `err_code`；例如 HTTP 401 表示认证失败，429 表示频率限制。下文的 4011 是已建连后的 **WebSocket 关闭码**，不是 HTTP 错误。

### gateway

**官方来源**：[获取通用 WSS 接入点](https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/url_get.html) · 核对日期：2026-11-30

**请求与返回**：`GET https://api.bot.qq.com/gateway`。成功响应只列出 `url`（string），即用于建立 WebSocket 长连接的地址。官方示例：`{"url":"wss://api.bot.qq.com/websocket/"}`。连接时使用本次返回值，不写死示例地址。

**当前 SDK**：构造时省略 `useShardedEndpoint` 或传 `false`，无论独立查询还是启动都只使用此接口。HTTP 失败、响应报告错误或没有有效的 `wss://` 地址时停止，不发起握手。接入点不决定分片；单连接在之后的 Identify 中发送本次启动指定的 `d.shard`，默认 `[0,1]`。

### gateway/bot

**官方来源**：[获取带分片 WSS 接入点](https://bot.q.qq.com/wiki/develop/api-v2/openapi/wss/shard_url_get.html) · 核对日期：2026-11-30

**请求与返回**：`GET https://api.bot.qq.com/gateway/bot`。除了一个接入地址，还返回建议的分片数及创建 Session 的配额；**不是每个分片返回一个 URL**。

| 成功响应字段 | 类型 | 含义 |
| --- | --- | --- |
| `url` | string | WebSocket 接入地址，与通用接口的同名字段用途相同。 |
| `shards` | int | 平台建议的分片总数，不是当前连接数。 |
| `session_start_limit` | SessionStartLimit 对象 | 创建 Session 的限制，包含下列四项。 |
| `session_start_limit.total` | int | 每 24 小时可创建的 Session 数。 |
| `session_start_limit.remaining` | int | 当前还可创建的 Session 数，不是当前在线数。 |
| `session_start_limit.reset_after` | int | 距离计数重置的剩余时间，单位为**毫秒**。 |
| `session_start_limit.max_concurrency` | int | **每 5 秒**可创建的 Session 数，不是可同时保持在线的连接数。 |

**当前 SDK（可选）**：构造时传 `useShardedEndpoint: true`，每次发现只查询此接口，不自动回退。成功解析后，可从 `client.Api.ShardedGatewayInfo` 读取最近一次的 `url`、`shards` 和 `session_start_limit`。SDK 要求建议片数为正、四项限额为非负整数；若 `remaining` 或 `max_concurrency` 为零，仍保留该快照并报告无启动额度：独立查询不会返回地址，连接流程也不会发起握手。这些是客户端策略，不会按建议片数自动建立多个会话。

真正需要分摊事件负载，或收到关闭码 `4011`（单连接需处理的频道过多）时，再按[官方分片说明](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#分片连接-loadbalance)规划：若采用 N 片，要在启动额度内分别建连并在各自的 Identify 中发送 `[0,N]` 至 `[N-1,N]`，覆盖全部分片才能收齐事件。每条连接分别处理 READY、序号和心跳。只更换发现接口、仍建立一条连接，并不等于支持多分片。上述官方页面没有给出必须启用分片的固定频道数。

## WebSocket 握手

**官方来源**：[事件订阅与通知：WebSocket 方式](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/event-emit.html) · 核对日期：2026-11-26

客户端连接本次所选发现接口响应中的 `url`。传输连接建立后，网关才会发送 Hello（`op = 10`）；客户端发送 Identify（`op = 2`）并鉴权成功后，平台才会下发 `READY`。

**本项目的成功条件**：`ConnectGatewayAsync` 等待 `ClientWebSocket.ConnectAsync` 完成并确认状态为 `Open`，此时称为“登录成功”。对外的一步启动方法 `StartBot()` 复用这一流程并自动启动原文接收，不是新的 REST 接口，也不代表已收到 `READY`。使用 `StartBot` 时，SDK 持有套接字并在接收结束时释放；只有直接调用低层 `ConnectGatewayAsync` 取得套接字时，才由调用方释放。

**接收与断开（SDK 行为）**：SDK 将每条 WebSocket 文本的分片合并后按 UTF-8 解码，通过 `RawMessageReceived` 原样发布（包括空文本、Hello 和 READY）。未收完的报文不发布；单条最多 1 MiB，这是 SDK 限制。`StartBot` 使用同一接收循环识别 Hello，无需控制台另行接收。已建立的连接关闭、故障或取消时，事件和观察序列各收到一次 `DisconnectionHappened`。低层 `ConnectGatewayAsync` / `ListenAsync` 不替调用者发送鉴权。

`StopAsync()` 和 `DisposeAsync()` 是[本 SDK 的生命周期操作](usage.md#lifecycle)，不是新增的 QQ 网关接口或 OpCode。前者只结束当前托管会话，后者同时禁止该客户端再次启动；两者都不接管调用者通过低层接口持有的套接字。

## WebSocket 会话鉴权与心跳

**官方来源**：[发起连接到 Gateway](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发起连接到-gateway) · [登录鉴权获得 Session](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#登录鉴权获得-session) · [发送心跳 Ack](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html#发送心跳-ack) · [Payload 与 OpCode](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html) · READY 详情复核：2026-12-01；心跳核对：2026-11-27

**官方协议**：WebSocket 握手成功只表示传输连接已打开。客户端从网关的第一条消息取得心跳周期；新会话鉴权成功后，需要在同一条 WebSocket 连接上周期性发送心跳。

| 顺序 | 方向 | 报文及含义 |
| --- | --- | --- |
| 1. 取得周期 | 网关 → 客户端 | Hello（`op: 10`），例如 `{"op":10,"d":{"heartbeat_interval":45000}}`。`d.heartbeat_interval` 的单位是毫秒；`45000` 是示例，不是固定周期。 |
| 2. 建立会话 | 客户端 → 网关 → 客户端 | 客户端发送 Identify（`op: 2`）；鉴权成功后，网关下发 `READY` 事件（`op: 0`、`t: "READY"`）。官方 READY 示例的根级序列号为 `s: 1`；`d.session_id` 是标识本次会话的 JSON 字符串。仅取得访问令牌、完成握手或写入 Identify 都不等于会话已鉴权。 |
| 3. 周期发送 | 客户端 → 网关 | 官网说明 Heartbeat（`op: 1`）的 `d` 为客户端最近收到的序号 `s`，首次连接传 `null`；给出的序号示例为 `{"op":1,"d":251}`。 |
| 4. 确认心跳 | 网关 → 客户端 | 成功收到心跳后，网关返回 Heartbeat ACK：`{"op":11}`。这是本次心跳的确认，不是新的发送周期。 |

官网 READY 示例的 `d` 包含 `version: 1`（整数）、`session_id`（字符串）、`user`（对象，`id` 与 `username` 为字符串，`bot` 为布尔值）以及 `shard: [0, 0]`（整数数组）。通用信封另有事件标识 `id`，此例未给出；它不是用户 ID 或会话 ID。该详情没有为 READY 提供逐字段必填表。SDK 将版本、用户、分片、事件标识和序号作为可选数据；不照搬发送 Identify 时的分片校验。

**官网未规定的细节**：READY 示例的会话标识看起来像 GUID，但文档没有规定其长度或格式。官网要求鉴权成功后按周期发送心跳，没有要求在 READY 前发送，也没有指定第一包必须立即发送或等待一个周期。

**以下是 SDK 托管连接的心跳策略，不是腾讯的协议要求。**

- **启动条件**：托管连接收到完整 Hello 并已成功发送 Identify 后，仅当完整下行报文满足数值 `op: 0`、精确的 `t: "READY"`，且 `d.session_id` 为非空、非纯空白的 JSON 字符串时，才接受为有效 READY。按不透明字符串处理，不要求 GUID。缺失或无效的标识不能触发心跳。
- **首包与后续**：SDK 将“首次连接传 `null`”落实为每条新连接的第一个心跳固定发送 `{"op":1,"d":null}`。在有效 READY 后立即首发的时机是 SDK 策略。首包不清空已收序号：若 READY 带 `s:1`、之后没有新的序号，则第二包为 `{"op":1,"d":1}`；其后每包取本连接最新的整数 `s`，从未收到序号时仍用 JSON `null`。重复 READY 不另起任务，ACK 不触发发送或重置周期。
- **间隔**：按本次 Hello 的毫秒数乘以客户端实例的 `heartbeatIntervalRatio`（SDK 默认 `0.8`），截去小数，下限为 1000 毫秒。例如下发 45001 毫秒时，立即首发后默认每 36000 毫秒发送一次；新连接重新计算，不沿用旧周期。Hello 缺少可用的毫秒数时仍兼容发送 Identify；若随后收到有效 READY，SDK 以网关错误结束本次会话，不猜测周期。

**当前实现边界**：托管连接复用本次交换的令牌，收到首条完整 Hello 后自动发送一次 Identify；重复 Hello 仍按原文发布，不再次发送。`StartBot` 不等待 READY。首次有效 READY 且心跳周期可用时，托管连接启动心跳任务，再向事件与观察序列发布同一份就绪参数。重复 READY 仅保留原文，不重复通知。心跳在同一套接字上成功写入才提供发送通知；Heartbeat ACK 只通过接收通知原样发布。低层单独监听不自动发送。SDK 不做 ACK 超时重试或自动重连；后续增加的显式 `ResumeBot()` 在新连接发 op 6、以 RESUMED 确认（[恢复协议](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/interface-framework/event-emit.html)）。控制台在断开后等待 Ctrl+C 只是保留进程，不表示网关会话仍然在线。

### Identify 的订阅与权限

**官方来源**：[WebSocket 方式：登录鉴权、分片与关闭码](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/websocket.html) · [事件订阅 Intents 与权限](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html#权限) · Identify 分片核对日期：2026-11-27；订阅权限核对日期：2026-11-27

Identify 是在已打开的网关连接上发送的 WebSocket 文本，不是 HTTP 请求。`op` 为 2，`d.token` 使用字符串 `QQBot <access_token>`（中间一个空格，不是应用密钥），`d.intents` 为按位或合并的数字，`d.shard` 为两元素数组 `[分片编号, 总片数]`，不分片用 `[0,1]`。`d.properties` 目前无实际作用，可以留空；本 SDK 发送空对象 `{}`。成功响应是下行的 READY，而不是 HTTP 状态或写入成功。

**SDK 对分片的映射**：`StartBot(intents, shard: null)` 与不传时一样，发送 `[0,1]` 而不是 JSON `null`。传 `new[] { 2, 4 }` 则发送 `[2,4]`，表示实际服务四片中的编号 2；不会创建或代收另外三片。两个发现接口均适用。

| 权限 | 官方类别（括号内为 `1 << n` 的位号 n） |
| --- | --- |
| 官方明确默认可订阅 | `GUILDS` (0)、`GUILD_MEMBERS` (1)、`PUBLIC_GUILD_MESSAGES` (30，公域消息) |
| 需另行申请 | `GUILD_MESSAGE_REACTIONS` (10)、`DIRECT_MESSAGE` (12)、`GROUP_AND_C2C_EVENT` (25)、`INTERACTION` (26)、`MESSAGE_AUDIT` (27)、`AUDIO_ACTION` (29) |
| 需另行申请，且仅限私域机器人 | `GUILD_MESSAGES` (9)、`FORUMS_EVENT` (28) |

每一位代表一类事件，具体收到的是哪一种事件由下行报文的 `t` 区分。官方没有在权限表中定义个人主体和企业主体各自固定的全集。携带无效订阅可能以关闭码 `4013` 结束；订阅无权限是 `4014`。不要把没有收到业务事件直接判定为无权，也不要把企业主体等同于私域机器人。

**发送通知（SDK 行为，非腾讯协议字段）**：成功写入 Identify 后，`RawMessageSent` 通过事件和可观察序列发布相同的出站诊断文本。线上帧使用本次访问令牌；通知的 `d.token` 固定为 `"QQBot [REDACTED]"`，其余字段与线上报文一致。发送失败不发布成功通知；关闭码 4013/4014 使托管会话的 `Completion` 异常结束，不尝试其他订阅。如何在启动时选择订阅，见[连接网关](usage.md#gateway)。

## QQ 群 @ 机器人消息（GROUP_AT_MESSAGE_CREATE）

**官方来源**：[群 @ 机器人消息：事件体与示例](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_at_message_create.html) · [网关 Payload、Intents 与权限](https://bot.q.qq.com/wiki/develop/api-v2/dev-prepare/event-emit/payload.html) · 核对日期：2026-11-27。

这是用户在群中 @ 机器人时从网关下发的事件，不是 HTTP 请求，没有请求路径或 HTTP 响应。应用须获准并在 Identify 中订阅 `GROUP_AND_C2C_EVENT`（`1 << 25`）；不需要群全量消息权限。完整网关报文中，`op` 为数值 `0`（Dispatch），`t` 为 `GROUP_AT_MESSAGE_CREATE`，官网群消息页所示的事件体位于 `d`。顶层 `id` 是事件 ID，`s` 是网关序号，都不是消息 ID。

| 官方事件体字段 | 类型 | 含义 |
| --- | --- | --- |
| `d.id` | string | 消息 ID，可用于该消息的被动回复或撤回。 |
| `d.group_openid` | string | 本条消息所在群的 OpenID。 |
| `d.author.member_openid` | string | 发送者的群成员 OpenID，不取 `author.id`。 |
| `d.content` | string | 文本正文，平台已去除 @ 机器人的前缀。带正文的消息也可能带附件。 |

**官方元数据与 SDK 映射。** 官方事件页还列出 `d.timestamp`（RFC3339 字符串）、`d.message_type`（整数）、`d.union_group_openid` 以及发送者对象。下表列的是本 SDK 选择公开的字段，**不是官方必填表**；可缺失的值不填默认数字或串。

| [接收模型](../QQBot.Official.Net/Models/Events/GroupAtMessageEventArgs.cs)的层级 | PascalCase 属性 → 线上键（通过 `[JsonPropertyName]` 映射） |
| --- | --- |
| 根：网关信封 | `Op → op`、`T → t`、`S → s`、`EventId → id`、`Data → d`。 |
| `Data`：事件体 | `Id → id`（消息 ID）、`GroupOpenId → group_openid`、`Content → content`、`Timestamp → timestamp`、`MessageType → message_type`、`UnionGroupOpenId → union_group_openid`、`Author → author`。 |
| `Data.Author`：发送者 | `Id → id`、`MemberOpenId → member_openid`、`Username → username`、`UnionOpenId → union_openid`、`MemberRole → member_role`、`MemberNickname → member_nickname`、`Bot → bot`。角色原值不用于推断应用权限。 |

**文本通知的条件（SDK 策略）**：托管连接先通知完整原文。对于匹配的 Dispatch，只需 `d.content` 为非空白字符串，即发布事件和观察序列共享的那一份群消息；正文逐字符保留。标识缺失、空白或类型错误只将该标识置 `null`，不用其他 ID 顶替；仅附件、无可用正文、事件类型或操作码不符时不发布群文本。低层 `ListenAsync` 只透传；不跨报文去重，不发起 HTTP 回复。

**原文与兼容入口**：根对象提供只读快捷属性（如 `Id`、`GroupOpenId`、`MemberOpenId`、`Content`）及旧的只读别名 `id`、`group_openid`、`member_openid`、`content`，均为 `[JsonIgnore]`，不改变上表的序列化层级。`realJsonstring` 是 SDK 的可读写属性，保留包含顶层和 `d` 的整条原文；赋新值时重新解析，不能在共享回调中改写它。扩展鉴权项（如 `message_scene.ext` 中的鉴权信息）、附件地址、未知字段不映射到公开业务属性。原文仍可能含这些值：不要记录或转发原文，不能把 `[JsonIgnore]` 当作脱敏。

## 单聊、文字子频道 @ 与频道私信事件

官方详情（2026-11-30 核对）：[单聊消息](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_message_create.html)、[频道消息事件：AT_MESSAGE_CREATE 与 DIRECT_MESSAGE_CREATE](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/event.html)。腾讯页面展示的是事件体；在完整的 WebSocket Dispatch 信封中，它位于 `d` 下。

| 事件 | Intent | 发送者 | 回复目标 |
| --- | --- | --- | --- |
| R01 `C2C_MESSAGE_CREATE` | `GROUP_AND_C2C_EVENT` | `d.author.user_openid` | 同一用户 OpenID |
| R04 `AT_MESSAGE_CREATE` | `PUBLIC_GUILD_MESSAGES` | `d.author.id` | `d.channel_id`（文字子频道） |
| R06 `DIRECT_MESSAGE_CREATE` | `DIRECT_MESSAGE` | `d.author.id` | `d.guild_id`（这次私信会话，不是源频道或子频道） |

与 R02 一样，消息 ID 是 `d.id`，不是信封 ID 或序号。SDK 先发布完整原文，再按数值 `op: 0`、精确事件名与非空白字符串 `d.content` 发布文本业务通知；不修剪正文，不用别的字段冒充缺失的标识。低层监听不解释业务类型，订阅不会触发 HTTP 回复，也不代表应用取得平台权限。已解析的事件含完整信封 `realJsonstring`，不要将它写入公共日志。

## 四种会话的被动文本回复

官方详情与请求、响应在 2026-11-30 核对。四个端点均为 `POST`，使用 `Authorization: QQBot <access_token>`、`application/json`；路径参数取自上行调用指定的同一会话，`msg_id` 必须使用**来信的消息 ID**。不把主动消息、撤回、附件、建私信会话或审核跟踪并入普通文本回复。

| 操作、官方依据 | 路径 | 文本 JSON 请求 | 成功回包 |
| --- | --- | --- | --- |
| S01 [发送单聊消息](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html) | `/v2/users/{user_openid}/messages` | `content`、`msg_type: 0`、`msg_id`、`msg_seq` | 新消息 `id`、RFC3339 `timestamp`；可选 `ext_info.ref_idx` |
| S02 [发送群聊消息](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html) | `/v2/groups/{group_openid}/messages` | 同单聊 | 同单聊 |
| S03 [发送子频道消息](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html) | `/channels/{channel_id}/messages` | `content`、`msg_id` | 频道 Message，包括 `id`、`channel_id`、`guild_id`、`content`、`timestamp` |
| S05 [发送频道私信](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信) | `/dms/{guild_id}/messages` | 同子频道 | 同子频道 |

QQ 单聊和群的 `msg_seq` 表示对同一条来信回复的序号，平台默认 1，同一 `msg_id` 加同一 `msg_seq` 重复发送会失败；SDK 默认发送 1，作为 SDK 参数校验，序号必须为正；后续序号由调用方指定，不自动递增或重发。子频道/频道私信请求不混入 `msg_type` 或 `msg_seq`。子频道详情还要求机器人在线并具有发送权限；调用 SDK 方法不会代为启动网关。

**SDK 成功判定：** 校验业务参数后，有非空白显式令牌则直接使用，否则用所属客户端的凭据为本次回复换取令牌。发送模型只用于序列化，按官网拼写定义字段。回执保存完整正文 `realJsonstring` 并逐字段解析；可选字段坏值不影响其他字段。只有 HTTP 成功、平台没有报错且存在有效的新消息 ID，才返回回执；非成功 HTTP、无效回包、审核中（例如 `304023`、`304024`）不作为已发送。不会伪造 WebSocket 的 `RawMessageSent` 通知。

<a id="gateway-events"></a>
## 群全量消息及机器人、群聊、频道管理事件

核对日期：2026-12-01。下表逐项对应腾讯的事件详情页。它们都是已鉴权 WebSocket 下发的 Dispatch（整数 `op: 0`、精确的 `t`、对象 `d`），不是 HTTP 操作。订阅位不代表平台已授予权限；群全量消息须开通接收所有消息，入群申请还要求机器人是群管理员。事件不会自动执行审批、回复或其他操作。

| 事件与官方详情 | 用途 | Intent 位 | 事件体最外层字段（不含信封） |
| --- | --- | ---: | --- |
| [`GROUP_MESSAGE_CREATE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_message_create.html) | 群消息（全量模式） | 25 | `id`、`author`、`content`、`group_openid`、`timestamp`、`message_type`、`message_scene`、`attachments`、`mentions`、`ark_data`、`msg_elements`、`union_group_openid` |
| [`FRIEND_ADD`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/friend_add.html) | 用户添加好友 | 25 | `timestamp`、`openid`、`scene`、`scene_param`、`author`、`short_code` |
| [`FRIEND_DEL`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/friend_del.html) | 用户删除好友 | 25 | `timestamp`、`openid`、`author` |
| [`C2C_MSG_RECEIVE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_msg_receive.html) | 单聊消息接收开启 | 25 | `timestamp`、`openid` |
| [`C2C_MSG_REJECT`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/c2c_msg_reject.html) | 单聊消息接收关闭 | 25 | `timestamp`、`openid` |
| [`GROUP_ADD_ROBOT`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_add_robot.html) | 机器人加入群聊 | 25 | `timestamp`、`group_openid`、`op_member_openid`、`union_group_openid` |
| [`GROUP_DEL_ROBOT`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_del_robot.html) | 机器人退出群聊 | 25 | `timestamp`、`group_openid`、`op_member_openid`、`union_group_openid` |
| [`GROUP_MSG_RECEIVE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_msg_receive.html) | 群聊消息接收开启 | 25 | `timestamp`、`group_openid`、`op_member_openid` |
| [`GROUP_MSG_REJECT`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_msg_reject.html) | 群聊消息接收关闭 | 25 | `timestamp`、`group_openid`、`op_member_openid` |
| [`GROUP_MEMBER_ADD`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_member_add.html) | 群成员加入 | 24 | `timestamp`、`group_openid`、`member_openid`、`union_group_openid` |
| [`GROUP_MEMBER_REMOVE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_member_remove.html) | 群成员退出 | 24 | `timestamp`、`group_openid`、`member_openid`、`user_openid`、`union_group_openid` |
| [`GROUP_JOIN_REQUEST`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_join_request.html) | 用户申请加群事件 | 24 | `group_openid`、`join_request_id`、`risk_tips`、`union_openid`、`member_openid`、`username`、`apply_at`、`apply_source`、`invited_by`、`bot`、`verify_info`、`auto_approved` |
| [`GUILD_CREATE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/guild_create.html) | 机器人被加入频道 | 0 | `id`、`name`、`icon`、`owner_id`、`member_count`、`max_members`、`description`、`joined_at`、`op_user_id` |
| [`GUILD_UPDATE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/guild_update.html) | 频道更新 | 0 | `id`、`name`、`icon`、`owner_id`、`member_count`、`max_members`、`description`、`joined_at`、`op_user_id` |
| [`GUILD_DELETE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/guild_delete.html) | 机器人退出频道 | 0 | `id`、`name`、`icon`、`owner_id`、`member_count`、`max_members`、`description`、`joined_at`、`op_user_id` |
| [`CHANNEL_CREATE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/channel_create.html) | 子频道创建 | 0 | `id`、`guild_id`、`name`、`type`、`sub_type`、`owner_id`、`op_user_id` |
| [`CHANNEL_UPDATE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/channel_update.html) | 子频道更新 | 0 | `id`、`guild_id`、`name`、`type`、`sub_type`、`owner_id`、`op_user_id` |
| [`CHANNEL_DELETE`](https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/channel_delete.html) | 子频道删除 | 0 | `id`、`guild_id`、`name`、`type`、`sub_type`、`owner_id`、`op_user_id` |

群与机器人管理事件中的整数 `timestamp` 按 Unix 秒解释；群消息的 `timestamp`、入群申请的 `apply_at` 按相应详情页的时间字符串解释。`id`（信封）、`d.id`、`member_openid`、`user_openid` 和 `op_member_openid` 不可互换。频道事件以详情页声明的频道或子频道对象为准。

SDK 分别公开 event 和观察序列，同一份强类型参数保留完整原文。错型字段不抹掉其他字段；未知类型、错型信封只走原文通知。群全量消息不等于群 @ 文本，事件体不能因没有文本正文而自动丢弃。

<a id="阶段-05--http-业务操作"></a>
<a id="http-operations"></a>
## HTTP 业务操作

### 消息业务操作（2026-12-01 对照腾讯详情页）

以下 18 个操作都归属本实例的 `BotApiManager`，使用 QQBot HTTP 鉴权，不需要启动网关。未显式指定有效令牌时为该次调用换取一次令牌；不缓存、不对生产平台试探权限、不自动重试。同步方法与异步方法同参。预签名 URL 包含授权信息，不记录、分发或跨主机转发 QQBot 令牌。HTTP 拒绝、平台错误码或缺少相应端点成功结果时，不把操作报告为成功。

| 编号及官方详情 | SDK 与方法路径 | 请求字段与单位 | 成功响应、判定和边界 |
| --- | --- | --- | --- |
| W01 [发送一片单聊流式消息](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_stream_messages.post.html) | `SendStreamMessageAsync` / `SendStreamMessage` · `POST /v2/users/{user_openid}/stream_messages` | JSON：`input_mode`、`input_state`、`index`、`content_type`、`content_raw`、`event_id` 或 `msg_id`、`stream_msg_id`、`msg_seq`、`is_wakeup`。 | 需要 `id`；可取 `timestamp`（RFC3339）、`ext_info.ref_idx` 与 `remain_msg_len`（字符）。首片返回的 ID 供续片传入，SDK 不维护跨片状态或自动重发。 |
| W02 [撤回单聊消息](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages_message_id.delete.html) | `RecallUserMessageAsync` / `RecallUserMessage` · `DELETE /v2/users/{user_openid}/messages/{message_id}` | 资源均在路径，无正文。 | 200 空正文或空确认。超过两分钟是否可撤回由平台判断。 |
| W03 [撤回群聊消息](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages_message_id.delete.html) | `RecallGroupMessageAsync` / `RecallGroupMessage` · `DELETE /v2/groups/{group_openid}/messages/{message_id}` | 资源均在路径，无正文。 | 200 空正文或空确认；普通成员仅能撤回自己的消息，权限与时限由平台判断。 |
| W04 [上传群富媒体或合并已上传分片](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_files.post.html) | `UploadGroupMediaAsync` / `UploadGroupMedia` · `POST /v2/groups/{group_openid}/files` | JSON：`file_type`（1/2/3/4）、`url` 或 `upload_id` 或 `file_data`（Base64）；合并/直传需 `file_name`；可传 `srv_send_msg`。 | 需要非空 `file_info`；`file_uuid`、`ttl`（秒，0 为可长期使用）、`id`、`raw_url` 按字段读取。要求直接发送时还检查消息 `id`。仅在群使用群上传文件。 |
| W05 [上传单聊富媒体或合并已上传分片](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_files.post.html) | `UploadUserMediaAsync` / `UploadUserMedia` · `POST /v2/users/{user_openid}/files` | JSON 同群上传，路径使用单聊用户 ID。 | 同群上传；仅在单聊使用单聊上传文件。 |
| W06 [申请群富媒体分片清单](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_prepare.post.html) | `PrepareGroupMediaUploadAsync` / `PrepareGroupMediaUpload` · `POST /v2/groups/{group_id}/upload_prepare` | JSON：`file_type`、`file_size`（字节，字符串）、`file_name`、`md5`、`sha1`、`md5_10m`（前 10002432 字节 MD5）。 | `upload_id`、`block_size`（字节，字符串）、`parts[]`（`index`、`presigned_url`、`block_size`）及可选 `upload_config`（并发数、重试超时/延迟秒数）。SDK 验证索引从 0 连续、每片长度与原文件字节数匹配，不要求平台按索引顺序列出；拒绝缺片、重复、长度错误或地址不可用。群预上传另按页面的 200 MB 限制校验，单聊详情未列该上限。 |
| W07 [确认群富媒体的一片已上传](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_id_upload_part_finish.post.html) | `FinishGroupMediaPartAsync` / `FinishGroupMediaPart` · `POST /v2/groups/{group_id}/upload_part_finish` | JSON：`upload_id`、`part_index`（从 0 起）、`block_size`（本片字节数字符串）、`md5`。 | 确认本片，无业务结果。全部确认后仍需通过 W04 合并。 |
| W08 [申请单聊富媒体分片清单](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_id_upload_prepare.post.html) | `PrepareUserMediaUploadAsync` / `PrepareUserMediaUpload` · `POST /v2/users/{user_id}/upload_prepare` | JSON 同群预上传，路径使用单聊的 `user_id`。 | 回执及验证同 W06；这是获取分片清单，不上传字节。 |
| W09 [确认单聊富媒体的一片已上传](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_id_upload_part_finish.post.html) | `FinishUserMediaPartAsync` / `FinishUserMediaPart` · `POST /v2/users/{user_id}/upload_part_finish` | JSON 同 W07，路径使用 `user_id`。 | 确认本片，无业务结果。全部确认后仍需 W05 合并。 |
| W15 [响应互动事件](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/interactions_interaction_id.put.html) | `RespondToInteractionAsync` / `RespondToInteraction` · `PUT /interactions/{interaction_id}` | JSON：`code`（0 成功、1 失败、2 频繁、3 重复、4 无权限、5 仅管理员）。路径用事件 `d.id`，不带 `INTERACTION_CREATE:` 前缀。 | 成功无业务数据；HTTP 拒绝或非零平台错误码是失败，不是成功响应互动。 |
| W29 [撤回子频道消息](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/recall.html) | `RecallChannelMessageAsync` / `RecallChannelMessage` · `DELETE /channels/{channel_id}/messages/{message_id}` | 路径为子频道和消息 ID；可选查询串 `hidetip=true/false` 控制小灰条，无 JSON。 | 成功为 200；私域权限以及成员角色、可撤回的范围由平台决定。 |
| W30 [创建频道私信会话](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#创建私信会话) | `CreateDirectMessageSessionAsync` / `CreateDirectMessageSession` · `POST /users/@me/dms` | JSON：`recipient_id`、`source_guild_id`。 | 必须返回 `guild_id` 与 `channel_id`；`create_time` 是时间戳字符串。双方应有共同频道，后续私信使用新返回的会话 ID。 |
| W31 [撤回频道私信](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#撤回私信) | `RecallDirectMessageAsync` / `RecallDirectMessage` · `DELETE /dms/{guild_id}/messages/{message_id}` | 路径为私信会话和消息 ID；可选查询串 `hidetip=true/false`，无 JSON。 | 成功为 200；仅可撤回机器人自己的频道私信。 |
| W32 [机器人发表表情表态](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#机器人发表表情表态) | `AddMessageReactionAsync` / `AddMessageReaction` · `PUT /channels/{channel_id}/messages/{message_id}/reactions/{type}/{id}` | 子频道 ID、消息 ID、整数表情类型、表情 ID 都在路径中，无正文。 | 只有 204 才作为表态成功。 |
| W33 [删除机器人表情表态](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#删除机器人发表的表情表态) | `RemoveMessageReactionAsync` / `RemoveMessageReaction` · `DELETE /channels/{channel_id}/messages/{message_id}/reactions/{type}/{id}` | 与 W32 相同的路径参数，无正文。 | 只有 204 才作为移除表态成功。 |
| W34 [申请素材图片上传](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#申请图片上传) | `PrepareMaterialImageUploadAsync` / `PrepareMaterialImageUpload` · `POST /v2/media-images/prepare` | JSON：`file_name`、`file_size`（数值，字节；上限 10 MiB）、`content_type`、`md5`、`sha1`。扩展名须匹配 PNG/JPEG/GIF/WebP 类型。 | `upload_id`、`presigned_url`、`expires_in`（签名有效秒数）。使用签名地址向 COS PUT 时保持原 MIME，**不附带 QQBot 令牌**；本方法不访问签名地址。 |
| W35 [完成素材图片上传](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#完成图片上传) | `CompleteMaterialImageUploadAsync` / `CompleteMaterialImageUpload` · `POST /v2/media-images/complete` | JSON：`upload_id`、`md5`（COS ETag 去掉引号）。 | 必须返回 `image_id` 与 `qqbot-media://image/v1/…` 的 `url`；另可有滑动有效期 `ttl`（秒）和短时 `preview_url`；不要持久化预览签名。 |
| W36 [删除素材图片](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#删除图片) | `DeleteMaterialImageAsync` / `DeleteMaterialImage` · `DELETE /v2/media-images/{image_id}/delete` | 路径中传 `image_id`，无正文。 | 官网成功回包是空 JSON 对象；SDK 只在 HTTP 200 且正文为 `{}` 时确认删除，拒绝空正文、202/204 与带字段对象。不影响已经发送的图片，但素材引用不能再用于新消息。 |

发送和上传的请求 DTO 使用官方键；无 JSON 的撤回/表态不建空请求。W04–W09 是按端点调用的低层操作，只处理本次请求，不替调用方读盘或访问 COS。分片预上传逐项映射清单，拒绝缺块、重复索引或不能覆盖文件的清单。[按本地文件路径上传](usage.md#file-upload)是这些端点之上的 SDK 组合操作，不是腾讯的新端点。它读取文件，按索引顺序逐片 PUT、确认，最后合并；QQBot 鉴权与 COS 文件传输分开。离线测试不证明平台已授予操作权限。

**敏感响应边界：** W04/05、W06/08、W34、W35 的原始 HTTP 回执和未知字段仅留在 SDK 内部接收模型。公开只读结果分别为 `UploadedConversationMedia`、`MediaUploadPlan`、`MaterialImageUpload` 和 `MaterialImageResult`。调用方按需显式取文件凭据、任务 ID、签名 URL 或引用；这些敏感属性不会随结果的普通 JSON 序列化导出。素材图片 PUT 仍由调用方按结果的 ContentType 发起，素材库接口不会访问签名地址。无论哪种上传都不应向签名地址转发 QQBot 凭证。

### 机器人与群聊管理操作（核对：2026-12-01）

服务端点见下表的腾讯详情页，使用 `Authorization: QQBot {access_token}`，所有操作均通过每个客户端自己的 `Api` 实例调用。参数标识和请求对象须先校验；显式令牌不刷新，省略或空白只为本次操作换取一次。不缓存、不自动重试、不在控制台演示。下表“成功回执”中对字段类型或非空所作检查是 SDK 的成功判定，不等同于腾讯将所有可选字段声明为必填。HTTP 非成功、平台非零或非法错误码、要求返回数据但缺少成功字段，均不报告成功。

| 编号 / 腾讯详情 | 方法及路径 | 请求、语义及限制 | 成功回执 | SDK（异步另加 Async） |
| --- | --- | --- | --- | --- |
| W10 [修改全局自定义菜单](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.put.html) | `PUT /v2/menu` | `menu.items` 替换完整菜单；最多 10 个，一级类型 `switch/send_message/link/menu`，子菜单最多 5 个 | `version` 非负整数 | `UpdateGlobalMenu` |
| W11 [创建指令面板](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.post.html) | `POST /v2/panels` | `scope`、`panel` 必填；可选 `target_type`、`user_openids`、`group_openids`；`specific` 仅单聊和群支持，最多 20 个关联对象 | `panel_id` 非空字符串 | `CreateCommandPanel` |
| W12 [修改指令面板关联对象](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id_target.put.html) | `PUT /v2/panels/{panel_id}/target` | `op: add/del`；本次 `user_openids` 或 `group_openids`，最多 20 个 | 无业务数据；示例为 `{}` | `UpdateCommandPanelTargets` |
| W13 [修改指令面板](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.put.html) | `PUT /v2/panels/{panel_id}` | `panel` 替换原配置及备注，不修改关联对象 | `version` 非负整数 | `UpdateCommandPanel` |
| W14 [删除指令面板](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.delete.html) | `DELETE /v2/panels/{panel_id}` | 仅路径 `panel_id`，无请求体 | 无业务数据；示例为 `{}` | `DeleteCommandPanel` |
| W19 [生成分享链接](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_generate_url_link.post.html) | `POST /v2/generate_url_link` | 可选 `callback_data`，最长 32 字符；添加好友时由平台透传 | `data.url` 非空字符串 | `GenerateBotShareLink` |
| W20 [群成员批量移除](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_batch_remove_members.post.html) | `POST /v2/groups/{group_openid}/batch_remove_members` | `member_openids`：1–20 个群成员 OpenID；需群主及机器人端开放权限 | `remove_members_result` 必须是 `success` | `RemoveGroupMembers` |
| W21 [入群申请审批](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_approval_join_request_member_openid.post.html) | `POST /v2/groups/{group_openid}/approval_join_request/{member_openid}` | `op: approve/decline`，可选 `join_request_id`；拒绝可带 `reject_reason`、`add_to_member_blacklist`，要求群管理员身份 | 无业务数据；示例为 `{}` | `ReviewGroupJoinRequest` |
| W22 [创建入群自动审批策略](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.post.html) | `POST /v2/groups/join_approval_strategy` | `group_openids` 或 `group_ids` 二选一（各最多 100；群号为 uint64 JSON 整数），可选 `is_enable: on/off`、`expire_at`（RFC3339）、`remark`（255 字） | `strategy_id` 非空；逐字段接收 `is_enable`、`expire_at` | `CreateGroupJoinStrategy` |
| W23 [修改入群自动审批策略](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id.patch.html) | `PATCH /v2/groups/join_approval_strategy/{strategy_id}` | 可选 `is_enable`、`expire_at`、`remark`、`group_action`。后者 `op: add/del` 和 `group_ids/group_openids` 二选一，标识种类须与创建时一致 | `is_enable` 为 `on/off`；另接收 `expire_at`（RFC3339） | `UpdateGroupJoinStrategy` |
| W24 [执行入群自动审批策略](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id_execute.post.html) | `POST /v2/groups/join_approval_strategy/{strategy_id}/execute` | 仅路径 `strategy_id`，按详情示例送 `{}`；服务器异步扫描，不轮询生效进度 | 无业务数据；示例为 `{}`，仅表示提交成功 | `ExecuteGroupJoinStrategy` |
| W25 [修改入群自动审批策略的白名单号码](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id_whitelist_users.post.html) | `POST /v2/groups/join_approval_strategy/{strategy_id}/whitelist_users` | `op: add/del`、`whitelist_users`（字符串形式的 QQ 号码，最多 10000 个） | `strategy_id` 非空，`whitelist_user_count` 非负整数、`updated_at`（RFC3339）；数量是估算值 | `UpdateGroupStrategyWhitelist` |
| W26 [删除入群自动审批策略](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy_strategy_id.delete.html) | `DELETE /v2/groups/join_approval_strategy/{strategy_id}` | 路径 `strategy_id`，请求示例附 `{}` | 无业务数据；示例为 `{}` | `DeleteGroupJoinStrategy` |
| W27 [群黑名单操作](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.post.html) | `POST /v2/groups/{group_openid}/member_blacklist` | `op: add/del`、`member_openids`（最多 20）；加黑仅适用于不在群内的用户；白名单机器人接口 | `fail_openids` 为字符串数组；原样报告部分失败，不重试，不把损坏的列表当作全部成功 | `UpdateGroupBlacklist` |
| W28 [设置群成员禁言](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.post.html) | `POST /v2/groups/{group_openid}/restrict_chat_setting` | `members` 最多 20 项；每项 `op: add/update/del`、`member_openid`、可选 `mute_expire_at`（RFC3339；解除时允许空串）。需管理员身份，期限至多 30 天 | 无业务数据；示例为 `{}` | `SetGroupMemberMute` |

菜单项按 `name/type/sub_menu_items/send_message/link/switch` 发送；`switch` 内是 `switch_id/default`，子菜单只含 `name/type/send_message/link`。面板配置按 `items/remark/version` 发送，元素字段为 `name/desc/type/only_admin/link`；菜单及面板链接应为 HTTPS，自定义菜单只用于单聊。变更这些配置比较权限、并发和内容的最终判断仍在平台：示例错误码包括 40030006（面板不存在）、40030008（URL 错误）、40030013（超量）、40030020（内容风险）。群成员移除可被平台以 40103011/40103012 拒绝，群黑名单可返回 11253（无访问权限）。这些规则在内存传输上核对；不验证真实应用权限或线上生效状态。

### 频道管理的 27 项 HTTP 业务操作 · 2026-12-01

以下操作均在所属客户端的 `Api` 上提供同参同步/异步入口；请求使用 `Authorization: QQBot <原始访问令牌>`。参数错误在换令牌前返回；缺省或空白 token 使用实例凭据交换一次，显式令牌不自动刷新。写请求不重试，权限、可见性、私域及管理员等资格由平台判定，无生产验证。SDK 策略：HTTP 错误、非零或错型平台错误码、畸形正文以及缺少本端点成功证据均不当作成功。无内容确认与必须返回 JSON 的回执分别处理，响应原文不进入异常。

| 编号及腾讯详情 | 方法与路径 | 请求与协议要点 | 返回及确认条件 |
| --- | --- | --- | --- |
| [W16 修改子频道](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.patch.html) | `PATCH /channels/{channel_id}` | name、position、parent_id、private_type、speak_permission，仅发本次提供项 | 子频道对象，id 必须可用 |
| [W17 删除子频道](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.delete.html) | `DELETE /channels/{channel_id}` | 无正文 | HTTP 200；官方说明无业务数据，示例 `{}`。空正文或空对象均可确认 |
| [W18 创建子频道](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.post.html) | `POST /guilds/{guild_id}/channels` | name、type、sub_type、position、parent_id、private_type、private_user_ids、speak_permission、application_id | 子频道对象，id 必须可用。`type=4` 的分组指定 position 时至少为 2 |
| [W37 删除频道成员](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/delete_member.html) | `DELETE /guilds/{guild_id}/members/{user_id}` | add_blacklist（布尔）、delete_history_msg_days（0、3、7、15、30 或 -1）；DELETE 使用 JSON 正文 | 204，无业务数据；成员须可被移除 |
| [W38 创建频道身份组](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/post_guild_role.html) | `POST /guilds/{guild_id}/roles` | name、color（十进制 uint32）、hoist（0/1），至少一项 | role_id、role（含 id/name/color/hoist/number/member_limit），SDK 核对回执的 role_id 与 role.id |
| [W39 修改频道身份组](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/patch_guild_role.html) | `PATCH /guilds/{guild_id}/roles/{role_id}` | 同创建身份组；仅提供需要修改的字段 | guild_id、role_id、role；SDK 还要求所属频道 ID |
| [W40 删除频道身份组](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/delete_guild_role.html) | `DELETE /guilds/{guild_id}/roles/{role_id}` | 无正文 | 204，无业务数据 |
| [W41 添加频道身份组成员](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/put_guild_member_role.html) | `PUT /guilds/{guild_id}/members/{user_id}/roles/{role_id}` | role_id=5 时传 `channel: {id}` 以确定子频道；普通身份组可无正文 | 204，无业务数据 |
| [W42 删除频道身份组成员](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/delete_guild_member_role.html) | `DELETE /guilds/{guild_id}/members/{user_id}/roles/{role_id}` | role_id=5 时传 `channel: {id}`，包括 DELETE；普通身份组可无正文 | 204，无业务数据 |
| [W43 修改子频道用户权限](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/put_channel_permissions.html) | `PUT /channels/{channel_id}/members/{user_id}/permissions` | add、remove 均为十进制位图字符串；同位冲突以 remove 为准 | 204，无业务数据；不支持修改可管理子频道权限 |
| [W44 修改子频道身份组权限](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/put_channel_roles_permissions.html) | `PUT /channels/{channel_id}/roles/{role_id}/permissions` | add、remove 同上，对象改为身份组 | 204，无业务数据；不支持修改可管理子频道权限 |
| [W45 发送频道接口授权链接](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/post_api_permission_demand.html) | `POST /guilds/{guild_id}/api_permission/demand` | channel_id、api_identify（path、method）、desc | guild_id、channel_id、api_identify、title、desc。SDK 要求频道、子频道及接口标识均可用 |
| [W46 设置频道全员禁言](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute.html) | `PATCH /guilds/{guild_id}/mute` | mute_end_timestamp（绝对 Unix 秒）、mute_seconds（时长秒），均为数字字符串；前者优先，`"0"` 解禁 | 204，无业务数据。作用于全员（不含管理员） |
| [W47 设置频道成员禁言](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_member_mute.html) | `PATCH /guilds/{guild_id}/members/{user_id}/mute` | 与 W46 相同，但路径定位一个成员 | 204，无业务数据 |
| [W48 批量设置频道成员禁言](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/patch_guild_mute_multi_member.html) | `PATCH /guilds/{guild_id}/mute` | mute_end_timestamp 或 mute_seconds，另有非空 user_ids 列表；路径与 W46 相同 | HTTP 200，user_ids 仅列设置成功者，不能将所有输入成员都视为成功 |
| [W49 创建频道公告](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/post_guild_announces.html) | `POST /guilds/{guild_id}/announces` | 消息型：message_id、channel_id；推荐型：announces_type 与 recommend_channels（每项 channel_id、introduce），最多 3 项 | guild_id、channel_id、message_id、announces_type、recommend_channels。推荐型 message_id 可为空，两种公告会替换 |
| [W50 删除频道公告](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/announces/delete_guild_announces.html) | `DELETE /guilds/{guild_id}/announces/{message_id}` | 无正文；删除推荐公告使用路径值 `all` | 204，无业务数据 |
| [W51 添加子频道精华消息](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/put_pins_message.html) | `PUT /channels/{channel_id}/pins/{message_id}` | 无正文 | guild_id、channel_id、message_ids；列表是操作后的全部精华消息，而非单项回执 |
| [W52 删除子频道精华消息](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/delete_pins_message.html) | `DELETE /channels/{channel_id}/pins/{message_id}` | 无正文；message_id=all 表示全部移除 | 204，无业务数据 |
| [W53 创建日程](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/post_schedule.html) | `POST /channels/{channel_id}/schedules` | `schedule` 对象，不传只读 id/creator。name、description、start_timestamp 和 end_timestamp（毫秒数字字符串）、jump_channel_id、remind_type（字符串 0–5） | 日程对象（含 id；可含 creator）。官网每日创建限额由平台判断 |
| [W54 修改日程](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/patch_schedule.html) | `PATCH /channels/{channel_id}/schedules/{schedule_id}` | 与 W53 相同；要修改的日程在路径中指定，不把 schedule_id 加入正文 | 更新后的日程对象，要求 id |
| [W55 删除日程](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/delete_schedule.html) | `DELETE /channels/{channel_id}/schedules/{schedule_id}` | 无正文 | 204，无业务数据 |
| [W56 控制子频道音频](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/audio_control.html) | `POST /channels/{channel_id}/audio` | status 为整数（开始 0、暂停 1、继续 2、停止 3）；开始时带 audio_url、可选 text，其他操作不带 | 成功为空 JSON 对象 `{}`，不是缺失正文。仅具有音频权限的机器人可用 |
| [W57 机器人上麦](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/put_mic.html) | `PUT /channels/{channel_id}/mic` | 仅路径子频道 ID，官网请求示例 `{}` | 空 JSON 对象 `{}`；需音频权限 |
| [W58 机器人下麦](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/delete_mic.html) | `DELETE /channels/{channel_id}/mic` | 仅路径子频道 ID，官网请求示例 `{}` | 空 JSON 对象 `{}`；需音频权限 |
| [W59 发表帖子](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/put_thread.html) | `PUT /channels/{channel_id}/threads` | title、content、format（1 文本、2 HTML、3 Markdown、4 JSON） | task_id（必需）、create_time（Unix 秒字符串）。仅证明取得发帖任务，并非帖子已可见 |
| [W60 删除帖子](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/delete_thread.html) | `DELETE /channels/{channel_id}/threads/{thread_id}` | 无正文；thread_id 为帖子 ID，不是 W59 的 task_id | 204，无业务数据 |

日程及音频取值另核对：[Schedule 与 RemindType](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/model.html#schedule)、[AudioControl 与 STATUS](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/audio/model.html#audiocontrol)。两种身份组和权限写入需相应管理权限，发帖等私域接口不能据离线验收推断已获授权。

W22/W23/W28 中填写的到期时间在换取令牌前按 RFC3339 的日期、时间与时区检查。保留原始偏移与小数秒；解除禁言允许空串，不以本机时钟猜测权限或实际处理结果。

### 四个消息发送端点的扩展 · 2026-12-01

重新核对[发送单聊](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_messages.post.html)、[发送群聊](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_messages.post.html)、[发送子频道消息](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/send.html)、[频道私信](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/message/dms.html#发送私信)及[频道消息模型](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/template/model.html)。均使用 QQBot 鉴权的原有 POST 路径；没有新建额外路由。

- QQ 单聊与群：传 `QQMessageRequest`。主动消息省略 `msg_id/event_id`，事件回复传信封的 `event_id`，被动消息传来信的 `msg_id`。可指定回复序号或引用。原生 Markdown 正文与模板参数不混用。按 `msg_type` 提交文本（0）、Markdown/键盘（2）、富媒体（7，使用上传得到的 file_info）或图文卡片（8）。输入状态（6，input_second 以秒计，最大 60）与互动召回（is_wakeup）限单聊。群来信可按官方好友与共享额度条件私聊回复；SDK 不绕过平台限制。校验成功以新消息 ID 为准。
- 子频道及频道私信：传 `ChannelMessageRequest`，支持内容、Embed、Ark、图片 URL、Markdown、引用（支持频道专有的 ignore_get_message_error）、主动或事件回复。子频道可额外传内存图片字节 `file_image`，发送 multipart，其中对象字段是 JSON；频道私信详情只声明 application/json，不对私信套用 multipart。私信目标是已有私信会话的 guild_id。
- 普通文本签名仍只返回成功发送的回执。频道及私信的新签名返回 `MessageSendResponse`，非空新消息 ID 表示已发送；审核码 304023/304024 **并且** data.message_audit.audit_id 非空才交付待审核结果，不声称已送达。SDK 兼容 2xx 及 HTTP 400 中明确的审核回执，不把 401/403 或其他失败响应当成送达或审核成功。只做模拟传输验收，不要求账户实际取得生产权限。
