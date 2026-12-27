# 第 16 至 20 关独立场地与 Agnes 贴图深化记录

日期 2026-12-23  
工程 `G:\AI work\GAME\BreachProtocolUnity`  
引擎 Unity `2022.3.62f3c1`  
渲染管线 URP `14.0.12`

第 16 至 20 关以前会追加地标，但场地里仍保留通用中央平台、基础掩体、固定出生区和同一套补给位置。玩家换关后，看到的还是那张熟悉的训练场。这次把五关的地面分区、碰撞掩体、敌人出生点和补给点分别重做，再用 Agnes 补齐对应材质，主光、补光、雾和反射探针也按关卡主题重新调整。

## 五关的空间结构

`ArenaBuilder.Build` 现在先判断关卡是否属于 `SplitBridge`、`CornerFoundry`、`ServiceTrench`、`AegisRing` 或 `EclipseGate`。这五关会跳过通用的地面装饰、中央平台、基础掩体、工业道具、通道闸门、场景贴花和通用氛围流程，改走各自的地标搭建方法。大厅外框、墙板和屋架继续复用，保证玩法和性能边界不变。

| 关卡 | 场地变化 | 掩体与路线 | 新增材质 |
| --- | --- | --- | --- |
| 第 16 关 双桥分流 | 高位东西桥体、中央分隔带、两侧导光边和入口分流箭头 | 中央隔离墩拆成南北两段，东西桥下各放中段和北段掩体，外沿再补两处掩体 | `BridgeDeckGrip` 用于桥面铺装、隔离墩和桥下掩体 |
| 第 17 关 四角熔铸 | 四座角落炉塔、中央熔池铺装、四角热槽和斜向炉口 | 内圈四块斜掩体和外圈四块斜掩体围出交叉射界，东西两侧另有炉料箱 | `FoundryBasinTile` 用于熔池、角区铺装和斜掩体 |
| 第 18 关 检修沟 | 横向主槽、南北引道、两侧长检修廊、高处横廊和三段低位冷光 | 四道横墙把中部压成沟道，中央泵组和槽内掩体形成短距离交火点，侧廊保留绕行路线 | `TrenchGrateDeck` 用于主槽、侧廊和槽内掩体 |
| 第 19 关 环形护盾 | 双层环形铺装、外沿导光线、八个径向刻度和主护盾环 | 八块弧形掩体沿半径排布，外圈四根锚柱打断远距离直射，中心保留可穿行的内圈 | `AegisRingInlay` 用于内外环铺装、弧形掩体和锚柱 |
| 第 20 关 星蚀门廊 | 中轴深色铺装、东西翼铺装、中心双环和三层门廊 | 南、中、北三道门墙把路线折成三段，门墙之间留横向通道，侧翼掩体供绕后 | `EclipseObsidianTile` 用于中轴、翼区和门廊掩体 |

玩家起点、医疗包、弹药、武器和轨道步枪也分别配置了位置。第 17 关起点移到西南，第 20 关起点移到南门偏西，敌人出生点同样避开新门墙和炉塔。相关代码在 `Assets/BreachProtocol/Runtime/World/ArenaBuilder.cs`，`ApplyLandmarkSpawns` 保存了五关各自的补给坐标。

高位桥体、炉塔、门廊和星蚀环属于视觉地标，没有加入碰撞或导航网格。实际改变走位和掩体关系的是地面分区、带碰撞的掩体、门墙和出生点。战斗仍发生在同一水平面上，没有做多层可攀爬地图。

## Agnes Pass9 贴图

上一段用 Agnes `agnes-image-2.5-flash` 生成了 5 张新表面贴图，生成记录在 `ArtSource/AgnesPass9/records`，原图在 `ArtSource/AgnesPass9/raw`，提示词清单在 `Tools/art/agnes_prompts_pass9.json`。5 次请求都有返回文件和任务记录。续接的验证没有再次调用 Agnes，也没有重复计费。

5 张图都处理成 `1024×1024` 的表面贴图，并生成对应法线贴图。主贴图左右和上下接缝的首尾像素平均差均为 `0.000000`。项目目前共有 33 套表面贴图和法线贴图，新增文件放在 `Assets/Resources/Art/Spare/Textures`。

| 文件 | 原始生成编号 | 用途 |
| --- | --- | --- |
| `BridgeDeckGrip.png` | `texture_bridge_deck_grip` | 双桥防滑甲板、排水槽、分段扣件 |
| `FoundryBasinTile.png` | `texture_foundry_basin_tile` | 耐热铸铁板、热胀缝和熏黑痕迹 |
| `TrenchGrateDeck.png` | `texture_trench_grate_deck` | 承重格栅、检修盖和排水暗槽 |
| `AegisRingInlay.png` | `texture_aegis_ring_inlay` | 复合甲板、分段压条和检修盖 |
| `EclipseObsidianTile.png` | `texture_eclipse_obsidian_tile` | 深色石墨甲板、斜切拼缝和金属压条 |

材质通过 `WorldFactory` 的 URP Lit 和三平面表面链路创建。程序化几何体不用重新展开 UV，贴图仍按世界坐标连续铺开。

## 光照与场景层次

这次没有靠整体抬曝光解决画面问题。全局 URP 后处理保持原参数，主要给五关分别设置主方向光角度、背向补光、三色环境光、线性雾起止距离和雾色。第 16 关偏冷蓝，第 17 关偏炉火暖色，第 18 关偏青绿，第 19 关偏冰蓝，第 20 关用紫色补光配少量青色。

每关还补了 4 至 5 盏主题点光。炉塔、护盾环和星蚀核心的灯带继续使用自发光材质，只有部分炉光带缓慢脉冲。`BuildLandmarkAtmosphere` 在地面低处加入积水贴片，在离地较高的位置加入冷暖或紫色体积光束，避免光束底部贴地后形成白斑。

反射探针按地标尺寸调整了位置和盒体范围，分辨率仍为 `128`，开启 HDR 和盒投影，只在场景唤醒时捕获一次。这样金属掩体、桥体和门廊能反射附近灯带与环境，不再只反射天空盒。

最新巡检截图的亮度如下，统计口径是整张 `1920×1080` 截图的灰度平均值。

| 截图 | 平均亮度 | 近白像素占比 |
| --- | --- | --- |
| `05_arena_hunter.png` | `59.8` | `0.03%` |
| `12_stage_16_split_bridge.png` | `49.8` | `0.03%` |
| `13_stage_17_corner_foundry.png` | `44.6` | `0.03%` |
| `14_stage_18_service_trench.png` | `53.6` | `0.03%` |
| `15_stage_19_aegis_ring.png` | `61.2` | `0.03%` |
| `16_stage_20_eclipse_gate.png` | `53.0` | `0.03%` |

第 19 关的平台甲板能看清拼缝和识别章，第 20 关的紫色门墙没有把前景冲成一片白。第 17 关本身最暗，炉光和橙色热槽仍能勾出斜掩体的位置。

## 验证结果

| 检查 | 结果 |
| --- | --- |
| 离线核心规则 | `27/27` 通过，失败 `0` |
| Unity EditMode | `61/61` 通过，失败 `0` |
| Unity PlayMode | `51` 条中 `49` 通过，`2` 条为 Input System 自带跳过，失败 `0` |
| Windows x64 构建 | 成功，构建资源时间 `2026-12-23 21:29` |
| 二十关构建版试玩 | 通过，`345` 次击杀、`4` 次首领击杀、`2825` 次真实武器射线开火、`335` 次拾取、`42` 次悬赏奖励、`82` 次超频爆裂、`4` 次爆裂击杀，重开清零 |
| 八随机种子 | `8/8` 通过，每个种子完成 20 关、`4` 次首领击杀，四把武器均实际使用 |
| 双进程联机 | 主机和客户端通过，拾取、切枪、开火、技能、结算和重开正常 |
| 界面巡检 | `33` 张 `1920×1080` 截图通过，包含第 16 至 20 关独立场地截图 |
| 三轮 1080p 性能采样 | 平均 `380.26 / 358.68 / 379.63 FPS`，P99 最高 `4.030ms`，最大帧 `6.562ms` |
| 本轮日志扫描 | 更新后产生的 `38` 个日志和报告里，编译错误、Shader 错误、空引用、未处理异常和资源加载失败均为 `0` |

性能采样的机器为 i9-12900H、RTX 3060 Laptop、16GB 内存，窗口 `1920×1080`，预热 `180` 帧，每次测量 `900` 帧。报告在 `TestResults/PerfAfterMapVariation/summary.txt`。

## 交付位置

最新程序

`G:\AI work\GAME\BreachProtocolUnity\Builds\Windows\BreachProtocol.exe`

重点截图

- `TestResults\UiShots\12_stage_16_split_bridge.png`
- `TestResults\UiShots\13_stage_17_corner_foundry.png`
- `TestResults\UiShots\14_stage_18_service_trench.png`
- `TestResults\UiShots\15_stage_19_aegis_ring.png`
- `TestResults\UiShots\16_stage_20_eclipse_gate.png`

测试记录在 `TestResults`，离线规则报告在 `TestResults/OfflineCore/OfflineCoreTests.xml`，种子汇总在 `TestResults/SeedSoak/summary.txt`，联机报告在 `TestResults/LanSmoke`。

## 还没覆盖的部分

- 自动试玩仍带 `BOT_INVULNERABLE=1`。它能证明路线可达、敌人能生成、补给能拾取和关卡能结算，不能代替真人判断掩体节奏与难度。
- 第 16 至 20 关的新结构只验证了自动流程和固定巡检机位，还没有让真人分别打完五关并记录卡点。
- 高位桥体、炉塔、门廊和星蚀环不带碰撞。若后续需要上下层战斗，要另做楼梯、跳跃、掉落、导航和多层出生点。
- 联机只验证了本机双进程，没有第二台实体电脑。
- 性能只覆盖固定巡检流程，不能外推到全部 20 关的复杂战斗。
- 低、中、高画质没有逐档做完整肉眼对比。
