# MW67 素材盘点与 P1 选关背景、材质、拓扑参考报告

生成日期：2026-12-26　｜　负责范围：贴图、HDRI、攻略/地图文档（不含 3D 模型与角色模型，那些由 A、B 子代理负责）

版权提醒：本文引用的贴图、截图、地图与文档均来自《三角洲行动》提取素材（D:\图形资产\MW67），仅限本地原型验证和关卡参考，不能公开发行或商用。本轮对源目录只读，未改动、未删除任何源文件，未运行源目录里的 exe/apk，未解析 `.bin`，也未写入 `Assets\`。

---

## 一、现状梳理

### 1. 素材总量（已核实）

D:\图形资产\MW67 共 1216 个文件，约 88.9 GB。

| 扩展名 | 数量 | 大小 | 说明 |
|---|---|---|---|
| .blend | 43 | 56941.9 MB | 场景模型，由 A 代理负责 |
| .zip | 8 | 22513.0 MB | 压缩包，未解压大包 |
| .tga | 557 | 5335.6 MB | 角色/装备贴图，536 张 2048×2048 |
| .fbx | 31 | 2121.7 MB | 模型，由 B 代理负责 |
| .png | 404 | 2013.4 MB | 角色/装备贴图，373 张 2048×2048 |
| .blend1 | 22 | 510.1 MB | Blender 备份 |
| .docx | 55 | 352.7 MB | 攻略 53 份 + 熟图神器使用教程 2 份 |
| .hdr | 11 | 261.0 MB | 3 种去重 HDRI |
| .mp4 | 1 | 242.4 MB | 教程视频 |
| .exe / .apk | 各 1 | 213.0 / 123.6 MB | 潮汐监狱软件，未运行 |
| .7z | 1 | 204.2 MB | 未解压 |
| .pdf | 59 | 105.3 MB | 攻略 53 份 + 赠品地图 3 份 ×2 处副本 |
| .dds | 15 | 30.0 MB | 仅麦晓雯_水墨云图目录 |
| .bin | 6 | 68.3 MB | 文件头 MDDB，未逆向 |

图片类共 987 张：PNG 404、TGA 557、DDS 15、HDR 11。按目录与尺寸看，全部位于 `三角洲人物模型\` 目录树，属于干员皮肤、BOSS、小兵与装备贴图。PNG 尺寸分布为 2048² 373 张、1024² 20 张、512² 6 张、2560×1440 3 张、4096² 2 张；TGA 为 2048² 536 张、512² 18 张、4096² 2 张、1024² 1 张；DDS 为 2048² 9 张、1024² 6 张。

**结论：MW67 没有现成的环境 PBR 材质包，也没有地图/建筑外置贴图。** 地图侧可用的是 PDF/DOCX 里的俯视图、结构图和实机点位截图。

### 2. 现有工程选关背景核对（已核实）

代码位置：`Assets\BreachProtocol\Runtime\UI\CampaignTerminalPanel.cs` 第 421 行 `StageBackdropPath(int stageIndex)`。背景经 `UiFactory.LoadSprite` 从 `Resources` 按无扩展名路径加载，文件在 `Assets\Resources\Art\...\*.png`（现有场景背景多为 2048×1152）。

核对修正：主线程之前说「6～15 关共用 FoundryArena」，实际代码不是这样。1～10 关按 6 张图循环轮换；11～15 关又重复了其中 5 张：

| 关卡 | Resources 路径（不含扩展名，实际文件为 Assets\Resources\<路径>.png） | 备注 |
|---|---|---|
| 1 | Art/Scenes/ArenaPass3Reference | 6 张循环的第 1 张 |
| 2 | Art/Scenes/ArenaCombatLanes | 6 张循环的第 2 张 |
| 3 | Art/Spare/Scenes/RailDepotArena | 6 张循环的第 3 张 |
| 4 | Art/Spare/Scenes/CryoPumpStation | 6 张循环的第 4 张 |
| 5 | Art/Scenes/ArenaKeyart | 6 张循环的第 5 张 |
| 6 | Art/Spare/Scenes/FoundryArena | 6 张循环的第 6 张 |
| 7 | Art/Scenes/ArenaPass3Reference | 与第 1 关相同 |
| 8 | Art/Scenes/ArenaCombatLanes | 与第 2 关相同 |
| 9 | Art/Spare/Scenes/RailDepotArena | 与第 3 关相同 |
| 10 | Art/Spare/Scenes/CryoPumpStation | 与第 4 关相同 |
| 11 | Art/Spare/Scenes/RailDepotArena | 与第 9 关相同（相邻重复） |
| 12 | Art/Spare/Scenes/CryoPumpStation | 与第 10 关相同（相邻重复） |
| 13 | Art/Spare/Scenes/FoundryArena | 与第 6 关相同 |
| 14 | Art/Scenes/ArenaCombatLanes | 与第 2、8 关相同 |
| 15 | Art/Scenes/ArenaKeyart | 与第 5 关相同 |
| 16 | Art/Spare/Scenes/Stage16SplitBridge | 独立背景 |
| 17 | Art/Spare/Scenes/Stage17CornerFoundry | 独立背景 |
| 18 | Art/Spare/Scenes/Stage18ServiceTrench | 独立背景 |
| 19 | Art/Spare/Scenes/Stage19AegisRing | 独立背景 |
| 20 | Art/Spare/Scenes/Stage20EclipseGate | 独立背景 |
| default | Art/Spare/Scenes/CryoPumpStation | 兜底 |

重复情况：
- 第 11 关与第 9 关同为 RailDepotArena，相邻重复。
- 第 12 关与第 10 关同为 CryoPumpStation，相邻重复。
- 第 13 关与第 6 关同为 FoundryArena，第 14 关与第 2、8 关同为 ArenaCombatLanes，第 15 关与第 5 关同为 ArenaKeyart。
- 只有第 16～20 关各有独立背景。

### 3. 攻略与地图文档（已核实）

- `攻略教学\攻略pdf版` 53 份 PDF，`攻略教学\攻略word版` 53 份同名 DOCX；另有 `三角洲熟图神器` 下 2 份使用教程 DOCX 与 1 个 242MB 教程视频。
- 赠品地图 PDF 3 份（`潮汐监狱3D行走软件\赠品\`，`三角洲人物模型\赠品\` 下有同名副本）：`监狱全地图共8层.pdf`（9 页，第 2～9 页各 1 张 4096×4096 楼层图）、`巴别塔全彩结构图.pdf`（5 页，1247×1150）、`【航天基地】-北极星跑刀课堂.pdf`（11 页，2048×1166）。
- 关键攻略 PDF 内嵌图数量：大坝刷红 18 页（约 612 次嵌图索引，本轮从该攻略的 PDF 与 DOCX 共筛出 35 张有效候选，缩略表抽样 16 张）、长弓溪谷 25 页、巴克什藏宝箱 8 页、航天基地露天刷卡 3 页 6 张、巴别塔免保 7 页 13 张、拉闸撤离 9 页 13 张、新人入门 25 页。BOSS 攻略目录下有老太（航天基地）、雷斯、渡鸦、赛伊德、罗米修斯博士与蓝鹰直升机等攻略。
- 已提取各文档文字原文，用于核对分区名称与机制（大坝、长弓、巴克什、航天基地、潮汐监狱的分区与规则见后文拓扑参考）。

### 4. 当前主要短板

- 选关背景复用严重：2～15 关中大量关卡共享同一张图，11/12 关甚至与上一关相邻重复，选关卡片缺乏辨识度。
- 没有环境 PBR 材质来源：角色贴图再多也不能直接变成地面/墙板材质；若 P1 要提升场景质感，只能走程序化材质、现有工程贴图或另找有授权的环境材质。
- 文档信息密度高但图形化不足：俯视图和实机截图都在 PDF/DOCX 里，主工程无法直接读取；本轮已拆出 24 张俯视图和 15 张缩略对照表。

---

## 二、开发方案（本轮素材到 P1 的接入顺序）

按优先级排：

1. **P1-A：替换第 2～15 关背景（最高优先级，本轮直接交付）**
   - 用 `stage_backdrops\` 的 12 张 1280×720 PNG 覆盖当前重复背景。建议映射见下表；13 雷达井与 14 外环指挥廊可先从 `stage_backdrops\backup\` 补 2 张，或者复用 10、11 两张。
   - 接入方式建议：拷入 `Assets\Resources\Art\MW67\`，在 `StageBackdropPath` 中替换为 `Art/MW67/<文件去掉扩展名>`；保持 `UiFactory.LoadSprite` 与 `SceneSpriteCache` 不变。12 张 PNG 合计约 10.0MB，按现有单张背景 1.7～2.5MB 的体量估算，加载端不会成为瓶颈。
   - 风险：我只能按像素统计与来源选图，没有目检；图里若带 HUD、水印或红字，请主线程用看图工具筛掉，用 `backup\` 替换或让我再选。

2. **P1-B：6 段 54×45m 骨架拓扑（设计参考，第二轮落地）**
   - 见下文第四节。它只给布局建议与 MW67 参考依据，不修改现有 `ArenaBuilder` 或 `StageLayoutVariant`。

3. **P2：材质与 HDRI（按需）**
   - 环境 PBR 无从 MW67 获取，不硬凑。
   - `materials\` 导出了 17 张小兵/装备贴图（512×512），供 P3 角色/装备参考或 B 代理核对配色，不适合当环境材质。
   - HDRI 3 种已定位并给了相对亮度统计，是否用来做室内反射测试由主线程看过后决定，未拷入工程。

4. **P2：俯视图/结构图接入关卡编辑器参考**
   - `topdown\` 24 张（2048×2048 或 2048×1166 / 1247×1150）可作为 6 段骨架布局与房间命名的视觉依据。文件较大，建议只放在 ArtSource 参考目录，不进 `Assets\Resources`。

---

## 三、实施与验证

### 1. 背景筛选过程

- 扫描了 12 份攻略 PDF 与 6 份 DOCX（大坝刷红、航天燃料、航天刷卡、拉闸撤离、抽屉柜、巴别塔、大坝红狼/极速摸卡/房卡/露天刷卡、老太 BOSS 攻略；另含长弓与巴克什备选），共读出 1236 条满足宽高比与尺寸的嵌图记录。
- 过滤规则：宽 ≥900、高 ≥500、宽高比 1.50～2.20；16×16 灰度哈希去重；排除白底占比 >24%、颜色数 <100、边缘密度 <5.5、平均亮度 <24 或 >195 的图。
- 对通过的 75 张候选，计算亮度均值/分位、白/黑像素占比、HSV 饱和度、边缘密度、颜色桶数、拉普拉斯方差（清晰度）、红色标注占比、上下区域亮度与对称度；再对 11 张短名单做 ASCII 灰度轮廓粗看，确认不是纯文字/纯色块后，选出 12 张正式图与 10 张备选。

**验证结果**：12 张正式图全部为 1280×720 PNG，单张 697～1008KB，合计 10.0MB；10 张备选 7.5MB；均来自 `航天火箭燃料刷新点汇总`、`大坝的刷红点位汇总`、`极速摸卡流大坝房卡刷新点位汇总`、`老太（德穆兰）BOSS 攻略` 四类点位攻略文档。白色像素占比 0～0.01，红色标注占比 ≤0.86%，拉普拉斯方差 643～1900，平均亮度 52～85，饱和度 16～55（均为冷灰/暗灰/蓝灰工业调）。

**未验证**：上面所有图的画面内容我都没有真正看过；是否含 HUD/水印/小字，以及构图能否直接当卡片背景，需要主线程目检确认。

### 2. 正式选关背景 12 张（stage_backdrops\）

| 文件（stage_backdrops\） | 候选编号 | 来源 PDF 与定位 | 原图 | 尺寸/大小 | 像素指标 | 建议关卡与主题 |
|---|---|---|---|---|---|---|
| mw67_backdrop_01_spacefuel.png | #0024 | 【三角洲行动】航天火箭燃料刷新点汇总 · p1/xref14 | 1080x664 | 1280×720 / 990KB | S100.0 mean52.1 sat46.9 lap932 red0.0003 | 第2关「冷却泵站」 |
| mw67_backdrop_02_dam.png | #0001 | 【三角洲行动】大坝的刷红点位汇总 · p1/xref122 | 1080x555 | 1280×720 / 780KB | S98.0 mean56.6 sat22.3 lap1365 red0.001 | 第3关「货运栈桥」 |
| mw67_backdrop_03_dam.png | #0004 | 【三角洲行动】大坝的刷红点位汇总 · p1/xref154 | 1080x554 | 1280×720 / 857KB | S98.0 mean60.2 sat22.1 lap1514 red0.0004 | 第4关「熔切车间」 |
| mw67_backdrop_04_dam.png | #0010 | 【三角洲行动】大坝的刷红点位汇总 · p1/xref217 | 1080x555 | 1280×720 / 817KB | S98.0 mean64.5 sat23.2 lap1287 red0.0006 | 第5关「破城者」 |
| mw67_backdrop_05_dam.png | #0006 | 【三角洲行动】大坝的刷红点位汇总 · p1/xref175 | 1080x560 | 1280×720 / 855KB | S84.0 mean53.5 sat32.2 lap1474 red0.0005 | 第6关「深层管廊」 |
| mw67_backdrop_06_spacefuel.png | #0025 | 【三角洲行动】航天火箭燃料刷新点汇总 · p1/xref34 | 1080x660 | 1280×720 / 931KB | S114.0 mean68.9 sat49.5 lap966 red0.0 | 第7关「反应堆外壁」 |
| mw67_backdrop_07_dam.png | #0012 | 【三角洲行动】大坝的刷红点位汇总 · p1/xref240 | 1080x534 | 1280×720 / 827KB | S98.0 mean62.1 sat24.0 lap1900 red0.0007 | 第8关「磁场装卸区」 |
| mw67_backdrop_08_dam.png | #0007 | 【三角洲行动】大坝的刷红点位汇总 · p1/xref18 | 1080x555 | 1280×720 / 697KB | S98.0 mean58.6 sat36.6 lap1028 red0.0013 | 第9关「熔核前廊」 |
| mw67_backdrop_09_dam.png | #0002 | 【三角洲行动】大坝的刷红点位汇总 · p1/xref129 | 1080x558 | 1280×720 / 797KB | S83.0 mean58.5 sat16.5 lap1114 red0.001 | 第10关「熔核主宰」 |
| mw67_backdrop_10_damfast.png | #0030 | 【三角洲行动】极速摸卡流大坝房卡刷新点位汇总 · p1/xref240 | 1080x667 | 1280×720 / 1008KB | S84.0 mean52.6 sat27.9 lap759 red0.0086 | 第11关「断轨枢纽」 |
| mw67_backdrop_11_spacefuel.png | #0026 | 【三角洲行动】航天火箭燃料刷新点汇总 · p1/xref66 | 1080x660 | 1280×720 / 980KB | S114.0 mean61.8 sat55.4 lap851 red0.0018 | 第12关「低温泵环」 |
| mw67_backdrop_12_bossspace.png | #0056 | 【三角洲行动】BOSS老太德穆兰攻略 新手必看 · p1/xref56 | 1080x618 | 1280×720 / 734KB | S112.0 mean84.5 sat51.3 lap643 red0.0011 | 第15关「天穹执政官」 |

逐张理由（简述）：
- 01 与 11（航天燃料图）：冷灰蓝暗场景，适合冷却泵站、低温泵环两关。
- 02～05、07～09（大坝刷红图）：低饱和暗灰工业场景，清晰度高，覆盖货运栈桥、熔切车间、破城者、深层管廊、磁场装卸区、熔核前廊、熔核主宰。
- 06（航天燃料图）：灰绿叶调、结构层次多，做反应堆外壁。
- 10（大坝极速摸卡图）：暗灰复杂场景，做断轨枢纽。
- 12（老太 BOSS 图）：蓝灰较亮、画面开阔，做最终关天穹执政官。

总览缩略表：`sheets\stage_backdrop_candidates_sheet.png`（3 列 × 4 行，每格带文件、建议关卡与指标）。

### 3. 备选 10 张（stage_backdrops\backup\）

| 文件（stage_backdrops\backup\） | 候选编号 | 来源 | 尺寸/大小 | 指标 | 建议用途 |
|---|---|---|---|---|---|
| backup_01_dam.png | #0020 | 【三角洲行动】大坝的刷红点位汇总.pdf | 1280×720 / 804KB | S88.0 mean59.2 sat17.1 lap924 | 备选：13 雷达井、14 外环指挥廊，或替换任一工业关；暗灰低饱和 |
| backup_02_dam.png | #0014 | 【三角洲行动】大坝的刷红点位汇总.pdf | 1280×720 / 772KB | S98.0 mean63.4 sat21.2 lap1289 | 备选：13 雷达井、14 外环指挥廊，或替换任一工业关 |
| backup_03_dam.png | #0008 | 【三角洲行动】大坝的刷红点位汇总.pdf | 1280×720 / 816KB | S98.0 mean57.0 sat18.9 lap935 | 备选：13 雷达井、14 外环指挥廊，或替换任一工业关 |
| backup_04_bossspace.png | #0057 | 【三角洲行动】BOSS老太德穆兰攻略 新手必看.pdf | 1280×720 / 785KB | S80.0 mean97.8 sat64.6 lap761 | 备选：10 熔核主宰，或替换 15 天穹执政官 |
| backup_05_babylon.png | #0035 | 【三角洲行动】通过地图看巴别塔免保点位教程.pdf | 1280×720 / 609KB | S81.0 mean56.0 sat48.8 lap658 | 备选：14 外环指挥廊（暖褐室内大厅色调；来源为巴别塔地图教程，需先确认是实机还是地图截图） |
| backup_06_babylon.png | #0037 | 【三角洲行动】通过地图看巴别塔免保点位教程.pdf | 1280×720 / 760KB | S81.0 mean55.2 sat93.9 lap613 | 备选：14 外环指挥廊（来源为巴别塔地图教程，需先确认是实机还是地图截图） |
| backup_07_evac.png | #0027 | 【三角洲行动】全地图拉闸撤离机制汇总.pdf | 1280×720 / 630KB | S67.0 mean49.3 sat26.3 lap767 | 备选：13 雷达井（暗灰场景；来源为拉闸机制图，需先确认是实机还是地图截图） |
| backup_08_longbow.png | #0048 | 【三角洲行动】长弓溪谷露天大红点位汇总.pdf | 1280×720 / 798KB | S95.0 mean135.1 sat62.8 lap627 | 备选：室外/外围替换图（来源长弓溪谷，暖色偏亮） |
| backup_09_longbow.png | #0051 | 【三角洲行动】长弓溪谷露天大红点位汇总.pdf | 1280×720 / 903KB | S95.0 mean85.3 sat77.0 lap493 | 备选：室外/外围替换图（来源长弓溪谷，偏青蓝） |
| backup_10_longbow.png | #0053 | 【三角洲行动】长弓溪谷露天大红点位汇总.pdf | 1280×720 / 786KB | S95.0 mean126.0 sat37.1 lap895 | 备选：室外/外围替换图（来源长弓溪谷） |

说明：第 13 雷达井、第 14 外环指挥廊在正式 12 张里没有单独配图，建议优先用 `backup_01_dam`、`backup_02_dam`、`backup_03_dam`（同类暗灰工业图）或 `backup_04_bossspace`；`backup_05_babylon`、`backup_06_babylon`、`backup_07_evac` 来自巴别塔地图教程与拉闸机制汇总，可能带地图标注，用前请先看图确认。

### 4. 材质贴图 17 张（materials\）

**环境 PBR 结论：无。** 没有从 MW67 找到环境地面、墙板、金属 PBR 贴图，`texture_backdrop_manifest.json` 中 `materials.environmentPbr` 为空数组。

可借用的仅是敌方小兵装备贴图（来自 `三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\`，原图均 2048×2048）。为便于预览和给 B 代理/P3 参考，本轮每张导出 512×512 PNG：

| 输出文件（materials\） | 来源（小兵模型\textures\） | 原图 | 说明 |
|---|---|---|---|
| soldier_assaulter_basecolor.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_assaulter_01_C_HD.png | 2048x2048 RGB | 突击兵基础色 C |
| soldier_assaulter_normal.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_assaulter_01_N_HD.png | 2048x2048 RGB | 突击兵法线 N |
| soldier_assaulter_specmask.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_assaulter_01_S_HD.png | 2048x2048 RGB | 突击兵 S 贴图 |
| soldier_heavy215_basecolor.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_Heavy_Armor_215_C_HD.tga | 2048x2048 RGB | 重装215基础色 C |
| soldier_heavy215_normal.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_Heavy_Armor_215_N_HD.tga | 2048x2048 RGB | 重装215法线 N |
| soldier_heavy215_mask.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_Heavy_Armor_215_M_HD.tga | 2048x2048 RGB | 重装215 M 贴图 |
| soldier_heavy215a_basecolor.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_Heavy_Armor_215A_C_HD.tga | 2048x2048 RGB | 重装215A基础色 C |
| soldier_heavy215a_normal.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_Heavy_Armor_215A_N_HD.tga | 2048x2048 RGB | 重装215A法线 N |
| soldier_fireflamer_basecolor.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_FireFlamer_01_173_C_HD.tga | 2048x2048 RGB | 喷火兵基础色 C |
| soldier_fireflamer_normal.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_FireFlamer_01_173_N_HD.tga | 2048x2048 RGB | 喷火兵法线 N |
| soldier_fireflamer_mask.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\DT_FireFlamer_01_173_M_HD.tga | 2048x2048 RGBA | 喷火兵 M 贴图 |
| soldier_shield_basecolor.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\M_Upper_Clothes_Clothes_DT_Shield_01_175_C_HD.tga | 2048x2048 RGB | 盾兵上衣基础色 C |
| soldier_shield_normal.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\M_Upper_Clothes_Clothes_DT_Shield_01_175_N_HD.tga | 2048x2048 RGB | 盾兵上衣法线 N |
| soldier_sniper_basecolor.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\M_DT_sniper_01_172_C_HD.tga | 2048x2048 RGB | 狙击兵基础色 C |
| soldier_sniper_normal.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\M_DT_sniper_01_172_N_HD.tga | 2048x2048 RGB | 狙击兵法线 N |
| soldier_fixedbody_basecolor.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\Raid_DT_FixedBody_01_3P_C.png | 2048x2048 RGB | 固定躯体(3P)基础色 C |
| soldier_fixedbody_normal.png | 三角洲人物模型\干员+boss+小兵模型\小兵模型\textures\Raid_DT_FixedBody_01_3P_N.png | 2048x2048 RGB | 固定躯体(3P)法线 N |

- C 为基础色（BaseColor），N 为法线，M/S 后缀的具体通道含义未经文档确认，输出文件名按原后缀保留（如 `_mask`、`_specmask`）。
- 对照表：`sheets\soldier_textures_sheet.png`（7 张基础色）。
- 这些是小兵衣服/护甲/躯体贴图，不是环境材质；直接铺地面或墙面会得到错误的 UV 和材质语义。

### 5. HDRI 3 种（11 个实例）

| 去重文件名 | 分辨率 | 大小 | 实例数 | 抽样亮度（mean / p50 / p95） | 分布路径 |
|---|---|---|---|---|---|
| Arnaud_Lonys-Nature_4k.hdr | 宽4000×高2000 | 24.16MB | 1 | 35.982 / 10.516 / 124.4 | 三角洲人物模型\干员+boss+小兵模型\全部干员模型\疾风\textures\Arnaud_Lonys-Nature_4k.hdr（另有 0 处同文件副本） |
| HDRI_Hen-Mpumalanga_Veld_4k.hdr | 宽4096×高2048 | 25.25MB | 9 | 26.079 / 11.309 / 112.723 | 三角洲人物模型\干员+boss+小兵模型\boss模型\博士\textures\HDRI_Hen-Mpumalanga_Veld_4k.hdr（另有 8 处同文件副本） |
| Zwishendrin-Fractalis_Innenraum_4k.hdr | 宽4000×高2000 | 9.57MB | 1 | 23.628 / 0.5 / 108.713 | 三角洲人物模型\干员+boss+小兵模型\全部干员模型\无名\银翼\textures\Zwishendrin-Fractalis_Innenraum_4k.hdr（另有 0 处同文件副本） |

- 三份文件的头部格式均为 `32-bit_rle_rgbe`。`HDRI_Hen-Mpumalanga_Veld_4k.hdr` 实际头部分辨率是 4096×2048（先前记为 4000×2000 有误，以本次为准），另两份为 4000×2000。
- 抽样亮度用 imageio 读取后截断 8bit 统计，只能作相对参考，不代表真实 HDR 动态范围。`Zwishendrin-Fractalis_Innenraum_4k.hdr` 文件名里的 Innenraum 是德语「室内」，若要试室内反射可以先看它；实际观感与是否适合工业反射未目检。
- 三份 HDRI 都未拷入 `Assets\`，正式使用前请核对许可。

### 6. 俯视图/结构图 24 张（topdown\）与缩略对照

| 输出文件（topdown\） | 来源 PDF | 页 | 尺寸 | 大小 | 标注 |
|---|---|---|---|---|---|
| tidal_prison_floor_02.png | 潮汐监狱3D行走软件\赠品\监狱全地图共8层.pdf | 2 | 2048×2048 | 252KB | 水下部分 按 PDF 文字顺序与第 2~9 页对应，具体楼层视觉待看 topdown 图确认 |
| tidal_prison_floor_03.png | 潮汐监狱3D行走软件\赠品\监狱全地图共8层.pdf | 3 | 2048×2048 | 865KB | 一层 按 PDF 文字顺序与第 2~9 页对应，具体楼层视觉待看 topdown 图确认 |
| tidal_prison_floor_04.png | 潮汐监狱3D行走软件\赠品\监狱全地图共8层.pdf | 4 | 2048×2048 | 754KB | 二层 按 PDF 文字顺序与第 2~9 页对应，具体楼层视觉待看 topdown 图确认 |
| tidal_prison_floor_05.png | 潮汐监狱3D行走软件\赠品\监狱全地图共8层.pdf | 5 | 2048×2048 | 506KB | 三层 按 PDF 文字顺序与第 2~9 页对应，具体楼层视觉待看 topdown 图确认 |
| tidal_prison_floor_06.png | 潮汐监狱3D行走软件\赠品\监狱全地图共8层.pdf | 6 | 2048×2048 | 655KB | 顶层 按 PDF 文字顺序与第 2~9 页对应，具体楼层视觉待看 topdown 图确认 |
| tidal_prison_floor_07.png | 潮汐监狱3D行走软件\赠品\监狱全地图共8层.pdf | 7 | 2048×2048 | 184KB | 电梯底部 按 PDF 文字顺序与第 2~9 页对应，具体楼层视觉待看 topdown 图确认 |
| tidal_prison_floor_08.png | 潮汐监狱3D行走软件\赠品\监狱全地图共8层.pdf | 8 | 2048×2048 | 175KB | 电梯中部 按 PDF 文字顺序与第 2~9 页对应，具体楼层视觉待看 topdown 图确认 |
| tidal_prison_floor_09.png | 潮汐监狱3D行走软件\赠品\监狱全地图共8层.pdf | 9 | 2048×2048 | 132KB | 电梯顶部 按 PDF 文字顺序与第 2~9 页对应，具体楼层视觉待看 topdown 图确认 |
| babylon_structure_01.png | 潮汐监狱3D行走软件\赠品\巴别塔全彩结构图.pdf | 1 | 1247×1150 | 1019KB |  巴别塔全彩结构图，第 1 页 |
| babylon_structure_02.png | 潮汐监狱3D行走软件\赠品\巴别塔全彩结构图.pdf | 2 | 1247×1150 | 803KB |  巴别塔全彩结构图，第 2 页 |
| babylon_structure_03.png | 潮汐监狱3D行走软件\赠品\巴别塔全彩结构图.pdf | 3 | 1247×1150 | 785KB |  巴别塔全彩结构图，第 3 页 |
| babylon_structure_04.png | 潮汐监狱3D行走软件\赠品\巴别塔全彩结构图.pdf | 4 | 1247×1150 | 784KB |  巴别塔全彩结构图，第 4 页 |
| babylon_structure_05.png | 潮汐监狱3D行走软件\赠品\巴别塔全彩结构图.pdf | 5 | 1247×1150 | 784KB |  巴别塔全彩结构图，第 5 页 |
| space_center_class_01.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 1 | 2048×1166 | 699KB |  航天基地课堂图，第 1 页 |
| space_center_class_02.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 2 | 2048×1166 | 726KB |  航天基地课堂图，第 2 页 |
| space_center_class_03.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 3 | 2048×1166 | 726KB |  航天基地课堂图，第 3 页 |
| space_center_class_04.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 4 | 2048×1166 | 703KB |  航天基地课堂图，第 4 页 |
| space_center_class_05.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 5 | 2048×1166 | 691KB |  航天基地课堂图，第 5 页 |
| space_center_class_06.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 6 | 2048×1166 | 704KB |  航天基地课堂图，第 6 页 |
| space_center_class_07.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 7 | 2048×1166 | 758KB |  航天基地课堂图，第 7 页 |
| space_center_class_08.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 8 | 2048×1166 | 696KB |  航天基地课堂图，第 8 页 |
| space_center_class_09.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 9 | 2048×1166 | 670KB |  航天基地课堂图，第 9 页 |
| space_center_class_10.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 10 | 2048×1166 | 671KB |  航天基地课堂图，第 10 页 |
| space_center_class_11.png | 潮汐监狱3D行走软件\赠品\【航天基地】-北极星跑刀课堂.pdf | 11 | 2048×1166 | 683KB |  航天基地课堂图，第 11 页 |

`sheets\` 下另有 15 张缩略对照：`stage_backdrop_candidates_sheet.png`、`soldier_textures_sheet.png`，以及 `tidal_prison_floor_sheet.png`、`babylon_structure_sheet.png`、`space_center_class_sheet.png`、`dam_red_sheet.png`、`longbow_red_sheet.png`、`brakkesh_chest_sheet.png`、`space_card_sheet.png`、`babylon_map_sheet.png`、`evac_all_sheet.png`、`docx_dam_sheet.png`、`docx_longbow_sheet.png`、`docx_brakkesh_sheet.png`、`docx_space_sheet.png`。

### 7. 自测结果

- 12 张正式背景、10 张备选：文件存在，PNG 可被 PIL 重新打开，尺寸均为 1280×720。
- 17 张材质贴图：PNG 可打开，尺寸均为 512×512，源自 2048×2048 原图。
- 24 张俯视图：可打开；巴别塔结构图保持 1247×1150，其余按最大边 2048 等比缩放（航天基地 2048×1166，监狱 2048×2048）。
- 15 张缩略对照表：可打开。
- 报告与 JSON 生成完毕后需用 Python `json.load` 复验一次（见生成器执行日志）。

---

## 四、阶段小结

### 1. 6 段 54×45m 骨架拓扑参考（设计建议，非 MW67 实测）

以下 6 段按 MW67 文档里的真实分区名称与机制归纳，尺寸与坐标是给 54×45m 骨架的落位建议，不是原地图实测数据；具体房间几何请主线程结合 `topdown\` 图确认。它们与现有 `ArenaSkeletonKind`（10 种）不是一一对应关系，只是主题族参考。

### 第 1 段｜低温泵环 / 冷却泵站族

对应关卡：第 2 关冷却泵站、第 12 关低温泵环。现有 `StageLayoutVariant`：`CoolingTowerYard / CryoPumpRing`，骨架标签：`SunkenTrench / RingPipeGallery`。

MW67 参考：【三角洲行动】全地图拉闸撤离机制汇总.pdf（蓝室+离心室双闸，撤离点桥下中心花园前）；【三角洲行动】航天火箭燃料刷新点汇总.pdf（核心区浮力室、蓝室、黑室、离心机室）；topdown/space_center_class_01..11.png（未目检）。

54×45m 建议布局：54×45m 外圈环廊贴边 5m 宽，中央 18×14m 泵岛不可穿透；四角各 5×5m 阀门小房；东西两侧各设 1 道对应双闸的闸门，北侧 8m 宽回廊，南侧 2 个入口。绕岛至少保留两条 5m 环路。

风险与注意：环廊过窄会把战斗压成单线；泵岛与四角房碰撞体需实测。

### 第 2 段｜货运堆场 / 深层管廊族

对应关卡：第 3 关货运栈桥、第 6 关深层管廊、第 11 关断轨枢纽。现有 `StageLayoutVariant`：`FreightYard / TwinLaneDepot / BrokenRailHub`，骨架标签：`FreightAisles / LShapeHub`。

MW67 参考：【三角洲行动】大坝的刷红点位汇总.pdf（行政楼含集装箱及金库，另分变电站、水泥厂、军营、游客中心、大坝地下材料运输区、野外刷新点，共 34 个点位）；【三角洲行动】航天火箭燃料刷新点汇总.pdf（工业区组装室、打印室）；topdown/space_center_class_*.png（未目检）。

54×45m 建议布局：沿 54m 长边做两条 6m 宽纵向货运巷道，中间 12m 堆场带错位摆 3 组 6×4m 集装箱掩体；北端 10×10m 装卸平台，南端 2 个入口；东西外墙各留 3m 检修廊作侧线，中轴放 2 个可交互补给点。

风险与注意：掩体过密会封死寻路和视线，每排掩体之间至少保留 2.2m 通道。

### 第 3 段｜反应堆外壁 / 熔切车间族

对应关卡：第 4 关熔切车间、第 7 关反应堆外壁、第 8 关磁场装卸区。现有 `StageLayoutVariant`：`ReactorRing / CoolingTowerYard / DockPlatform / OperationsHub`，骨架标签：`RingPipeGallery / SunkenTrench / LShapeHub`。

MW67 参考：【三角洲行动】航天火箭燃料刷新点汇总.pdf（核心区四部分都有刷油点，离心机室 2 楼、蓝室最底下拉闸层、黑室机械臂台）；【三角洲行动】大坝的刷红点位汇总.pdf（水泥厂、行政楼）；topdown/space_center_class_*.png（未目检）。

54×45m 建议布局：中央 16×16m 反应堆/熔炉核心不可穿透，四周 5m 环廊；四角各 7×7m 车间凹室放设备台；东西侧设 2F 夹层（对应离心机室二楼），楼梯/斜坡连接；北侧 6m 宽熔切闸口。

风险与注意：高低差与二层夹层碰撞需实测，夹层不能变成无风险输出位。

### 第 4 段｜指挥甲板 / 雷达井族

对应关卡：第 13 关雷达井、第 14 关外环指挥廊。现有 `StageLayoutVariant`：`RadarWell / OuterCommandGallery / OperationsHub`，骨架标签：`HighlandCommand / LShapeHub`。

MW67 参考：【三角洲行动】通过地图看巴别塔免保点位教程.pdf（巴别塔分左侧海洋区、右侧医疗区、中间塔顶区；中控索道、总裁房、黄金树）；【三角洲行动】全地图抽屉柜点位汇总.pdf（航天基地中控室、总裁室）；topdown/babylon_structure_01..05.png（未目检）。

54×45m 建议布局：54×45m 分东、中、西三厅，各宽 15~18m；中厅 18×22m 为塔顶/中控大厅，正中央 6×6m 终端台；中厅北端 12×10m 总裁/发射控制室；三厅间各开 2 道 2.4m 门，南北各一条 4m 横向连廊；可加中央索道竖井作视觉地标与 2F 走廊。

风险与注意：隔墙太多会迷路；建议用冷蓝（海洋区）、冷白（医疗区）、暖金（塔顶）三套灯带做方向感。

### 第 5 段｜双角楼门闸 / 熔核核心族

对应关卡：第 5 关破城者、第 10 关熔核主宰。现有 `StageLayoutVariant`：`BreacherGate / MoltenCore`，骨架标签：`GateBastion / FoundryPit`。

MW67 参考：【三角洲行动】大坝的刷红点位汇总.pdf（行政楼含金库、地下材料运输区）；【三角洲行动】航天火箭燃料刷新点汇总.pdf（核心区围绕总裁/离心/蓝室/黑室）；已核对的现有骨架标签：双角楼门闸骨架、熔核环岛骨架。

54×45m 建议布局：45×45m 方形竞技场居中，54m 长边余 9m 做南侧前厅（出生点+补给终端）；场心 21×21m 开放战斗区，四角各 4×4m 双角楼/门闸；北侧 12×8m 首领台抬高 0.4m，两侧各 3m 绕后侧廊；场内 4 根对称柱加 2 块可破坏掩体；南侧 2 个入口，角楼之间保留 6m 闸口。

风险与注意：首领弹幕加掩体容易卡位，需要预留至少两条 3m 宽横向安全通道。

### 第 6 段｜天穹指挥甲板 / 天穹走廊族

对应关卡：第 15 关天穹执政官。现有 `StageLayoutVariant`：`StormCorridor / OuterCommandGallery`，骨架标签：`StormGallery`。

MW67 参考：【三角洲行动】通过地图看巴别塔免保点位教程.pdf（塔顶区、中控索道、总裁房门口、黄金树隔墙后沙色保险）；【三角洲行动】全地图拉闸撤离机制汇总.pdf（航天基地：拉蓝室+离心室两个闸后，桥下中心花园前撤离）；topdown/babylon_structure_*.png、space_center_class_*.png（未目检）。

54×45m 建议布局：54×45m 轴对称南北中轴：南入口 8m 宽 → 前庭 24×14m（中央 6×6m 花坛/掩体，两侧 4 座灯塔柱）→ 抬高 0.5m 的 18×14m 中央终端台（悬浮环）→ 北侧 18×10m 执政官廊；东西两侧各 6m 宽 2F 高台回廊，四角各 3×3m 索道/电梯井。

风险与注意：高台回廊不能给玩家无限安全输出角度；最终 BOSS 弹幕需保持左右对称、可预判。


### 2. 已核实与未验证边界

已核实：
- MW67 文件数量、扩展名、大小统计；987 张图片的尺寸分布与所属目录。
- 3 份赠品地图 PDF 的页数、嵌图尺寸；本轮 24 张俯视图与 15 张缩略表已实际生成。
- 现有 `StageBackdropPath` 的 1～20 关映射与重复点。
- 大坝、长弓、巴克什、航天基地、潮汐监狱的分区文字与拉闸/撤离机制原文。
- 3 种 HDRI 的文件头、分辨率、实例数与 8bit 截断相对亮度。

未验证：
- 任何一张图的实际画面观感、UI/水印占比、主体位置（没有看图工具，只用像素统计与 ASCII 轮廓筛过）。
- `topdown\` 图里的房间拓扑、层号对应与标注文字。
- HDRI 的实际反射效果与素材授权范围。
- 小兵贴图与具体 FBX 的绑定关系（由 B 代理负责）。

### 3. 下一步建议

1. 主线程先看 `sheets\stage_backdrop_candidates_sheet.png` 与 12 张正式背景，确认画面是否可用；若个别图带 HUD/水印，用 `backup\` 里的备选替换，或把编号发回来我重选。
2. 13 雷达井、14 外环指挥廊的背景从 `backup\` 或现有 16～20 关独立图里补位。
3. P2 若要环境材质，建议在 MW67 之外另寻许可明确的环境 PBR，或基于现有工程程序化材质迭代；不要从小兵贴图硬凑。
4. 6 段骨架如需落地，请主线程把 `topdown\` 里对应图确认后的几何约束发回来，我再为每段补精确的 54×45m 坐标表。

---

### 附：交付文件索引

- `ArtSource\MW67Candidates\TexturesDocs\stage_backdrops\`：12 张正式 1280×720 PNG
- `ArtSource\MW67Candidates\TexturesDocs\stage_backdrops\backup\`：10 张备选 PNG
- `ArtSource\MW67Candidates\TexturesDocs\materials\`：17 张小兵装备贴图 512×512 PNG
- `ArtSource\MW67Candidates\TexturesDocs\topdown\`：24 张俯视/结构图
- `ArtSource\MW67Candidates\TexturesDocs\sheets\`：15 张缩略对照表
- `ArtSource\MW67Candidates\TexturesDocs\texture_backdrop_manifest.json`：全部交付条目、许可证与指标
- `ArtSource\MW67Candidates\TexturesDocs\candidate_scores.json`：75 张初筛候选的完整指标（审计用）
- `ArtSource\MW67Candidates\TexturesDocs\inventory_images.json`：987 张图片逐条清单（审计用）
- `ArtSource\MW67Candidates\TexturesDocs\report_textures_docs.md`：本报告
