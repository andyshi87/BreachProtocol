# Agnes 场景贴图第二轮深化记录

日期：2026-12-23  
工程：`G:\AI work\GAME\BreachProtocolUnity`  
引擎：`2022.3.62f3c1`

上一轮主要补高位墙面、屋面和管线。这一轮继续处理玩家在交战中看得最近的表面，包括主地面、掩体货箱、中央平台、承重柱和高墙下半部。改动前备份在 `Backups/20261223_agnes_scene_textures_pass7_before`。

## Agnes 生成

本轮使用 `Tools/art/agnes_prompts_pass7.json`，模型为 `agnes-image-2.5-flash`，接口地址为 `https://api.agnes-ai.cn`。5 张图都按 `1:1`、`1K` 生成，原始图在 `ArtSource/AgnesPass7/raw`，生成记录在 `ArtSource/AgnesPass7/records`。

| 贴图 | 用途 | 原始文件 |
| --- | --- | --- |
| `FloorSlab.png` | 主场地基础地面、大尺度板块接缝和排水嵌条 | `texture_floor_slab_raw.png` |
| `CoverArmor.png` | 掩体货箱外壳、加强筋、检修盖和铆钉 | `texture_cover_armor_raw.png` |
| `PlatformDeck.png` | 中央平台顶面、侧面和可踏甲板 | `texture_platform_deck_raw.png` |
| `ColumnCladding.png` | 墙肋、屋架立柱和通道闸门框架 | `texture_column_cladding_raw.png` |
| `LowerWallPanel.png` | 四周下半墙、横向护板和检修盖 | `texture_lower_wall_raw.png` |

提示词继续要求俯视正交、无透视、无文字、无标志、均匀漫射光和可平铺材质。原图经过 `Tools/art/prepare_art_assets.py` 裁切、镜像拼接，输出为 `1024×1024` 可平铺贴图，四边接缝误差均为 `0.000/0.000`。配套法线贴图由 `Tools/art/generate_normal_maps.py` 生成，当前项目共有 23 套表面贴图与法线贴图。

处理后总览图在 `ArtSource/AgnesPass7/tileable_contact_sheet.jpg`。

## 场景接入

- `FloorMaterial()` 改用 `FloorSlab`，主地面从原来偏细碎的地面纹理换成大板块结构，行走时有更清楚的尺度参照。
- `BuildBoundary()` 四周下半墙改用 `LowerWallPanel`，横向护板把地面和高位墙面连接起来。
- `AddCover()` 普通掩体货箱改用 `CoverArmor`，结构柱改用 `ColumnCladding`，货箱外壳和结构支撑的材质区分更明显。
- `BuildCenter()` 中央平台顶面和侧面改用 `PlatformDeck`，平台外装甲板改用 `CoverArmor`。
- `BuildArchitecturalPolish()` 墙体雕塑肋和 `BuildOverheadStructure()` 屋架立柱改用 `ColumnCladding`。
- `BuildChannelGates()` 的通道闸门框架改用 `ColumnCladding`。
- `BreachArtImporter.cs` 已把 5 张新贴图和 5 张法线贴图加入导入列表。

地面、南墙和中央平台保留原有碰撞，装饰性高位构件仍不加入碰撞或导航。PlayMode 用例已改成分别检查结构件和装饰件的碰撞状态。

## 验证结果

| 检查 | 结果 |
| --- | --- |
| Agnes 图像生成 | `5/5` 成功 |
| 可平铺处理 | 5 张均为 `1024×1024`，接缝误差 `0.000/0.000` |
| 离线核心规则 | `27/27` 通过 |
| Unity EditMode | `60/60` 通过 |
| Unity PlayMode | `48` 条中 `46` 通过，`2` 条既有跳过，失败 `0` |
| Windows 构建 | 成功 |
| 二十关自动试玩 | 通过，`347` 次击杀、`4` 次首领击杀、`331` 次拾取、`42` 次悬赏奖励、`91` 次超频爆裂、`5` 次爆裂击杀，重开清零 |
| 界面巡检 | `33` 张 `1920×1080` 截图通过 |
| 日志扫描 | 最新 63 个日志和报告中，编译错误、Shader 错误、空引用和未处理异常均为 `0` |

实机检查重点看了：

- `TestResults/UiShots/05_arena_hunter.png`
- `TestResults/UiShots/05c_cover_blender.png`
- `TestResults/UiShots/05f_art_corner.png`
- `TestResults/UiShots/05g_supply_locker.png`

画面里能直接看到主地面的板块接缝、掩体货箱的装甲盖板和铆钉、中央平台的大甲板，以及侧墙下部和立柱的护板结构。新增材质没有覆盖敌人轮廓、准星和掉落物识别色。

## 性能结果

三次连续采样记录在 `TestResults/PerfAgnesSceneTexturesPass7/summary.txt`：

| 轮次 | 平均帧率 | 平均帧时间 | P95 | P99 | 最大帧时间 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | `61.51 FPS` | `16.258ms` | `38.646ms` | `41.996ms` | `47.704ms` |
| 2 | `43.04 FPS` | `23.236ms` | `38.722ms` | `43.245ms` | `77.405ms` |
| 3 | `49.03 FPS` | `20.394ms` | `42.001ms` | `60.394ms` | `90.436ms` |

采样时后台有多个常驻程序占用 CPU，显卡处于低空闲频率，第二、三轮波动很大。随后单独复测一次，结果在 `TestResults/PerfAgnesSceneTexturesPass7Retry/summary.txt`：

- 平均 `65.72 FPS`
- 平均帧时间 `15.215ms`
- P95 `37.268ms`
- P99 `39.237ms`
- 最大帧时间 `44.618ms`

复测结果与首轮接近，说明画面改动没有造成稳定的大幅性能下降，但采样环境不够干净，仍不能把这组数据当成严格的性能对比。当前版本依然存在长帧，不能宣称稳定 60 FPS。

## 还没覆盖的部分

- 新贴图只在这台机器和 `1920×1080` 下检查过，低、中画质档位没有逐档目检。
- 自动试玩仍带 `BOT_INVULNERABLE=1`，不能代替真人难度、枪法和长时间视觉疲劳验收。
- `CoverArmor` 和 `PlatformDeck` 的重复面板在近距离仍能看出规律，后续可以再补局部污渍、破损和遮罩混合。
- 本轮没有新增模型，主要变化仍然来自表面贴图、法线和材质分层。
