# 破阵协议

《破阵协议》是一款用 Unity 开发的第一人称 PvE 英雄射击游戏，目标平台为 Windows x64。玩家从四名英雄中选一名出战，在 `54×45m` 的工业场地里使用五把枪械、角色技能、终极技能与手雷作战。当前可玩内容有二十关战役、首领连战、无尽生存、训练靶场，以及双人局域网五波合作。

工程路径为 `G:\AI work\GAME\BreachProtocolUnity`。同仓库外层的 Godot《大航海时代2》工程与这款作品无关，本轮开发只改 Unity 工程。

12 月 22 日之后的迭代记录都写在 `docs/` 下。本文单列 4.0.1 最新验收结果，保留 4.0.0 正式发行历史，以及 P0 完整验收基线。未在本轮重跑的检查不会写成新结果，改动过程见文末专项记录。

## 4.0.1 正式发行验收

2026-12-27 的正式包版本为 `4.0.1`，Windows x64 分发压缩包为 `Dist\BreachProtocol_v4.0.1_Windows_x64.zip`，SHA256 为 `bef66fd0331a03029f6f2884bdebb5017c46829c413e702b586c005dedb1b3f9`。包内有 153 个受校验文件和一份校验清单，已排除 Burst 调试目录。发布元数据在 `Dist\BreachProtocol_v4.0.1_Windows_x64.release.json`。

本版修好了自动验收的偶发超时。机器人原先每帧推进四次固定步长，游戏更新又按真实帧时间推进一次，并行跑压力测试时两边进度逐渐错开，最后耗尽弹药卡在步数上限。现在自动验收只走一套固定步长，并固定显示帧时间；正式游玩路径没有改动，诊断逻辑也不会进入正式包。

GitHub 仓库保存 Unity 源码、导入资源、美术源文件、工具和文档。本机的 Unity 缓存、备份、构建目录和测试证据不进入 Git；可运行包与校验文件放在项目的 Releases 页面。

| 检查项 | 最新实测结果 | 证据位置 |
| --- | --- | --- |
| 离线核心规则 | 43/43 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 110/110 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 142 条中 140 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml` |
| 第 20 关专项压力 | 450/450 通过，失败 0；步数 P99 为 2577，最大 2644 | `TestResults/Stage20StressDeterministic_20261227/summary.txt`、`statistics.txt` |
| 同种子并行复验 | 8/8 个并行实例报告完全一致 | `TestResults/Stage20FixVerify_20261227/determinism_summary.txt` |
| 构建版二十关自动试玩 | 通过，355 次击杀、4 次首领击杀、414 次拾取、42 次悬赏奖励，五把武器均开火，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |
| 多随机种子 | 8/8 通过，每个种子完成 40 步 AI 浸泡与二十关通关 | `TestResults/SeedSoak/summary.txt` |
| 界面自动巡检 | 68 张 1920×1080 截图通过；R-7 透明镜片、分类音量页和失败后调整入口已目检 | `TestResults/UiShots/ui_capture_report.txt` |
| 双进程局域网 | 主机与客户端均通过，完成连接、拾取、切枪、开火、技能、手雷、结算与重开 | `TestResults/LanSmoke/` |
| 正式包构建与隔离 | `BuildReport` 为 `Succeeded`，错误 0，诊断宏关闭，四个诊断 Runner 和启动参数均不在 DLL 中 | `TestResults/UnityLogs/build-release.log`、`Builds/WindowsRelease/` |
| 正式包解压与启动 | 153 条文件校验全部匹配；正常启动记录版本 4.0.1；诊断参数不会触发自动试玩；两次关窗退出码均为 0 | `TestResults/ReleaseVerify_v4.0.1_final/` |

超时现场的原始报告、复现步骤、修复依据和全部验证数字见 `docs/正式发行验收报告_v4.0.1.md`。自动试玩和种子浸泡机器人启用了无敌，不能代替真人不无敌通关。低配硬件、实体双机、实体手柄和真人听感仍是未验证项。本轮没有重跑性能采样，4.0.0 的本机高配数据只作历史记录。

## 4.0.0 正式发行验收

2026-12-26 的正式包版本为 `4.0.0`，Windows x64 分发压缩包为 `Dist\BreachProtocol_v4.0.0_Windows_x64.zip`，SHA256 为 `620617ac9f76fdfcceadb18a81e53daa5d8065e97d77baa38fe5a628a79157e0`。包内有 153 个受校验文件和一份校验清单，已排除 Burst 调试目录。发布元数据在 `Dist\BreachProtocol_v4.0.0_Windows_x64.release.json`。

| 检查项 | 最新实测结果 | 证据位置 |
| --- | --- | --- |
| 离线核心规则 | 43/43 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 108/108 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 137 条中 135 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml`，跳过项仍是 Input System 自带的两条 Windows 鼠标集成用例 |
| 构建版二十关自动试玩 | 通过，347 次击杀、4 次首领击杀、406 次拾取、42 次悬赏奖励，五把武器均开火，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |
| 多随机种子 | 8/8 通过，每个种子完成 40 步 AI 浸泡与二十关通关 | `TestResults/SeedSoak/summary.txt` |
| 界面自动巡检 | 64 张 1920×1080 截图通过，战役胜利、失败文案已目检 | `TestResults/UiShots/ui_capture_report.txt` |
| 双进程局域网 | 主机与客户端均通过，完成连接、拾取、切枪、开火、技能、手雷、结算与重开 | `TestResults/LanSmoke/` |
| 性能采样 | 三轮平均 347.38 至 354.56 FPS，P99 3.406 至 3.548 ms，平均 GC 分配 0 | `TestResults/PerfReleaseQA/summary.txt` |
| 正式包构建与隔离 | `BuildReport` 为 `Succeeded`，错误 0，诊断宏关闭，四个诊断 Runner 和启动参数均不在 DLL 中 | `TestResults/UnityLogs/build-release.log`、`Builds/WindowsRelease/` |
| 正式包解压与启动 | 153 条文件校验全部匹配，正常启动并记录版本 4.0.0，诊断参数不会触发自动试玩，关窗退出码 0 | `TestResults/ReleaseVerify_v4.0.0/` |

完整问题清单、排期建议、推进状态和遗留风险见 `docs/正式发行验收报告_v4.0.0.md`。本次交付是解压即用的便携 zip，没有系统安装器或代码签名；真人不无敌通关、实体双机、低配硬件和实体输入设备仍属于未验证项。

## P0 验收基线

下表数字来自 2026-12-26 P0 阶段在最终构建上的实测与报告核对。原始 XML、报告、日志和截图保留在 `TestResults/` 中。

| 检查项 | 实测结果 | 证据位置 |
| --- | --- | --- |
| 离线核心规则 | 33/33 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| 默认配置资产 | `Assets/BreachProtocolData` 下 78 个 `.asset`，含 5 把武器、7 类敌人、12 个技能、4 名英雄、49 个波次资产（5 个训练波次、44 个战役波次）和 1 份二十关战役，另有 `Assets/Resources/GameConfig.asset` | `Assets/BreachProtocolData/`、`Assets/Resources/GameConfig.asset` |
| 美术与模型资源 | `Art` 下 94 张 PNG，`UI` 下 63 张 PNG，`Models` 下 21 个 FBX，`Audio` 下 16 个 WAV | `Assets/Resources/` 对应子目录 |
| Unity EditMode | 82/82 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 101 条中 99 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml`，跳过的是 Input System 包自带的两条 Windows 真实鼠标用例 |
| 三类 Windows x64 构建 | 验收包、性能采样包、正式发行包均构建成功，78 个数据 `.asset` 在三次构建前后 SHA256 零变化 | `Builds/Windows`、`Builds/Perf`、`Builds/WindowsRelease` |
| 正式包诊断隔离 | 正式包 DLL 中搜不到 4 个诊断 Runner 类型名与 `bpPerfTest`、`bpSmokeTest` 等启动参数；带诊断参数启动正式包不会进入自动试玩或性能采样 | `Builds/WindowsRelease/BreachProtocol_Data/Managed/BreachProtocol.Runtime.dll` |
| 界面自动巡检 | 通过，59 张 1920×1080 截图 | `TestResults/UiShots/ui_capture_report.txt` |
| 构建版二十关自动试玩 | 通过，345 次击杀、4 次首领击杀、5 把武器均实际开火（`WEAPONS_FIRED=1,2,3,4,5`），397 次拾取、42 次悬赏奖励，机器人开无敌 | `TestResults/BuildSmoke/smoke-report.txt` |
| 多随机种子测试 | 8/8 通过，每个种子完成 40 步 AI 浸泡与二十关通关，5 把武器均开火，开无敌 | `TestResults/SeedSoak/summary.txt`，种子为 11、29、47、83、131、257、521、1021 |
| 双进程局域网冒烟 | 主机与客户端均通过，完成连接、拾取、切枪、开火、技能、手雷、结算与重开，协议版本 8 | `TestResults/LanSmoke/host-report.txt`、`client-report.txt` |

P0 为调表保护新增了 EditMode 用例，为近战精英词缀字段保留和无尽满层卡过滤新增了离线测试与 EditMode 测试。站桩承伤用例后来固定了每名角色的随机源，最新全量 PlayMode 已稳定通过。

### P2-0 阶段结果

P2-0 统一了三档弹药的战役进度与纪录资格，补上重武器初始第 3 槽的规则和版本 3 存档字段，并在结算页明确区分正式通关与辅助通关。本轮重跑结果如下。

| 检查项 | 实测结果 | 证据位置 |
| --- | --- | --- |
| Unity 项目静态检查 | 0 错误，0 警告，检查 898 个文件 | `check_unity_project.py` 本轮输出 |
| 离线核心规则 | 37/37 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 93/93 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 110 条中 108 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml` |
| Windows x64 验收包 | 构建成功 | `Builds/Windows/BreachProtocol.exe` |
| 构建版二十关自动试玩 | 通过，345 次击杀、4 次首领击杀、388 次拾取，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |

两条跳过项仍是 Input System 自带的 Windows 真实鼠标集成测试，原因为 `Unstable due to 1252825`。本轮没有重跑三类构建、UI 截图巡检、多随机种子、性能采样和双进程局域网冒烟，这些项目仍以上表和对应专项记录为基线。

### P2-1 阶段结果

P2-1 接入了重武器研发、初始第 3 槽设置和战役部署。S-12、V-4、AWM 各自只有一次研发费用，研发完成不会自动替换当前选择；之后可在终端免费设为初始重武器或取消。单人战役里，选中的重武器直接进入物理第 3 槽并解锁，其他重武器仍按固定身份生成拾取物。武器统计和联机协议继续使用固定武器下标，只有单人战役输入和 HUD 显示按物理槽位换算。无尽、首领连战、训练靶场和局域网不使用这套初始槽映射。

| 检查项 | 实测结果 | 证据位置 |
| --- | --- | --- |
| Unity 项目静态检查 | 0 错误，0 警告，检查 900 个文件 | `check_unity_project.py` 本轮输出 |
| 离线核心规则 | 38/38 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 95/95 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 114 条中 112 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml` |
| Windows x64 验收包 | 构建成功 | `Builds/Windows/BreachProtocol.exe` |
| 构建版二十关自动试玩 | 通过，345 次击杀、4 次首领击杀、393 次拾取、5 把武器均实际开火，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |

新增的 4 条重武器 PlayMode 用例全部通过，覆盖 V-4 与 AWM 初始第 3 槽、固定下标到物理槽位的换算、已携带重武器不重复生成拾取物、无尽模式隔离，以及终端研发、扣费、设置初始槽和主菜单同步显示。两条跳过项仍是 Input System 自带的 Windows 真实鼠标集成测试。本轮没有重跑三类构建、UI 截图巡检、多随机种子、性能采样和双进程局域网冒烟。

### P2-2 阶段结果

P2-2 把无尽强化池扩到 24 张，补了 4 张重武器专属卡、距离与目标增伤卡、生存恢复卡和终极/手雷卡。所有武器增伤进入同一个加法池，重武器射速与全局射速同池相加。补给强化三项都开放到 5 级；第 12 关起敌血倍率按目标曲线收敛。天穹执政官与星蚀典狱长会在玩家连续暴露于高台时锁定落点，玩家可以离开范围或通过现有打断手段取消蓄力。

| 检查项 | 实测结果 | 证据位置 |
| --- | --- | --- |
| Unity 项目静态检查 | 0 错误，0 警告，检查 906 个文件 | `check_unity_project.py` 本轮输出 |
| 离线核心规则 | 43/43 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 97/97 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 117 条中 115 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml` |
| Windows x64 验收包 | 构建成功 | `Builds/Windows/BreachProtocol.exe` |
| 构建版二十关自动试玩 | 通过，347 次击杀、4 次首领击杀、395 次拾取、5 把武器均实际开火，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |

新增的 3 条 PlayMode 用例全部通过，覆盖重武器弹匣扩容与换弹、破片手榴弹倍率、终极持续时间、清波临时护盾、脱战自愈、击杀回血，以及高台点名的锁定、躲避、打断、落点伤害和首领死亡清理。两条跳过项仍是 Input System 自带的 Windows 真实鼠标集成测试。既有第 16 关站桩承伤用例仍受未固定种子的 AI 随机影响，迭代中出现过失败，单独运行和最终完整回归均通过。

### P3-0 阶段结果

P3-0 先用 Blender 原创低模处理近战兵和首领。三类元素近战兵现在各有独立外观，刀、锤、盾和双刃直接蒙皮到手臂骨骼；破城者与熔核主宰补上专属模型；四名首领都有两级 LOD；星蚀典狱长的 48 个运行时环片换成两件导入网格。碰撞、寻路、武器数值、敌人 AI、波次和联机协议未改，MW67 提取资产没有进入 `Assets` 或构建包。

| 检查项 | 实测结果 | 证据位置 |
| --- | --- | --- |
| Unity 项目静态检查 | 0 错误，0 警告，检查 938 个文件 | `check_unity_project.py` 本轮输出 |
| 离线核心规则 | 43/43 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 99/99 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 119 条中 117 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml` |
| Windows x64 验收包 | 构建成功 | `Builds/Windows/BreachProtocol.exe` |
| 构建版二十关自动试玩 | 通过，343 次击杀、4 次首领击杀、401 次拾取，5 把武器均实际开火，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |

新增的 2 条 PlayMode 用例实际执行并通过，检查三种近战兵不再生成运行时兵器、四名首领的专属模型与动画 LOD，以及星蚀双环已改用导入网格。两条跳过项仍是 Input System 自带的 Windows 真实鼠标集成测试。本轮没有重跑 UI 截图巡检、多随机种子、双进程局域网冒烟、性能采样，以及性能包和正式包构建。完整资产表、回退策略和剩余限制见 `docs/P3原创低模与首领近战迭代记录.md`。

### P3-1 与 P3-2 阶段结果

P3-1 补齐步枪兵、重装兵和标准首领的原创模型与两级动画 LOD，重新导出天穹执政官和星蚀典狱长的近景模型，去掉了两者误带的普通步枪。P3-2 把近战脚下识别环和三套元素扇形预警改为 Blender 静态低模。常驻识别环从 20 个独立方块改成单个 432 三角面网格，三套预警为 766 至 798 三角面。模型缺失或实际扇形半角与资源不一致时，继续使用旧几何体回退。碰撞、数值、AI、波次和联机协议未改，MW67 只做了只读造型评估，没有复制或导入工程。

| 检查项 | 实测结果 | 证据位置 |
| --- | --- | --- |
| Unity 项目静态检查 | 0 错误，0 警告，检查 958 个文件 | `check_unity_project.py` 本轮输出 |
| 离线核心规则 | 43/43 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 100/100 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 121 条中 119 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml` |
| Windows x64 验收包 | 构建成功 | `Builds/Windows/BreachProtocol.exe` |
| 构建版二十关自动试玩 | 通过，347 次击杀、4 次首领击杀、394 次拾取，5 把武器均实际开火，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |

本轮扩充的 EditMode 和 PlayMode 用例检查了六个角色模型、四件近战地面低模、标准首领旧叠件关闭、步枪兵和重装兵两级动画 LOD、识别环与预警显隐和朝向。两条跳过项仍是 Input System 自带的 Windows 真实鼠标集成测试。构建版自动试玩机器人开着无敌，只能证明主流程、结算和重开没有中断。未重跑 UI 截图巡检、多随机种子、双进程局域网冒烟、性能采样以及性能包和正式包构建。

P3 阶段结束时，三个元素近战兵的实际 `MeleeHalfAngle` 都是 62°，MW67 也只做了只读评估，没有进入工程。这两项在后续 P4 已改变：半角拆成 62°、85°、70°，MW67 经用户明确授权后导入 Blender 修改并接入全部敌人与首领。P3 阶段的原始记录仍保留在 `docs/P3原创低模与首领近战迭代记录.md`。

### P4 与 MW67 全量接入结果

P4 先拆开三个近战半角，补上静态几何合批、环形特效对象池，拆分 `ArenaController` 与 `HudController`，并收敛 HUD 热路径分配。用户授权使用 MW67 后，接入范围从三个模型扩到六种普通敌人和五类首领，共 11 套近景、11 套远景。远程兵和首领都挂有可见枪械，三名近战兵改用与蓄力时长同步的举刀、下劈动作。

| 检查项 | 实测结果 | 证据位置 |
| --- | --- | --- |
| Blender 回读 | 22 个 MW67 FBX 全部通过，四段动作齐全，单顶点最多 4 个权重影响 | `ArtSource/MW67Candidates/Adapted/verify_all_characters.json` |
| 离线核心规则 | 43/43 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 104/104 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 126 条中 124 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml` |
| Unity 项目静态检查 | 0 错误，0 警告 | `check_unity_project.py` 本轮输出 |
| Windows x64 验收包 | 构建成功 | `Builds/Windows/BreachProtocol.exe` |
| 构建版二十关自动试玩 | 通过，345 次击杀、4 次首领击杀，5 把武器均实际开火，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |
| 第 16 关压力性能采样 | 两次平均 366.07 和 361.93 FPS，Draw Calls 1,423 和 1,382，Profiler GC 1,882 和 1,732 B/帧 | `TestResults/PerfMW67All/summary.txt` |

两条跳过项仍是 Input System 自带的 Windows 真实鼠标集成测试。Unity 运行环境预览共 17 张，覆盖 11 个角色待机和三套近战兵的前摇、下劈，位于 `ArtSource/MW67Candidates/Adapted/previews/unity_*.png`。完整改动、性能口径和剩余限制见 `docs/P4全量MW67接入与角色动画迭代记录.md`。

### 近战、救援与三项反馈修复结果

这一轮补了玩家近战刀和单人救援助阵，并修复了敌人普通墙体防穿透、V-4 镜片发黑两项问题。救援干员会在玩家附近生成，跟随玩家并自动迎击可见敌人，持续 16 秒，呼叫冷却 34 秒。它只在单人模式启用，局域网主机、客户端和代理视角不显示入口，联机协议未改。

| 检查项 | 实测结果 | 证据位置 |
| --- | --- | --- |
| 离线核心规则 | 43/43 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 107/107 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 135 条中 133 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml` |
| Windows x64 验收包 | 构建成功 | `Builds/Windows/BreachProtocol.exe` |
| 构建版二十关自动试玩 | 通过，347 次击杀、4 次首领击杀、396 次拾取，5 把武器均实际开火，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |
| 界面自动巡检 | 通过，64 张 1920×1080 截图 | `TestResults/UiShots/ui_capture_report.txt` |

两条跳过项仍是 Input System 自带的 Windows 真实鼠标集成测试。界面巡检已目检改键面板、战斗 HUD、V-4 开镜和系统设置；救援入口位于右侧状态区，没有挤占近战、手榴弹和武器面板。完整规则、关键取舍和剩余限制见 `docs/近战救援与三项反馈修复记录.md`。

### 救援队友导航脱困修复结果

救援干员现在会先确认完整路径再移动，目的地按间隔刷新。被动态障碍围住、路径变成部分路径或停在孤立导航区域时，它会重寻路；连续恢复仍走不动，就回到玩家附近的导航点继续助阵。跟随、追击和绕开目标都有独立测试，原有救援呼叫与射击流程没有改动。

| 检查项 | 实测结果 | 证据位置 |
| --- | --- | --- |
| 离线核心规则 | 43/43 通过，失败 0 | `TestResults/OfflineCore/OfflineCoreTests.xml` |
| Unity EditMode | 107/107 通过，失败 0，跳过 0 | `TestResults/Unity/EditMode.xml` |
| Unity PlayMode | 137 条中 135 条通过，失败 0，跳过 2 条 | `TestResults/Unity/PlayMode.xml` |
| Windows x64 验收包 | 构建成功，`BreachProtocol.Runtime.dll` 已更新 | `Builds/Windows/BreachProtocol.exe` |
| 构建版二十关自动试玩 | 通过，347 次击杀、4 次首领击杀、395 次拾取，5 把武器均实际开火，结算与重开正常 | `TestResults/BuildSmoke/smoke-report.txt` |

新增的围栏脱困和坡道追上高层桥面两条 PlayMode 用例均通过。两条跳过项仍是 Input System 自带的 Windows 真实鼠标集成测试。自动冒烟没有专门呼叫救援，不能代替这两条寻路回归。本轮没有重跑界面巡检、性能包、正式包、多随机种子和双进程局域网冒烟。详细参数与验证范围见 `docs/救援队友导航脱困修复记录.md`。

## 版本、依赖与工具

| 项目 | 当前值 |
| --- | --- |
| Unity 版本 | `2022.3.62f3c1`，本机安装路径 `G:\Unity\2022.3.62f3c1` |
| 语言与 API | C# 9，.NET Standard 2.1 |
| 渲染管线 | Universal Render Pipeline（URP）`14.0.12`，管线资产在 `Assets/Settings/BreachURP.asset` |
| 输入 | Input System `1.19.0`，键鼠与手柄双方案，支持改键 |
| 导航 | AI Navigation `1.1.7`，`NavMeshSurface` 在运行时烘焙 |
| 界面 | uGUI `1.0.0`，代码动态构建 |
| 联机传输 | Unity Transport `2.7.5` |
| 测试框架 | Test Framework `1.1.33` |
| 建模工具 | Blender `4.5.18 LTS`，路径 `G:\AI work\GAME\tools\blender-4.5.18\blender-4.5.18-windows-x64\blender.exe` |

项目引用的第三方能力仅限上表中的 Unity 官方包和 Blender。本轮未引入新的第三方库。

Agnes 插画和本地程序化贴图、Blender 模型都已接入工程。密钥没有写进代码、日志或文档。2026-12-26 本机进程、用户和系统三级环境变量中都没有找到 `AGNES_API_KEY` 等密钥变量，本轮 P0 没有调用 Agnes，也没有消耗 Suno 积分。后续 P3 按既定方案先用 Blender 出模型和渲染配图，拿到密钥并经确认后再单独调用 Agnes。

## 打开、运行与默认资产

直接运行构建包，两个入口如下。

- 验收包（带自动化诊断组件）为 `Builds\Windows\BreachProtocol.exe`。
- 正式发行包（不含自动试玩等诊断组件）为 `Builds\WindowsRelease\BreachProtocol.exe`。

在编辑器中打开工程。

1. 用 `G:\Unity\2022.3.62f3c1\Editor\Unity.exe` 打开本工程目录。
2. 等待 Package Manager 导入 URP、Input System、AI Navigation、Transport、uGUI 和 Test Framework。
3. 打开 `Assets/Scenes/MainMenu.unity` 进入 Play Mode。

`MainMenu` 和 `Arena` 已写入 `ProjectSettings/EditorBuildSettings.asset`，`MainMenu` 排第一。场景文件本身是空场景模板，界面、场地、灯光和 NavMesh 都在运行时生成。

默认资产分两种写入方式，这条规则在 P0 改过，调数值时请留意。

- 菜单 `破阵协议/生成默认资产、场景与配置`（方法 `BreachDefaultContent.GenerateAll()`，内部调用 `EnsureDefaultAssets()`）只做补缺省。新建资产写入 `DefaultCatalog` 默认表；已有资产只补空字符串、空引用和空数组，保留 Inspector 里改过的数值与已填数组。额外启用的构建场景会保留，并确保 `MainMenu` 在首位、`Arena` 在列表中。
- 菜单 `破阵协议/重置为代码默认数值表`（方法 `ResetToCatalogDefaults()`）会把 `DefaultCatalog` 全量写回 `.asset`，同时重置场景列表和产品信息。需要恢复出厂数值时才执行它。
- 三种构建入口在打包前调用的都是 `EnsureDefaultAssets()`，因此在 Inspector 中手工调过的武器、敌人、技能、英雄、波次和战役数值不会被构建冲掉。P0 实测三次构建前后 78 个数据资产的 SHA256 完全一致。

## 操作键位

| 动作 | 默认键位 | 输入动作名 |
| --- | --- | --- |
| 移动 | W、A、S、D | `Move` |
| 视角 | 鼠标 | `Look` |
| 开火 | 鼠标左键 | `Fire` |
| 开镜 | 鼠标右键 | `Aim` |
| 换弹 | R | `Reload` |
| 近战 | V | `Melee` |
| 呼叫救援 | H | `CallAlly` |
| 冲刺 | 左 Ctrl | `Sprint` |
| 跳跃 | Space | `Jump` |
| 蹲伏 | 左 Shift | `Crouch` |
| 切换枪械 | 1、2、3、4、5 | `Weapon1` 至 `Weapon5` |
| 普通技能 | Q、E | `AbilityQ`、`AbilityE` |
| 终极技能 | X | `Ultimate` |
| 投掷手雷 | G | `Grenade` |
| 战绩面板 | 按住 Tab | `Scoreboard` |
| 暂停 | Esc | `Pause` |

手柄近战为 `LB + B`，呼叫救援为 `LB + Y`，两者都能在设置面板改键。输入资产为 `Assets/InputSystem_Actions.inputactions`。打开暂停、设置、联机或结算界面时会切到 `UI` 映射并关闭战斗 `Player` 映射，回到战斗再切回。设置与改键保存在 `PlayerPrefs`。

## 英雄、武器与敌人

### 四名英雄

四名英雄各有被动、Q、E、X 四部分，终极技能开局充能 30%，由伤害、击杀和存活继续充能。数值定义在 `DefaultCatalog` 与对应的 `HeroData`、`AbilityData` 资产中。

| 英雄 | 定位与生命/护盾 | 被动 | Q | E | X |
| --- | --- | --- | --- | --- | --- |
| 破阵 | 突击位，175 生命、0 护盾 | 「连破」，击杀后 3 秒内换弹缩短 25%，Q/E 冷却各减 1.5 秒并回复 14 生命 | 爆燃弹（10 秒冷却） | 战术突进（6 秒冷却，0.2 秒位移 6m 并减伤 30%） | 超载（10 秒射速 +25%、换弹 -30%、后坐力 -25%） |
| 猎隼 | 侦察位，155 生命、45 护盾，移速 +8% | 「轻装」，45 护盾在 4.5 秒未受伤后每秒回 22 | 脉冲扫描（12 秒冷却，25m 穿墙标记 5 秒） | 震荡雷（11 秒冷却，5m 减速 35% 持续 3 秒） | 猎杀视界（8 秒 35m 透视、爆头倍率乘 1.5、开镜移速 +20%） |
| 堡垒 | 重装位，220 生命、70 护盾，移速 ×0.9 | 「重型护盾」，70 护盾在 3.8 秒未受伤后每秒回 30 | 展开护盾（14 秒冷却，能量墙持续 6 秒、耐久 400） | 震地重踏（9 秒冷却，4m 内 45 伤害并减速 30%） | 堡垒形态（10 秒 150 临时护盾、减伤 20%、Q 冷却翻倍） |
| 灵医 | 支援位，150 生命、0 护盾 | 「战地恢复」，4 秒未受伤后每秒回 22 生命，清波回复比例 45%（其他英雄 35%） | 再生脉冲（11 秒冷却，立即回 30 再于 3 秒内回 30） | 治疗信标（16 秒冷却，持续 8 秒，5m 内每秒回 15） | 生命超载（10 秒自身 100、6m 友军 50 临时生命，换弹 -25%，Q 冷却 +50%） |

### 五把武器与解锁

未设置初始重武器时，新局默认解锁掩码为 `0b011`，开局自带 R-7 和 P-9。S-12、V-4、AWM 初始锁定，首波及后续地面刷出对应武器拾取物，走近拾取后解锁、补弹并自动切枪。拾取解锁只在当前这一局有效，战役每关重新部署后按当前初始重武器设置重新部署。

在作战终端研发并设置初始重武器后，该武器直接解锁并占物理第 3 槽，对应地面拾取物不再重复生成；其余两把重武器仍可在地面拾取。武器身份、统计下标和联机快照不随物理槽位重排。物理槽位映射为：未选择 `[0,1,2,3,4]`，S-12 `[0,1,2,3,4]`，V-4 `[0,1,3,2,4]`，AWM `[0,1,4,2,3]`。

| 武器 | 单发伤害 | 射速 | 弹匣 / 备弹 | 换弹 | 爆头倍率 | 开镜 FOV 缩放 | 说明 |
| --- | ---: | ---: | --- | ---: | ---: | ---: | --- |
| R-7 突击步枪 | 28 | 10 发/秒 | 30 / 120 | 2.0s | 2.0 | 0.65 | 全自动主武器 |
| P-9 手枪 | 38 | 4 发/秒 | 12 / 48 | 1.5s | 2.0 | 0.65 | 半自动副武器 |
| S-12 破门霰弹枪 | 19 × 8 弹丸 | 1.9 发/秒 | 6 / 24 | 2.1s | 1.5 | 0.62 | 一次扳机扣 1 发弹匣，近距高伤 |
| V-4 轨道步枪 | 170 | 1.7 发/秒 | 5 / 35 | 2.2s | 2.3 | 0.65 | 高单发精确射击 |
| AWM 反器材狙击枪 | 245 | 0.62 发/秒 | 5 / 30 | 2.8s | 2.8 | 0.30 | 远距高倍开镜，专用高倍镜 FOV |

5 把武器都有 Blender 制作的第一人称 FBX 模型（`fp_r7`、`fp_p9`、`fp_s12`、`fp_v4`、`fp_awm`）。S-12 的 8 颗弹丸只扣 1 发弹药。详细伤害衰减与 TTK 计算见 `docs/数值与TTK.md` 和 `Assets/BreachProtocol/Core/WeaponSpec.cs`。

### 七类敌人

| 敌人 | 基础生命 | 移速 | 攻击与特点 |
| --- | ---: | ---: | --- |
| 突击兵（Assault） | 80 | 4.8 | 3 发连射、单发 8 伤害，中近距穿插 |
| 步枪兵（Rifleman） | 120 | 3.6 | 3 发连射、单发 10 伤害，中远距压制 |
| 重装兵（Heavy） | 300 | 2.6 | 0.8 秒蓄力后 5 发连射、单发 9 伤害 |
| 破城首领（Boss） | 1100 | 3.0 | 7 发连射与专属首领招式，4 种首领模式见下文 |
| 炽刃突袭兵（FlameRaider） | 115 | 6.4 | 近战 22 伤害并附加灼烧，带突进 |
| 霜甲重卫（FrostBruiser） | 260 | 4.2 | 近战 26 伤害并附加寒霜减速 |
| 雷影双刃（ShockStalker） | 135 | 6.8 | 近战 17 伤害并附加感电，带快速突进 |

战役波次在 `DefaultCatalog.InjectCampaignMelee` 中混编近战兵，替换部分远程小兵但不加总人数。第 3 关起混入炽刃突袭兵，第 5 关起混入霜甲重卫，第 8 关起混入雷影双刃。首领所在波只放轻量近战数量，给玩家留出处理首领弹幕的空间。

近战兵被无尽精英词缀或关卡倍率缩放时，P0 已改为通过 `EnemySpec.Clone()` 完整复制字段，保留 `IsMelee`、`Element`、`MeleeRange`、`ElementDps`、突进速度与持续时间，不会再出现拿刀的远程兵。`Clone()` 另有反射全字段测试兜底。

## 战役、首领连战、无尽与靶场

### 二十关战役与补给站

第 1 至 15 关各 2 波，第 16 至 19 关各 3 波，第 20 关 2 波。第 5 关首领为破城者（`Breacher`），第 10 关为熔核主宰（`MoltenOverlord`），第 15 关为天穹执政官（`StormMarshal`），第 20 关为星蚀典狱长（`EclipseWarden`）。四名首领都有独立的 Blender 模型和近远景两级模型。

第 16 至 20 关使用独立规则，名称和倍率定义在 `CampaignRules`。

| 关卡 | 关卡名 | 规则枚举与标签 | 规则效果 |
| --- | --- | --- | --- |
| 16 | 补给争夺 | `SupplyHunt` | 小兵掉落率提高，信用芯片价值翻倍 |
| 17 | 超频回廊 | `AbilitySurge`（超频回响） | Q / E 冷却恢复速度提高 35% |
| 18 | 猎杀试炼 | `UltimateSurge`（终极涌动） | 伤害与击杀提供的终极充能提高 30% |
| 19 | 精准封锁 | `PrecisionTrial`（精准试炼） | 爆头倍率提高 25% |
| 20 | 星蚀典狱长 | `FinalStand`（终局突围） | 冷却与终极充能提高 20%，小兵掉落率提高 |

首次通关发放全额奖励，重复通关按 35% 发放，战利品解码器每级再加 10%。第 20 关首通基础奖励为 1560 信用点、84 合金、14 数据核心。补给站三项永久强化为反应装甲（每级部署加 20 护盾）、扩容备弹（每级初始备弹 +15%）和战利品解码器（每级掉落 +10%），上限都是 5 级。第 4 级费用乘 1.6，第 5 级费用乘 2.0，三项满级合计消耗 5166 信用点、141 合金、48 数据核心。重武器研发页提供三项一次性研发，费用和前置关卡如下表。存档使用版本 3 JSON，带 `.tmp` 与 `.bak` 回退；版本 2 旧档读入时自动补齐重武器字段，旧 10 关、15 关存档会扩展到 20 关。

| 重武器 | 前置关卡 | 信用点 | 合金 | 数据核心 |
| --- | ---: | ---: | ---: | ---: |
| S-12 破门霰弹枪 | 第 5 关 | 360 | 12 | 1 |
| V-4 轨道步枪 | 第 10 关 | 720 | 28 | 4 |
| AWM 反器材狙击枪 | 第 15 关 | 1200 | 48 | 8 |

失败或中途退出按击杀、有效伤害和波次折算 5 至 45 信用点行动补给，只加资源不解锁关卡。主菜单的作战终端可以查看关卡、首领标记和掉落，在「补给强化」页购买永久强化，在「重武器研发」页完成研发并设置初始第 3 槽。

战役中的战斗增益有下面几类。

- 连杀与超频，4 秒内连续击杀累积连杀，单机战役 3 连杀启动 4 秒超频（射速 +20%、换弹耗时 -20%），后续连杀延长最多 7 秒，5 连杀额外补 15% 终极充能；超频中击破普通敌人触发范围爆裂。
- 悬赏目标，第 2 关起每波至少 3 名敌人时标记一名悬赏敌人（生命 +30%），击杀给信用点、`10 + 关卡编号 × 2` 奖励和 20% 终极充能，超频中再延长超频 1.5 秒。
- 地面掉落，普通小兵 34% 概率掉落应急医疗包、应急弹药包或信用芯片，近战兵 48%，重装与霜甲重卫 62%，首领固定掉三份（基础概率还受关卡规则影响），场上最多同时保留 6 份敌人掉落。应急医疗包恢复 24 生命（`SurvivalBalanceRules.MiniMedicalHeal`），固定医疗包恢复 55 生命（`StandardMedicalHeal`）。

三项补给强化满级合计消耗 5166 信用点、141 合金、48 数据核心；三项重武器研发再消耗 2280 信用点、88 合金、13 数据核心。补给第 4、5 级与重武器研发共同承担后期资源回收。

### 首领连战、无尽生存与训练靶场

- 首领连战，共 4 轮，依次取第 5、10、15、20 关的首领波编成单波关卡，使用对应关卡的布局、首领招式和难度倍率。不计入战役通关奖励，最佳用时记录在 `PlayerPrefs`。
- 无尽生存，场地当前固定为训练场骨架，波次由 `EndlessRules` 生成。每 5 波一轮首领循环，按破城者、熔核主宰、天穹执政官、星蚀典狱长轮换；非首领波从第 3 波起每 3 波触发一次精英事件，依次轮换 `Juggernaut`（重装督军）、`Overclocked`（过载猎手）、`Suppressor`（压制监军）。击杀精英敌人给额外强化选择。
- 无尽三选一强化，共 24 张卡。新增 4 张重武器卡，覆盖重武器伤害、射速、弹匣和散布；另有近距压制、远距校准、标记猎杀、破甲弹芯、战地自愈、护盾回收、超频延时、破片增伤、破片扩散和击杀修复。所有武器增伤在同一个加法池结算，重武器射速与全局射速同池相加，重武器弹匣强化作用于 S-12、V-4、AWM。抽卡时优先从未满层的卡里抽取，未满层不足 3 张时由满层卡补足。选卡面板显示 `当前层数 / 上限 N 层`。若 24 张卡全部满层仍选中满层卡，该次选择转化为回满生命并缩短 8 秒技能冷却的战地补给，并照常推进波次。
- 训练靶场，固定训练流程，弹药按训练规则默认无限备弹，适合测试枪械和手感。

### 难度与弹药档位

难度分两档，定义在 `DifficultyRules.cs`。

- 标准难度下，单人按原始数值结算。
- 困难难度下，敌方生命 ×1.20、敌方伤害 ×1.25、战役通关奖励 ×1.30。

弹药分三档，定义在 `AmmoModeRules`。

- 标准弹药用常规弹匣与备弹，需要换弹和捡弹药。
- 无限备弹的备弹不耗尽，打空弹匣仍需换弹。
- 无限弹匣的弹匣不减且免换弹。

训练靶场始终无限备弹。局域网联机由主机统一同步弹药档位，且联机强度固定为标准难度。

弹药资格在开局时锁定，运行中改设置不会改变本局结算。标准弹药可正式通关、领取首通奖励并推进解锁，也可写入无尽和首领连战最佳纪录。无限备弹可正式通关、领取首通奖励并推进解锁，但不写这两类最佳纪录。无限弹匣按辅助通关处理，不发首通奖励，不写正式通关标记，不推进最高关卡和战役计数，也不写最佳纪录；结算仍发重复通关档补给，失败行动补给保留。训练靶场不写正式进度，局域网不写正式进度和最佳纪录。

结算页会显示「辅助通关」、本次补给明细以及不记录的范围；辅助通关不能直接进入下一关。重武器研发、初始槽设置和战役部署已在 P2-1 接通，研发扣费只发生一次，切换或取消初始槽不收费。

## AI、场地、画面与声音

场地尺寸为 `54×45m`，玩家活动半边界约 X `±26.3m`、Z `±21.8m`。AI 关卡标量从第 1 关 `0.85` 起，每关加 `0.04`（普通关上限 `1.25`），首领关再加 `0.08`。敌人具备视野与听觉感知、警戒共享、调查枪声、绕侧、低血撤离和 NavMesh 路径复核，能登桥追击高层目标。蹲姿会降低碰撞体与瞄准点高度，但不会让敌人完全失去感知。战役敌方伤害倍率经 `SurvivalBalanceRules.CampaignDamageCurve` 收敛，第 3 关后逐步贴近 `0.95 + (关卡 - 2) × 0.025`，上限 1.38。

画面使用 URP `14.0.12`，后处理由 `ScreenPostFx` 配合 URP Volume 与自定义效果执行。画质分低、中、高三档（`GameSettings.GraphicsQuality`），低画质关闭泛光和环境遮蔽并减少粒子与阴影。模型库与美术资源概况：

- `Models` 下现有 71 个 FBX，其中 22 个是 MW67 普通敌人、近战兵和首领的近远景模型。其余包含五把第一人称枪模、旧原创敌人与 LOD1、星蚀内外环、近战地面低模，以及掩体、门框、能源塔、控制台、排风机、吊装灯、补给柜、上下层路线支撑件和门廊框架。旧的 `enemy_melee.fbx` 与 LOD1 继续作回退资源。
- `Art` 下现有 183 张 PNG，包含 75 张 MW67 角色与近战刀贴图，以及 Agnes 插画、场景贴图、法线贴图和原创贴片；`UI` 下 63 张 PNG 由 `Tools/art/generate_ui_kit.py` 等脚本生成。
- 模型导入和贴图压缩规则由 `BreachArtImporter` 统一配置。Blender 模型做过 Smart UV Project，有自动 UV 和基础骨骼动画，没有手工精修 UV 或商业级贴图烘焙图集。

声音使用 16 个本地生成的 WAV（14 类音效加 2 个循环层），`AudioManager` 使用固定数量的二维和三维音源池播放，环境底噪与战斗音乐使用独立循环声源。战斗音乐现为 32 秒无打击乐的持续和声铺底，混音时以音乐为主、环境底噪为辅，避免被误听成枪声。本轮未调用 Suno，未消耗积分。相关测量见 `Docs/背景音乐去枪声迭代记录.md`。

## 局域网联机

主菜单「局域网联机」支持一台主机加一名客户端合作。

1. 主机选角色并填端口（默认 `7777`），点击创建主机并开始。首次监听时放行 Windows 防火墙提示。
2. 客户端填主机 IPv4 地址和端口加入。连接成功后两端进入 `Arena`。
3. 主机权威模拟敌人、波次、伤害和结算，客户端上传输入请求并接收快照。

联机协议定义在 `LanProtocol.cs`，`Version = 8`，快照发送间隔 `SnapshotInterval = 0.05f`（20Hz），接收缓冲 2048 字节。快照包含五槽武器的当前槽位、解锁掩码、弹匣与备弹、蹲姿、手雷与弹药模式字段。联机地图固定为竞技场五波训练组合，界面已写明当前不含战役关卡与战术终端机制；弹药档位由主机设置并同步给客户端。

当前联机只验证了本机双进程回环，没有 UDP 自动发现、准备大厅、三人及以上房间、断线重连或主机迁移。本轮深度开发按既定取舍暂不扩展联机地图，只保证单机改动不破坏现有五波合作（协议保持版本 8）。

## 构建入口与诊断隔离

P0 把四个诊断 Runner（`BuildSmokeRunner`、`BuildPerfRunner`、`BuildUiCaptureRunner`、`BuildLanSmokeRunner`）和 `GameBootstrap` 中挂载它们的代码统一包进 `#if UNITY_EDITOR || BP_ENABLE_DIAGNOSTICS`。`BP_ENABLE_DIAGNOSTICS` 通过 `BuildPlayerOptions.extraScriptingDefines` 按单次构建注入，不修改 `ProjectSettings` 里的全局 Scripting Define Symbols。

| 构建入口 | 脚本 | 输出路径 | BuildOptions | 诊断宏 | 用途 |
| --- | --- | --- | --- | --- | --- |
| `BreachBuild.BuildWindows64()` | `Tools/build_windows.ps1` | `Builds\Windows\BreachProtocol.exe` | `BuildOptions.None` | 开启 | 验收包，跑冒烟、种子、联机、UI 巡检和非 Dev 性能测试 |
| `BreachBuild.BuildPerformanceWindows64()` | `Tools/build_perf_windows.ps1` | `Builds\Perf\BreachProtocol.exe` | `BuildOptions.Development` | 开启 | 性能采样包，支持 `ProfilerRecorder` 和 `FrameTimingManager` |
| `BreachBuild.BuildReleaseWindows64()` | `Tools/build_release.ps1`（支持 `-OutputPath`） | `Builds\WindowsRelease\BreachProtocol.exe` | `BuildOptions.None` | 关闭 | 给玩家的正式发行包，不包含诊断代码 |

正式包隔离已实测验证：正式包 `BreachProtocol.Runtime.dll` 中按 ASCII 和 UTF-16LE 两种编码搜索 4 个 Runner 类名、`bpPerfTest`、`bpSmokeTest`、`bpUiCapture`、`bpLanSmoke` 均不存在，验收包和性能包中均可找到；给正式包传 `-bpSmokeTest -bpPerfTest` 启动 10 秒不会自动退出或写报告，正常关窗退出，日志无空引用异常。

`Tools/run_perf.ps1` 的轮次之间已加入 3 秒间隔。实测发现 Development 包启动时的 Profiler UDP 广播在连续紧接启动时偶发卡住初始化，留出间隔后后续基线均正常完成。

## 批处理命令

在 `G:\AI work\GAME\BreachProtocolUnity` 下打开 PowerShell 执行。测试脚本会解析 NUnit XML 统计通过和失败数，不只看进程退出码。

```powershell
# 离线核心规则测试（不启动 Unity）
.\Tools\run_offline_checks.ps1

# 默认资产补缺省（保留 Inspector 手工数值）
.\Tools\generate_assets.ps1 -UnityEditor 'G:\Unity\2022.3.62f3c1\Editor\Unity.exe'

# 显式把全部默认资产重置为代码默认数值表（会覆盖手工调表）
.\Tools\generate_assets.ps1 -Reset -UnityEditor 'G:\Unity\2022.3.62f3c1\Editor\Unity.exe'

# 重新应用美术、法线贴图与界面贴图的导入设置
.\Tools\reimport_art.ps1 -UnityEditor 'G:\Unity\2022.3.62f3c1\Editor\Unity.exe'

# Unity EditMode 与 PlayMode 测试
.\Tools\run_unity_tests.ps1 -Mode EditMode -UnityEditor 'G:\Unity\2022.3.62f3c1\Editor\Unity.exe' -NoGraphics
.\Tools\run_unity_tests.ps1 -Mode PlayMode -UnityEditor 'G:\Unity\2022.3.62f3c1\Editor\Unity.exe'

# 三种 Windows x64 构建
.\Tools\build_windows.ps1
.\Tools\build_perf_windows.ps1
.\Tools\build_release.ps1

# 以下命令默认使用 Builds\Windows 验收包
# 59 个界面自动巡检截图
.\Tools\capture_ui.ps1

# 主菜单、二十关战役、四首领、结算和重开冒烟
.\Tools\launch_smoke.ps1

# 8 个随机种子浸泡和二十关自动试玩
.\Tools\run_seed_soak.ps1 -Seeds @(11,29,47,83,131,257,521,1021) -AiSoakSteps 40

# 双进程局域网冒烟
.\Tools\run_lan_smoke.ps1

# 性能采样（需 Performance 包才有 ProfilerRecorder 与 GPU 帧时数据）
$perfExe = (Resolve-Path .\Builds\Perf\BreachProtocol.exe).Path
.\Tools\run_perf.ps1 -ExePath $perfExe -Stress -StressStage 16 -Runs 3 -MeasureSeconds 10 -ResultFolder PerfP0\DevStressStage16
.\Tools\run_perf.ps1 -ExePath $perfExe -Runs 3 -MeasureSeconds 10 -ResultFolder PerfP0\DevBaseline6Enemies
```

`run_perf.ps1` 会检查报告首行是 `PASSED` 且 `VALID_SAMPLE=1`。采样器在测量窗口内要求 `Time.timeScale == 1`、实际帧数达到 `-bpPerfFrames` 且逻辑时间与墙钟时间均达到 `-bpPerfSeconds`，墙钟时长与逐帧间隔总和误差不超过 2%；压力模式下还要求开火 ≥ 30 发、换弹 ≥ 1 次、释放技能 ≥ 1 次、测量期最低存活敌人数 ≥ 8。不满足时报告首行写 `FAILED`、退出码为 2。诊断心跳日志默认关闭，只有额外传 `-bpPerfVerbose` 才会打印，避免日志写入干扰帧时。

本机 Unity 在测试写完 XML 后偶尔不自行退出。`run_unity_tests.ps1` 检测到完整 `/test-run` 结果后再等 10 秒，仍未退出就结束该编辑器进程树，并清理 `Assets/InitTestScene*.unity` 临时场景及 `.meta`。`PlayMode.xml` 根结果可能显示 `Skipped:Ignored`，脚本以失败数为 0 且通过数大于 0 判定有效。

## P0 性能基线

以下基线于 2026-12-26 在最终重打包的性能采样包上测得，结果保存在 `TestResults/PerfP0/`。测试机为 i9-12900H、RTX 3060 Laptop GPU、16108 MB 内存，1920×1080 窗口模式，VSync 关闭，`Application.targetFrameRate = -1`，预热 180 帧，每轮测量 900 帧且不少于 10 秒逻辑/墙钟时间。

压力模式负载说明如下。固定随机种子 `20261226`，强制标准弹药（关无限弹匣与无限备弹），解锁全部 5 把枪，玩家开无敌以免中途死亡打断测量，场上维持 12 只混编敌人（含 3 类近战元素兵，最低存活不低于 10 只时才补刷）。机器人朝最近可视线敌人的瞄准点真实开火，打空弹匣走真实换弹或切枪，周期性释放 Q/E、充能放大招、投掷手雷，并定期在周围触发爆炸特效。

| 测试组 | 轮次 | 平均帧时 (ms) | 平均 FPS | P99 (ms) | 最大帧时 (ms) | Main Thread 均值 (ms) | GPU 均值 (ms) | Draw Calls 均值 | Profiler GC 均值 (B/帧) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dev 压力第 16 关 | 1 / 2 / 3 | 2.386 / 2.402 / 2.406 | 419.11 / 416.38 / 415.61 | 3.170 / 3.229 / 3.297 | 6.837 / 6.600 / 9.265 | 2.380 / 2.396 / 2.400 | 2.215 / 2.225 / 2.219 | 1785 / 1915 / 1902 | 1918 / 1939 / 1715 |
| Dev 压力第 20 关 | 1 / 2 / 3 | 2.434 / 2.464 / 2.463 | 410.81 / 405.91 / 405.93 | 3.311 / 3.604 / 3.246 | 39.116 / 7.494 / 8.593 | 2.428 / 2.457 / 2.458 | 2.255 / 2.275 / 2.294 | 1806 / 1722 / 1903 | 1751 / 1873 / 1801 |
| Dev 普通 6 敌基线 | 1 / 2 / 3 | 2.397 / 2.410 / 2.360 | 417.15 / 414.96 / 423.69 | 3.165 / 3.071 / 3.085 | 5.750 / 3.974 / 3.863 | 2.390 / 2.404 / 2.354 | 2.241 / 2.257 / 2.210 | 2012 / 2011 / 2011 | 98 / 98 / 97 |

三组 Development 采样的墙钟时长 `WALL_SECONDS` 均在 `10.000` 至 `10.002` 秒之间，`SUM_FRAME_MS` 与墙钟一致，没有 `timeScale` 偏离。Dev 压力模式 10 秒内 Gen0、Gen1、Gen2 回收各约 9 次；`THREAD_GC_COUNTER_RELIABLE` 为 0，因为 Mono Player 下 `GC.GetAllocatedBytesForCurrentThread()` 返回值不可信，报告中 `GC_ALLOC_AVG_BYTES` 和 `GC_ALLOC_MAX_BYTES` 按要求输出 `N/A`，GC 分配以 `ProfilerRecorder` 的 `PROFILER_GC_ALLOC_*` 为准。

第 20 关第 1 轮出现过一次 `39.116ms` 的单帧最大尖峰，但该轮 P99 仍为 `3.311ms`。另外 `Render Thread` 这个 `ProfilerRecorder` marker 在这批构建里 `Valid=0`，报告写为 `N/A`；CPU 渲染侧可参考报告里的 `FRAME_TIMING_RENDER_AVG_MS`。

非 Development 的验收包也跑过 2 轮第 16 关压力对照，结果保存在 `TestResults/PerfP0/NonDevStressStage16`。两轮平均帧时为 2.404 ms 和 2.326 ms，P99 为 3.288 ms 和 3.039 ms，Draw Calls 均值 2066 和 1924（recorder 有效），Main Thread 均值 2.399 ms 和 2.322 ms。非 Dev 包中 `PROFILER_GC_ALLOC_VALID=0`、`FRAME_TIMING_ENABLED=0`，Profiler GC 与 GPU 帧时输出 `N/A`；线程直读的 `GC_ALLOC_*` 同样为 `N/A`。非 Dev 与 Dev 包测量条件不同，两组数字不要混作同一基准。

## 代码与资产位置

| 内容 | 路径 |
| --- | --- |
| 纯 C# 规则、数值、AI 战术、无尽与战役规则 | `Assets/BreachProtocol/Core`（`BreachProtocol.Core.asmdef`，不引用 `UnityEngine`） |
| 运行时控制、场景构建、战斗、敌人、网络、UI、声音 | `Assets/BreachProtocol/Runtime`（`BreachProtocol.Runtime`） |
| 默认资产补缺省/重置、美术导入规则、构建脚本 | `Assets/BreachProtocol/Editor`（`BreachProtocol.Editor`） |
| 单元与运行时测试 | `Assets/Tests/EditMode`、`Assets/Tests/PlayMode`、`Tools/OfflineCoreTests.cs` |
| Blender 建模与贴图脚本 | `Tools/blender/`、`Tools/art/` |
| 默认数据资产与游戏总配置 | `Assets/BreachProtocolData`、`Assets/Resources/GameConfig.asset` |
| 输入动作 | `Assets/InputSystem_Actions.inputactions` |
| 场景 | `Assets/Scenes/MainMenu.unity`、`Assets/Scenes/Arena.unity` |
| 模型、美术、UI 贴图、音频与着色器 | `Assets/Resources/Models`、`Art`、`UI`、`Audio`、`Shaders` |
| 历史迭代与专项文档 | `docs/` |

程序集共 5 个：`BreachProtocol.Core`、`BreachProtocol.Runtime`、`BreachProtocol.Editor`、`BreachProtocol.EditModeTests`、`BreachProtocol.PlayModeTests`。`Core` 不依赖 `UnityEngine`，可通过注入 `deltaTime` 在 `dotnet` 下直接测试。运行时状态保存在 MonoBehaviour 和运行时对象中，不会写回共享的 `ScriptableObject` 资产。

P0 至 4.0.1 的本地备份留在作者机器的 `Backups/` 目录，不进入版本库。`BreachProtocolUnity/` 现为独立 Git 仓库；`Library/`、`Builds/`、`Dist/`、`Backups/`、`TestResults/`、`Logs/` 和 `UserSettings/` 由 `.gitignore` 排除。历史验收报告中的本机证据路径需要到作者机器或 GitHub Release 附件中查找。

## 测试覆盖摘要

- 五把武器的伤害、射速、距离衰减、散布、弹丸数、弹匣、备弹、换弹、开镜 FOV 与切枪链路。
- 四名英雄的被动、Q/E/X 技能、终极充能、临时生命和护盾、脱战回复、能量墙、治疗信标。
- 二十关战役、每五关首领及 4 种首领招式、16 至 20 关规则、首通与重复奖励折算、三项补给强化、三项重武器研发、版本 3 存档、版本 2 旧档迁移与 `.bak` 回退。
- 第 3 关起近战兵混编与元素异常（灼烧、寒霜减速、感电麻痹），近战扇形判定、突进和骨骼挂点。
- 玩家平底锅近战、敌人普通墙体与能量墙拦截、R-7 与 V-4 镜片材质、单人救援呼叫、助阵射击、左手握持、冷却与撤离。
- 无尽波次与首领轮换、精英词缀、24 张强化的叠层上限、统一增伤池、满层过滤、满层兜底补给和近战精英 `Clone` 全字段保留。
- 补给站、终端机制、悬赏目标、连杀超频与爆裂、地面武器拾取与解锁掩码 `0b011`、三档弹药规则、开局弹药资格锁定，以及重武器研发扣费、初始第 3 槽、固定身份映射和拾取物去重。
- 场地边界、出生点导航可达、AI 听觉与警戒、首领二阶段召唤、对高层目标的追击与反制。
- 71 个 FBX 导入规格与骨骼动画、贴图导入压缩、16 个 WAV 与固定音源池。P3 检查了原创近战兵、普通远程兵、五类首领、星蚀双环、近战识别环和元素预警；P4 另检查了 22 个 MW67 近远景模型、25 组贴图、可见武器、近战骨架动作和蓄力速度同步。
- 局域网协议版本 8、五槽武器快照往返与 2048 字节缓冲上限、双进程完整流程。
- 资产补缺省不覆盖 Inspector 手工数值、显式重置恢复默认表、诊断宏只经 `extraScriptingDefines` 注入且不污染全局宏。

## 已知限制

- 自动试玩、八种子浸泡和性能压力机器人都开着无敌（冒烟报告含 `BOT_INVULNERABLE=1`，性能压力用 `SetDiagnosticInvulnerable(true)`）。这些测试能证明流程不卡死、武器与拾取链路可用、性能采样负载真实，但不能替代真人不无敌通关和难度手感验收。
- PlayMode 用例 `AmmoSurvivalMeleePlayModeTests.非灵医角色脱战护盾恢复破阵击杀回血与开局生存实测` 会让角色不开无敌在第 16 关真实波次站桩 12 秒。该用例曾因敌方随机瞄准出现一次全量失败、单条重跑通过。4.0.0 验收前已在每名角色进入真实波次前固定随机种子，保留 12 秒、真实伤害和不开无敌条件；4.0.1 全量 PlayMode 为 140/142 通过、0 失败、2 跳过。固定种子只稳定这条回归，不代表不同随机条件下所有承伤结果都一致。
- P2-0 至 P2-2 已完成重武器研发与部署、24 张无尽强化、补给 4/5 级费用、后期敌血曲线收敛和首领高台点名反制。
- 无限弹匣辅助通关仍会按重复通关档发补给，失败行动也保留补给，这是 P2-0 定下的结算口径；它不会因此获得首通、正式解锁或纪录资格。
- 无尽每 5 波换区、第 2 至 15 关独立骨架和 `ArenaBuilder` 按职责拆分已在 P1 完成。`ArenaController`、`HudController` 拆分、HUD 热路径分配收敛、静态几何合批和环形特效对象池已在 P4 完成，见 `docs/P4全量MW67接入与角色动画迭代记录.md`。
- P4 已把三个近战半角拆成 62°、85°、70°，并把 MW67 的 11 套近景、远景接入全部普通敌人和首领。MW67 近战兵由真实的举刀、下劈片段驱动，LOD1 也保留骨骼动作；远程兵与首领的近远景骨架已有左手握持 IK，霜甲重卫另有盾牌，救援干员也复用这套握持求解。性能数据只代表本机和当前负载，不能外推到低配机器。
- 救援是单人临时 AI 支援，没有扩成局域网玩家之间的求援或跨机同步。墙体保护只把胸到头的通行包络当作硬拦截，低矮护栏交给烘焙导航绕行；运行中临时生成、低于这条包络的矮障碍不在这层兜底范围内。
- P2-2 已补上补给强化第 4、5 级费用，后期资源回收不再只依赖三项一次性重武器研发。
- Input System 自带的两条 Windows 真实鼠标集成测试在批处理下被跳过（`IntegrationTests.WindowsInput_MouseMovements_AreDetected` 和 `IntegrationTests.WindowsInput_RemoteDesktopMouseMovements_AreDetected`）。真人长时间手感、不同屏幕比例、实体两台电脑联机、分辨率多显示器切换都还没做完整硬件验收。
- 联机仍是双人五波训练的最小合作版本，没有自动发现、大厅、三人房、断线重连或主机迁移。4.0.1 已补上精英与首领血条、技能命中图形、浮动伤害数字，以及主音量加战斗音效、音乐、环境、界面四项分控；声音仍缺真人听感评审。

## 专项迭代记录索引

- `docs/当前版本全面核查与任务清单.md`（历史清单，部分条目已在后续版本完成）
- `docs/无限弹药画面提亮生存与元素近战迭代记录.md`
- `docs/手柄改键难度训练靶场与无尽模式迭代记录.md`
- `docs/训练靶场与无尽成品细节优化记录.md`
- `docs/画面校正AWM手榴弹与无尽强化迭代记录.md`
- `docs/敌人AI高层追击迭代记录.md`
- `docs/第16至20关多层路线与Blender模型迭代记录.md`
- `docs/第16至20关独立场地与Agnes贴图深化记录.md`
- `docs/武器外观掩体碰撞与穿墙修复记录.md`
- `docs/画质渲染与连杀迭代记录.md`
- `docs/画质层次与工业氛围迭代记录.md`
- `docs/按键绑定战前情报与复盘迭代记录.md`
- `docs/八项反馈修复记录.md`、`docs/三客户端评审修复记录.md`
- `docs/DeltaForce公开资料对照与改进记录.md`
- `docs/场景贴片与Blender图形迭代记录.md`、`docs/Agnes场景贴图与场地层次迭代记录.md`、`docs/Agnes关卡地标贴图与URP光照升级记录.md`
- `docs/性能优化记录.md`、`docs/声音优化记录.md`、`docs/战役与补给站.md`、`docs/场地AI与武器迭代记录.md`、`docs/数值与TTK.md`
- `docs/P1关卡骨架与无尽换区迭代记录.md`
- `docs/P2玩法数值与重武器迭代记录.md`
- `docs/P3原创低模与首领近战迭代记录.md`
- `docs/P4全量MW67接入与角色动画迭代记录.md`
- `docs/MW67素材适配与授权接入记录.md`
- `docs/近战救援与三项反馈修复记录.md`
- `docs/救援队友导航脱困修复记录.md`
- `docs/正式发行验收报告_v4.0.0.md`
- `docs/正式发行验收报告_v4.0.1.md`
