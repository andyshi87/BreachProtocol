# 场景贴片与 Blender 图形迭代记录

日期：2026-12-22  
工程：`G:\AI work\GAME\BreachProtocolUnity`  
范围：对局内场景装饰、透明贴片和 Blender 场景模型。本轮没有修改武器数值、关卡数据、联机协议、操作方式或存档格式，也没有切换 Unity 版本。

## 本轮目标

上一版对局已经加入墙面嵌板、警示带、能源塔、控制台和基础后处理，但墙面和地面仍有大片空白，墙边景观件的种类也偏少。本轮在现有工业战术风格上补三类内容：

1. 用本地脚本绘制无文字的原创透明贴片，给墙面和地面增加可读的检修标识、警示牌和导向符号。
2. 用 Blender 增加壁挂排风机、吊装检修灯和补给储物柜，填充高处、墙角和通道两侧的轮廓。
3. 把新增内容接入现有 `ArenaBuilder`、`WorldFactory` 和资源导入流程，并在真实构建里截图核对朝向、比例和遮挡。

## Agnes 状态与素材来源

本轮没有调用 Agnes。检查时，`AGNES_API_KEY`、`AGNES_API_TOKEN` 和 `APIHUB_AGNES_API_KEY` 都没有配置，之前的临时密钥文件也已经不存在。没有伪造生成记录，也没有改用其他付费接口。

新增的 5 张贴片全部由 `Tools/art/generate_scene_decals.py` 在本地绘制。图形只使用六边形、三角警示牌、箭头、货箱轮廓、色块和程序化噪点磨损，没有文字、没有外部图片、没有使用《三角洲行动》的官方截图、图标或宣传素材。此前检索到的公开资料只作为界面层级、低饱和配色和战术标识密度的风格参考。

后续如果本机提供 Agnes 密钥，可以继续用现有 `agnes-ai-generation` 工作流补生成墙面主视觉或场景概念图；生成结果仍需经过尺寸、透明通道和实机遮挡检查，不能直接当作完成资产。

## 新增透明贴片

生成脚本：`Tools/art/generate_scene_decals.py`  
资源目录：`Assets/Resources/Art/Decals/`  
原始记录：`ArtSource/Decals/manifest.json`、`ArtSource/Decals/decal_contact_sheet.jpg`

| 贴片 | 尺寸 | 用途 | 场景放置数量 |
| --- | --- | --- | ---: |
| `decal_maintenance.png` | 1024×512 | 检修徽记和诊断面板，放在南北墙主嵌板与东西墙嵌板上 | 4 |
| `decal_reactor_warning.png` | 1024×512 | 能量设备警示牌，放在反应堆和能源塔附近墙面 | 4 |
| `decal_route_arrow.png` | 1024×1024 | 地面推进箭头，沿中央平台两侧引导视线 | 4 |
| `decal_cargo_mark.png` | 1024×1024 | 货运识别章，放在东西两侧地坪 | 2 |
| `decal_access_chevrons.png` | 1024×256 | 连续导向条，放在南北墙高位和场地两端入口 | 6 |

贴片导入设置由 `BreachArtImporter.cs` 单独处理：纹理类型为 Default，开启 sRGB、Mipmap、Trilinear、Alpha Is Transparency 和 BC7／CompressedHQ，不改变原始 PNG。`WorldFactory.Decal` 使用 Standard 透明混合材质，关闭深度写入，渲染队列设为 Transparent+20，并根据用途给 0.10 至 0.22 的轻微自发光，保证阴影面仍能看清标识。

## 新增 Blender 模型

建模脚本：`Tools/blender/build_breach_models.py`  
预览目录：`ArtSource/BlenderPreviews/`  
资源目录：`Assets/Resources/Models/`

| 模型 | 三角面 | 材质槽 | 尺寸（宽×深×高，米） | 场景位置与数量 |
| --- | ---: | ---: | --- | --- |
| `wall_ventilation_fan.fbx` | 6,332 | 7 | 2.47×0.84×2.16 | 东西墙高位各 2 台，共 4 台；位于对应嵌板上方，不遮挡下方贴片 |
| `gantry_light.fbx` | 3,784 | 6 | 2.00×0.69×1.28 | 屋架下方 4 盏，位于中央平台两侧上方，灯面朝下 |
| `cargo_locker.fbx` | 5,612 | 9 | 3.10×1.14×2.35 | 南北墙左右两端各 1 组，共 4 组；柜门朝场内 |

三件模型都由现有 Blender 辅助函数建模，保留 Smart UV Project 自动 UV 和倒角曲面。`ModelLibrary.Spawn` 把它们映射到现有世界材质，挂载到 `Layers.TriggerZone`，并移除碰撞体。它们不加入 `GroundMask`，不参与导航网格，也没有改变玩家活动边界、敌人出生点、掩体和补给点。

排风机在 2.66 米高度挂在东西墙内侧，尺度为 0.56；吊装灯从 6.46 米高度向下悬挂，尺度为 0.74；补给柜放在南北墙两端，尺度为 0.62。模型与贴片、既有能源塔和控制台之间留有间距，实机截图中没有看到明显穿模。

## 接入位置

- `Assets/BreachProtocol/Runtime/World/ArenaBuilder.cs`
  - `Build()` 在原有建筑装饰之后调用 `BuildSceneDecals()`。
  - `BuildArtDirectionPass()` 末尾按模型是否存在分别生成排风机、吊装灯和补给柜。
  - `AddSceneDecal()` 统一创建 Quad、设置尺寸、朝向、材质和层级。
- `Assets/BreachProtocol/Runtime/Core/WorldFactory.cs`
  - 新增 `Decal()` 透明贴片材质缓存方法。
- `Assets/BreachProtocol/Editor/BreachArtImporter.cs`
  - 增加 `Decals/` 路径识别、贴片导入配置和 `NeedsApply()` 检查。
- `Assets/BreachProtocol/Runtime/Core/BuildUiCaptureRunner.cs`
  - 新增 `05e_art_details.png`、`05f_art_corner.png`、`05g_supply_locker.png` 三个巡检机位。
- `Assets/Tests/EditMode/ProjectAssetsEditModeTests.cs`
  - 模型验收从 11 个更新到 14 个。
  - 新增 5 张贴片的尺寸、sRGB、Mipmap、透明通道和 Alpha Is Transparency 检查。

## 实机截图

最新构建的巡检截图为 1920×1080，共 25 张，新增的三张如下：

| 截图 | 检查内容 | 结果 |
| --- | --- | --- |
| `TestResults/UiShots/05e_art_details.png` | 西北方向墙面贴片、吊装灯、远处景观件和地面箭头 | 贴片文字化图形清晰，吊装灯轮廓可辨，没有明显闪烁 |
| `TestResults/UiShots/05f_art_corner.png` | 西墙壁挂排风机、反应堆警示贴片和能源塔 | 排风机正确贴合墙面，警示贴片没有被风机遮住 |
| `TestResults/UiShots/05g_supply_locker.png` | 北墙西侧补给储物柜正面 | 柜门、顶部补给箱、状态灯和气瓶朝场内可见 |

原有截图也重新生成。`05_arena_hunter.png` 中能看到远处墙面导向条、地面推进箭头和两侧吊装灯；`05c_cover_blender.png` 中新增吊装灯位于掩体上方，没有进入第一人称准星区域。

## 验证结果

| 检查 | 结果 | 说明 |
| --- | --- | --- |
| 离线核心规则 | 27/27 通过 | 本轮没有改玩法规则 |
| Unity EditMode | 53/53 通过 | 包含 14 个 FBX 和 5 张贴片的导入验收 |
| Unity PlayMode | 39 条中 37 条通过、2 条跳过、失败 0 | 跳过项仍是 Input System 自带的两条 Windows 真实鼠标集成用例 |
| Windows x64 构建 | 成功 | 最新程序在 `Builds/Windows/BreachProtocol.exe` |
| 构建版十五关自动试玩 | 通过 | 211 次击杀、3 次首领击杀、156 次拾取，重开清零 |
| 界面自动巡检 | 25 张通过 | 新增 3 张场景细节图 |
| 构建目录大小 | `223,159,449` 字节 | 含新增模型和贴片 |
| 最新日志扫描 | 编译错误、Shader 错误、空引用、资源加载失败均为 0 | 扫描 `ui_capture.log` 与 `BuildSmoke/player.log` |

本轮只修改画面和资源导入，没有重跑八种子、双进程联机和三轮性能采样。上一轮已通过的联机协议和玩法规则没有改动，但本轮新增的 20 个透明 Quad 和 4 组新模型没有单独做性能采样，长帧表现需要后续用清场环境复测。

## 仍有的限制

- 新模型仍是静态风格化低模，没有骨骼动画、LOD 或手工精修 UV；它们用于远景和墙边景观，不承担近景角色交互。
- 贴片使用本地程序化绘制，视觉细节比正式手绘或生成素材简单。没有 Agnes 密钥时，不能把本地贴片称为 Agnes 生成结果。
- 贴片采用透明混合，透明物体仍会带来少量绘制开销。本轮没有测到明显的渲染异常，但没有单独做 GPU 时间分解。
- 墙面贴片主要集中在南北墙中部和东西墙嵌板，墙角、门框背面和屋顶仍保留较多程序化几何细节。
- 截图只能证明这些角度下的可见效果，不能代替真人长时间游玩时的视觉疲劳、亮度和遮挡验收。
