# -*- coding: utf-8 -*-
import json, os, io, sys, datetime
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
BASE = r"G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\CharsProps"
AN = os.path.join(BASE, "analysis")
def J(n):
    with open(os.path.join(AN, n), "r", encoding="utf-8") as f:
        return json.load(f)
ver = {r["id"]: r for r in J("verify_exports.json")}
knife = J("export_knife_record.json")
props = {r["id"]: r for r in J("export_props_record.json")}
boss_files = {"boss_duya.json": "渡鸦", "boss_leisi.json": "雷斯", "boss_boshi.json": "博士", "boss_saiyide.json": "赛医德", "boss_laotai.json": "老太"}
boss_fbx = {"boss_duya.json": "boss模型\\渡鸦\\渡鸦.fbx", "boss_leisi.json": "boss模型\\雷斯\\leisi.fbx", "boss_boshi.json": "boss模型\\博士\\boshi.fbx", "boss_saiyide.json": "boss模型\\赛医德\\saiyide.fbx", "boss_laotai.json": "boss模型\\老太\\laotai.fbx"}
def r4(x): return round(float(x), 4)
exp = []
# 小刀
r = ver["Melee_WaterInkKnife"]
exp.append({
 "id": "Melee_WaterInkKnife", "kind": "近战武器",
 "fbx": "exported\\Melee_WaterInkKnife.fbx", "preview": "previews\\Melee_WaterInkKnife.png", "bytes": r["bytes"],
 "tris": r["tris"], "verts": r["verts"],
 "size_blender_xyz_m": r["size_blender_xyz"], "size_unity_xyz_m": [r["size_blender_xyz"][0], r["size_blender_xyz"][2], r["size_blender_xyz"][1]],
 "bounds_blender_min": r["bounds_min_blender"], "bounds_blender_max": r["bounds_max_blender"],
 "pivot_and_axes": "握柄中心为原点；刀尖朝 Blender -Y（对应 Unity 本地 +Z，+0.558m），柄尾朝 -Z（-0.162m）；刀身厚 0.066m 沿本地 X，宽 0.118m 沿本地 Y。",
 "uv_channels": ["uv_0", "uv_1", "uv_2", "uv_3"],
 "material": "MW67_WaterInkKnife（FBX 内已接 BaseColor + Normal；MRA 未接线，留给 Unity 侧按通道解包）",
 "textures": [
   {"role": "BaseColor(sRGB)", "file": "exported\\Textures\\Melee_WaterInkKnife_BaseColor.png", "size": [2048, 2048], "bytes": 4273121},
   {"role": "Normal(切线空间)", "file": "exported\\Textures\\Melee_WaterInkKnife_Normal.png", "size": [2048, 2048], "bytes": 2935254},
   {"role": "MRA(遮罩,未接线)", "file": "exported\\Textures\\Melee_WaterInkKnife_MRA.png", "size": [2048, 2048], "bytes": 4536823}],
 "source": "staging\\水墨小刀\\小刀.fbx（源：水墨小刀.zip，11.68MB；源网格 mesh_360，无骨骼/无动画，6526 顶点/6504 三角面）",
 "transform_note": "源长轴 15.615 单位、位于 Z≈409；导出时旋转并缩放 0.0461095 到总长 0.72m、握柄中心归零，无减面。",
 "stay_in_repo": "仅本地 ArtSource 候选区，未复制进 Assets/。"
})
# 三件道具
meta = {
 "Prop_Helmet_HeavyArmor216": {"kind": "场景/装备道具（重装头盔）", "pivot": "底面中心（X/Y 居中，Z 最低点=0）；直立朝 +Z，正面朝 Blender -Y（Unity +Z）。", "mat": "MW67_Helmet216（FBX 内已接 BaseColor + Normal；M 贴图未接线）",
   "tex_roles": ["BaseColor(sRGB)", "Normal(切线空间)", "M(遮罩,未接线)"], "note": "源 8119 三角面，Decimate 0.8 后 6494 三角面；保留 1 套 UV。"},
 "Prop_HelmetVisor216": {"kind": "场景小件（面罩/挡片，源无贴图）", "pivot": "底面中心（X/Y 居中，Z 最低点=0）；直立朝 +Z。", "mat": "MW67_HelmetVisor216（纯色，Metallic 0.5 / Roughness 0.42）", "tex_roles": [], "note": "源 228 三角面，未减面；FBX 材质槽无任何贴图，预览为浅钢灰纯色。"},
 "Prop_ShieldPlate": {"kind": "场景小件（弧形盾板/护板，源无贴图）", "pivot": "底面中心（X/Y 居中，Z 最低点=0）；直立朝 +Z。", "mat": "MW67_ShieldPlate（纯色，Metallic 0.5 / Roughness 0.42）", "tex_roles": [], "note": "源 384 三角面，未减面；FBX 材质槽无任何贴图，预览为浅钢灰纯色。"},
}
for pid in ["Prop_Helmet_HeavyArmor216", "Prop_HelmetVisor216", "Prop_ShieldPlate"]:
    r = ver[pid]; pr = props[pid]; m = meta[pid]
    tex = []
    if pid == "Prop_Helmet_HeavyArmor216":
        tex = [
         {"role": "BaseColor(sRGB)", "file": "exported\\Textures\\Prop_Helmet_HeavyArmor216_BaseColor.png", "size": [2048, 2048], "bytes": 3244999},
         {"role": "Normal(切线空间)", "file": "exported\\Textures\\Prop_Helmet_HeavyArmor216_Normal.png", "size": [2048, 2048], "bytes": 7017894},
         {"role": "M(遮罩,未接线)", "file": "exported\\Textures\\Prop_Helmet_HeavyArmor216_M.png", "size": [2048, 2048], "bytes": 5171601}]
    exp.append({
     "id": pid, "kind": m["kind"], "fbx": "exported\\%s.fbx" % pid, "preview": "previews\\%s.png" % pid, "bytes": r["bytes"],
     "tris": r["tris"], "tris_source": pr["tris_before"], "decimate_ratio": pr["decimate_ratio"], "verts": r["verts"],
     "size_blender_xyz_m": r["size_blender_xyz"], "size_unity_xyz_m": [r["size_blender_xyz"][0], r["size_blender_xyz"][2], r["size_blender_xyz"][1]],
     "bounds_blender_min": r["bounds_min_blender"], "bounds_blender_max": r["bounds_max_blender"],
     "pivot_and_axes": m["pivot"], "uv_channels": pr["uv_layers"], "material": m["mat"], "textures": tex,
     "source": "小兵7个.fbx → 对象 %s（%s）" % (pr["source_object"], m["kind"]), "note": m["note"]
    })
# 小兵变体
s7 = J("soldiers7.json"); s7b = J("soldiers7_bounds.json")
soldier_meta = {
 "DT_FireFlamer_01_3P_HD.ao": ("火焰喷射兵（全身）", ["DT_FireFlamer_01_173_C_HD.tga", "DT_FireFlamer_01_173_N_HD.tga"]),
 "DT_RPGer_01_3P_HD": ("火箭筒兵（全身）", ["DT_assaulter_01_C_HD.png", "DT_assaulter_01_N_HD.png"]),
 "DT_Shield_01_3P_HD.ao": ("盾兵（全身 22735 面 + 小盾片 384 面）", ["M_Upper_Clothes_Clothes_DT_Shield_01_175_C_HD.tga", "M_Upper_Clothes_Clothes_DT_Shield_01_175_N_HD.tga"]),
 "DT_sniper_01_3P_HD.ao": ("狙击手（全身）", ["M_DT_sniper_01_172_C_HD.tga", "M_DT_sniper_01_172_N_HD.tga"]),
 "HS_FireFlamer_01_3P_HD.ao": ("头盔/头部变体火焰兵（全身）", ["HS_FireFlamer_C_HD.tga", "HS_FireFlamer_N_HD.tga"]),
 "M_DT_Heavy_Armor_215_3P_HD.ao": ("重甲 215（全身 39842 面 + 腿挂件 1952 面）", ["DT_Heavy_Armor_215_C_HD.tga", "DT_Heavy_Armor_215_N_HD.tga", "DT_Heavy_Armor_215A_C_HD.tga"]),
 "M_HS_Heavy_Armor_216_3P_HD.ao": ("重甲 216（本体 29194 面 + 半身甲 9623 面）", ["HS_Heavy_Armor_216_C_HD.png", "HS_Heavy_Armor_216_N_HD.png"]),
 "M_Head_Head_Helmet_Heavy_Armor_216_3P_HD.ao": ("重甲 216 头盔附件（头盔 8119 面 + 面罩 228 面）", ["HS_Heavy_Armor_216_a_C_HD.png", "HS_Heavy_Armor_216_a_N_HD.png"]),
 "Raid_DT_FixedBody_01_3P_HD": ("固定体全身兵（全身）", ["Raid_DT_FixedBody_01_3P_C.png", "Raid_DT_FixedBody_01_3P_N.png"]),
}
arm_ad = {a["name"]: a for a in s7["armatures"]}
soldiers = []
for k, v in soldier_meta.items():
    a = arm_ad[k]
    objs = [o for o in s7b if o["parent"] == k]
    tris = sum(o["tris"] for o in objs)
    zmin = min(o["min"][2] for o in objs); zmax = max(o["max"][2] for o in objs)
    xmin = min(o["min"][0] for o in objs); xmax = max(o["max"][0] for o in objs)
    soldiers.append({"armature": k, "label": v[0], "bones": a["bone_count"], "tris": tris, "height_m": round(zmax - zmin, 3),
        "x_range": [round(xmin, 3), round(xmax, 3)], "meshes": [{"name": o["name"], "tris": o["tris"]} for o in objs],
        "textures_cn": v[1], "actions": 0})
bosses = []
for fn, cn in boss_files.items():
    j = J(fn); a = j["armatures"][0]
    bosses.append({"name_cn": cn, "file": boss_fbx[fn], "size_mb": j["size_mb"], "tris": j["total_tris"], "verts": j["total_verts"],
        "meshes": j["mesh_count"], "armature": a["name"], "bones": a["bone_count"], "actions": 0,
        "size_m": j["bounds"]["size"], "materials": sorted(set(m["name"] for o in j["objects"] for m in o.get("materials", []))), "images": len(j["images"]),
        "mesh_tris": [{"name": o["name"], "tris": o["tris"]} for o in j["objects"]]})
data = {
 "generated": "2026-12-26",
 "scope": "MW67 角色 / 首领 / 近战武器 / 小型道具候选盘点（只读源素材；产出仅写入 BreachProtocolUnity\\ArtSource\\MW67Candidates\\CharsProps）",
 "output_root": BASE,
 "source_root": "D:\\图形资产\\MW67\\三角洲人物模型",
 "game_reference": {"project": "G:\\AI work\\GAME\\BreachProtocolUnity（Unity 2022.3.62f3c1 + URP 14.0.12）",
   "enemy_kind_enum": ["Assault", "Rifleman", "Heavy", "Boss", "FlameRaider", "FrostBruiser", "ShockStalker"],
   "boss_patterns_cn": {"Breacher": "破城者", "MoltenOverlord": "熔核主宰", "StormMarshal": "天穹执政官", "EclipseWarden": "星蚀典狱长"},
   "baseline_models": {"enemy_assault": {"tris": 16628, "size_m": [1.0778, 1.1297, 2.14], "actions": ["Idle", "Run", "Fire", "Hit"]},
                       "enemy_melee": {"tris": 15628, "size_m": [1.0539, 1.0555, 2.1321], "actions": ["Idle", "Run", "Fire", "Hit"]},
                       "boss_storm_marshal": {"tris": 19700, "size_m": [1.3728, 1.485, 2.27], "actions": ["Idle", "Run", "Fire", "Hit"]}},
   "code_hooks": ["EnemyController.PlayVisualClip 播放 Idle/Run/Fire/Hit", "EnemyController.BuildMeleePresentation 查找 Arm.R / Arm.L / Arm.R_end / Arm.L_end 并创建 MeleeRightRig / MeleeLeftRig / MeleeRightMount / MeleeLeftMount", "ModelLibrary 按材质槽名映射世界材质"]},
 "exported": exp,
 "analyzed_not_exported": {
   "soldiers_fbx": {"file": "干员+boss+小兵模型\\小兵模型\\小兵7个.fbx", "size_mb": s7["size_mb"], "tris": s7["total_tris"], "verts": s7["total_verts"], "meshes": s7["mesh_count"], "armatures": s7["armature_count"], "actions": 0,
     "note": "单文件内 9 套骨架 / 13 个网格并排摆放；8 套全身或半身变体 + 1 套头盔附件；贴图 22 张 2048×2048 打包在 FBX 内，另有同名散图在 干员+boss+小兵模型\\小兵模型\\textures\\。全部无内置动画，骨骼为 Mixamo 命名（Root/Hips/Spine/RightShoulder/RightArm/RightHand…），与现有 EnemyController 需要的 Arm.R/Arm.L 不一致。", "variants": soldiers},
   "bosses": bosses,
   "knife_source": {"zip": "水墨小刀.zip（11.68MB）", "extracted": "staging\\水墨小刀\\（小刀.fbx 492KB、小刀.obj 777KB、3 张 2048×2048 PNG）+ 探查报告 analysis\\melee_knife.json", "other_zips": {"水墨云图.zip": "263.6MB，仅核对中央目录（含 水墨云图无骨骼\\水墨云图.fbx 5.66MB、水墨云图.blend 104.6MB 等），未提取未探查", "基础干员（无深蓝）.zip": "2033MB，仅核对中央目录，未解压", "蚀金玫瑰.zip": "1288MB，仅核对中央目录，未解压"}},
   "boss_textures_note": "5 个 Boss 目录各自带 textures\\ 子目录（约 70 个文件，其中大量文件名重复，疑为合集倾倒）；每个 Boss 的 FBX 内已打包 6～11 张 2048×2048 贴图，重挂材质时可直接从 FBX 取用。"
 },
 "recommended_mapping": {
   "disclaimer": "依据文件名语义、骨架数量、面数与游戏 EnemyKind / BossPattern 枚举给出；外观契合度未逐个渲染确认，属建议而非结论。",
   "enemies": [
     {"game": "FlameRaider", "candidate": "DT_FireFlamer_01_3P_HD", "tris": 20227, "height_m": 1.821, "scale_to_2.14m": 1.18, "priority": "高：同名直配；右手炽焰长刃（原程序化 0.62m 方块刃）可换 Melee_WaterInkKnife"},
     {"game": "Assault", "candidate": "DT_RPGer_01_3P_HD", "tris": 24246, "height_m": 2.031, "scale_to_2.14m": 1.05, "priority": "高"},
     {"game": "Rifleman", "candidate": "DT_sniper_01_3P_HD", "tris": 23125, "height_m": 1.801, "scale_to_2.14m": 1.19, "priority": "中"},
     {"game": "Heavy", "candidate": "M_HS_Heavy_Armor_216_3P_HD（全身 29194 面 + 半身甲 9623 面；头盔可用 Prop_Helmet_HeavyArmor216）", "tris": 38817, "height_m": 1.822, "scale_to_2.14m": 1.17, "priority": "高"},
     {"game": "Heavy 备选", "candidate": "M_DT_Heavy_Armor_215_3P_HD", "tris": 41794, "height_m": 1.800, "scale_to_2.14m": 1.19, "priority": "中（三角面最多，需减面）"},
     {"game": "FrostBruiser", "candidate": "HS_FireFlamer_01_3P_HD", "tris": 17729, "height_m": 1.824, "scale_to_2.14m": 1.17, "priority": "低：仅体型可借，与霜甲主题不贴合"},
     {"game": "ShockStalker", "candidate": "Raid_DT_FixedBody_01_3P_HD", "tris": 27096, "height_m": 1.814, "scale_to_2.14m": 1.18, "priority": "低"},
     {"game": "Heavy/精英盾卫", "candidate": "DT_Shield_01_3P_HD", "tris": 23119, "height_m": 1.823, "scale_to_2.14m": 1.17, "priority": "低：可作持盾重装变体"}
   ],
   "bosses": [
     {"game_pattern": "EclipseWarden（星蚀典狱长，主推）", "candidate": "渡鸦（M_DT_BOSS05_3P_HD，133 骨，6 网格，59947 面）", "height_m": 1.827, "scale_to_2.27m": 1.24, "reason": "骨架最全、贴图含 Coat（大衣）与 Head/Body 分区，主题偏暗色；仅为命名与骨架推测"},
     {"game_pattern": "Breacher（破城者，主推）", "candidate": "雷斯（M_Reis_220_3P_HD，113 骨，5 网格，57617 面）", "height_m": 1.847, "scale_to_2.27m": 1.23, "reason": "骨数第二，贴图含 Overcoat / Pants / Face 分区，偏重装执法；推测"},
     {"game_pattern": "MoltenOverlord（熔核主宰，主推）", "candidate": "博士（M_HS_Romytheus_3P_HD，91 骨，5 网格，43382 面）", "height_m": 1.805, "scale_to_2.27m": 1.26, "reason": "面数最低、Romytheus 属 HS 系列，可当学者型首领；推测"},
     {"game_pattern": "StormMarshal（天穹执政官，主推）", "candidate": "老太（F_HS_BOSS03_HD，75 骨，5 网格，47064 面）", "height_m": 1.820, "scale_to_2.27m": 1.25, "reason": "唯一女性骨架（F_ 前缀），与现行男性重甲首领形成区分；推测"},
     {"game_pattern": "第 5 名候选 / 备选", "candidate": "赛医德（M_DT_Maurice_205_3P_HD，75 骨，3 网格，52874 面）", "height_m": 1.808, "scale_to_2.27m": 1.26, "reason": "网格最整（3 块），可直接顶替任一 Boss"}
   ],
   "melee_weapon": "Melee_WaterInkKnife：总长 0.72m，握柄中心为原点、刀尖沿本地 +Z 0.558m；可替换 FlameRaider 挂在 MeleeRightMount 下的 FlameBladeBody/FlameBladeSpine/FlameBladeGuard/FlameBladeHilt（原程序化刃身 0.62m，挂点下已有 8° 俯仰与 -38°/-12° 的 Rig 旋转），也可用于拾取物或展台陈列。",
   "props": "Prop_Helmet_HeavyArmor216 可作补给点/陈列头盔，或重装兵替换件；Prop_HelmetVisor216（228 面）与 Prop_ShieldPlate（384 面）源模型无贴图，适合当纯色挡片/掩体小装饰。"
 },
 "integration_notes": [
   "导出参数与项目现有 Tools\\blender\\build_breach_models.py 的 export_model 一致：axis_forward=-Z、axis_up=Y、apply_scale_options=FBX_SCALE_UNITS、bake_space_transform=True、path_mode=AUTO。Unity 侧本地轴向为：Blender X→Unity X（左向取反）、Blender Z→Unity Y（上）、Blender -Y→Unity +Z（前）；以上为按导出参数换算，未在 Unity 编辑器内实测。",
   "4 个 FBX 只含 1 个静态网格、无骨骼、无动画；Unity 导入后按静态网格使用即可（勾选 Read/Write 仅在做减面或合并时需要）。",
   "材质槽名已改为 MW67_ 前缀，不命中 ModelLibrary 现有 armor/fabric/mark 等关键字；需要在 Unity 侧用独立材质映射（按 MW67_ 前缀或按 FBX 内已接的贴图路径）。",
   "小刀贴图 3 张、头盔贴图 3 张均为 2048×2048；建议 Unity 内按质量档压到 1024 或 512（BC7 / ASTC），MRA 按通道解包（R=金属度、G=粗糙度、B=AO 仅为通用假设，未核对源引擎通道定义）。",
   "小刀保留 4 套 UV（uv_0～uv_3），Unity 默认用 uv0；其余 3 套如无光照图需求可在 Blender 中删除后再导出。",
   "若要把小兵/Boss 接入 EnemyController：需要补 ① 骨骼名映射或重定向（MW67 为 Mixamo 风格 Root/Hips/Spine/RightArm/RightHand，现有代码找 Arm.R/Arm.L/Arm.R_end/Arm.L_end）② Idle/Run/Fire/Hit 四段动画（MW67 源模型全部 0 动画）③ 材质重挂（FBX 内槽名为 材质 / 材质.00x）④ 按源高缩放：小兵 1.05～1.19 倍对齐 2.13～2.14m，Boss 约 1.23～1.26 倍对齐 2.27m；缩后横向约 1.6～1.7m 宽于现有基线（1.08～1.49m），可能需收臂或调碰撞体。",
   "小兵7个.fbx 中 Heavy_Armor_216 与 DT_FireFlamer 位于同一站位（X≈-0.7～0.7）互相重叠，拆分时按骨架归属（parent）取网格，不要按空间位置取。"
 ],
 "verification": {
   "method": "scripts\\verify_exports.py 逐件重新导入 exported\\*.fbx 回读三角面、顶点、包围盒、材质与贴图路径；结果写入 analysis\\verify_exports.json",
   "result": "4/4 通过：网格数均为 1、骨架数 0、面数与导出记录一致；小刀/头盔的 BaseColor 与 Normal 相对路径在 exported\\Textures\\ 下可解析（2048×2048）；面罩与盾板材质无贴图（与源一致）。",
   "blender": "G:\\AI work\\GAME\\tools\\blender-4.5.18\\blender-4.5.18-windows-x64\\blender.exe（4.5.18 LTS）",
   "not_tested": "未在 Unity 编辑器/运行时内导入或渲染；未做小兵/Boss 的导出、减面、重定向与预览。"
 },
 "copyright_notice": "MW67 素材为《三角洲行动》客户端提取物，版权归原权利方所有；仅可在本地做原型验证与内部评估，不得进入对外构建或发行包。正式发布前必须替换为原创或已获授权的模型与贴图。"
}
with open(os.path.join(BASE, "char_candidates.json"), "w", encoding="utf-8") as f:
    json.dump(data, f, ensure_ascii=False, indent=2)
print("JSON_OK bytes", os.path.getsize(os.path.join(BASE, "char_candidates.json")))
# 预览拼图
from PIL import Image, ImageDraw, ImageFont
items = [("Melee_WaterInkKnife", "Melee_WaterInkKnife | 6504 tris | 0.72 m"), ("Prop_Helmet_HeavyArmor216", "Prop_Helmet_HeavyArmor216 | 6494 tris | 0.30 m"),
         ("Prop_HelmetVisor216", "Prop_HelmetVisor216 | 228 tris | 0.18 m"), ("Prop_ShieldPlate", "Prop_ShieldPlate | 384 tris | 0.18 m")]
sheet = Image.new("RGB", (1024, 1024), (24, 26, 30)); dr = ImageDraw.Draw(sheet)
try: font = ImageFont.truetype("arial.ttf", 17)
except Exception: font = ImageFont.load_default()
for i, (fn, label) in enumerate(items):
    im = Image.open(os.path.join(BASE, "previews", fn + ".png")).convert("RGB")
    sheet.paste(im, ((i % 2) * 512, (i // 2) * 512)); dr.text(((i % 2) * 512 + 12, (i // 2) * 512 + 8), label, fill=(255, 220, 90), font=font)
sheet.save(os.path.join(BASE, "previews", "chars_props_sheet.png")); print("SHEET_OK")
