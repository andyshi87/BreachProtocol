# Agnes 关卡地标贴图与 URP 光照升级记录

日期：2026-12-23  
工程：`G:\AI work\GAME\BreachProtocolUnity`  
引擎：Unity `2022.3.62f3c1`  
渲染管线：从内置渲染管线迁移到 URP `14.0.12`

这一轮接着上一段 Agnes 贴图工作往下做。前半段补了第 16 至 20 关的地标贴图，并修掉中央平台近景泛白。后半段把项目迁到 URP，加入 HDR 后处理、环境遮蔽、反射探针和新的材质链路。改动前备份在 `Backups/20261223_urp_visual_upgrade_before`。

## Agnes 贴图与场景接入

新增 5 张地标贴图，清单在 `Tools/art/agnes_prompts_pass8.json`，原图在 `ArtSource/AgnesPass8/raw`，生成记录在 `ArtSource/AgnesPass8/records`。

| 贴图 | 使用位置 |
| --- | --- |
| `BridgeGirder.png` | 第 16 关双桥桥面、桥塔和桥体钢梁 |
| `FoundryShell.png` | 第 17 关四角熔铸炉塔外壳 |
| `TrenchLiner.png` | 第 18 关检修廊立柱、梁体和管线包覆 |
| `AegisArmor.png` | 第 19 关环形护盾主环装甲 |
| `EclipseArmor.png` | 第 20 关星蚀门廊双塔、环体和门楣 |

5 张图都处理成 `1024×1024` 可平铺贴图，接缝误差为 `0.000/0.000`，并生成了对应法线贴图。项目目前共有 28 套表面贴图和法线贴图。接入代码在 `Assets/BreachProtocol/Runtime/World/ArenaBuilder.cs`，导入配置在 `Assets/BreachProtocol/Editor/BreachArtImporter.cs`。

这一阶段还调整了第 16 至 18 关的低位主题补光，压低了第 19、20 关核心点光，把地面材质的金属度和光滑度降到 `0.10/0.18`，并抬高了体积光束底部，避免光束贴着地面形成亮斑。

## 平台泛白的原因与处理

第 19、20 关的展示机位站在中央平台上，画面底部的大块浅色区域来自平台顶甲板，不是普通地面。原来的 `PlatformDeckMaterial` 金属度 `0.56`、光滑度 `0.43`，在中央暖光下会形成整片高光。

本轮把平台材质改为金属度 `0.24`、光滑度 `0.28`，平台底色从 `0.40/0.42/0.39` 降到 `0.27/0.30/0.28`，甲板底色改为 `0.25/0.29/0.27`。平台中央加了一枚低亮度货运识别章，位置在 `(0, 1.562, -0.9)`。第 19、20 关截图里已经能看到甲板拼缝和识别章，原来的白色高光不再出现。

## URP 迁移

`Packages/manifest.json` 已加入 `com.unity.render-pipelines.universal` `14.0.12`。管线资产和渲染器资产放在：

- `Assets/Settings/BreachURP.asset`
- `Assets/Settings/BreachURP_Renderer.asset`
- `Assets/Resources/Rendering/UrpLit.mat`

管线开启 HDR、4 倍 MSAA、深度纹理和不透明纹理，阴影距离 `76`，四级阴影级联。渲染器加入屏幕空间环境遮蔽，参数为强度 `1.55`、半径 `0.32`、半分辨率采样，使用深度法线来源。

`WorldFactory` 的运行时材质改用 `Universal Render Pipeline/Lit`。原来的三平面表面着色器 `BreachSurface.shader` 重写为 URP HLSL，包含 ForwardLit、ShadowCaster、DepthOnly 和 DepthNormals 四个通道。这样不用给程序化几何体重新展开 UV，也能继续按世界坐标平铺贴图。

`ScreenPostFx` 改成 URP 的全局 Volume，使用 ACES 色调映射、泛光、色彩调整和暗角。受击红晕和低血量边缘提示改为独立的全屏 UI 叠层，避免 URP 不执行 `OnRenderImage` 后丢失反馈。当前参数为曝光 `0.95`、对比度 `3`、饱和度 `3`，暗角按画质档位的 `0.70` 倍输出。

## 光照和层次调整

URP 首次构建的画面偏暗，平均亮度只有 `35.2–41.7`。本轮分两次校准，提高环境天空、赤道和地面颜色，并抬高 Volume 曝光。最终 5 张对照图的平均亮度为：

| 截图 | 平均亮度 |
| --- | --- |
| `05_arena_hunter.png` | `64.1` |
| `12_stage_16_split_bridge.png` | `54.5` |
| `14_stage_18_service_trench.png` | `57.8` |
| `15_stage_19_aegis_ring.png` | `62.6` |
| `16_stage_20_eclipse_gate.png` | `56.4` |

场景里新增一枚 128 分辨率的实时反射探针，位置在 `(0, 2.65, 0)`，使用盒投影和 HDR 捕获，只在场景启动时渲染一次。武器、平台和金属表面的反射不再只依赖天空盒。

画质设置现在会实际修改 URP 的阴影距离、MSAA 和渲染比例。低画质为 1 倍 MSAA、`0.85` 渲染比例，中画质为 2 倍 MSAA，高画质为 4 倍 MSAA。屏幕空间环境遮蔽目前在所有档位保持开启，没有按低、中、高分别关闭。

## 验证结果

| 检查 | 结果 |
| --- | --- |
| 离线核心规则 | `27/27` 通过 |
| Unity EditMode | `61/61` 通过，失败 `0` |
| Unity PlayMode | `49` 条中 `47` 通过、`2` 条既有跳过、失败 `0` |
| Windows x64 构建 | 成功 |
| 二十关构建版试玩 | 通过，`345` 次击杀、`4` 次首领击杀、`2851` 次真实武器射线开火、`335` 次拾取、`42` 次悬赏奖励、`88` 次超频爆裂、`9` 次爆裂击杀，重开清零 |
| 八随机种子 | `8/8` 通过，每个种子完成 20 关、`4` 次首领击杀，四把武器均实际使用 |
| 双进程联机 | 主机和客户端通过，拾取、切枪、开火、技能、结算和重开正常 |
| 界面巡检 | `33` 张 `1920×1080` 截图通过 |
| 三轮 1080p 性能采样 | 平均 `349.18 / 360.50 / 354.62 FPS`，P99 最高 `7.424ms`，最大帧时间 `22.070ms` |
| 最新日志扫描 | `187` 个日志和报告文件中，编译错误、Shader 错误、空引用、未处理异常和资源加载失败均为 `0` |
| 源码静态扫描 | `746` 个文件中冲突标记 `0`，源码无 TODO/FIXME |

性能采样的机器为 i9-12900H、RTX 3060 Laptop、16GB 内存，窗口 `1920×1080`。第一次采样出现过 `22.070ms` 的最大帧，后两次最大帧为 `7.970ms` 和 `6.118ms`。平均帧率很高，但最大帧还不能当作完全稳定，后续需要清场复测。

## 交付位置

最新程序：

`G:\AI work\GAME\BreachProtocolUnity\Builds\Windows\BreachProtocol.exe`

重点截图：

- `TestResults\UiShots\05_arena_hunter.png`
- `TestResults\UiShots\05g_supply_locker.png`
- `TestResults\UiShots\12_stage_16_split_bridge.png`
- `TestResults\UiShots\14_stage_18_service_trench.png`
- `TestResults\UiShots\15_stage_19_aegis_ring.png`
- `TestResults\UiShots\16_stage_20_eclipse_gate.png`

性能报告在 `TestResults\PerfUrpUpgrade\summary.txt`，种子报告在 `TestResults\SeedSoak\summary.txt`，界面巡检报告在 `TestResults\UiShots\ui_capture_report.txt`。

## 还没覆盖的部分

- 自动试玩仍带 `BOT_INVULNERABLE=1`，不能代替真人难度、手感和长时间试玩。
- 低、中、高画质只验证了参数和构建运行，没有逐档做完整肉眼对比。
- 反射探针只验证了运行和截图，没有逐关检查所有金属构件的反射是否自然。
- 局域网仍只验证了本机双进程，没有第二台实体电脑。
- 性能采样只覆盖这台机器和固定流程，不能外推到全部 20 关的复杂战斗。
- 本轮 URP 迁移没有调用 Agnes、Suno 或 Tripo。5 张 Agnes 贴图来自上一段已完成的生成，不重复计费。
