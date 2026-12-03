# 兼容性与本地验证

消费 SDK 时，按你的应用选择目标框架；不必安装下表中的全部运行时。要在 Windows 上复现整个仓库的构建和测试，才需要准备完整环境。

| 工程 | 可运行目标（TFM） | 仅类库目标（TFM） |
| --- | --- | --- |
| SDK | `net10.0;net9.0;net8.0;net7.0;net6.0;net5.0;net481;net48;net472;net471;net47;net462` | `netstandard2.1;netstandard2.0` |
| 两个控制台示例和测试工程 | 与 SDK 的 12 个可运行目标相同 | 无 |

.NET Standard 是类库规范，不能单独启动示例或测试宿主。保留较旧的目标是为了兼容已有应用，不代表相应运行时仍受微软支持。

## 在 Windows 上验证源码

1. 安装 PowerShell 7、支持 `.slnx` 和 .NET 10 目标的 .NET SDK、.NET 5 至 10 各主版本的运行时，以及 .NET Framework 4.8.1。首次还原需要可访问的 NuGet 包源或已备齐的本地缓存。
2. 使用干净的源码副本；两个示例的 `appId` 和 `clientSecret` 均应为 `"xxx"`。不要复制联调目录中的 `bin/`、`obj/`、日志或带真实凭据的文件。
3. 在仓库根目录依次执行：

   ```powershell
   pwsh -NoProfile -File eng/Verify-TargetFrameworks.ps1
   pwsh -NoProfile -File eng/Verify-HeartbeatDemos.ps1
   ```

第一个脚本会核对上表、构建整个 Release 解决方案、检查 14 份 SDK XML 文档，并按目标分别运行 12 组 xUnit 测试。Windows 上各 .NET Framework 4.x 目标共用就地更新的 CLR，并非在六台历史环境上分别运行。第二个脚本用模拟网关验证两个示例入口，不需要 QQ 凭据。这些检查不代表已验证机器人的生产权限。

接入 SDK 请从[快速开始](../README.md)或[使用手册](usage.md)开始。
