# Heavy 的 LabAPI 部署与验证

目标为 Steam 996560 的 public-beta 分支、SCP:SL 15.0.x 和随服提供的 LabAPI 2.0。Heavy 依赖同一解决方案的 NS_site27_api，由主插件提供设置菜单、DisplayKit 和导航服务。Heavy 和 NS_site27_api 共用模块基类和配置读取代码，各自保留配置目录与缓存。请用同一提交构建并同时更新两个 DLL。先在测试服验证，避免与旧版 Heavy 同时加载。

## 自定义角色

LabAPI 2.0 提供玩家和基础角色接口。Heavy 的 [CustomRole.cs](heavy/Module/CustomRolePlus/CustomRole.cs) 移植自 ExMod Team 的 [EXILED v9.15.3](https://github.com/ExMod-Team/EXILED/blob/4b59d10a1fd5d491e9ded4866431cb72512f7b0a/EXILED/Exiled.CustomRoles/API/Features/CustomRole.cs)，该文件沿用 [CC BY-SA 3.0](heavy/Module/CustomRolePlus/LICENSE-EXILED.txt)。部署无需安装 EXILED。

本地基类提供注册、按 ID、名称、类型或玩家查询、角色分配和移除。每名玩家同时保留一个 Heavy 角色。角色未指定 Inventory 时沿用原生装备。CustomRolePlus 继续处理 Heavy 技能和 HUD。波次和友伤使用现有模块，未移植 EXILED 的自动生成系统、友伤表和 .special 命令。

## 构建

在 Windows 上使用支持 C# 11 的 Visual Studio MSBuild，安装 Git、Python 3、NuGet CLI、.NET 9 SDK 和 .NET Framework 4.8 和 4.8.1 开发包。准备与服务器版本一致的 SCPSL_Data 下的 Managed 目录、使用 [MER 2026.12.20.1](https://github.com/Michal78900/MapEditorReborn/releases/tag/2026.12.20.1)。旧版 ProjectMER 和 NuGet 中的 AudioManagerAPI 2.4.2 引用了迁移前的 Assembly-CSharp 类型，不能混用。两个项目使用相同的 MSBuild 属性。

| 属性 | 用途 |
| --- | --- |
| ScpManagedDir | 包含 Assembly-CSharp.dll、LabApi.dll、CommandSystem.Core.dll、NorthwoodLib.dll 和 Unity DLL 的目录 |
| LabApiRoot | 默认使用当前用户的 %APPDATA%\SCP Secret Laboratory\LabAPI |
| MerPath | 默认使用 LabApiRoot 下的 plugins\global\MER.dll |
| AudioManagerPath | AudioManagerAPI.dll 的路径。默认先检查 LabAPI 的 dependencies\global，再检查 plugins\global |

在仓库根目录的 Developer PowerShell 执行以下命令。示例使用独立的输出目录，防止覆盖正在运行的服务器插件。按本机安装位置调整游戏目录。

```powershell
$managed = 'C:\Program Files (x86)\Steam\steamapps\common\SCP Secret Laboratory Dedicated Server\SCPSL_Data\Managed'
$stage = Join-Path $PWD 'build\LabAPI'
New-Item -ItemType Directory -Force -Path "$stage\plugins\global" | Out-Null
$plugins = "$stage\plugins\global"
nuget restore NS_site27_api\packages.config -PackagesDirectory packages
nuget restore NS_site27_heavyThings\packages.config -PackagesDirectory packages
Invoke-WebRequest 'https://github.com/Michal78900/MapEditorReborn/releases/download/2026.12.20.1/MER.dll' -OutFile "$plugins\MER.dll"
python NS_site27_heavyThings\build_audio15.py "$managed" packages "$plugins"
$audio = "$plugins\AudioManagerAPI.dll"
msbuild NS_site27_heavyThings\NS_site27_heavy.csproj -restore -p:RestorePackagesConfig=true -p:Configuration=Release -p:Platform=AnyCPU "-p:ScpManagedDir=$managed" "-p:AudioManagerPath=$audio" "-p:LabApiRoot=$stage" "-p:RestorePackagesPath=$PWD\packages"
```

Windows 构建成功后，如果 LabApiRoot 下已有 plugins\global，构建事件会将两个项目的插件 DLL 复制进去。部署时保留服务器已有的依赖和资源，备份旧插件及配置。停服后将旧版 Heavy 移出原插件目录，再将两个插件、MER.dll 和重编的 AudioManagerAPI.dll 放进 LabAPI 的 plugins\global。保留音频库的 MIT 许可文件。将缺少的 Harmony、NAudio、NLayer、数据库等第三方依赖放在 dependencies\global。不要覆盖服务端自带的 LabApi.dll、YamlDotNet.dll 或游戏 DLL。

## 配置与资源

首次加载后，在 LabAPI 为 NS_site27_heavy 分配的配置目录中找到 ModulesConfig\端口号。旧服的模块 YAML 和音频文件需要复制到对应端口的目录。不要用旧框架的整份全局配置覆盖 LabAPI 配置。

- 音频包括 dage.wav、WindupStart.wav、WindupLoop.wav、WindDown.wav、ShootingL.wav、ShootingH.wav 和 End.wav。
- MER 模型包括 testHeli、testAirDropSpawn、parachute、Turret、test-armor、chixiao、chixiao-child、ZhuXian 和 nuke-panel。
- 修改模块 YAML 后用 site27_reload_heavy 清理缓存。修改模块启用状态后需重启插件。

## 测试服检查

1. 启动后检查日志中的 Heavy registered 4 roles and 7 items，并确认没有模块注册失败或 Harmony 报错。
2. 使用具有 ServerConfigs 权限的远程管理账户执行 s27_give role 37198 42。将 42 换成测试玩家 ID，检查角色、技能菜单和 HUD。换角色后确认技能消失。
3. 对存活的测试玩家执行 s27_give item 411 42。丢弃后由第二名玩家拾取，确认技能随物品转移，普通硬币不触发该技能。
4. 在有等待复活玩家的回合中分别执行 s27_forcewave test 和 s27_forcewave air-test。检查动画、角色分配和重力恢复。
5. 检查决斗双方能互相造成伤害，旁观玩家不受影响。检查炮塔弹药与血量显示。当前炮塔标签统一显示绿色，弹药耗尽时显示黄色。
6. 启用 NS_site27_api 的 Scp049ControlModule 后执行 `s27_give role 37193221 42`。再用角色名执行 `s27_give role b049 42`，确认没有重复绑定技能。确认 b049 能用鼠标右键召唤僵尸、中键指挥僵尸，或在客户端控制台执行 `.049spawn` 和 `.049command`。按键以主插件配置为准。Heavy 已移除 BotZombie 命令。换角色后检查僵尸回收。
7. 第二回合和插件重载后重复测试，确认没有重复按键响应、残留假人或重复波次。

在仓库根目录运行 python NS_site27_heavyThings/verify_labapi.py 可离线检查编译清单、旧依赖、共享包版本及事件配对。此检查不编译 C#，也不加载游戏 DLL。
