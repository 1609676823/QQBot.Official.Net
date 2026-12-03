#Requires -Version 7.0
# 在无凭据副本完成 Release 构建后运行。验证两个无参 Main 默认只监听，开启测试区后依次查询；不使用真实凭据或资源。
[CmdletBinding()]
param([ValidateSet('All', 'EventDemo', 'ObservableDemo')][string]$Demo = 'All')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sdk = Join-Path $root 'QQBot.Official.Net/bin/Release/net10.0/QQBot.Official.Net.dll'
if (-not (Test-Path -LiteralPath $sdk -PathType Leaf)) { throw '请先在无凭据副本构建 Release 解决方案。' }

function Replace-Once([string]$text, [string]$from, [string]$to) {
    if ([regex]::Matches($text, [regex]::Escape($from)).Count -ne 1) {
        throw '示例入口已变化；请复核测试注入点，不执行未确认的代码。'
    }
    return $text.Replace($from, $to)
}

$entries = @{}
foreach ($name in 'EventDemo','ObservableDemo') {
    $entry = Get-Content -LiteralPath (Join-Path $root "samples/$name/Program.cs") -Raw -Encoding utf8
    # 对入口源码核对注册位置；模拟网关再验证这些回调实际被调用且各输出一次。
    $eventEntry = $name -eq 'EventDemo'
    $groupAt = if ($eventEntry) { 'client.Events.GroupAtMessageReceived +=' } else { 'client.MessageReceived.OfType<GroupAtMessageEventArgs>().Subscribe(' }
    $sent = if ($eventEntry) { 'client.Events.RawMessageSent +=' } else { 'client.RawMessageSent.Subscribe(' }
    $after = $entry.IndexOf($groupAt, [StringComparison]::Ordinal)
    $before = $entry.IndexOf($sent, [StringComparison]::Ordinal)
    if ($after -lt 0 -or $before -le $after -or $entry.IndexOf('await client.StartBot(', [StringComparison]::Ordinal) -le $before) {
        throw "$name 须在群 @ 之后、发送监听与托管启动之前注册业务事件。"
    }
    foreach ($kind in 'GroupMessage','FriendAdd','FriendDel','C2CMsgReceive','C2CMsgReject','GroupAddRobot','GroupDelRobot',
        'GroupMsgReceive','GroupMsgReject','GroupMemberAdd','GroupMemberRemove','GroupJoinRequest','GuildCreate','GuildUpdate',
        'GuildDelete','ChannelCreate','ChannelUpdate','ChannelDelete') {
        $registration = if ($eventEntry) { "client.Events.${kind}Received +=" } else { "client.MessageReceived.OfType<${kind}EventArgs>().Subscribe(" }
        $position = $entry.IndexOf($registration, [StringComparison]::Ordinal)
        if ($position -le $after -or $position -ge $before -or $entry.LastIndexOf($registration, [StringComparison]::Ordinal) -ne $position) {
            throw "$name 的 $kind 应按计划顺序只注册一次。"
        }
        $after = $position
    }
    foreach ($field in 'appId','clientSecret') {
        $decl = [regex]::Matches($entry, "(?m)^[ \t]*string\s+$field\s*=.*$")
        if ($decl.Count -ne 1 -or $decl[0].Value -cnotmatch "^\s*string\s+$field\s*=\s*\x22xxx\x22\s*;\s*$") {
            throw '只能在两个示例凭据均为 xxx 的脱敏副本运行；未复制示例或执行构建。'
        }
        $value = if ($field -eq 'appId') { 'global::HeartbeatDemoScenario.AppId' } else { 'QQBot.Official.Net.Tests.GatewayFixture.Secret' }
        $entry = $entry.Replace($decl[0].Value, "        string $field = $value;")
    }
    # 仅在内存验收副本给资源占位符填入合成 ID；保留示例里的查询调用和错误处理。
    $ids = @{
        user_openid = '105'
        panel_id = '109'
        group_openid = '110'
        member_openid = '113'
        guild_id = '119'
        channel_id = '118'
        user_id = '123'
        role_id = '124'
        message_id = '130'
        id = '203'
        schedule_id = '133'
        thread_id = '135'
    }
    # 只替换命名实参，避免 id 意外匹配 group_openid、panel_id 等字段的一部分。
    foreach ($resource in $ids.Keys) {
        $fixtureValue = if ($resource -eq 'user_openid') { 'global::HeartbeatDemoScenario.UserOpenId' } else { '"' + $ids[$resource] + '"' }
        $namePattern = '(?<!\w)' + [regex]::Escape($resource) + '\s*:'
        $argument = $namePattern + ' ""(?=[,)])'
        $count = [regex]::Matches($entry, $namePattern).Count
        if ($count -eq 0 -or [regex]::Matches($entry, $argument).Count -ne $count) {
            throw "资源参数 $resource 须全部为空的命名占位符；不复制本机资源标识。"
        }
        $entry = [regex]::Replace($entry, $argument, ($resource + ': ' + $fixtureValue))
    }
    $entry = Replace-Once $entry 'private static async Task<int> Main()' 'internal static async Task<int> Main()'
    # 只给实际编译的构造行增加本地传输；行尾的原参数（包括 true / false）和注释不变。
    $prefix = 'await using var client = new BotClient(appId, clientSecret'
    $ctor = [regex]::Matches($entry, '(?m)^(?<indent>[ \t]*)' + [regex]::Escape($prefix) + '(?<tail>(?:, useShardedEndpoint: (?:true|false))?\);[^\r\n]*)$')
    if ($ctor.Count -ne 1) { throw '示例应只有一个活动构造行。' }
    $injected = @(
        'var fake = global::HeartbeatDemoScenario.CreateTransport();'
        'using var http = global::HeartbeatDemoScenario.CreateHttpClient(fake);'
        ($prefix + ', http, fake.Connect' + $ctor[0].Groups['tail'].Value)
        'global::HeartbeatDemoScenario.Prepare(client, fake, personalIntents.Aggregate(0u, (mask, item) => mask | (item.BaseValue << item.BitIndex)));'
    ) | ForEach-Object { $ctor[0].Groups['indent'].Value + $_ }
    $entry = Replace-Once $entry $ctor[0].Value ($injected -join "`n")
    # 仅通知模拟网关可投递后续报文；示例仍等待同一个 Completion。
    $entry = Replace-Once $entry 'await client.Completion;' 'global::HeartbeatDemoScenario.AtCompletion(); await client.Completion;'
    # 报告示例自己创建的等待句柄；仍调用同一个、无超时的 WaitOne，不模拟系统 Ctrl+C。
    $entries[$name] = Replace-Once $entry 'exit.WaitOne();' 'global::HeartbeatDemoScenario.AtExitPrompt(exit); exit.WaitOne();'
    # 默认入口保留原开关；另编译一份只改开关值的入口，复用同一组内存传输和查询断言。
    $enabled = Replace-Once $entries[$name] 'bool exectest = false;' 'bool exectest = true;'
    $entries["${name}QueriesEnabled"] = Replace-Once $enabled "namespace $name;" "namespace ${name}QueriesEnabled;"
}

$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$work = Join-Path $temp ("qqbot-heartbeat-demos-" + [guid]::NewGuid().ToString('N'))
[void](New-Item -Path $work -ItemType Directory -ErrorAction Stop)
try {
    foreach ($name in $entries.Keys) {
        [IO.File]::WriteAllText((Join-Path $work "$name.cs"), ($entries[$name] -replace "`r`n","`n"), [Text.UTF8Encoding]::new($false))
    }
    Copy-Item -LiteralPath $sdk -Destination $work
    Copy-Item -LiteralPath (Join-Path $root 'QQBot.Official.Net.Tests/GatewayFixture.cs') -Destination $work
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'fixtures/HeartbeatDemoScenario.cs') -Destination $work
    $project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>
    <StartupObject>HeartbeatDemoScenario</StartupObject><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup><Reference Include="QQBot.Official.Net"><HintPath>QQBot.Official.Net.dll</HintPath></Reference></ItemGroup>
</Project>
"@
    $utf8 = [Text.UTF8Encoding]::new($false)
    [IO.File]::WriteAllText((Join-Path $work 'Smoke.csproj'), ($project -replace "`r`n","`n") + "`n", $utf8)
    # 完全离线：不还原 SDK，也不查询包源；仅引用上述已验收的 Release DLL。
    [IO.File]::WriteAllText((Join-Path $work 'NuGet.Config'), "<configuration><packageSources><clear /></packageSources></configuration>`n", $utf8)
    dotnet build (Join-Path $work 'Smoke.csproj') -c Release --nologo --configfile (Join-Path $work 'NuGet.Config')
    if ($LASTEXITCODE) { throw "示例离线验收工程构建失败（exit $LASTEXITCODE）。" }
    dotnet (Join-Path $work 'bin/Release/net10.0/Smoke.dll') $Demo
    if ($LASTEXITCODE) { throw "真实示例输出未通过核对（exit $LASTEXITCODE）。" }
} finally {
    # 只清理本次由 New-Item 唯一创建的外部目录。
    $actual = (Resolve-Path -LiteralPath $work).Path
    if ([IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetDirectoryName($actual)) -ne [IO.Path]::TrimEndingDirectorySeparator($temp) -or
        [IO.Path]::GetFileName($actual) -notmatch '^qqbot-heartbeat-demos-[a-f0-9]{32}$') {
        throw '临时目录路径未通过范围检查，跳过清理。'
    }
    Remove-Item -LiteralPath $actual -Recurse -Force
}
