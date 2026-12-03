#Requires -Version 7.0
# 在 Windows 的无凭据副本内运行：pwsh -File eng/Verify-TargetFrameworks.ps1
[CmdletBinding()]
param([string]$ResultsDirectory = (Join-Path ([IO.Path]::GetTempPath()) ("qqbot-trx-" + [guid]::NewGuid().ToString('N'))))

$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw '多目标验收必须在 Windows 上运行，包括 .NET Framework 测试宿主。' }
$results = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ResultsDirectory)
$previousRollForward = $env:DOTNET_ROLL_FORWARD
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    $sdk = 'QQBot.Official.Net'
    $tests = "$sdk.Tests"
    $samples = @('EventDemo', 'ObservableDemo')
    $roles = @($sdk, $tests) + $samples
    [xml]$solution = Get-Content -LiteralPath "$sdk.slnx" -Raw
    $projectPaths = @($solution.SelectNodes('//Project/@Path') | ForEach-Object { $_.Value.Replace('\', '/') })
    $projects = [ordered]@{}
    foreach ($name in $roles) {
        $isSample = $name -in $samples
        $dir = if ($isSample) { "samples/$name" } else { $name }
        if ($isSample) {
            $entryPath = "$dir/Program.cs"
            foreach ($field in 'appId','clientSecret') {
                # 每个字段必须只有一个声明且为公开占位符 xxx；不打印匹配行，也不运行示例入口。
                $declarations = @(Select-String -LiteralPath $entryPath -Pattern "^\s*string\s+$field\s*=")
                if ($declarations.Count -ne 1 -or $declarations[0].Line -cnotmatch "^\s*string\s+$field\s*=\s*\x22xxx\x22\s*;\s*$") {
                    throw '请在两个示例凭据均为 xxx 的干净副本运行。'
                }
            }
        }
        $projects[$name] = "$dir/$name.csproj"
        if ($projects[$name] -notin $projectPaths) { throw "解决方案缺少工程：$name" }
    }

    # 工程自行声明矩阵，验收独立读取公开兼容表；不以当前工程恰好声明了几个作为通过标准。
    $spec = Get-Content -LiteralPath 'docs/compatibility.md' -Raw
    $matrix = [regex]::Match($spec, '(?m)^\s*\|\s*SDK\s*\|\s*\x60([^\x60]+)\x60\s*\|\s*\x60([^\x60]+)\x60\s*\|')
    if (-not $matrix.Success) { throw '无法从 docs/compatibility.md 读取 SDK 目标框架表。' }
    $runnable = $matrix.Groups[1].Value.Split(';')
    $libraryOnly = $matrix.Groups[2].Value.Split(';')
    $all = $runnable + $libraryOnly
    if ($runnable.Count -ne 12 -or $all.Count -ne 14 -or @($all | Sort-Object -Unique).Count -ne 14) {
        throw '需求矩阵应为 12 个可运行目标、2 个类库专用目标且不重复。'
    }
    # .NET Framework 4.x 原位升级：至少需要能运行最高目标 net481 的本机 CLR。
    $frameworkRelease = Get-ItemPropertyValue -LiteralPath 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -Name Release
    if ($frameworkRelease -lt 533320) { throw '请先安装 .NET Framework 4.8.1 运行时。' }
    $runtimes = dotnet --list-runtimes
    if ($LASTEXITCODE) { throw '无法枚举已安装运行时。' }
    foreach ($tfm in $runnable -match '^net\d+\.') {
        $version = [regex]::Escape($tfm.Substring(3))
        if (-not ($runtimes -match "^Microsoft\.NETCore\.App $version\.")) { throw "缺少 $tfm 对应的 .NET 运行时。" }
    }
    $env:DOTNET_ROLL_FORWARD = 'LatestPatch'
    function Assert-Matrix($Name, [string[]]$Expected) {
        [xml]$project = Get-Content -LiteralPath $projects[$Name] -Raw
        $declarations = @($project.SelectNodes('/Project/PropertyGroup/TargetFrameworks'))
        if ($declarations.Count -ne 1 -or $project.SelectSingleNode('/Project/PropertyGroup/TargetFramework')) { throw "$Name 未按约定声明 TargetFrameworks。" }
        $declared = $declarations[0].InnerText.Split(';')
        if ((($declared | Sort-Object) -join ';') -cne (($Expected | Sort-Object) -join ';')) { throw "$Name 声明与需求不符：$declared" }
    }
    Assert-Matrix $sdk $all
    foreach ($name in $roles[1..3]) { Assert-Matrix $name $runnable }

    if ([IO.Directory]::Exists($results) -and @(Get-ChildItem -LiteralPath $results -Force).Count) { throw "请提供空的结果目录：$results" }
    [void][IO.Directory]::CreateDirectory($results)
    dotnet build "$sdk.slnx" -c Release --no-incremental --nologo
    if ($LASTEXITCODE) { throw "全解决方案构建失败（exit $LASTEXITCODE）。" }
    foreach ($name in $roles) {
        $targets = if ($name -eq $sdk) { $all } else { $runnable }
        $dir = Split-Path -Parent $projects[$name]
        foreach ($tfm in $targets) {
            $ext = if ($name -in $samples -and $tfm -match '^net4') { 'exe' } else { 'dll' }
            if (-not (Test-Path -LiteralPath "$dir/bin/Release/$tfm/$name.$ext" -PathType Leaf)) { throw "缺少编译产物：$name / $tfm" }
            if ($name -eq $sdk) {
                $docPath = "$dir/bin/Release/$tfm/$name.xml"
                [xml]$apiDoc = Get-Content -LiteralPath $docPath -Raw -Encoding utf8
                if ($apiDoc.doc.assembly.name -cne $sdk -or -not $apiDoc.SelectSingleNode('/doc/members/member/summary')) {
                    throw "SDK XML 文档缺少程序集名称或成员摘要：$tfm"
                }
            }
        }
        Write-Host "$name 已编译 $($targets.Count) 个目标。"
        if ($name -eq $sdk) { Write-Host "SDK 的 $($targets.Count) 份 XML 文档均已生成并解析。" }
    }

    $referenceCases = $null
    foreach ($tfm in $runnable) {
        dotnet test $projects[$tests] -c Release --no-build -f $tfm --nologo --results-directory $results --logger "trx;LogFileName=$tfm.trx"
        if ($LASTEXITCODE) { throw "$tfm 测试失败（exit $LASTEXITCODE）。" }
        [xml]$trx = Get-Content -LiteralPath (Join-Path $results "$tfm.trx") -Raw
        $rows = @($trx.TestRun.Results.UnitTestResult)
        $counters = $trx.TestRun.ResultSummary.Counters
        if (-not $counters -or [int]$counters.total -lt 1 -or [int]$counters.passed -ne [int]$counters.total -or
            $rows.Count -ne [int]$counters.total -or @($rows | Where-Object outcome -ne 'Passed').Count) {
            throw "$tfm 的 TRX 包含未通过、跳过或未执行的用例。"
        }
        $cases = ($rows.testName | Sort-Object -CaseSensitive) -join [char]0
        if ($null -ne $referenceCases -and $referenceCases -cne $cases) { throw "$tfm 的测试用例集合与其他目标不一致。" }
        $referenceCases = $cases
        Write-Host "$tfm : 通过 $($counters.passed)/$($counters.total)"
    }
    Write-Host "12 个目标均已执行相同测试。TRX：$results"
    Write-Host '.NET Framework 4.x 目标使用本机原位更新的 CLR，不代表在 6 个独立历史运行时上测试。'
} finally {
    $env:DOTNET_ROLL_FORWARD = $previousRollForward
    Pop-Location
}
