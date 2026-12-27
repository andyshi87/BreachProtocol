# MW67 角色与道具候选盘点报告

- 日期：2026-12-26
- 源素材：`D:\图形资产\MW67\三角洲人物模型`（只读，未改动任何文件）
- 产出目录：`G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\CharsProps`
- 目标工程：`G:\AI work\GAME\BreachProtocolUnity`（Unity 2022.3.62f3c1 + URP 14.0.12）
- 配套数据：`char_candidates.json`、`exported\`、`exported\Textures\`、`previews\`、`analysis\`、`scripts\`

本轮交给 Unity 的成品是 **4 个静态 FBX**（近战小刀 1 把 + 小型道具 3 件），均已完成导出回读自检，全部写在 `ArtSource` 下，没有复制进 `Assets/`，不会触发 Unity 重导入。7 套小兵与 5 个 Boss 源模型已做过探查，但按收尾要求没有导出。

> 版权提醒：MW67 为《三角洲行动》客户端提取素材，版权归原权利方所有，只能用于本地原型验证与内部评估，不得进入对外构建或发行包。

## 1. 可直接复制进 Unity 的导出件（4 个）

| 名称 | 类型 | 三角面 | 顶点 | Unity 本地尺寸 X宽 × Y高 × Z长（m） | 贴图 | 原点 / 朝向 |
| --- | --- | ---: | ---: | --- | --- | --- |
| `Melee_WaterInkKnife` | 近战小刀 | 6,504 | 6,526 | 0.066 × 0.118 × 0.720 | BaseColor + Normal + MRA（2048，3 张） | 握柄中心；刀尖沿本地 +Z 到 0.558m，柄尾 −0.162m |
| `Prop_Helmet_HeavyArmor216` | 重装头盔 | 6,494（源 8,119，减面 0.8） | 5,063 | 0.297 × 0.304 × 0.353 | BaseColor + Normal + M（2048，3 张） | 底面中心（Y=0 起）；直立 +Y，正面 +Z |
| `Prop_HelmetVisor216` | 面罩 / 挡片 | 228 | 236 | 0.258 × 0.176 × 0.143 | 无贴图（源材质槽即无图），纯色材质 | 底面中心（Y=0 起）；直立 +Y |
| `Prop_ShieldPlate` | 弧形护板小件 | 384 | 247 | 0.266 × 0.184 × 0.124 | 无贴图（源材质槽即无图），纯色材质 | 底面中心（Y=0 起）；直立 +Y |

尺寸说明：表中「Unity 本地尺寸」是按现有导出参数的轴向换算值（Blender X→Unity X、Blender Z→Unity Y、Blender −Y→Unity +Z），**未在 Unity 编辑器里实测**，导入后请以 Inspector 为准。

### 1.1 文件与贴图绝对路径

**`Melee_WaterInkKnife`**（FBX 1,626,076 字节）
- FBX：`G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\CharsProps\exported\Melee_WaterInkKnife.fbx`
- 预览：`G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\CharsProps\previews\Melee_WaterInkKnife.png`
- 底色（sRGB）：`...\exported\Textures\Melee_WaterInkKnife_BaseColor.png`（2048×2048，4,273,121 字节）
- 法线（切线空间，Non-Color）：`...\exported\Textures\Melee_WaterInkKnife_Normal.png`（2048×2048，2,935,254 字节）
- 遮罩 MRA（未接进 FBX 节点）：`...\exported\Textures\Melee_WaterInkKnife_MRA.png`（2048×2048，4,536,823 字节）
- 材质槽：`MW67_WaterInkKnife`（FBX 内已把底色与法线接进 Principled BSDF，金属度 0.8 / 粗糙度 0.32 只是占位值）

**`Prop_Helmet_HeavyArmor216`**（FBX 461,244 字节）
- FBX：`...\CharsProps\exported\Prop_Helmet_HeavyArmor216.fbx`
- 预览：`...\CharsProps\previews\Prop_Helmet_HeavyArmor216.png`
- 底色：`...\exported\Textures\Prop_Helmet_HeavyArmor216_BaseColor.png`（2048×2048，3,244,999 字节）
- 法线：`...\exported\Textures\Prop_Helmet_HeavyArmor216_Normal.png`（2048×2048，7,017,894 字节）
- 遮罩 M（未接线）：`...\exported\Textures\Prop_Helmet_HeavyArmor216_M.png`（2048×2048，5,171,601 字节）
- 材质槽：`MW67_Helmet216`

**`Prop_HelmetVisor216`**（FBX 35,356 字节）
- FBX：`...\CharsProps\exported\Prop_HelmetVisor216.fbx`；预览：`...\CharsProps\previews\Prop_HelmetVisor216.png`
- 材质槽：`MW67_HelmetVisor216`（纯色，无贴图；预览中为浅钢灰）

**`Prop_ShieldPlate`**（FBX 38,940 字节）
- FBX：`...\CharsProps\exported\Prop_ShieldPlate.fbx`；预览：`...\CharsProps\previews\Prop_ShieldPlate.png`
- 材质槽：`MW67_ShieldPlate`（纯色，无贴图；预览中为浅钢灰）

四张预览的 2×2 拼图：`...\CharsProps\previews\chars_props_sheet.png`。

### 1.2 导出时做过什么

- 小刀源件 `staging\水墨小刀\小刀.fbx` 是单网格 `mesh_360`（6,526 顶点 / 6,504 三角面，无骨骼无动画，4 套 UV：`uv_0`～`uv_3`），长轴沿源 X 轴、刀尖在 −X 端，整体悬在 Z≈409 处。导出时旋转并缩放 0.0461095，总长从 15.615 单位归一到 0.72m，握柄中心（距刀尖 77.5% 处）归零，刀尖朝 Blender −Y，没有减面。
- 头盔、面罩、护板取自 `小兵7个.fbx` 的网格，按骨架归属取出、应用世界矩阵、原点落到底面中心。头盔用 Decimate（Collapse，ratio 0.8）从 8,119 减到 6,494 三角面；面罩、护板未减面。三件都重建了干净材质，只保留一张 Principled 节点。
- FBX 导出参数与项目 `Tools\blender\build_breach_models.py` 的 `export_model` 保持一致：`axis_forward=-Z`、`axis_up=Y`、`apply_unit_scale=True`、`apply_scale_options=FBX_SCALE_UNITS`、`bake_space_transform=True`、`mesh_smooth_type=FACE`、`use_tspace=True`、`path_mode=AUTO`、`embed_textures=False`。
- 回读自检：`scripts\verify_exports.py` 重新导入 4 个 FBX，均为 1 个网格 / 0 骨架，面数、顶点、包围盒与导出记录一致；小刀与头盔的 BaseColor、Normal 相对路径在 `exported\Textures\` 下可解析（2048×2048）。明细在 `analysis\verify_exports.json`。

### 1.3 挂点与导入建议

**小刀挂到 `EnemyController` 的近战挂点**
- 现有近战物挂在 `MeleeRightMount`（`MeleeRightRig` 的子物体，父 Rig 带 `Euler(-38, -12, 0)` 旋转）。`FlameRaider` 目前用 4 个程序化方块件：`FlameBladeBody`（长 0.62m）、`FlameBladeSpine`、`FlameBladeGuard`、`FlameBladeHilt`。
- 替换做法：在 `BuildMeleePresentation` 的 FlameRaider 分支里，把这 4 个子物体换成实例化的 `Melee_WaterInkKnife`，起始值建议 `localPosition = (0.02f, 0.03f, 0.02f)`、`localRotation = Quaternion.Euler(8f, 0f, 0f)`、`localScale = Vector3.one`。小刀自身已带握柄中心原点和 0.72m 长度，刀身宽 0.118m 对应原方块刃的 0.14m，厚度 0.066m（原 0.02m），视觉上更宽更实。若想和原 0.62m 刃身等长，可把 `localScale` 设 0.86 左右。
- 想保留原来的发光刃做蓄力/受击态，可以两套并存，按状态切换 `SetActive`；程序化的 `FlameBladeGuard` 细长亮条也可以留作护手灯带。
- 别的小型道具没有现成挂点：头盔适合放补给点/展台（高度 0.30m，底面中心原点，直接落在地面或台面上）；面罩（0.26m 宽）与护板（0.27m 宽）可当纯色掩体装饰或挂墙件。

**Unity 导入设置**
- 模型：Scale Factor 1，Bake Axis Conversion 不用额外勾选（轴向已按现有管线烘焙），Read/Write 关，Optimize Mesh 可开，Import Cameras/Lights 关，Generate Colliders 关（这 4 件都不带碰撞体，需要碰撞请另挂简化 Box/Sphere）。
- 贴图：BaseColor 用 sRGB；Normal 的 Texture Type 选 Normal map（切线空间）；MRA 的 sRGB 关掉，按需要读通道。三张 2048 贴图在 `exported\Textures\`，建议按画质档压到 1024 或 512（BC7 或 ASTC），Mipmap 开，不用 Read/Write。
- MRA 通道含义（R=金属度、G=粗糙度、B=AO）是通用假设，**未核对源引擎的通道定义**，接入时以实际观感校正。
- 材质重挂：4 个 FBX 的材质槽是 `MW67_*` 前缀，现有 `ModelLibrary` 的 `armor/fabric/mark` 关键字匹配不到它们。建议在 `ModelLibrary` 里加一条显式分支（按 `MW67_` 前缀或按这三个材质名），用 URP/Lit 或项目现有世界材质重建：小刀给金属度/光滑度高一点并保留法线；头盔按布面+硬壳处理；面罩与护板给纯色即可。
- 小刀留了 4 套 UV，Unity 默认只取 uv0；其余 3 套如果确认没有光照图用途，可以在 Blender 里删掉再导一次，能省一点体积。

## 2. 源素材盘点（已探查，未导出）

### 2.1 小兵：`干员+boss+小兵模型\小兵模型\小兵7个.fbx`

- 152.86MB，13 个网格、9 套骨架，185,491 顶点 / 224,500 三角面，**0 个动作**。
- 22 张 2048×2048 贴图打包在 FBX 内，`干员+boss+小兵模型\小兵模型\textures\` 下有同名散图（TGA/PNG，C/N/M/MRA 后缀）。
- 骨骼为 Mixamo 风格（`Root, Hips, Spine, Spine1, Spine2, RightShoulder, RightArm, RightHand, Weapon_RightHand_Joint…`），与现有 `EnemyController` 查找的 `Arm.R / Arm.L / Arm.R_end / Arm.L_end` 不一致。
- 各变体按骨架归属汇总：

| 骨架 | 变体说明 | 骨骼 | 三角面 | 身高（m） | 站位 X 范围（m） |
| --- | --- | ---: | ---: | ---: | --- |
| `DT_FireFlamer_01_3P_HD.ao` | 火焰喷射兵（全身） | 101 | 20,227 | 1.821 | −0.70 ～ 0.70 |
| `DT_RPGer_01_3P_HD` | 火箭筒兵（全身） | 101 | 24,246 | 2.031 | −10.72 ～ −9.33 |
| `DT_Shield_01_3P_HD.ao` | 盾兵（全身 22,735 + 弧面小件 384） | 101 | 23,119 | 1.823 | −4.32 ～ −2.92 |
| `DT_sniper_01_3P_HD.ao` | 狙击手（全身） | 101 | 23,125 | 1.801 | −2.58 ～ −1.18 |
| `HS_FireFlamer_01_3P_HD.ao` | 火焰兵头盔变体（全身） | 101 | 17,729 | 1.824 | −7.52 ～ −6.12 |
| `M_DT_Heavy_Armor_215_3P_HD.ao` | 重甲 215（全身 39,842 + 腿挂骨架件 1,952） | 101 | 41,794 | 1.800 | −5.97 ～ −4.73 |
| `M_HS_Heavy_Armor_216_3P_HD.ao` | 重甲 216（全身 29,194 + 半身甲 9,623） | 149 | 38,817 | 1.822 | −0.69 ～ 0.70 |
| `M_Head_Head_Helmet_Heavy_Armor_216_3P_HD.ao` | 重甲 216 头盔附件（头盔 8,119 + 面罩 228） | 3 | 8,347 | — | −0.15 ～ 0.13 |
| `Raid_DT_FixedBody_01_3P_HD` | 固定体全身兵 | 101 | 27,096 | 1.814 | −8.94 ～ −7.55 |

两个注意点：`Heavy_Armor_216` 与 `DT_FireFlamer` 占同一个站位（X≈−0.7～0.7），两者在 FBX 里是重叠的，拆分要按 `parent` 骨架归属取网格，别按坐标取；`215` 的腿挂件（`M_DT_Heavy_Armor_215_3P_HD.mo.001`，1,952 面）包围盒里有离群顶点（0.64×0.52×0.69m 里只占底部一小段），不适合当独立道具，已放弃导出。

### 2.2 Boss：`干员+boss+小兵模型\boss模型\`

| 中文名 | 源文件 | 大小 | 三角面 | 网格 | 骨架（骨骼数） | 动作 | 尺寸 宽×深×高（m） |
| --- | --- | ---: | ---: | ---: | --- | ---: | --- |
| 渡鸦 | `渡鸦\渡鸦.fbx` | 39.92MB | 59,947 | 6 | `M_DT_BOSS05_3P_HD.ao`（133） | 0 | 1.392 × 0.469 × 1.827 |
| 雷斯 | `雷斯\leisi.fbx` | 77.73MB | 57,617 | 5 | `M_Reis_220_3P_HD.ao`（113） | 0 | 1.393 × 0.542 × 1.847 |
| 博士 | `博士\boshi.fbx` | 69.27MB | 43,382 | 5 | `M_HS_Romytheus_3P_HD.ao`（91） | 0 | 1.395 × 0.476 × 1.805 |
| 赛医德 | `赛医德\saiyide.fbx` | 62.65MB | 52,874 | 3 | `M_DT_Maurice_205_3P_HD.ao`（75） | 0 | 1.394 × 0.524 × 1.808 |
| 老太 | `老太\laotai.fbx` | 81.67MB | 47,064 | 5 | `F_HS_BOSS03_HD.ao`（75） | 0 | 1.324 × 0.438 × 1.820 |

- 五个 Boss 全部 0 个内置动作，骨骼同为 Mixamo 风格；FBX 内打包 6～11 张 2048 贴图，材质槽为 `材质` / `材质.00x`。
- 每个 Boss 目录另有 `textures\` 子目录（各约 70 个文件，里面大量是五个角色共用的重复贴图，像合集乱倒的），重挂材质时优先用 FBX 自带的打包贴图即可。
- 与现有基线相比：源身高 1.80～1.85m，现有 `boss_storm_marshal` 2.27m（19,700 面），要乘 1.23～1.26 才够高；源模型呈张臂姿态（宽约 1.39m），缩放后横向约 1.7m，比现有 Boss 的 1.37m 宽不少。

### 2.3 压缩包与未探查项

- `水墨小刀.zip`（11.68MB）已解出到 `staging\水墨小刀\`：`小刀.fbx`（492,652 字节）、`小刀.obj`（777,141 字节）与 3 张 2048×2048 贴图（底色 `00000002A34BA570.png`、法线 `00000002A34B3720.png`、MRA `00000002A34B7950.png`）。`小刀.obj` 未使用。
- `水墨云图.zip`（263.6MB）：只核对了中央目录，含 `水墨云图无骨骼\水墨云图.fbx`（5.66MB）、`水墨云图.blend`（104.6MB）、`.obj`、`.stl` 及贴图。**未提取、未探查**。
- `基础干员（无深蓝）.zip`（2,033MB）、`蚀金玫瑰.zip`（1,288MB）：只核对了中央目录，未解压。前者是各干员 `TEX\*.png`，后者是 `M_Kai_Subrosa_S_006_*` 系列贴图。
- `潮汐监狱3D行走软件\` 只有 `监狱3D行走地图.exe` 与赠品 PDF，没有模型文件，exe 未执行。

## 3. 推荐映射、缩放与接入前置条件

映射依据是文件名语义、骨架数量/面数与游戏里的 `EnemyKind` / `BossPattern` 枚举；**外观契合度没有逐个渲染确认，属于建议**。

### 3.1 小兵 → 敌人种类

游戏非 Boss 的 `EnemyKind`：`Assault`、`Rifleman`、`Heavy`、`FlameRaider`、`FrostBruiser`、`ShockStalker`。现有基线身高：`enemy_assault` 2.14m、`enemy_melee` 2.132m。

| 游戏种类 | 候选骨架 | 三角面 | 源身高（m） | 对齐 2.14m 的缩放 | 优先级 |
| --- | --- | ---: | ---: | ---: | --- |
| `FlameRaider` | `DT_FireFlamer_01_3P_HD` | 20,227 | 1.821 | 1.18 | 高（同名直配，右手长刃可换小刀） |
| `Assault` | `DT_RPGer_01_3P_HD` | 24,246 | 2.031 | 1.05 | 高 |
| `Rifleman` | `DT_sniper_01_3P_HD` | 23,125 | 1.801 | 1.19 | 中 |
| `Heavy` | `M_HS_Heavy_Armor_216_3P_HD`（全身 + 半身甲） | 38,817 | 1.822 | 1.17 | 高（面数需减到 2.5 万以内） |
| `Heavy` 备选 | `M_DT_Heavy_Armor_215_3P_HD` | 41,794 | 1.800 | 1.19 | 中（面数最多） |
| `Heavy` 精英 / 盾卫 | `DT_Shield_01_3P_HD` | 23,119 | 1.823 | 1.17 | 低（可做持盾重装变体） |
| `FrostBruiser` | `HS_FireFlamer_01_3P_HD` | 17,729 | 1.824 | 1.17 | 低（仅体型可借，主题不贴合） |
| `ShockStalker` | `Raid_DT_FixedBody_01_3P_HD` | 27,096 | 1.814 | 1.18 | 低 |

### 3.2 Boss → `BossPattern`

游戏四个首领位：破城者 `Breacher`、熔核主宰 `MoltenOverlord`、天穹执政官 `StormMarshal`、星蚀典狱长 `EclipseWarden`。

| 游戏首领位（建议） | 候选 | 骨骼 / 网格 / 三角面 | 源身高（m） | 对齐 2.27m 的缩放 | 备注 |
| --- | --- | --- | ---: | ---: | --- |
| 星蚀典狱长 | 渡鸦 | 133 / 6 / 59,947 | 1.827 | 1.24 | 骨架最全，贴图含 Coat，暗色主题 |
| 破城者 | 雷斯 | 113 / 5 / 57,617 | 1.847 | 1.23 | 骨数第二，贴图含 Overcoat，偏重装 |
| 熔核主宰 | 博士 | 91 / 5 / 43,382 | 1.805 | 1.26 | 面数最低，学者型 |
| 天穹执政官 | 老太 | 75 / 5 / 47,064 | 1.820 | 1.25 | 唯一女性骨架（`F_` 前缀） |
| 备选 / 第五人 | 赛医德 | 75 / 3 / 52,874 | 1.808 | 1.26 | 网格最整，可顶替任意一位 |

### 3.3 接入前置条件（小兵与 Boss 都没解决）

1. **动画（0 个）**：所有角色 FBX 无内置动作；`EnemyController` 按 `PlayVisualClip("Idle"/"Run"/"Fire"/"Hit")` 查片段。要么在 Unity 里用 Humanoid 重定向现有基线模型的 4 段动画，要么另做动作。
2. **骨骼命名**：现有近战逻辑查 `Arm.R / Arm.L / Arm.R_end / Arm.L_end`，`ModelLibrary` 与 `EnemyController` 还依赖现有 12 骨骼结构；MW67 是 Mixamo 风格，需加名字映射表，或在 Blender 里改骨名/重定向。
3. **材质槽**：MW67 槽名是 `材质` / `材质.00x`，`ModelLibrary` 按 `armor/fabric/mark` 关键字匹配，全部不命中，必须重挂。
4. **面数**：小兵单个 1.77～4.18 万面、Boss 4.34～5.99 万面，现有基线是 1.56～1.97 万面；接入前要 Decimate（Boss 目标 ≤2.5 万面，与现有 `boss_storm_marshal` 1.97 万面同量级）。
5. **尺寸**：按上表放大 1.05～1.26 倍；缩放后横向偏宽，需微调碰撞体或收臂。

## 4. 复现脚本与自检

| 脚本（`CharsProps\scripts\` 与 `analysis\`） | 用途 |
| --- | --- |
| `analysis\_inspect_fbx.py` | 通用 FBX 探查（面数、骨架、动作、材质/贴图、包围盒），输出 `analysis\*.json` |
| `analysis\_bounds_by_object.py` | 统计 `小兵7个.fbx` 逐网格包围盒与骨架归属 → `analysis\soldiers7_bounds.json` |
| `analysis\_knife_axis_profile.py` | 小刀沿长轴的截面分布（定位刀尖与握柄） |
| `scripts\export_knife.py` | 小刀重定向/缩放/重建材质/导出 FBX/渲染预览 → `analysis\export_knife_record.json` |
| `scripts\export_props.py` | 头盔（减面 0.8）、面罩、护板拆件/归零/重建材质/导出/预览 → `analysis\export_props_record.json` |
| `scripts\verify_exports.py` | 4 个 FBX 回读自检 → `analysis\verify_exports.json`（4/4 通过） |
| `scripts\build_candidates_json.py` | 汇总生成 `char_candidates.json` 与 `previews\chars_props_sheet.png` |

自检结果：`verify_exports.json` 中 4 件均为 1 网格 / 0 骨架，三角面、顶点、包围盒与导出记录一致，小刀与头盔贴图路径可解析。**未做**：Unity 内导入与渲染实测、小兵/Boss 的导出/减面/动画处理/预览。

## 5. 版权与使用限制

MW67（含「三角洲行动」角色、Boss、小刀与贴图）是第三方游戏的提取素材，版权归原权利方所有。这里只把它们当本地原型候选：可以放在 `ArtSource` 里做对比、试装与内部验证，**不要复制进 `Assets/` 的正式资源目录，不要进构建包，也不要对外分发**。正式发行前，需要用原创或已获授权的美术资源替换。
