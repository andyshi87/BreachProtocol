# 第 16 至 20 关多层路线与 Blender 模型迭代记录

这一轮把第 16 至 20 关原有高位装饰桥改成了可走的路线，同时接入 Blender 建模的护栏、支撑塔和门廊入口架。Agnes 新生成五张关卡场景图，已经进入战役终端背景。

## 五个关卡的高层路线

第 16 关为东西两条双桥，桥面高 4.8 米，每座桥有一条南侧长坡道。桥面宽度、坡道宽度和护栏位置都按训练场的真实尺度重新换算。

第 17 关保留北侧横向熔炉天桥，东西两端各有一条坡道。第 18 关是两条跨检修沟的桥，每条桥南北各有一条坡道。第 19 关是东西护盾翼桥，南北各有坡道。第 20 关是星蚀门廊高位桥，中央南侧为入口坡道。

每条甲板和坡道都有 `BoxCollider`，并进入运行时烘焙的导航网格。甲板带上层落点，坡道带上下端点，自动测试会用这些标记检查碰撞、高度、路径和实际站立面。

联机位置同步原先把 Y 轴限制在 3.2 米，高层路线会被压回地面。现在统一改用 `GameRules.MaxPlayableHeight`，上限为 6 米。

## 尺度、导航与碰撞修复

训练场根节点按 X 轴 1.35、Z 轴 1.25 做非等比缩放。旋转后的坡道直接放在这个节点下时，碰撞体会和可见坡面出现剪切偏差，导航网格在高处逐渐落到错误表面。

上层路线现在放进独立的真实尺度组，父级缩放由该组抵消。甲板、坡道、护栏和支撑塔改用换算后的世界尺度，碰撞与导航重新对齐。

坡道几何起点向地面下方埋入 0.25 米，让坡面从地面内部穿出，避免导航体素化后留下断缝。第 16 关坡道也相应延长，桥面继续保持在 4.8 米高。

第 19 关四根外圈锚柱原先位于半径 15.2 米的斜角，正好压住东西翼桥的坡道入口。锚柱已收回到半径 11.6 米，仍在护盾环外侧，与坡道留出净距。

## Blender 场景物件

Blender 4.5.18 导出的三份 FBX 已放入 `Assets/Resources/Models`。

| 资源 | 用途 |
| --- | --- |
| `upper_route_rail.fbx` | 四米工业护栏，带立柱、斜撑、灯带和警示片 |
| `upper_route_pier.fbx` | 模块化钢架支撑塔，带交叉撑、底座和检修灯 |
| `portal_support_frame.fbx` | 星蚀门廊坡道入口门架 |

护栏按甲板边长分段摆放，Z 方向护栏旋转 90 度。支撑塔根据桥面高度缩放，底端落在地面。第 20 关中央坡道入口增加一座纯视觉门架。

这些 FBX 只负责外观，`ModelLibrary.Spawn` 会移除模型自带碰撞。行走和导航仍由已有的甲板、坡道和隐藏碰撞立方体负责，避免装饰模型把通道卡死。

生成脚本位于 `Tools/blender/build_upper_route_models.py`，三张预览图位于 `ArtSource/BlenderPreviews`。

## Agnes 场景图片

新清单为 `Tools/art/agnes_prompts_pass10_scenes.json`。五张图使用 `agnes-image-2.5-flash` 生成，原始尺寸均为 2624×1472，归档在 `ArtSource/AgnesPass10Scenes`。

| 关卡 | 工程资源 |
| --- | --- |
| 第 16 关 双桥分流 | `Assets/Resources/Art/Spare/Scenes/Stage16SplitBridge.png` |
| 第 17 关 四角熔铸 | `Assets/Resources/Art/Spare/Scenes/Stage17CornerFoundry.png` |
| 第 18 关 检修廊 | `Assets/Resources/Art/Spare/Scenes/Stage18ServiceTrench.png` |
| 第 19 关 环形护盾 | `Assets/Resources/Art/Spare/Scenes/Stage19AegisRing.png` |
| 第 20 关 星蚀门廊 | `Assets/Resources/Art/Spare/Scenes/Stage20EclipseGate.png` |

五张图已登记到 `BreachArtImporter.SpareSpritePaths`，导入规格为单张 Sprite、16 比 9、无 mipmap。`CampaignTerminalPanel` 新增 `StageBackdropPath`，第 16 至 20 关会切换到各自的场景图，背景透明度提高到 0.14。

这些图片用于关卡选择和场景参考，不是实时三维模型。

## 界面巡检扩展

`BuildUiCaptureRunner` 增加一段仅由 `-bpUiCapture` 启用的巡检流程。它会临时解锁到第 20 关，依次选中第 16 至 20 关，保存五张终端截图，结束后把选中关卡复位到第 1 关，再继续原有巡检。

当前界面巡检共 38 张截图。五张新增终端截图能够辨认出对应关卡的背景，文字和按钮仍可读。

## 本轮验证

| 检查 | 结果 |
| --- | --- |
| 离线核心规则 | 27/27 通过 |
| Unity EditMode | 61/61 通过 |
| Unity PlayMode | 53 条中 51 通过，2 条 Input System 既有跳过，失败 0 |
| Windows x64 构建 | 成功 |
| 二十关自动试玩 | 通过，345 次击杀，4 次首领击杀，2822 次开火，335 次拾取 |
| 八随机种子 | 8/8 通过，每个种子完成 20 关并击杀 4 名首领 |
| 双进程联机 | 通过，拾取、切枪、开火、技能、结算和重开正常 |
| 界面巡检 | 38 张 1920×1080 截图通过 |
| 三轮 1080p 性能采样 | 平均 310.91 / 317.04 / 309.21 FPS，P99 最高 4.805ms，最大帧 7.325ms |
| 最新文本日志扫描 | 52 个日志和报告中未发现编译错误、Shader 错误、空引用、未处理异常或资源加载失败 |
| 改动文件静态检查 | 未发现冲突标记、TODO 或 FIXME |

高层路线自动测试覆盖了第 16 至 20 关的碰撞、导航采样、完整导航路径和站立面高度。角色控制器测试实际沿第 16 关双桥坡道和第 20 关星蚀门廊坡道走到了高层。第 19 关锚柱移位后，五关导航路径均已完整连通。

## 交付位置

最新程序

`G:\AI work\GAME\BreachProtocolUnity\Builds\Windows\BreachProtocol.exe`

实机截图

- `TestResults\UiShots\12_stage_16_split_bridge.png`
- `TestResults\UiShots\13_stage_17_corner_foundry.png`
- `TestResults\UiShots\14_stage_18_service_trench.png`
- `TestResults\UiShots\15_stage_19_aegis_ring.png`
- `TestResults\UiShots\16_stage_20_eclipse_gate.png`

终端背景截图

- `TestResults\UiShots\02c_campaign_terminal_stage16.png`
- `TestResults\UiShots\02c_campaign_terminal_stage17.png`
- `TestResults\UiShots\02c_campaign_terminal_stage18.png`
- `TestResults\UiShots\02c_campaign_terminal_stage19.png`
- `TestResults\UiShots\02c_campaign_terminal_stage20.png`

## 仍需保留的边界

自动试玩仍带 `BOT_INVULNERABLE=1`，它能证明关卡推进、武器链路和机制结算正常，不能代替真人难度与手感验收。

导航路径已经证明五关高层路线连通，角色控制器也实际走通了第 16、20 关坡道。敌人是否会在实战中主动选择高层路线追击玩家，还需要专门观察和调 AI 决策。

护栏、支撑塔和门架是静态装饰模型，没有破坏、攀爬或独立机关玩法。现有显式碰撞负责阻挡和行走。

局域网只验证了本机双进程。性能数据只适用于当前 i9-12900H、RTX 3060 Laptop、16GB 环境。
