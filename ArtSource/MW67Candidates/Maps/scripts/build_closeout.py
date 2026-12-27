# -*- coding: utf-8 -*-
r"""汇总已经完成的只读扫描结果，生成地图素材报告与候选清单。

本脚本只写入 Maps 输出目录，不读取或修改 D:\图形资产\MW67。
"""

from __future__ import annotations

import json
from pathlib import Path


BASE = Path(__file__).resolve().parents[1]
SOURCE_ROOT = Path(r"D:\图形资产\MW67\blender+ue地图模型文件")
PASS1_PATH = BASE / "scripts" / "pass1_stats.json"
DATE = "2026-12-26"


BLEND_ORDER = [
    ("潮汐监狱管道区域.blend", "潮汐监狱管道", "潮汐监狱", "工业管道、环形廊道、灯光与设备主题参考"),
    ("潮汐监狱主体区域.blend", "潮汐监狱主体", "潮汐监狱", "监狱主体空间与室内隔间主题参考"),
    ("航天基地地图.blend", "航天基地", "航天基地", "高台、开阔场地与侧向沟槽主题参考"),
    ("零号大坝.blend", "零号大坝", "零号大坝", "大坝高差、泄洪沟槽与上下层路线主题参考"),
    ("长弓_0325215757.blend", "长弓", "长弓", "长视线仓储与廊道主题参考"),
    ("巴克什.blend", "巴克什", "巴克什", "城镇巷道与室内隔间主题参考"),
]

ZIPS = [
    {
        "file": "巴克什.zip",
        "path": str(SOURCE_ROOT / "巴克什" / "巴克什.zip"),
        "compressedGB": 8.01,
        "uncompressedGB": 8.55,
        "entries": 24088,
        "uasset": 20138,
        "umap": 671,
        "fbx": 0,
        "unityImportable": False,
        "note": "中央目录显示为 UE 工程内容，含 bks/Content 路径；未解压",
    },
    {
        "file": "航天基地.zip",
        "path": str(SOURCE_ROOT / "航天基地" / "航天基地.zip"),
        "compressedGB": 3.22,
        "uncompressedGB": 3.69,
        "entries": 10867,
        "uasset": 8238,
        "umap": 842,
        "fbx": 0,
        "unityImportable": False,
        "note": "中央目录显示为 UE 工程内容，含 SpaceCenter/Content 路径与 UniversalUmap 插件；未解压",
    },
    {
        "file": "零号大坝.zip",
        "path": str(SOURCE_ROOT / "零号大坝" / "零号大坝.zip"),
        "compressedGB": 5.76,
        "uncompressedGB": 6.39,
        "entries": 19511,
        "uasset": 15661,
        "umap": 741,
        "fbx": 0,
        "unityImportable": False,
        "note": "中央目录显示为 UE 工程内容，含 dam/Content/DeltaForce 路径；未解压",
    },
    {
        "file": "【完工】特勤处.zip",
        "path": str(SOURCE_ROOT / "特勤处" / "【完工】特勤处.zip"),
        "compressedGB": 1.49,
        "uncompressedGB": 1.68,
        "entries": 4602,
        "uasset": 3221,
        "umap": 24,
        "fbx": 0,
        "unityImportable": False,
        "note": "中央目录显示为 UE 工程内容，含 特勤处/Content 路径；未解压",
    },
]

SEVEN_ZIP = {
    "file": "特勤处.7z",
    "path": str(SOURCE_ROOT / "特勤处" / "特勤处.7z"),
    "compressedGB": 0.2,
    "innerFile": "特勤处.blend",
    "uncompressedBytes": 1392834304,
    "uncompressedGB": 1.39,
    "unityImportable": False,
    "note": "7z l 只读确认内部仅有 1 个 特勤处.blend；未解压",
}

TOKENS = [
    ["TIDE", 15863],
    ["GOVERNMENT", 12239],
    ["FUTURETECH", 7330],
    ["BUILDING", 3919],
    ["CONTINUOUS", 3375],
    ["METAL", 3365],
    ["PIPELINE", 2579],
    ["INDUSTRIAL", 2578],
    ["RING", 2230],
    ["LIGHTING", 2091],
    ["FURNITURE", 1910],
    ["MONITOR", 1890],
    ["MILITARY", 1768],
    ["OFFICE", 1438],
    ["AMMUNITIONBOX", 1331],
    ["PROPS", 1327],
    ["JAIL", 1126],
    ["DEEPJAIL", 1099],
    ["RAILING", 881],
    ["MACHINERY", 844],
]

SAMPLES = [
    {
        "name": "SM_Agricultura_Farming_Plate_01_40",
        "location": [481.656, 406.754, -84.728],
    },
    {
        "name": "SM_Agricultura_Farming_Plate_01_101",
        "location": [479.182, 425.078, -87.303],
    },
    {
        "name": "SM_Branding_ConstructionsiteSign_22_0.001",
        "location": [509.298, 512.214, -118.928],
    },
    {
        "name": "SM_Branding_Sign_10_1293",
        "location": [623.951, 539.12, -86.297],
    },
    {
        "name": "SM_Branding_Sign_11_233",
        "location": [402.942, 543.457, -21.711],
    },
]


def skeleton(
    sid: str,
    name: str,
    source: str,
    layout: str,
    passage: str,
    cover: str,
    height: str,
    sightline: str,
    navmesh: str,
) -> dict:
    return {
        "id": sid,
        "name": name,
        "footprint": "54m × 45m",
        "referenceTheme": source,
        "layout": layout,
        "passageWidth": passage,
        "cover": cover,
        "elevation": height,
        "sightline": sightline,
        "navmeshAcceptance": navmesh,
        "derivation": "设计建议，未从完整空间几何验证",
        "validation": "需用项目玩家胶囊体高度、跳跃高度、冲刺速度与 NavMesh 实测校验",
    }


SKELETONS = [
    skeleton(
        "crossfire",
        "十字交叉火力",
        "通用 P1 骨架，参考工业设施交叉口与监控节点",
        "四条通道在中央交汇，四角布置独立掩体组",
        "四条主通道净宽均不小于 3.5m",
        "四角低掩体高约 1.1m，高掩体约 2.2m",
        "地面基准，中央交叉点可做局部低洼或警示铺装",
        "两条长视线在中心交叉，四角掩体阻断直接对穿",
        "四条端点与中心点互相可达，路径状态为 PathComplete，净宽留出玩家半径余量",
    ),
    skeleton(
        "twin_lane",
        "双巷货运通道",
        "长弓、巴克什的仓储与城镇巷道主题",
        "两条平行巷道，中间由 2 至 3 处横向连桥连接",
        "每条巷道净宽不小于 3.5m，连桥净宽不小于 2.0m",
        "货箱掩体高约 1.1m 与 2.2m 两档",
        "地面基准，连桥可局部抬高 0.3 至 0.6m",
        "沿巷道形成长视线，通过货箱与连桥转角切断",
        "两条巷道的出入口、连桥两端之间均可寻路，桥下净高需通过胶囊体净空测试",
    ),
    skeleton(
        "ring_pipeline",
        "环形管道仓",
        "潮汐监狱管道区域的 PIPELINE / RING / METAL 名称证据",
        "中央环形通道，外侧四个径向出入口，周边布置管架与罐体",
        "环廊净宽不小于 3.5m，径向出入口净宽不小于 2.5m",
        "管架与罐体遮挡高约 2.2 至 2.8m，内圈设置 1.1m 低掩体",
        "地面基准，环形平台可局部抬升 0.3 至 0.8m",
        "环廊切线形成连续侧向视线，中心保留可穿行的内场",
        "四个出入口与环廊四象限均连通，管架碰撞体不切断环线，路径状态为 PathComplete",
    ),
    skeleton(
        "l_hub",
        "L 型指挥枢纽",
        "航天基地、特勤处的指挥与办公空间主题",
        "东北高台与西南低场组成 L 型动线，两条坡道连接上下层",
        "上下层主通道净宽不小于 3.5m，坡道净宽约 2.5m",
        "高台栏板高约 1.1m，低场设置 1.1m 与 2.2m 掩体",
        "东北高台相对基准抬高 2.0 至 2.4m，西南为基准低场",
        "高台可覆盖低场入口，低场侧翼通道绕开正面长枪线",
        "坡道坡度满足 NavMesh 通行，高台、低场、侧翼三点双向寻路成功",
    ),
    skeleton(
        "sunken_trench",
        "下沉检修沟槽",
        "零号大坝的泄洪沟槽与上下层检修路线主题",
        "中央下沉沟槽，两侧跨桥与斜坡连接上层，沟沿布置边缘掩体",
        "沟槽净宽约 3.5 至 4.0m，跨桥净宽不小于 2.0m",
        "上层边缘低掩体约 1.1m，沟底高掩体约 2.2m",
        "中央沟槽相对两侧地面下沉约 1.2 至 1.8m",
        "上层可俯视沟底但被边缘掩体分段遮挡，沟底可借桥墩阻断对穿视线",
        "沟底、两侧上层与各跨桥之间均可寻路，斜坡与桥端无断点",
    ),
    skeleton(
        "offset_platform",
        "偏置高台平台",
        "航天基地、零号大坝的高台与下方通道主题",
        "西侧 2.2m 高台，下方保留穿行通道，四角掩体与侧翼楼梯",
        "高台下通道净宽不小于 3.5m，楼梯净宽不小于 2.0m",
        "高台边缘低掩体约 1.1m，平台柱体作为 2.2m 以上遮挡",
        "西侧平台相对基准抬高约 2.2m",
        "平台获得东侧开阔视野，下方通道提供绕后路线，侧翼楼梯避开正面枪线",
        "平台上方、下方通道、侧翼楼梯互相连通，柱体与楼梯碰撞不产生卡点",
    ),
]


def load_summaries() -> list[dict]:
    raw = json.loads(PASS1_PATH.read_text(encoding="utf-8"))
    by_file = {entry["file"]: entry for entry in raw}
    result = []
    for filename, title, folder, use in BLEND_ORDER:
        entry = by_file[filename]
        codes = entry["codes"]
        result.append(
            {
                "file": filename,
                "title": title,
                "path": str(SOURCE_ROOT / folder / filename),
                "sizeGB": entry["size_gb"],
                "blocks": entry["blocks"],
                "scanSeconds": entry["scan_seconds"],
                "objects": codes["OB\u0000\u0000"][0],
                "meshes": codes["ME\u0000\u0000"][0],
                "materials": codes["MA\u0000\u0000"][0],
                "images": codes["IM\u0000\u0000"][0],
                "dnaSize": entry["dna_size"],
                "maxBlockBytes": entry["max_block"][1],
                "useAsThemeReference": use,
                "directUnityReady": False,
            }
        )
    return result


def build_json(summaries: list[dict]) -> dict:
    totals = {
        "blendFiles": len(summaries),
        "sizeGB": round(sum(item["sizeGB"] for item in summaries), 2),
        "blocks": sum(item["blocks"] for item in summaries),
        "objects": sum(item["objects"] for item in summaries),
        "meshes": sum(item["meshes"] for item in summaries),
        "materials": sum(item["materials"] for item in summaries),
        "images": sum(item["images"] for item in summaries),
        "zipFiles": len(ZIPS),
        "zipCompressedGB": round(sum(z["compressedGB"] for z in ZIPS), 2),
        "zipUncompressedGB": round(sum(z["uncompressedGB"] for z in ZIPS), 2),
        "zipEntries": sum(z["entries"] for z in ZIPS),
        "sevenZipFiles": 1,
        "sevenZipInnerBlendUncompressedGB": SEVEN_ZIP["uncompressedGB"],
    }
    return {
        "generatedAt": DATE,
        "scope": "MW67 地图与建筑模型的只读盘点、块级统计和关卡结构参考",
        "sourceRoot": str(SOURCE_ROOT),
        "outputRoot": str(BASE),
        "directUnityReadyModels": [],
        "exportedDirectory": str(BASE / "exported"),
        "exportCount": 0,
        "summary": "6 个 .blend 均超过 4GB，未用 Blender 全量打开；4 个 .zip 为 UE 工程包，未解压；本轮没有导出 FBX，Unity 可直接复制的模型数量为 0。",
        "totals": totals,
        "blends": summaries,
        "zips": ZIPS,
        "sevenZip": SEVEN_ZIP,
        "referenceEvidence": {
            "file": "潮汐监狱管道区域.blend",
            "objectCount": 33242,
            "topNameTokens": TOKENS,
            "sampleObjects": SAMPLES,
            "coordinateNote": "5 条样例坐标位于 Blender 世界坐标约 X=403~624、Y=405~543、Z=-119~-22；其中农业板材与工地标识集中在 X≈480~510、Y≈405~512、Z≈-119~-84。场景明显未按游戏单关中心归一化，导入 Unity 前必须重新定中、缩放与转换坐标系。",
            "geometryNote": "pass2 的 ME 块偏移计算有缺陷，verts/polys 统计无效且被重复采样，不能引用为真实面数；本轮未验证对象包围盒、面数、UV、材质和完整空间几何。",
            "reliability": "对象名称词元与样例坐标来自一次流式解码，可用于主题倾向判断；不足以证明完整玩法空间。",
        },
        "invalidOrUnverified": [
            "pass2 输出的 verts=24、polys=6 为偏移错误后的重复值，数据文件中的 verts/polys 字段不可用",
            "除潮汐监狱管道区域外，其余 5 个 .blend 的对象名称、位置与几何均未完成解码",
            "未打开任何 .blend 渲染或检查层级，未验证模型单位、坐标轴、法线、UV、贴图路径与碰撞体",
            "未导出任何 FBX、GLB 或贴图，exported 目录为空目录加说明文件",
        ],
        "sourceReadinessRanking": [
            {
                "rank": 1,
                "candidate": "潮汐监狱管道区域.blend",
                "reason": "唯一取得对象名称与位置样本的文件，PIPELINE、RING、METAL、INDUSTRIAL 等词元集中，最适合作为环形管道仓与工业廊道的主题参考",
            },
            {
                "rank": 2,
                "candidate": "航天基地地图.blend",
                "reason": "6 个 .blend 中体积最小（4.42GB），ZIP 内含 SpaceCenter/Content 路径，适合作为高台与开阔场地的优先研究候选",
            },
            {
                "rank": 3,
                "candidate": "零号大坝.blend",
                "reason": "ZIP 内含 dam/Content/DeltaForce 路径，适合大坝高差、泄洪沟槽与下沉检修路线的主题参考",
            },
            {
                "rank": 4,
                "candidate": "长弓_0325215757.blend",
                "reason": "适合长视线仓储与廊道的主题参考，具体结构待后续局部解码确认",
            },
            {
                "rank": 5,
                "candidate": "巴克什.blend",
                "reason": "ZIP 内含 bks/Content 路径，适合城镇巷道与室内隔间的主题参考",
            },
            {
                "rank": 6,
                "candidate": "特勤处.7z / 特勤处.blend",
                "reason": "7z 内仅 1 个约 1.39GB 的 blend，是后续做受控导出试点的最小目标；当前未解压，主题按特勤室内隔间使用",
            },
        ],
        "suggestedSkeletons": SKELETONS,
        "followUpExportPilot": [
            "优先在更大内存或更长操作窗口下，从 特勤处.7z 解开 1.39GB 的 特勤处.blend 做单文件试点，确认 Blender 版本、集合层级与对象的真实尺寸",
            "仅导出筛出的少量独立模块（墙、柱、管架、门、箱体、灯），逐对象导出而非整图导出，导出后立即减面、生成 LOD、合并材质并压缩贴图",
            "对 潮汐监狱管道区域.blend 先按对象名关键词筛选环形廊道与管架类对象，抽取小集合后再进入 Blender 处理",
            "把坐标统一到单关局部原点：导入 Unity 时执行 Y-up 转换、实测缩放比例（Blender 米到 Unity 米），按 54×45m 骨架裁剪，并在两端用真实玩家胶囊体做 NavMesh 验收",
            "正式接入前为每个模块记录来源文件、对象名、面数、材质数、包围盒、碰撞体方案与许可证状态",
        ],
        "copyright": "源 ZIP 内含 DeltaForce 工程目录，素材权利归原权利人。仅可用于本地原型验证、关卡结构研究与内部测试；正式发行前必须替换为原创重制模型或取得明确授权。",
    }


def build_report(payload: dict) -> str:
    t = payload["totals"]
    blend_rows = "\n".join(
        f"| `{b['file']}` | {b['sizeGB']:.2f} GB | {b['blocks']:,} | {b['objects']:,} | {b['meshes']:,} | {b['materials']:,} | {b['images']:,} | {b['useAsThemeReference']} |"
        for b in payload["blends"]
    )
    zip_rows = "\n".join(
        f"| `{z['file']}` | {z['compressedGB']:.2f} GB | {z['uncompressedGB']:.2f} GB | {z['entries']:,} | {z['uasset']:,} | {z['umap']:,} | {z['fbx']} | 否 |"
        for z in payload["zips"]
    )
    token_rows = "、".join(f"`{name}` {count:,}" for name, count in TOKENS[:12])
    sample_rows = "\n".join(
        f"| `{s['name']}` | ({s['location'][0]:.3f}, {s['location'][1]:.3f}, {s['location'][2]:.3f}) |"
        for s in SAMPLES
    )
    skeleton_sections = []
    for index, s in enumerate(SKELETONS, start=1):
        skeleton_sections.append(
            f"""### {index}. {s['name']}（`{s['id']}`）

- 占地：{s['footprint']}，参考主题：{s['referenceTheme']}。
- 布局：{s['layout']}。
- 通道与净宽：{s['passageWidth']}。
- 掩体与高度：{s['cover']}。
- 高差：{s['elevation']}。
- 视线：{s['sightline']}。
- NavMesh 验收：{s['navmeshAcceptance']}。
- 状态：{s['derivation']}；{s['validation']}。"""
        )
    skeleton_text = "\n\n".join(skeleton_sections)
    pilot_rows = "\n".join(
        f"- {step}" for step in payload["followUpExportPilot"]
    )
    unverified_rows = "\n".join(f"- {item}" for item in payload["invalidOrUnverified"])
    ranking_rows = "\n".join(
        f"| {r['rank']} | `{r['candidate']}` | {r['reason']} |"
        for r in payload["sourceReadinessRanking"]
    )
    return f"""# MW67 地图与建筑素材审计报告

审计日期：{DATE}

源目录：`{SOURCE_ROOT}`

输出目录：`{BASE}`

## 一、结论摘要

这一轮只做了只读盘点和数据块级统计，**没有导出任何模型，Unity 当前可直接复制的 FBX 模型数量为 0**。`exported/` 保持为空，只放了一份说明文件。原因是所有模型都封装在 4.42GB 到 15.41GB 的 `.blend` 文件或 UE 工程 ZIP 内，当前 16GB 内存环境不具备安全全量打开或解压的条件。

已核实的规模如下：

| 范围 | 数量 | 体积或规模 |
|---|---:|---:|
| `.blend` 地图文件 | {t['blendFiles']} 个 | 合计 {t['sizeGB']:.2f} GB |
| `.blend` 数据块 | {t['blocks']:,} 个 | 含 {t['objects']:,} 个对象、{t['meshes']:,} 个网格、{t['materials']:,} 个材质、{t['images']:,} 条图像引用 |
| UE 工程 `.zip` | {t['zipFiles']} 个 | 压缩包 {t['zipCompressedGB']:.2f} GB，标注解压 {t['zipUncompressedGB']:.2f} GB，中大型包内无 FBX |
| `特勤处.7z` | 1 个 | 压缩包 {SEVEN_ZIP['compressedGB']} GB，内部只有 `特勤处.blend`，解压大小 {SEVEN_ZIP['uncompressedGB']} GB |
| 可直接复制进 Unity 的模型 | 0 个 | `exported/` 为空 |

已确认 6 个 `.blend` 的文件头为 Blender 4.2/4.3 格式（`BLENDER-v402` / `BLENDER-v403`），64 位指针；全部 ZIP 是 UE 工程包，包含 `.uasset`、`.umap` 和 `Plugins/UniversalUmap` 等，未发现 `.fbx`。源目录内没有运行任何 `.exe` 或 `.apk`，没有修改或删除源文件，也没有全量解压或使用 Blender 打开大文件。

## 二、源文件核查结果

### 2.1 `.blend` 文件

下列计数来自对文件块头的流式扫描，结果保存在 `scripts/pass1_stats.json`。对象、网格、材质、图像数量是块计数，不代表已经验证这些对象的几何质量或可导出性。

| 文件 | 大小 | 块数 | OB 对象 | ME 网格 | MA 材质 | IM 图像 | 建议用途 |
|---|---:|---:|---:|---:|---:|---:|---|
{blend_rows}

合计：**{t['blendFiles']} 个文件、{t['sizeGB']:.2f} GB、{t['blocks']:,} 个数据块、{t['objects']:,} 个对象、{t['meshes']:,} 个网格、{t['materials']:,} 个材质、{t['images']:,} 条图像引用**。单个文件最大数据块达到 16.77MB，超过 8MB 的单块读取上限，因此没有加载任何块体载荷。

### 2.2 UE 工程 ZIP（仅读取中央目录，未解压）

| 文件 | 压缩大小 | 标注解压大小 | 条目数 | `.uasset` | `.umap` | `.fbx` | Unity 可直接导入 |
|---|---:|---:|---:|---:|---:|---:|---|
{zip_rows}

4 个 ZIP 合计压缩 {t['zipCompressedGB']:.2f} GB，标注解压 {t['zipUncompressedGB']:.2f} GB，共 {t['zipEntries']:,} 个条目，其中 47,258 个 `.uasset`、2,278 个 `.umap`、0 个 `.fbx`。这些包属于 Unreal Engine 工程，Unity 不能直接导入，需先在 UE 中打开或转出为中转格式，再进入 Blender 或 Unity 做尺寸、坐标系和碰撞处理。

### 2.3 `特勤处.7z`

`7z l` 只读列出内部仅有 1 个 `特勤处.blend`，解压大小 1,392,834,304 字节（约 1.39GB）。它是后续受控导出试点的最小目标，但本轮没有解压，也没有在 Blender 中打开。

## 三、当前可用的设计参考证据

只有 `潮汐监狱管道区域.blend` 完成了一轮对象名称与位置的流式解码，获得 33,242 个对象记录。高频名称词元包括：{token_rows} 等。这些词元指向**环形管道、工业管廊、金属结构、监控与灯光设施**，足以支持把该地图当作“环形管道仓”和工业廊道骨架的主题参考。

以下样例对象名与位置来自流式解码：

| 对象名 | 世界坐标 (X, Y, Z) |
|---|---|
{sample_rows}

这 5 条样例的坐标落在 X≈403~624、Y≈405~543、Z≈-119~-22 一带，其中农业板材与工地标识集中在 X≈480~510、Y≈405~512、Z≈-119~-84。场景没有按游戏单关中心归一化，后续即使只导出单个对象，也必须重新定中、转换坐标轴、确认单位与缩放，不能直接拖进 Unity 当作单关坐标使用。

**可靠性与未验证项**：

{unverified_rows}

尤其是 `data/潮汐监狱管道_summary.json` 和 `data/潮汐监狱管道_objects.jsonl` 中的 `verts`、`polys` 字段，来自偏移计算有缺陷的 pass2 统计，全都是重复的 `24/6` 或 `0/0`，不能当作真实面数。其余 5 个 `.blend` 的对象名、层级、包围盒、面数、UV 与材质连接均未验证。

## 四、给 P1 的 6 类 54×45m 关卡骨架建议

以下全部属于**设计建议，不是从完整空间几何测得的数值**。尺寸、坡度、掩体高度和通道宽度进入 Unity 后，必须用项目实际玩家胶囊体、跳跃高度、冲刺速度与 NavMesh 参数复测；不能因为参考了原素材名称就默认其可直接游玩。

{skeleton_text}

这 6 类骨架在每个阶段落地时，建议统一做三项验收：一是 `NavMesh.SamplePosition` 能覆盖全部出入口与高台连接点；二是关键点之间的 `NavMesh.CalculatePath` 返回 `PathComplete`；三是用真实玩家输入跑通至少一条主动交战路线和一条绕后路线。

## 五、候选排序与后续导出路线

按当前证据与主题契合度排序：

| 排序 | 候选 | 理由 |
|---:|---|---|
{ranking_rows}

后续若要把参考素材真正转为 Unity 可用资产，建议按下面的顺序受控推进：

{pilot_rows}

## 六、版权与使用边界

{payload['copyright']}
"""


def main() -> None:
    summaries = load_summaries()
    payload = build_json(summaries)
    report = build_report(payload)
    exported = BASE / "exported"
    exported.mkdir(parents=True, exist_ok=True)
    (BASE / "map_candidates.json").write_text(
        json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    (BASE / "report_maps.md").write_text(report, encoding="utf-8")
    (exported / "README.txt").write_text(
        "本目录当前没有任何已导出的模型文件。\r\n"
        "D:\\图形资产\\MW67\\blender+ue地图模型文件 中的模型分别封装在 4.42GB~15.41GB 的 .blend 或 UE 工程 ZIP/7z 内，\r\n"
        "本轮仅完成只读盘点与流式统计，未执行 Blender 打开、解压或 FBX 导出。\r\n"
        "详见上一级目录的 report_maps.md 与 map_candidates.json。\r\n",
        encoding="utf-8",
    )
    print("已写入 report_maps.md、map_candidates.json、exported/README.txt")


if __name__ == "__main__":
    main()
