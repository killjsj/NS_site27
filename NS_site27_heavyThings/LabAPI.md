# Heavy 的 LabAPI 部署与验证

目标版本为 Northwood.LabAPI 1.1.7。Heavy 依赖同一解决方案的 NS_site27_api，由主插件提供设置菜单、DisplayKit 和导航服务。Heavy 和 NS_site27_api 共用模块基类和配置读取代码，各自保留配置目录与缓存。请用同一提交构建并同时更新两个 DLL。先在测试服验证，避免与旧版 Heavy 同时加载。

## 构建

在 Windows 上使用支持 C# 11 的 Visual Studio MSBuild，安装 .NET Framework 4.8 和 4.8.1 开发包。准备与服务器版本一致的 SCPSL_Data 下的 Managed 目录、AudioManagerAPI.dll 及 ProjectMER。两个项目使用相同的 MSBuild 属性。

| 属性 | 用途 |
| --- | --- |
| ScpManagedDir | 包含 Assembly-CSharp.dll、LabApi.dll、CommandSystem.Core.dll、NorthwoodLib.dll 和 Unity DLL 的目录 |
| LabApiRoot | 默认使用当前用户的 %APPDATA%\SCP Secret Laboratory\LabAPI |
| AudioManagerPath | AudioManagerAPI.dll 的路径。默认先检查 LabAPI 的 dependencies\global，再检查 plugins\global |

在仓库根目录的 Developer PowerShell 执行以下命令。示例使用独立的输出目录，防止覆盖正在运行的服务器插件。按本机安装位置调整游戏和音频依赖路径。

```powershell
$managed = 'C:\Program Files (x86)\Steam\steamapps\common\SCP Secret Laboratory Dedicated Server\SCPSL_Data\Managed'
$audio = "$env:APPDATA\SCP Secret Laboratory\LabAPI\dependencies\global\AudioManagerAPI.dll"
$stage = Join-Path $PWD 'build\LabAPI'
New-Item -ItemType Directory -Force -Path "$stage\plugins\global" | Out-Null
msbuild NS_site27_heavyThings\NS_site27_heavy.csproj -restore -p:RestorePackagesConfig=true -p:Configuration=Release -p:Platform=AnyCPU "-p:ScpManagedDir=$managed" "-p:AudioManagerPath=$audio" "-p:LabApiRoot=$stage" "-p:RestorePackagesPath=$PWD\packages"
```

Windows 构建成功后，如果 LabApiRoot 下已有 plugins\global，构建事件会将两个项目的插件 DLL 复制进去。部署时保留服务器已有的依赖和资源，备份旧插件及配置。停服后将旧版 Heavy 移出原插件目录，再将构建的两个插件放进 LabAPI 的 plugins\global。

## 配置与资源

首次加载后，在 LabAPI 为 NS_site27_heavy 分配的配置目录中找到 ModulesConfig\端口号。旧服的模块 YAML 和音频文件需要复制到对应端口的目录。不要用旧框架的整份全局配置覆盖 LabAPI 配置。

- 音频包括 dage.wav、WindupStart.wav、WindupLoop.wav、WindDown.wav、ShootingL.wav、ShootingH.wav 和 End.wav。
- ProjectMER 模型包括 testHeli、testAirDropSpawn、parachute、Turret、test-armor、chixiao、chixiao-child、ZhuXian 和 nuke-panel。
- 修改模块 YAML 后用 site27_reload_heavy 清理缓存。修改模块启用状态后需重启插件。

## 测试服检查

1. 启动后检查日志中的 Heavy registered 4 roles and 7 items，并确认没有模块注册失败或 Harmony 报错。
2. 使用具有 ServerConfigs 权限的远程管理账户执行 s27_give role 37198 42。将 42 换成测试玩家 ID，检查角色、技能菜单和 HUD。换角色后确认技能消失。
3. 对存活的测试玩家执行 s27_give item 411 42。丢弃后由第二名玩家拾取，确认技能随物品转移，普通硬币不触发该技能。
4. 在有等待复活玩家的回合中分别执行 s27_forcewave test 和 s27_forcewave air-test。检查动画、角色分配和重力恢复。
5. 检查决斗双方能互相造成伤害，旁观玩家不受影响。检查炮塔弹药与血量显示。当前炮塔标签统一显示绿色，弹药耗尽时显示黄色。
6. 启用 NS_site27_api 的 Scp049ControlModule 后执行 `s27_give role 37193221 42`。确认 b049 能用鼠标右键召唤僵尸、中键指挥僵尸，或在客户端控制台执行 `.049spawn` 和 `.049command`。按键以主插件配置为准。Heavy 已移除 BotZombie 命令。换角色后检查僵尸回收。
7. 第二回合和插件重载后重复测试，确认没有重复按键响应、残留假人或重复波次。

在仓库根目录运行 python NS_site27_heavyThings/verify_labapi.py 可离线检查编译清单、旧依赖、共享包版本及事件配对。此检查不编译 C#，也不加载游戏 DLL。
