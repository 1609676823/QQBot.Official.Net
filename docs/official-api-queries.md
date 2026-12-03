# 只读查询：请求与响应契约

本文是[接口与网关协议参考](official-api.md)的只读查询附表，列出 Q04–Q35 的 SDK 方法名、请求字段、响应与分页方式。协议核对日期：**2026-11-30**。Q01/Q02 见[网关地址发现](official-api.md#网关地址发现)，Q03 见[获取机器人详情](official-api.md#获取机器人详情q03)。

从 `client.Api` 调用表中的方法，不必先连接 WebSocket。本文使用异步方法名；去掉 `Async` 后缀即为对应的同步入口，请求与响应契约相同。要看 C# 调用示例，请参阅[使用手册](usage.md)。

按资源查找：[机器人、素材和菜单](#机器人素材和菜单) · [QQ群资料、成员与管理设置](#qq群资料成员与管理设置) · [频道、成员与身份组](#频道成员与身份组) · [权限、频率设置和表态](#权限频率设置和表态) · [精华、日程与帖子](#精华日程与帖子)。

## 共用请求与错误边界

- 基址 `https://api.bot.qq.com`。各项都是 **GET**，请求头为 `Authorization: QQBot <access_token>`。最后一个 SDK 参数 `string? token = null` 是原始访问令牌。先校验必填 ID、分页等业务参数；不合法时不发令牌 POST 或业务 GET。通过后，省略、`null`、空串或纯空白时，`client.Api.getAppAccessToken()` 使用所属客户端的默认凭据为本次调用换令牌，成功才发 GET；显式传非空白原始字符串则只发一次 GET。不缓存、不因 401/403 刷新重试，不建立网关连接。
- 路径中的字符串 ID 各占一个 URI 段，查询参数单独编码；不要混用频道 ID、群 OpenID 和用户 OpenID。除 Q14–Q16 外均无 JSON 正文。Q14–Q16 遵循官方**请求体**表：`cursor` 和 `limit` 都未传时直接 GET；指定分页参数时以 `GroupQueryPageRequest` 序列化 GET 的 JSON 正文（`application/json`），不改成 POST 或查询字符串。在 Windows 的 .NET Framework 目标上，SDK 的默认 HTTP 客户端使用微软 WinHttpHandler，以避免旧 HttpClientHandler 在发送前拒绝 GET 正文；保持禁用重定向和 Cookie。自定义 HttpClient 或代理仍须支持这一请求形状。离线测试不代表具有真实平台权限。
- 本页字段名为**线上键**。SDK 接收属性用 PascalCase；后缀 `[]` 表示数组；接收整数用可空 `long`，响应中的字符串 ID、权限位图及字符串时间戳不强转为数字。各段“成功条件”是 SDK 的本地判定，不是腾讯必填字段表。
- 先检查 HTTP 状态及对象根上的平台错误码，再判断业务形状；403、格式不合法或非零的错误码、缺少成功形状，不转为空结果。显式存在的空数组是合法空页。完整响应保留在独立接收对象的 `realJsonstring`，不随模型序列化。原文可能有成员资料、申请问答、权限、游标或带签名 URL；勿输出原文，也不在异常或演示中转发平台错误正文。
- 这些方法只做单次读取；调用者按下文的游标、页大小与结束标志决定是否翻页。没有公开页参数就不要自行构造。访问能力由机器人类型、平台授权及群/频道角色共同决定；本表不代表任何账户已获权限。

## 机器人、素材和菜单

### Q04 · 获取机器人频道列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/users_me_guilds.get.html)** · `GET /users/@me/guilds` · `client.Api.GetBotGuildsAsync` → `BotGuildsResponse`。

- **请求**：查询串：`before: string?` 获取此 guild_id 之前的数据，先反序再分页；`after: string?` 获取此 guild_id 之后的数据；若同时给定 before，则 after 不生效；`limit: int?` 每页拉取条数，默认 100，最大 100。
- **返回**：顶层数组，对应 SDK 集合 `guilds`（也接受同名数组字段包裹）。`guilds: BotGuildSummary[]`。
- **成功条件**：存在频道数组。文档表给 guilds，成功示例为顶层数组；只返回一页。before、after 可同时传，由服务器按 before 优先处理。

### Q05 · 获取用户基本信息

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_users_user_openid_info.get.html)** · `GET /v2/users/{user_openid}/info` · `client.Api.GetUserInfoAsync` → `BotUserInfoResponse`。

- **请求**：路径：`user_openid: string` 与机器人有好友关系的用户 OpenID。
- **返回**：对象根。`union_openid: string`、`username: string`、`avatar: string`、`allow_proactive_msg: bool`。
- **成功条件**：用户名、跨应用 ID、头像任一为非空白文本，或主动消息许可为合法布尔值（含 false）。成功示例不返回 id 或 user_openid；SDK 只要求至少有一项已知有效资料，不能把 false 当作缺失。40184001 表示无好友关系。

### Q06 · 查询有效图片

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/material-management.html#查询有效图片)** · `GET /v2/media-images` · `client.Api.GetMediaImagesAsync` → `BotMediaImagesResponse`。

- **请求**：查询串：`cursor: string?` 首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空。
- **返回**：对象根。`images: BotMediaImage[]`、`next_cursor: string`、`total: 整数`。
- **成功条件**：存在 images 数组。按上传时间倒序；仅有 cursor，无 page/limit。created_at、expires_at 是 Unix 秒数；total 官方 uint64，SDK 按约定 int64 越界为 null。preview_url 是短时预签名 URL，原文及链接不得记录或持久化。

### Q07 · 查询全局自定义菜单

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_menu.get.html)** · `GET /v2/menu` · `client.Api.GetGlobalMenuAsync` → `GlobalMenuResponse`。

- **请求**：无路径参数、查询参数或正文。
- **返回**：对象根。`version: 整数`、`menu: MenuConfiguration`。
- **成功条件**：有整数 version、有效 menu 对象或显式的 `"menu": null`（尚未设置）。没有任何成功字段的 `{}`、HTTP 拒绝或业务错误均不能当作空菜单。

### Q08 · 查询指令面板列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels.get.html)** · `GET /v2/panels` · `client.Api.GetCommandPanelsAsync` → `CommandPanelsResponse`。

- **请求**：查询串：`scope: string` 必填。单聊 c2c、群聊 group、文字子频道 channel 或频道私信 dm；`cursor: string?` 首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空；`limit: int?` 每页拉取条数，默认 20，最大 50。
- **返回**：对象根。`records: MenuPanelRecord[]`、`next_cursor: string`、`is_end: bool`。
- **成功条件**：存在 records 数组。scope 必填；空 next_cursor 或 is_end=true 指示末页。

### Q09 · 查询指令面板详情

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_panels_panel_id.get.html)** · `GET /v2/panels/{panel_id}` · `client.Api.GetCommandPanelAsync` → `CommandPanelResponse`。

- **请求**：路径：`panel_id: string` 指令面板 ID。
- **返回**：对象根。`panel_id: string`、`scope: string`、`target_type: string`、`panel: MenuPanel`、`created_at: string`、`updated_at: string`、`version: 整数`、`user_openids: string[]`、`group_openids: string[]`。
- **成功条件**：panel_id 为非空白字符串。仅 specific 范围按场景返回关联的 openid（最多 1000 条）。

## QQ群资料、成员与管理设置

### Q10 · 获取群基本信息

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_info.get.html)** · `GET /v2/groups/{group_openid}/info` · `client.Api.GetGroupInfoAsync` → `GroupInfoResponse`。

- **请求**：路径：`group_openid: string` 本次查询所在群的 OpenID。
- **返回**：对象根。`group_openid: string`、`group_name: string`、`group_finger_memo: string`、`group_class_text: string`、`group_tags: string[]`、`group_member_num: 整数`、`union_group_openid: string`。
- **成功条件**：group_openid 为非空白字符串。仅白名单机器人可用；11253 是权限错误，不是空资料。

### Q11 · 获取机器人群内状态

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_bot_state.get.html)** · `GET /v2/groups/{group_openid}/bot_state` · `client.Api.GetGroupBotStateAsync` → `GroupBotStateResponse`。

- **请求**：路径：`group_openid: string` 本次查询所在群的 OpenID。
- **返回**：对象根。`member_openid: string`、`joined_at: string`、`allow_proactive_msg: bool`、`recv_msg_setting: string`、`member_role: string`。
- **成功条件**：member_openid 为非空白字符串。仅白名单机器人；joined_at 是 RFC3339 字符串，SDK 不根据信息猜权限。官方响应样例的 member_role 值缺结束引号，测试用格式合法的合成 JSON。

### Q12 · 获取群成员列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members.get.html)** · `GET /v2/groups/{group_openid}/members` · `client.Api.GetGroupMembersAsync` → `GroupMembersResponse`。

- **请求**：路径：`group_openid: string` 本次查询所在群的 OpenID。查询串：`cursor: string?` 首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空。
- **返回**：对象根。`members: GroupMemberSummary[]`、`next_cursor: string`。
- **成功条件**：存在 members 数组。内邀/白名单，每次最多 30。参数表把 cursor 放在「请求体」，但请求示例明确 ?cursor=；依可执行示例将 cursor 放 URL，不发送额外正文，不提供 limit。

### Q13 · 获取群成员信息

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_members_member_openid.get.html)** · `GET /v2/groups/{group_openid}/members/{member_openid}` · `client.Api.GetGroupMemberAsync` → `GroupMemberResponse`。

- **请求**：路径：`group_openid: string` 本次查询所在群的 OpenID；`member_openid: string` 此群内的成员 OpenID。
- **返回**：对象根。`member_openid: string`、`username: string`、`member_role: string`、`bot: bool`、`joined_at: string`、`union_openid: string`。
- **成功条件**：member_openid 为非空白字符串。内邀/白名单；群注销与无权限是失败。

### Q14 · 入群申请列表拉取

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_join_request_list.get.html)** · `GET /v2/groups/{group_openid}/join_request_list` · `client.Api.GetGroupJoinRequestsAsync` → `GroupJoinRequestsResponse`。

- **请求**：路径：`group_openid: string` 本次查询所在群的 OpenID。JSON 正文：`cursor: string?` 首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空；`limit: int?` 每页拉取条数，默认 20，最大 50。
- **返回**：对象根。`list: GroupJoinRequest[]`、`next_cursor: string`。
- **成功条件**：存在 list 数组。需要群管理员。按「请求体」表将分页参数放 GET JSON，不猜 URL 参数。示例首页仅展示无参路径。

### Q15 · 查询入群自动审批策略列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_join_approval_strategy.get.html)** · `GET /v2/groups/join_approval_strategy` · `client.Api.GetGroupJoinApprovalStrategiesAsync` → `GroupJoinApprovalStrategiesResponse`。

- **请求**：JSON 正文：`cursor: string?` 首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空；`limit: int?` 每页拉取条数，默认 20，最大 50。
- **返回**：对象根。`strategies: GroupJoinApprovalStrategy[]`、`next_cursor: string`。
- **成功条件**：存在 strategies 数组。按创建时间倒序。官方同时给「请求体」表和首页 {} 示例。group_ids 类型仅标 array，示例元素是掩码字符串。

### Q16 · 群黑名单查询

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_member_blacklist.get.html)** · `GET /v2/groups/{group_openid}/member_blacklist` · `client.Api.GetGroupMemberBlacklistAsync` → `GroupMemberBlacklistResponse`。

- **请求**：路径：`group_openid: string` 本次查询所在群的 OpenID。JSON 正文：`cursor: string?` 首次省略或传空串；翻页使用上次返回的 next_cursor，末页为空；`limit: int?` 每页拉取条数，默认 20，最大 100。
- **返回**：对象根。`users: GroupBlacklistMember[]`、`next_cursor: string`。
- **成功条件**：存在 users 数组。内邀/白名单。按「请求体」表传 cursor 与 limit，请求示例只有无参数路径。

### Q17 · 查询群禁言状态

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_restrict_chat_setting.get.html)** · `GET /v2/groups/{group_openid}/restrict_chat_setting` · `client.Api.GetGroupRestrictChatSettingAsync` → `GroupRestrictChatSettingResponse`。

- **请求**：路径：`group_openid: string` 本次查询所在群的 OpenID。
- **返回**：对象根。`global_rule: GroupMuteRule`、`members: GroupMutedMember[]`。
- **成功条件**：同时有 global_rule 对象及 members 数组。需要群管理员。文档无请求字段，虽请求示例附空 JSON，不构造空请求 DTO。周几取 1–7；start_time/end_time 为北京时间 HH:mm。

## 频道、成员与身份组

### Q18 · 获取子频道详情

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/channels_channel_id.get.html)** · `GET /channels/{channel_id}` · `client.Api.GetChannelAsync` → `ChannelResponse`。

- **请求**：路径：`channel_id: string` 要查询的子频道 ID。
- **返回**：对象根。`id: string`、`guild_id: string`、`name: string`、`type: 整数`、`sub_type: 整数`、`position: 整数`、`parent_id: string`、`owner_id: string`、`private_type: 整数`、`speak_permission: 整数`、`application_id: string`、`permissions: string`。
- **成功条件**：id 为非空白字符串。按子频道 ID 查询；无分页。permissions 是十进制字符串，子频道种类及权限设置枚举以数字保留。官网频率限制 50 QPS。

### Q19 · 获取频道详情

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id.get.html)** · `GET /guilds/{guild_id}` · `client.Api.GetGuildAsync` → `GuildResponse`。

- **请求**：路径：`guild_id: string` 要查询的频道 ID。
- **返回**：对象根。`id: string`、`name: string`、`icon: string`、`owner_id: string`、`owner: bool`、`member_count: 整数`、`max_members: 整数`、`description: string`、`joined_at: string`。
- **成功条件**：id 为非空白字符串。无分页；joined_at 是 ISO 8601 时间字符串，owner 是机器人是否为创建者。官网频率限制 50 QPS。

### Q20 · 获取子频道列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/guilds_guild_id_channels.get.html)** · `GET /guilds/{guild_id}/channels` · `client.Api.GetGuildChannelsAsync` → `GuildChannelsResponse`。

- **请求**：路径：`guild_id: string` 要查询的频道 ID。
- **返回**：顶层数组，对应 SDK 集合 `channels`（也接受同名数组字段包裹）。`channels: GuildChannelItem[]`。
- **成功条件**：存在子频道数组。无分页。官方响应示例为 Channel 裸数组，响应表则标 channels 数组；SDK 两种形状都读取，空数组也是成功。官网频率限制 50 QPS。

### Q21 · 获取子频道在线成员数

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/get_online_nums.html)** · `GET /channels/{channel_id}/online_nums` · `client.Api.GetChannelOnlineMemberCountAsync` → `ChannelOnlineCountResponse`。

- **请求**：路径：`channel_id: string` 要查询的子频道 ID。
- **返回**：对象根。`online_nums: 整数`。
- **成功条件**：online_nums 为非负整数，包括 0。仅音视频或直播子频道，无分页。官方正文写“成功返回空对象”，但返回段及响应示例均有整数 online_nums。SDK 以读到非负人数为可用结果，0 是有效值，不把空对象解释成 0。

### Q22 · 获取频道成员列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_members.html)** · `GET /guilds/{guild_id}/members` · `client.Api.GetGuildMembersAsync` → `GuildMembersResponse`。

- **请求**：路径：`guild_id: string` 要查询的频道 ID。查询串：`after: string?` 上页最后一位成员的 user.id；首次为字符串 0，默认 0，官网未列长度上限；`limit: int?` 本页请求的成员数，1–400，默认 1，最多 400；返回数不一定等于此值。
- **返回**：顶层数组，对应 SDK 集合 `members`（也接受同名数组字段包裹）。`members: GuildMemberItem[]`。
- **成功条件**：存在成员数组。只适用已开通权限的私域机器人；需要先将机器人移出再加入频道以生效。裸数组；末项 user.id 作为 after 续页，即使不足 limit 也继续，空数组才是结束。可能跨页重复，由调用者按 user.id 去重。

### Q23 · 获取频道成员详情

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_member.html)** · `GET /guilds/{guild_id}/members/{user_id}` · `client.Api.GetGuildMemberAsync` → `GuildMemberResponse`。

- **请求**：路径：`guild_id: string` 要查询的频道 ID；`user_id: string` 频道成员的用户 ID，不是真实 QQ 号。
- **返回**：对象根。`user: GuildMemberUser`、`nick: string`、`roles: string[]`、`joined_at: string`、`deaf: bool`、`mute: bool`、`pending: bool`。
- **成功条件**：user.id 为非空白字符串。单个 Member 对象，无分页。它的 user 是频道身份，而非真实 QQ 号。关联应用字段仅特殊申请并配置才会返回，不作必需字段。

### Q24 · 获取频道身份组成员列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/get_role_members.html)** · `GET /guilds/{guild_id}/roles/{role_id}/members` · `client.Api.GetGuildRoleMembersAsync` → `GuildRoleMembersResponse`。

- **请求**：路径：`guild_id: string` 要查询的频道 ID；`role_id: string` 频道身份组 ID。查询串：`start_index: string?` 翻页时原样传入上次返回的 next；首次为字符串 0，默认 0，官网未列长度上限；`limit: int?` 本页请求的成员数，1–400，默认 1，最多 400；返回数不一定等于此值。
- **返回**：对象根。`data: GuildMemberItem[]`、`next: string`。
- **成功条件**：存在 data 数组。仅已开通权限的私域机器人可用，开通后需移除再添加。data 为数组，next 是字符串；以返回的 next 续页，不能用条数等于 limit 判断末页。某些管理身份组可能一次返回全部；官方示例 next 为字符串 “0”。

### Q25 · 获取频道身份组列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/get_guild_roles.html)** · `GET /guilds/{guild_id}/roles` · `client.Api.GetGuildRolesAsync` → `GuildRolesResponse`。

- **请求**：路径：`guild_id: string` 要查询的频道 ID。
- **返回**：对象根。`guild_id: string`、`roles: GuildRoleItem[]`、`role_num_limit: string`。
- **成功条件**：存在 roles 数组。无分页。role_num_limit 是字符串；role 中的 color、hoist、number、member_limit 是 uint32 数值，hoist 不是布尔值；接收模型用 long? 保留全范围。

## 权限、频率设置和表态

### Q26 · 获取子频道用户权限

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/get_channel_permissions.html)** · `GET /channels/{channel_id}/members/{user_id}/permissions` · `client.Api.GetChannelMemberPermissionsAsync` → `ChannelMemberPermissionsResponse`。

- **请求**：路径：`channel_id: string` 要查询的子频道 ID；`user_id: string` 频道成员的用户 ID，不是真实 QQ 号。
- **返回**：对象根。`channel_id: string`、`user_id: string`、`permissions: string`。
- **成功条件**：permissions 为非空白字符串，包括 "0"。要求管理子频道权限，机器人需为管理员；无分页。返回 user_id，不是 role_id。permissions 是十进制位图字符串；“0”是有效值。

### Q27 · 获取子频道身份组权限

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role-group/channel_permissions/get_channel_roles_permissions.html)** · `GET /channels/{channel_id}/roles/{role_id}/permissions` · `client.Api.GetChannelRolePermissionsAsync` → `ChannelRolePermissionsResponse`。

- **请求**：路径：`channel_id: string` 要查询的子频道 ID；`role_id: string` 频道身份组 ID。
- **返回**：对象根。`channel_id: string`、`role_id: string`、`permissions: string`。
- **成功条件**：permissions 为非空白字符串，包括 "0"。要求管理子频道权限，机器人需为管理员；无分页。返回 role_id，不是 user_id。权限位图按十进制字符串接收。

### Q28 · 获取机器人在频道可用权限列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/api_permissions/get_guild_api_permission.html)** · `GET /guilds/{guild_id}/api_permission` · `client.Api.GetGuildApiPermissionsAsync` → `GuildApiPermissionsResponse`。

- **请求**：路径：`guild_id: string` 要查询的频道 ID。
- **返回**：对象根。`apis: GuildApiPermissionItem[]`。
- **成功条件**：存在 apis 数组。无分页。列出机器人在此频道的接口权限，按 path 和 method 区分；auth_status=1 表示已授权，数组中可含未授权项，不能因状态 0 过滤。

### Q29 · 获取频道消息频率的设置详情

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/setting/message_setting.html)** · `GET /guilds/{guild_id}/message/setting` · `client.Api.GetGuildMessageSettingAsync` → `GuildMessageSettingResponse`。

- **请求**：路径：`guild_id: string` 频道 ID。
- **返回**：对象根。`disable_create_dm: bool`、`disable_push_msg: bool`、`channel_ids: string[]`、`channel_push_max_num: 整数`。
- **成功条件**：两个开关、子频道数组或配额至少识别出一项。模型表将开关写为 string，接口示例给出 JSON 布尔值；SDK 同时接受布尔值和可解释为 true/false 的字符串，不取反，不把其他值猜成 false。channel_push_max_num 为 uint32。无分页。

### Q30 · 获取消息表情表态的用户列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/message/trans/emoji.html#获取消息表情表态的用户列表)** · `GET /channels/{channel_id}/messages/{message_id}/reactions/{type}/{id}` · `client.Api.GetMessageReactionUsersAsync` → `MessageReactionUsersResponse`。

- **请求**：路径：`channel_id: string` 子频道 ID；`message_id: string` 消息 ID；`type: int` 表情类型：1 为系统表情、2 为 emoji；`id: string` 表情 ID；可为系统表情数字字符串或 emoji 字符。查询串：`cookie: string?` 上一页的不透明 cookie；首次不传；`limit: int?` 每页数量，仅首次设置；官方默认 20，最多 50。
- **返回**：对象根。`users: ReactionUser[]`、`cookie: string`、`is_end: bool`。
- **成功条件**：存在 users 数组。仅频道内的表态。首次可传 limit，后续仅传上一页 cookie；is_end 为 true 表示末页。空 users 数组有效；不返回表情用户的其他字段。

## 精华、日程与帖子

### Q31 · 获取精华消息

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/get_pins_message.html)** · `GET /channels/{channel_id}/pins` · `client.Api.GetPinnedMessagesAsync` → `PinnedMessagesResponse`。

- **请求**：路径：`channel_id: string` 子频道 ID。
- **返回**：对象根。`guild_id: string`、`channel_id: string`、`message_ids: string[]`。
- **成功条件**：存在 message_ids 数组。根为 PinsMessage 对象；无精华时有效 message_ids 空数组仍是成功，不展开成完整的消息对象。无分页。

### Q32 · 获取频道日程列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedules.html)** · `GET /channels/{channel_id}/schedules` · `client.Api.GetSchedulesAsync` → `SchedulesResponse`。

- **请求**：路径：`channel_id: string` 子频道 ID。查询串：`since: long?` 起始 Unix 毫秒时间戳，可省略；不传时返回当天日程，传入时返回结束时间在该值之后的日程。
- **返回**：顶层数组，对应 SDK 集合 `schedules`（也接受同名数组字段包裹）。`schedules: ScheduleItem[]`。
- **成功条件**：存在日程数组。官方返回顶层 Schedule 数组，允许 []。since 是毫秒时间过滤而非页游标；官网参数为 uint64，SDK long? 支持非负 Int64；示例仅展示参数值，腾讯官方 botgo 使用 URL 查询参数，不设置 GET 请求体。

### Q33 · 获取日程详情

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/get_schedule.html)** · `GET /channels/{channel_id}/schedules/{schedule_id}` · `client.Api.GetScheduleAsync` → `ScheduleResponse`。

- **请求**：路径：`channel_id: string` 子频道 ID；`schedule_id: string` 日程 ID。
- **返回**：对象根。`id: string`、`name: string`、`description: string`、`start_timestamp: string`、`end_timestamp: string`、`creator: ScheduleCreator`、`jump_channel_id: string`、`remind_type: string`。
- **成功条件**：id 为非空白字符串。根直接是单个 Schedule，不包在 schedule 字段中。start_timestamp/end_timestamp 为字符串形式的毫秒值，remind_type 也是字符串；creator 为 Member。无分页。

### Q34 · 获取帖子列表

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_threads_list.html)** · `GET /channels/{channel_id}/threads` · `client.Api.GetThreadsAsync` → `ThreadsResponse`。

- **请求**：路径：`channel_id: string` 子频道 ID。
- **返回**：对象根。`threads: ThreadItem[]`、`is_finish: 整数`。
- **成功条件**：存在 threads 数组。仅私域机器人，开通后须按官网重新入频道。threads 是数组（允许空），is_finish 是 uint32：0 未完、1 已完。详情页未定义请求游标或翻页参数，不虚构分页。

### Q35 · 获取帖子详情

**[官方详情](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/get_thread.html)** · `GET /channels/{channel_id}/threads/{thread_id}` · `client.Api.GetThreadAsync` → `ThreadResponse`。

- **请求**：路径：`channel_id: string` 子频道 ID；`thread_id: string` 帖子（主题）ID。
- **返回**：对象根。`thread: ThreadItem`。
- **成功条件**：thread.thread_info.thread_id 为非空白字符串。仅私域机器人。返回表标记 thread 为 ThreadInfo，但官方示例明确为 thread→{guild_id,channel_id,author_id,thread_info}；按实际示例映射，标题/正文/时间从 thread_info 取。content 是富文本 JSON 的原始字符串，不二次解析/下载。无分页。

## 嵌套模型字段

上文的响应根保留一次完整原文，下列对象是该根内的字段，不分别重新解析整段文本。表内列 SDK 读取的线上键；未声明的扩展仍保留在根的原文。

| SDK 类型 | 线上字段及类型 |
| --- | --- |
| `BotGuildSummary` | `id: string`、`name: string`、`icon: string`、`owner_id: string`、`owner: bool`、`joined_at: string`、`member_count: 整数`、`max_members: 整数`、`description: string` |
| `BotMediaImage` | `image_id: string`、`url: string`、`file_name: string`、`preview_url: string`、`created_at: 整数`、`expires_at: 整数` |
| `MenuConfiguration` | `items: MenuButton[]` |
| `MenuButton` | `name: string`、`type: string`、`sub_menu_items: MenuChildButton[]`、`send_message: string`、`link: string`、`switch: MenuSwitch` |
| `MenuChildButton` | `name: string`、`type: string`、`send_message: string`、`link: string` |
| `MenuSwitch` | `switch_id: string`、`default: bool` |
| `MenuPanelRecord` | `panel_id: string`、`scope: string`、`target_type: string`、`panel: MenuPanel`、`created_at: string`、`updated_at: string`、`version: 整数` |
| `MenuPanel` | `items: MenuPanelItem[]`、`remark: string`、`version: 整数` |
| `MenuPanelItem` | `name: string`、`desc: string`、`type: string`、`only_admin: bool`、`link: string` |
| `GroupMemberSummary` | `member_openid: string`、`username: string`、`member_role: string`、`bot: bool`、`joined_at: string`、`union_openid: string` |
| `GroupJoinRequest` | `join_request_id: string`、`risk_tips: string`、`union_openid: string`、`member_openid: string`、`username: string`、`apply_at: string`、`apply_source: string`、`invited_by: string`、`bot: bool`、`verify_info: GroupJoinVerification` |
| `GroupJoinVerification` | `method: string`、`verify_message: string`、`review_qa_list: GroupReviewAnswer[]` |
| `GroupReviewAnswer` | `question: string`、`answer: string` |
| `GroupJoinApprovalStrategy` | `strategy_id: string`、`group_openids: string[]`、`group_ids: string[]`、`whitelist_user_count: 整数`、`is_enable: string`、`expire_at: string`、`created_at: string`、`updated_at: string`、`remark: string` |
| `GroupBlacklistMember` | `union_openid: string`、`member_openid: string`、`username: string`、`banned_at: string`、`bot: bool` |
| `GroupMuteRule` | `mode: string`、`schedule_rules: GroupMuteScheduleRule[]`、`recurring_rules: GroupMuteRecurringRule[]` |
| `GroupMuteScheduleRule` | `task_id: string`、`start_at: string`、`end_at: string`、`enabled: bool` |
| `GroupMuteRecurringRule` | `task_id: string`、`weekdays: 整数[]`、`start_time: string`、`end_time: string`、`enabled: bool` |
| `GroupMutedMember` | `member_openid: string`、`mute_expire_at: string`、`username: string`、`union_openid: string` |
| `GuildChannelItem` | `id: string`、`guild_id: string`、`name: string`、`type: 整数`、`sub_type: 整数`、`position: 整数`、`parent_id: string`、`owner_id: string`、`private_type: 整数`、`speak_permission: 整数`、`application_id: string`、`permissions: string` |
| `GuildMemberUser` | `id: string`、`username: string`、`avatar: string`、`bot: bool`、`public_flags: 整数`、`system: bool`、`union_openid: string`、`union_user_account: string` |
| `GuildMemberItem` | `user: GuildMemberUser`、`nick: string`、`roles: string[]`、`joined_at: string`、`deaf: bool`、`mute: bool`、`pending: bool` |
| `GuildRoleItem` | `id: string`、`name: string`、`color: 整数`、`hoist: 整数`、`number: 整数`、`member_limit: 整数` |
| `GuildApiPermissionItem` | `path: string`、`method: string`、`desc: string`、`auth_status: 整数` |
| `ReactionUser` | `id: string`、`username: string`、`avatar: string` |
| `ScheduleCreatorUser` | `id: string`、`username: string`、`avatar: string`、`bot: bool`、`union_openid: string`、`union_user_account: string` |
| `ScheduleCreator` | `user: ScheduleCreatorUser`、`nick: string`、`roles: string[]`、`joined_at: string` |
| `ScheduleItem` | `id: string`、`name: string`、`description: string`、`start_timestamp: string`、`end_timestamp: string`、`creator: ScheduleCreator`、`jump_channel_id: string`、`remind_type: string` |
| `ThreadDetails` | `thread_id: string`、`title: string`、`content: string`、`date_time: string` |
| `ThreadItem` | `guild_id: string`、`channel_id: string`、`author_id: string`、`thread_info: ThreadDetails` |

**模型来源补充：** [频道成员](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/model.html#member)、[用户](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/manage/user/model.html#user)、[身份组](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/role/member/role_model.html)、[消息频率设置](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/speak/setting/model.html#MessageSetting)、[精华消息](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/pins/model.html#PinsMessage)、[日程](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/schedule/model.html#schedule)、[帖子与 ThreadInfo](https://bot.q.qq.com/wiki/develop/api-v2/server-inter/channel/content/forum/model.html#ThreadInfo)。其余嵌套结构直接见各端点详情的请求/响应表与示例。
