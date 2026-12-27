# Agnes 场景贴图与场地层次迭代记录

日期：2026-12-23  
工程：`G:\AI work\GAME\BreachProtocolUnity`  
引擎：`2022.3.62f3c1`

这轮继续处理场地画面偏平、远处墙面和屋面缺少材质层次的问题。实际调用了 Agnes 国内站图像接口，新生成 5 张工业表面贴图，并把项目里原本闲置的 `CeilingTruss`、`BunkerConcrete` 一起接入场景。改动前备份在 `Backups/20261223_agnes_scene_textures_before`。

## Agnes 生成结果

本轮使用 `Tools/art/agnes_prompts_pass6.json`，模型为 `agnes-image-2.5-flash`，接口地址为 `https://api.agnes-ai.cn`。5 张图都按 `1:1`、`1K` 生成，原始图归档在 `ArtSource/AgnesPass6/raw`，生成记录在 `ArtSource/AgnesPass6/records`。

新增贴图如下：

| 贴图 | 用途 | 原始文件 |
| --- | --- | --- |
| `RoofPanel.png` | 两侧屋面钢板、纵向肋条和屋面收边 | `ArtSource/AgnesPass6/raw/texture_roof_panel_raw.png` |
| `PipeJacket.png` | 高位主管、风管、循环管和垂直落管 | `ArtSource/AgnesPass6/raw/texture_pipe_jacket_raw.png` |
| `TrenchCover.png` | 出生甲板、检修沟盖板和设备基座 | `ArtSource/AgnesPass6/raw/texture_trench_cover_raw.png` |
| `WallLouver.png` | 高位侧墙百叶和通风检修面板 | `ArtSource/AgnesPass6/raw/texture_wall_louver_raw.png` |
| `SupportPier.png` | 墙基承重墩和柱脚混凝土 | `ArtSource/AgnesPass6/raw/texture_support_pier_raw.png` |

生成时的提示词要求俯视正交、无透视、无文字、无标志、均匀漫射光，并强调可平铺材质。每张原图经过 `Tools/art/prepare_art_assets.py` 裁切、镜像拼接，输出为 `1024×1024` 可平铺贴图，四边接缝误差均为 `0.000/0.000`。随后用 `Tools/art/generate_normal_maps.py` 生成配套法线贴图。

处理后的总览图在 `ArtSource/AgnesPass6/tileable_contact_sheet.jpg`。密钥只在本机临时文件中使用，没有写入工程、文档或提交记录。

## 场景接入

`ArenaBuilder.cs` 新增了 8 组工业材质辅助方法，并把新贴图接到具体构件上：

- 高位外墙和上层嵌板改用 `BunkerConcrete`，让原本平直的墙板出现模块化接缝、铆钉和轻微磨损。
- 两侧屋面板改用 `RoofPanel`，屋面下方增加 8 块 `CeilingTruss` 桁架衬板，抬头时能看到屋架和衬板两层结构。
- 高位主管、细管、循环管、回流管、顶部主缆和东西风管改用 `PipeJacket`，圆柱表面出现包覆带和接缝。
- 南侧出生甲板改用 `TrenchCover`，从出生点开始就能看到带防滑纹和螺栓的金属板。
- 东西两侧高位增加 4 块 `WallLouver` 百叶面板，墙面不再只有连续的平面嵌板。
- 东西两侧墙基增加 10 个 `SupportPier` 承重墩，给金属墙体和地面之间补一层混凝土基座。
- `ReactorHousing` 继续用于设备外壳和管法兰，原有的 `CeilingTruss`、`BunkerConcrete` 也终于进入对局场景。

这些新增构件都只负责视觉，没有加入碰撞、寻路或射击判定。新贴图路径已经加入 `BreachArtImporter.cs` 的导入列表，法线贴图数量从 13 套增加到 18 套。

## 验证结果

| 检查 | 结果 |
| --- | --- |
| Agnes 图像生成 | `5/5` 成功，原始图均下载完成 |
| 可平铺处理 | 5 张均为 `1024×1024`，接缝误差 `0.000/0.000` |
| 离线核心规则 | `27/27` 通过 |
| Unity EditMode | `60/60` 通过 |
| Unity PlayMode | `48` 条中 `46` 通过，`2` 条既有跳过，失败 `0` |
| Windows 构建 | 成功 |
| 二十关自动试玩 | 通过，`345` 次击杀、`4` 次首领击杀、`343` 次拾取、`42` 次悬赏奖励、`84` 次超频爆裂、`4` 次爆裂击杀，重开清零 |
| 界面巡检 | `33` 张 `1920×1080` 截图通过 |
| 日志扫描 | 最新 57 个日志和报告中，编译错误、Shader 错误、空引用和未处理异常均为 `0` |

新增 PlayMode 用例会检查新贴图是否绑定到关键构件，并确认这些构件没有碰撞体。实机检查重点看了：

- `TestResults/UiShots/05_arena_hunter.png`
- `TestResults/UiShots/05c_cover_blender.png`
- `TestResults/UiShots/05e_art_details.png`
- `TestResults/UiShots/05f_art_corner.png`
- `TestResults/UiShots/05g_supply_locker.png`
- `TestResults/UiShots/05i_wall_screen.png`
- `TestResults/UiShots/12_stage_16_split_bridge.png`

从实机图看，高位墙板、百叶、管线包覆、屋面桁架衬板和墙基承重墩都已经进入对局。画面层次比上一版更密，中央通道、敌人轮廓和掉落物仍然能看清，没有出现整片过亮或明显重复块。

## 性能结果

最终版本在本机 `i9-12900H / RTX 3060 Laptop / 16GB` 上做了三轮 `1920×1080` 采样，报告在 `TestResults/PerfAgnesSceneTextures/summary.txt`。

| 轮次 | 平均帧率 | 平均帧时间 | P95 | P99 | 最大帧时间 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | `61.60 FPS` | `16.233ms` | `42.332ms` | `46.837ms` | `49.585ms` |
| 2 | `64.70 FPS` | `15.457ms` | `39.497ms` | `44.366ms` | `49.291ms` |
| 3 | `58.55 FPS` | `17.079ms` | `39.456ms` | `43.640ms` | `49.785ms` |

平均帧率在 `58–65 FPS` 之间，P99 仍在 `43–47ms`。这轮新增了 5 套表面贴图和多组高位构件，长帧问题没有改善，不能宣称稳定 60 FPS。当前结果只说明画面层次和材质区分度提升，后续还要继续看阴影、后处理、粒子过绘和场景批次的开销。

## 还没覆盖的部分

- 新贴图只在这台机器和 `1920×1080` 下检查过，低、中画质档位没有逐档目检。
- 自动试玩仍带 `BOT_INVULNERABLE=1`，不能代替真人难度、枪法和长时间视觉疲劳验收。
- 贴图用镜像方式做成可平铺，近距离看个别接缝会有重复感。后续如果继续深化，应给重点表面补手工 UV、遮罩混合和局部污渍贴片。
- 本轮没有新增模型，主要补的是表面材质和少量高位装饰件。
