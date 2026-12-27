"""把已获授权的 MW67 角色整理成 BreachProtocol 使用的近景、远景和动作资源。

源文件只读。脚本在 Blender 内存中清理网格、重挂材质、生成动作并导出 FBX，
同时把角色贴图压到 1024 像素后写入 Unity 的 Resources 目录。
"""

from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Euler, Matrix, Vector


PROJECT = Path(__file__).resolve().parents[2]
MODEL_OUTPUT = PROJECT / "Assets" / "Resources" / "Models"
TEXTURE_OUTPUT = PROJECT / "Assets" / "Resources" / "Art" / "Textures" / "MW67"
PREVIEW_OUTPUT = PROJECT / "ArtSource" / "MW67Candidates" / "Adapted" / "previews"
RECORD_OUTPUT = PROJECT / "ArtSource" / "MW67Candidates" / "Adapted" / "build_records.json"
SOLDIER_BLEND = Path(
    r"D:\图形资产\MW67\三角洲人物模型\干员+boss+小兵模型\小兵模型\无标题.blend"
)
SOLDIER_TEXTURES = SOLDIER_BLEND.parent / "textures"
BOSS_BLEND_DIR = SOLDIER_BLEND.parents[1] / "boss模型"
KNIFE_WEAPON = {
    "fbx": PROJECT
    / "ArtSource"
    / "MW67Candidates"
    / "CharsProps"
    / "exported"
    / "Melee_WaterInkKnife.fbx",
    "texture_dir": PROJECT
    / "ArtSource"
    / "MW67Candidates"
    / "CharsProps"
    / "exported"
    / "Textures",
    "material": "MW67_WaterInkKnife",
    "texture_prefix": "WaterInkKnife",
    "source_textures": {
        "BaseColor": "Melee_WaterInkKnife_BaseColor.png",
        "Normal": "Melee_WaterInkKnife_Normal.png",
        "Mask": "Melee_WaterInkKnife_MRA.png",
    },
    "bone": "Weapon_RightHand_Joint",
    "grip_final": (-0.105, -0.445, 1.31),
    "blade_direction": (0.08, -0.78, 0.62),
    "scale": 0.90,
    "lod0_ratio": 0.62,
}


SHIELD_PROP = (
    PROJECT
    / "ArtSource"
    / "MW67Candidates"
    / "CharsProps"
    / "exported"
    / "Prop_ShieldPlate.fbx"
)


def gun_weapon(
    file_name: str,
    scale: float,
    grip_offset=(0.0, 0.0, 0.0),
    support_grip=(0.0, 0.0, 0.0),
) -> dict:
    """给远程角色挂一把已有原创枪械，枪口沿角色前方 -Y。"""
    return {
        "fbx": PROJECT / "Assets" / "Resources" / "Models" / file_name,
        "preserve_materials": True,
        "name": "MW67_Gun",
        "bone": "Weapon_RightHand_Joint",
        "bone_relative": True,
        "grip_offset": grip_offset,
        "barrel_direction": (0.0, -1.0, 0.0),
        "support_grip": support_grip,
        "support_bone": "Weapon_LeftHand_Grip_Joint",
        "scale": scale,
        "lod0_ratio": 0.58,
        "lod1_ratio": 0.28,
    }


R7_GUN = gun_weapon("fp_r7.fbx", 0.72, support_grip=(0.020, -0.200, -0.035))
AWM_GUN = gun_weapon("fp_awm.fbx", 0.64, support_grip=(0.018, -0.270, -0.030))
S12_GUN = gun_weapon("fp_s12.fbx", 0.68, support_grip=(0.018, -0.230, -0.025))
V4_GUN = gun_weapon("fp_v4.fbx", 0.55, support_grip=(0.022, -0.310, -0.040))


CONFIGS = {
    "flame": {
        "blend": SOLDIER_BLEND,
        "armature": "DT_FireFlamer_01_3P_HD.ao",
        "meshes": [
            {
                "source": "DT_FireFlamer_01_3P_HD.mo",
                "material": "MW67_FlameRaider",
                "texture_prefix": "FlameRaider",
                "source_textures": {
                    "BaseColor": "DT_FireFlamer_01_173_C_HD.tga",
                    "Normal": "DT_FireFlamer_01_173_N_HD.tga",
                    "Mask": "DT_FireFlamer_01_173_M_HD.tga",
                },
            }
        ],
        "weapon": {**KNIFE_WEAPON, "scale": 0.90},
        "melee_style": "chop",
        "output": "mw67_enemy_melee_flame",
        "target_height": 2.12,
        "lod0_ratio": 0.85,
        "lod_ratio": 0.32,
        "preview": "flame",
    },
    "heavy": {
        "blend": SOLDIER_BLEND,
        "armature": "M_HS_Heavy_Armor_216_3P_HD.ao",
        "meshes": [
            {
                "source": "M_HS_Heavy_Armor_216_3P_HD.mo.001",
                "material": "MW67_HeavyBody",
                "texture_prefix": "HeavyBody",
                "source_textures": {
                    "BaseColor": "HS_Heavy_Armor_216_C_HD.png",
                    "Normal": "HS_Heavy_Armor_216_N_HD.png",
                    "Mask": "HS_Heavy_Armor_216_M_HD.png",
                },
            },
            {
                "source": "M_HS_Heavy_Armor_216_3P_HD.mo",
                "material": "MW67_HeavyArmor",
                "texture_prefix": "HeavyArmor",
                "source_textures": {
                    "BaseColor": "HS_Heavy_Armor_216_a_C_HD.png",
                    "Normal": "HS_Heavy_Armor_216_a_N_HD.png",
                    "Mask": "HS_Heavy_Armor_216_a_M_HD.png",
                },
            },
        ],
        "weapon": S12_GUN,
        "output": "mw67_enemy_heavy",
        "target_height": 2.14,
        "lod0_ratio": 0.57,
        "lod_ratio": 0.18,
        "preview": "heavy",
        "pose": {"arm_out": 0.37, "forearm_in": 0.29, "forearm_lift": 0.24, "lean": 3.0},
    },
    "breacher": {
        "blend": BOSS_BLEND_DIR / "雷斯" / "无标题.blend",
        "texture_dir": BOSS_BLEND_DIR / "雷斯" / "textures",
        "armature": "M_Reis_220_3P_HD.ao",
        "meshes": [
            {
                "source": "M_Reis_220_3P_HD.mo",
                "material": "MW67_BreacherFace",
                "texture_prefix": "BreacherFace",
                "source_textures": {
                    "BaseColor": "M_Head_Faces_Face_REIS_New_220_C.png",
                    "Normal": "M_Head_Faces_Face_REIS_New_220_N.png",
                    "Mask": "M_Head_Faces_Face_REIS_New_220_M.png",
                },
            },
            {
                "source": "M_Reis_220_3P_HD.mo.001",
                "material": "MW67_BreacherLower",
                "texture_prefix": "BreacherLower",
                "source_textures": {
                    "BaseColor": "M_HS_Romytheus_Lower_C.tga",
                    "Normal": "M_HS_Romytheus_Lower_N.tga",
                    "Mask": "M_HS_Romytheus_Lower_MRA.tga",
                },
            },
            {
                "source": "M_Reis_220_3P_HD.mo.002",
                "material": "MW67_BreacherUpper",
                "texture_prefix": "BreacherUpper",
                "source_textures": {
                    "BaseColor": "M_Upper_Clothes_Clothes_REIE_New_220_C.tga",
                    "Normal": "M_HS_Romytheus_Upper_N.tga",
                    "Mask": "M_HS_Romytheus_Upper_MRA.tga",
                },
            },
            {
                "source": "M_Reis_220_3P_HD.mo.003",
                "material": "MW67_BreacherOvercoat",
                "texture_prefix": "BreacherOvercoat",
                "source_textures": {
                    "BaseColor": "M_Upper_Clothes_Overcoat_REIS_New_220_C.tga",
                    "Normal": "M_Upper_Clothes_Overcoat_REIS_New_220_N.tga",
                    "Mask": "M_Upper_Clothes_Overcoat_REIS_New_220_M.tga",
                },
            },
        ],
        "weapon": V4_GUN,
        "output": "mw67_boss_breacher",
        "target_height": 2.27,
        "lod0_ratio": 0.52,
        "lod_ratio": 0.17,
        "preview": "breacher",
        "pose": {"arm_out": 0.35, "forearm_in": 0.30, "forearm_lift": 0.24, "lean": 3.5},
    },
    "assault": {
        "blend": SOLDIER_BLEND,
        "armature": "DT_RPGer_01_3P_HD",
        "meshes": [
            {
                "source": "DT_RPGer_01_3P_HD.001",
                "material": "MW67_Assault",
                "texture_prefix": "Assault",
                "source_textures": {
                    "BaseColor": "DT_assaulter_01_C_HD.png",
                    "Normal": "DT_assaulter_01_N_HD.png",
                    "Mask": "DT_assaulter_01_S_HD.png",
                },
            }
        ],
        "weapon": R7_GUN,
        "output": "mw67_enemy_assault",
        "target_height": 2.12,
        "lod0_ratio": 0.88,
        "lod_ratio": 0.28,
        "preview": "assault",
    },
    "rifleman": {
        "blend": SOLDIER_BLEND,
        "armature": "DT_sniper_01_3P_HD.ao",
        "meshes": [
            {
                "source": "DT_sniper_01_3P_HD.mo",
                "material": "MW67_Rifleman",
                "texture_prefix": "Rifleman",
                "source_textures": {
                    "BaseColor": "M_DT_sniper_01_172_C_HD.tga",
                    "Normal": "M_DT_sniper_01_172_N_HD.tga",
                    "Mask": "M_DT_sniper_01_172_M_HD.tga",
                },
            }
        ],
        "weapon": AWM_GUN,
        "output": "mw67_enemy_rifleman",
        "target_height": 2.14,
        "lod0_ratio": 0.88,
        "lod_ratio": 0.28,
        "preview": "rifleman",
    },
    "frost": {
        "blend": SOLDIER_BLEND,
        "armature": "DT_Shield_01_3P_HD.ao",
        "meshes": [
            {
                "source": "DT_Shield_01_3P_HD.mo.001",
                "material": "MW67_FrostBruiser",
                "texture_prefix": "FrostBruiser",
                "source_textures": {
                    "BaseColor": "M_Upper_Clothes_Clothes_DT_Shield_01_175_C_HD.tga",
                    "Normal": "M_Upper_Clothes_Clothes_DT_Shield_01_175_N_HD.tga",
                    "Mask": "M_Upper_Clothes_Clothes_DT_Shield_01_175_M_HD.tga",
                },
            }
        ],
        "weapon": {**KNIFE_WEAPON, "scale": 1.15},
        "shield": {
            "fbx": SHIELD_PROP,
            "name": "MW67_Shield",
            "material": "MW67_ShieldPlate",
            "parent_bone": "LeftForeArm",
            "center_offset": (0.110, -0.290, 0.100),
            "rotation_euler": (0.0, -5.0, 13.0),
            "size": (0.720, 0.150, 0.920),
            "front_panel_scale": (0.86, 0.72, 0.86),
            "front_panel_offset": (0.0, -0.045, 0.0),
            "lod1_ratio": 0.42,
        },
        "melee_style": "heavy",
        "output": "mw67_enemy_melee_frost",
        "target_height": 2.14,
        "lod0_ratio": 0.86,
        "lod_ratio": 0.28,
        "preview": "frost",
        "pose": {"arm_out": 0.36, "forearm_in": 0.30, "forearm_lift": 0.25, "lean": 3.5},
    },
    "shock": {
        "blend": SOLDIER_BLEND,
        "armature": "Raid_DT_FixedBody_01_3P_HD",
        "meshes": [
            {
                "source": "Raid_DT_FixedBody_01_3P_HD.001",
                "material": "MW67_ShockStalker",
                "texture_prefix": "ShockStalker",
                "source_textures": {
                    "BaseColor": "Raid_DT_FixedBody_01_3P_C.png",
                    "Normal": "Raid_DT_FixedBody_01_3P_N.png",
                    "Mask": "Raid_DT_FixedBody_01_3P_MRA.png",
                },
            }
        ],
        "weapon": {**KNIFE_WEAPON, "scale": 0.96},
        "melee_style": "slash",
        "output": "mw67_enemy_melee_shock",
        "target_height": 2.14,
        "lod0_ratio": 0.76,
        "lod_ratio": 0.24,
        "preview": "shock",
        "pose": {"arm_out": 0.29, "forearm_in": 0.34, "forearm_lift": 0.28, "lean": 5.0},
    },
    "storm": {
        "blend": BOSS_BLEND_DIR / "老太" / "无标题.blend",
        "texture_dir": BOSS_BLEND_DIR / "老太" / "textures",
        "armature": "F_HS_BOSS03_HD.ao",
        "meshes": [
            {
                "source": "F_HS_BOSS03_HD.mo.002",
                "material": "MW67_StormUpper",
                "texture_prefix": "StormUpper",
                "source_textures": {
                    "BaseColor": "F_HS_Upper_BOSS03_C.tga",
                    "Normal": "F_HS_Upper_BOSS03_N.tga",
                    "Mask": "F_HS_Upper_BOSS03_MRA.tga",
                },
            },
            {
                "source": "F_HS_BOSS03_HD.mo.001",
                "material": "MW67_StormFace",
                "texture_prefix": "StormFace",
                "source_textures": {
                    "BaseColor": "F_Head_Faces_Face_HS_BOSS03_C.tga",
                    "Normal": "F_Head_Faces_Face_HS_BOSS03_N.tga",
                    "Mask": "F_Head_Faces_Face_HS_BOSS03_MRA.tga",
                },
            },
            {
                "source": "F_HS_BOSS03_HD.mo",
                "material": "MW67_StormTV",
                "texture_prefix": "StormTV",
                "source_textures": {
                    "BaseColor": "M_Upper_TV_AV_HS_BOSS03_C.tga",
                    "Normal": "M_Upper_TV_AV_HS_BOSS03_N.tga",
                    "Mask": "M_Upper_TV_AV_HS_BOSS03_MRA.tga",
                },
            },
            {
                "source": "F_HS_BOSS03_HD.mo.004",
                "material": "MW67_StormLower",
                "texture_prefix": "StormLower",
                "source_textures": {
                    "BaseColor": "F_HS_Lower_BOSS03_C.tga",
                    "Normal": "F_HS_Lower_BOSS03_N.tga",
                    "Mask": "F_HS_Lower_BOSS03_MRA.tga",
                },
            },
        ],
        "weapon": AWM_GUN,
        "output": "mw67_boss_storm_marshal",
        "target_height": 2.27,
        "lod0_ratio": 0.69,
        "lod_ratio": 0.22,
        "preview": "storm",
        "pose": {"arm_out": 0.34, "forearm_in": 0.31, "forearm_lift": 0.25, "lean": 3.5},
    },
    "molten": {
        "blend": BOSS_BLEND_DIR / "博士" / "无标题.blend",
        "texture_dir": BOSS_BLEND_DIR / "博士" / "textures",
        "armature": "M_HS_Romytheus_3P_HD.ao",
        "meshes": [
            {
                "source": "M_HS_Romytheus_3P_HD.mo",
                "material": "MW67_MoltenUpper",
                "texture_prefix": "MoltenUpper",
                "source_textures": {
                    "BaseColor": "M_HS_Romytheus_Upper_C.tga",
                    "Normal": "M_HS_Romytheus_Upper_N.tga",
                    "Mask": "M_HS_Romytheus_Upper_MRA.tga",
                },
            },
            {
                "source": "M_HS_Romytheus_3P_HD.mo.001",
                "material": "MW67_MoltenLower",
                "texture_prefix": "MoltenLower",
                "source_textures": {
                    "BaseColor": "M_HS_Romytheus_Lower_C.tga",
                    "Normal": "M_HS_Romytheus_Lower_N.tga",
                    "Mask": "M_HS_Romytheus_Lower_MRA.tga",
                },
            },
            {
                "source": "M_HS_Romytheus_3P_HD.mo.003",
                "material": "MW67_MoltenFace",
                "texture_prefix": "MoltenFace",
                "source_textures": {
                    "BaseColor": "M_HS_Romytheus_Face_C.tga",
                    "Normal": "M_HS_Romytheus_Face_N.tga",
                    "Mask": "M_HS_Romytheus_Face_CSAR.tga",
                },
            },
        ],
        "weapon": V4_GUN,
        "output": "mw67_boss_molten_overlord",
        "target_height": 2.27,
        "lod0_ratio": 0.76,
        "lod_ratio": 0.25,
        "preview": "molten",
        "pose": {"arm_out": 0.33, "forearm_in": 0.32, "forearm_lift": 0.26, "lean": 4.0},
    },
    "eclipse": {
        "blend": BOSS_BLEND_DIR / "渡鸦" / "无标题.blend",
        "texture_dir": BOSS_BLEND_DIR / "渡鸦" / "textures",
        "armature": "M_DT_BOSS05_3P_HD.ao",
        "meshes": [
            {
                "source": "M_DT_BOSS05_3P_HD.mo",
                "material": "MW67_EclipseBody",
                "texture_prefix": "EclipseBody",
                "source_textures": {
                    "BaseColor": "M_DT_BOSS05_Body_C.png",
                    "Normal": "M_DT_BOSS05_Body_N.png",
                    "Mask": "M_DT_BOSS05_Body_MRA.png",
                },
            },
            {
                "source": "M_DT_BOSS05_3P_HD.mo.002",
                "material": "MW67_EclipseHead",
                "texture_prefix": "EclipseHead",
                "source_textures": {
                    "BaseColor": "M_DT_BOSS05_Head_C.png",
                    "Normal": "M_DT_BOSS05_Head_CSAR.png",
                    "Mask": "M_DT_BOSS05_Head_MRA.png",
                },
            },
            {
                "source": "M_DT_BOSS05_3P_HD.mo.003",
                "material": "MW67_EclipseHead",
                "texture_prefix": "EclipseHead",
                "source_textures": {
                    "BaseColor": "M_DT_BOSS05_Head_C.png",
                    "Normal": "M_DT_BOSS05_Head_CSAR.png",
                    "Mask": "M_DT_BOSS05_Head_MRA.png",
                },
            },
            {
                "source": "M_DT_BOSS05_3P_HD.mo.005",
                "material": "MW67_EclipseCoat",
                "texture_prefix": "EclipseCoat",
                "source_textures": {
                    "BaseColor": "M_DT_BOSS05_Coat_C.png",
                    "Normal": "M_DT_BOSS05_Coat_N.png",
                    "Mask": "M_DT_BOSS05_Coat_MRA.png",
                },
            },
        ],
        "weapon": R7_GUN,
        "output": "mw67_boss_eclipse_warden",
        "target_height": 2.27,
        "lod0_ratio": 0.59,
        "lod_ratio": 0.20,
        "preview": "eclipse",
        "pose": {"arm_out": 0.33, "forearm_in": 0.31, "forearm_lift": 0.25, "lean": 4.0},
    },
    "standard": {
        "blend": BOSS_BLEND_DIR / "赛医德" / "无标题.blend",
        "texture_dir": BOSS_BLEND_DIR / "赛医德" / "textures",
        "armature": "M_DT_Maurice_205_3P_HD.ao",
        "meshes": [
            {
                "source": "M_DT_Maurice_205_3P_HD.mo",
                "material": "MW67_StandardHead",
                "texture_prefix": "StandardHead",
                "source_textures": {
                    "BaseColor": "M_Head_DT_Maurice_205_C.tga",
                    "Normal": "M_Head_DT_Maurice_205_N.tga",
                    "Mask": "M_Head_DT_Maurice_205_MRA.tga",
                },
            },
            {
                "source": "M_DT_Maurice_205_3P_HD.mo.001",
                "material": "MW67_StandardBody",
                "texture_prefix": "StandardBody",
                "source_textures": {
                    "BaseColor": "M_DT_Maurice_205_C.tga",
                    "Normal": "M_DT_Maurice_205_N.tga",
                    "Mask": "M_DT_Maurice_205_MRA.tga",
                },
            },
            {
                "source": "M_DT_Maurice_205_3P_HD.mo.002",
                "material": "MW67_StandardUpper",
                "texture_prefix": "StandardUpper",
                "source_textures": {
                    "BaseColor": "M_Upper_DT_Maurice_205_C.tga",
                    "Normal": "M_Upper_DT_Maurice_205_N.tga",
                    "Mask": "M_Upper_DT_Maurice_205_MRA.tga",
                },
            },
        ],
        "weapon": S12_GUN,
        "output": "mw67_boss_standard",
        "target_height": 2.27,
        "lod0_ratio": 0.48,
        "lod_ratio": 0.16,
        "preview": "standard",
        "pose": {"arm_out": 0.34, "forearm_in": 0.31, "forearm_lift": 0.25, "lean": 3.5},
    },
}


TRACKED_BONES = [
    "Hips",
    "Spine",
    "Spine1",
    "Spine2",
    "Neck",
    "Head",
    "RightShoulder",
    "RightArm",
    "RightForeArm",
    "RightHand",
    "LeftShoulder",
    "LeftArm",
    "LeftForeArm",
    "LeftHand",
    "RightUpLeg",
    "RightLeg",
    "RightFoot",
    "LeftUpLeg",
    "LeftLeg",
    "LeftFoot",
    "Weapon_RightHand_Joint",
]

POSE_STYLE = {"arm_out": 0.30, "forearm_in": 0.34, "forearm_lift": 0.28, "lean": 4.0}


def triangle_count(mesh) -> int:
    return sum(max(0, len(poly.vertices) - 2) for poly in mesh.polygons)


def update_scene():
    bpy.context.view_layer.update()


def rebuild_material(mesh_obj, spec, texture_dir=SOLDIER_TEXTURES):
    material = bpy.data.materials.new(spec["material"])
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    bsdf = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Metallic"].default_value = 0.28
    bsdf.inputs["Roughness"].default_value = 0.56
    for role, input_name in (("BaseColor", "Base Color"), ("Normal", "Normal")):
        texture = bpy.data.images.load(
            str(texture_dir / spec["source_textures"][role]), check_existing=True
        )
        texture.colorspace_settings.name = "sRGB" if role == "BaseColor" else "Non-Color"
        image_node = nodes.new("ShaderNodeTexImage")
        image_node.image = texture
        if role == "BaseColor":
            links.new(image_node.outputs["Color"], bsdf.inputs[input_name])
        else:
            normal_node = nodes.new("ShaderNodeNormalMap")
            links.new(image_node.outputs["Color"], normal_node.inputs["Color"])
            links.new(normal_node.outputs["Normal"], bsdf.inputs[input_name])
    mesh_obj.data.materials.clear()
    mesh_obj.data.materials.append(material)


def rebuild_plain_material(mesh_obj, material_name, color, metallic, roughness):
    """给没有贴图的 MW67 道具建立单色金属材质，Unity 再按同名槽重映射。"""
    material = bpy.data.materials.new(material_name)
    material.use_nodes = True
    material.diffuse_color = (*color, 1.0)
    bsdf = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    mesh_obj.data.materials.clear()
    mesh_obj.data.materials.append(material)


def tint_preserved_materials(mesh_obj):
    """保留原创枪械材质槽名称，仅给 Blender 预览补上可辨认的颜色。"""
    colors = {
        "accent": (0.75, 0.22, 0.06, 1.0),
        "armor": (0.28, 0.31, 0.36, 1.0),
        "glass": (0.06, 0.16, 0.22, 1.0),
        "gundark": (0.055, 0.060, 0.070, 1.0),
        "gunmetal": (0.24, 0.28, 0.33, 1.0),
        "lens": (0.015, 0.035, 0.05, 1.0),
        "metal": (0.46, 0.50, 0.55, 1.0),
        "polymer": (0.085, 0.090, 0.105, 1.0),
        "sight": (0.12, 0.60, 0.78, 1.0),
    }
    for material in mesh_obj.data.materials:
        if not material:
            continue
        color = colors.get(material.name.lower(), (0.26, 0.30, 0.36, 1.0))
        material.diffuse_color = color
        if material.use_nodes:
            bsdf = next((node for node in material.node_tree.nodes
                         if node.type == "BSDF_PRINCIPLED"), None)
            if bsdf:
                bsdf.inputs["Base Color"].default_value = color


def export_texture(source_name: str, output_prefix: str, role: str, source_dir=SOLDIER_TEXTURES):
    TEXTURE_OUTPUT.mkdir(parents=True, exist_ok=True)
    source = source_dir / source_name
    file_name = f"{output_prefix}.png" if role == "BaseColor" else f"{output_prefix}_{role}.png"
    target = TEXTURE_OUTPUT / file_name
    image = bpy.data.images.load(str(source), check_existing=False)
    if max(image.size) > 1024:
        image.scale(1024, 1024)
    image.file_format = "PNG"
    image.filepath_raw = str(target)
    image.save()
    bpy.data.images.remove(image)
    return target


def normalize_weights(mesh_obj, limit=4):
    groups = mesh_obj.vertex_groups
    for vertex in mesh_obj.data.vertices:
        entries = sorted(
            [(entry.group, entry.weight) for entry in vertex.groups if entry.weight > 1e-6],
            key=lambda item: item[1],
            reverse=True,
        )
        if not entries:
            continue
        kept = entries[:limit]
        kept_ids = {group_id for group_id, _ in kept}
        for group_id, _ in entries[limit:]:
            groups[group_id].remove([vertex.index])
        total = sum(weight for _, weight in kept)
        if total > 0.0:
            for group_id, weight in kept:
                groups[group_id].add([vertex.index], weight / total, "REPLACE")


def apply_decimate(mesh_obj, ratio):
    modifier = mesh_obj.modifiers.new("远景减面", "DECIMATE")
    modifier.ratio = ratio
    modifier.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = mesh_obj
    while mesh_obj.modifiers.find(modifier.name) > 0:
        bpy.ops.object.modifier_move_up(modifier=modifier.name)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    normalize_weights(mesh_obj)


def reset_pose(armature):
    for pose_bone in armature.pose.bones:
        pose_bone.matrix_basis.identity()
    update_scene()


def aim_bone(armature, bone_name, child_name, target_direction):
    pose_bone = armature.pose.bones.get(bone_name)
    child = armature.pose.bones.get(child_name)
    if not pose_bone or not child:
        return
    head = pose_bone.head.copy()
    current = (child.head - head).normalized()
    target = Vector(target_direction).normalized()
    rotation = current.rotation_difference(target).to_matrix().to_4x4()
    pose_bone.matrix = (
        Matrix.Translation(head)
        @ rotation
        @ Matrix.Translation(-head)
        @ pose_bone.matrix
    )
    update_scene()


def rotate_bone(armature, bone_name, axis, degrees):
    pose_bone = armature.pose.bones.get(bone_name)
    if not pose_bone:
        return
    head = pose_bone.head.copy()
    rotation = Matrix.Rotation(math.radians(degrees), 4, Vector(axis))
    pose_bone.matrix = (
        Matrix.Translation(head)
        @ rotation
        @ Matrix.Translation(-head)
        @ pose_bone.matrix
    )
    update_scene()


def translate_bone(armature, bone_name, offset):
    pose_bone = armature.pose.bones.get(bone_name)
    if not pose_bone:
        return
    pose_bone.matrix = Matrix.Translation(Vector(offset)) @ pose_bone.matrix
    update_scene()


def apply_combat_stance(armature, variant=0.0, recoil=0.0, lean=0.0):
    reset_pose(armature)
    forearm_in = max(POSE_STYLE["forearm_in"], 0.36)
    forearm_lift = max(POSE_STYLE["forearm_lift"], 0.28)
    rotate_bone(armature, "Spine", (1, 0, 0), POSE_STYLE["lean"] + lean)
    rotate_bone(armature, "Spine1", (1, 0, 0), 3.0 + lean * 0.45)
    rotate_bone(armature, "Spine1", (0, 0, 1), -20.0)
    rotate_bone(armature, "Head", (1, 0, 0), -4.0 - lean * 0.55)
    rotate_bone(armature, "Head", (0, 0, 1), 12.0)
    aim_bone(armature, "RightUpLeg", "RightLeg", (-0.10, -0.10, -0.99))
    aim_bone(armature, "RightLeg", "RightFoot", (0.02, 0.12, -0.99))
    aim_bone(armature, "LeftUpLeg", "LeftLeg", (0.10, 0.07, -0.99))
    aim_bone(armature, "LeftLeg", "LeftFoot", (-0.02, -0.03, -0.999))
    aim_bone(
        armature,
        "RightArm",
        "RightForeArm",
        (-0.28, -0.12 + recoil * 0.07, -0.95 + recoil * 0.05),
    )
    aim_bone(
        armature,
        "LeftArm",
        "LeftForeArm",
        (0.28, -0.12 + recoil * 0.07, -0.95 + recoil * 0.05),
    )
    aim_bone(
        armature,
        "RightForeArm",
        "RightHand",
        (forearm_in, -0.88, forearm_lift + variant * 0.02 + recoil * 0.10),
    )
    aim_bone(
        armature,
        "LeftForeArm",
        "LeftHand",
        (-forearm_in, -0.88, forearm_lift - 0.03 + variant * 0.02 + recoil * 0.10),
    )
    if "Weapon_RightHand_Joint" in armature.pose.bones:
        rotate_bone(
            armature,
            "Weapon_RightHand_Joint",
            (1, 0, 0),
            -2.0 + variant * 1.5 - recoil * 4.5,
        )


def pose_idle(armature, phase):
    breath = math.sin(phase * math.tau)
    apply_combat_stance(armature, variant=breath, lean=breath * 0.9)
    rotate_bone(armature, "Head", (0, 1, 0), breath * 0.8)


def pose_run(armature, phase):
    swing = math.sin(phase * math.tau)
    apply_combat_stance(armature, variant=swing, lean=5.5)
    forearm_in = max(POSE_STYLE["forearm_in"], 0.36)
    forearm_lift = max(POSE_STYLE["forearm_lift"], 0.28)
    bob = 0.022 * (0.5 - 0.5 * math.cos(phase * math.tau * 2.0))
    translate_bone(armature, "Hips", (0.0, 0.0, bob))
    rotate_bone(armature, "Hips", (0, 0, 1), swing * 4.0)
    rotate_bone(armature, "Hips", (0, 1, 0), swing * 2.2)
    rotate_bone(armature, "Spine1", (0, 0, 1), -swing * 5.0)
    rotate_bone(armature, "Spine2", (0, 1, 0), -swing * 2.6)
    rotate_bone(armature, "RightShoulder", (0, 1, 0), swing * 2.0)
    rotate_bone(armature, "LeftShoulder", (0, 1, 0), -swing * 2.0)
    aim_bone(
        armature,
        "RightUpLeg",
        "RightLeg",
        (-0.08, -0.38 * swing, -0.92 - 0.04 * abs(swing)),
    )
    aim_bone(
        armature,
        "LeftUpLeg",
        "LeftLeg",
        (0.08, 0.38 * swing, -0.92 - 0.04 * abs(swing)),
    )
    right_knee = 0.22 + max(0.0, -swing) * 0.42
    left_knee = 0.22 + max(0.0, swing) * 0.42
    aim_bone(armature, "RightLeg", "RightFoot", (0.02, right_knee, -0.98))
    aim_bone(armature, "LeftLeg", "LeftFoot", (-0.02, left_knee, -0.98))
    rotate_bone(armature, "RightFoot", (1, 0, 0), -10.0 * max(0.0, swing) + 7.0 * max(0.0, -swing))
    rotate_bone(armature, "LeftFoot", (1, 0, 0), -10.0 * max(0.0, -swing) + 7.0 * max(0.0, swing))
    aim_bone(
        armature,
        "RightArm",
        "RightForeArm",
        (-0.28, -0.12 - 0.025 * swing, -0.95),
    )
    aim_bone(
        armature,
        "LeftArm",
        "LeftForeArm",
        (0.28, -0.12 + 0.025 * swing, -0.95),
    )
    aim_bone(
        armature,
        "RightForeArm",
        "RightHand",
        (forearm_in, -0.88, forearm_lift + 0.02 * swing),
    )
    aim_bone(
        armature,
        "LeftForeArm",
        "LeftHand",
        (-forearm_in, -0.88, forearm_lift - 0.03 - 0.02 * swing),
    )
    rotate_bone(armature, "Spine1", (0, 0, 1), swing * 2.2)
    rotate_bone(armature, "Head", (0, 0, 1), -swing * 2.8)
    rotate_bone(armature, "Head", (0, 1, 0), -swing * 1.5)


def pose_fire(armature, recoil):
    apply_combat_stance(armature, variant=0.0, recoil=recoil, lean=-1.8 * recoil)
    rotate_bone(armature, "Spine1", (0, 1, 0), recoil * 1.2)


def pose_melee_attack(armature, progress, style):
    """近战 Fire 片段按 0 到 1.4 推进，先举刀蓄力，再向前下方劈斩。"""
    windup = max(0.0, min(1.0, progress))
    slash = max(0.0, min(1.0, (progress - 1.0) / 0.4))
    style_scale = {"chop": 1.0, "heavy": 1.12, "slash": 0.92}.get(style, 1.0)
    apply_combat_stance(armature, variant=0.0, lean=-5.0 * windup + 16.0 * slash)

    right_upper_ready = Vector((-0.30, -0.38, -0.87))
    right_upper_peak = Vector((-0.38, 0.02, 0.58)) * style_scale
    right_upper_slash = Vector((-0.24, -0.66, -0.34))
    right_fore_ready = Vector((0.34, -0.88, 0.28))
    right_fore_peak = Vector((0.10, -0.44, 0.83)) * style_scale
    right_fore_slash = Vector((0.10, -0.92, -0.32))

    if style == "slash":
        right_upper_peak = Vector((-0.52, 0.10, 0.28))
        right_fore_peak = Vector((0.32, -0.62, 0.56))
        right_upper_slash = Vector((0.08, -0.74, -0.30))
        right_fore_slash = Vector((-0.18, -0.92, -0.22))
    elif style == "heavy":
        right_upper_peak = Vector((-0.34, 0.08, 0.66))
        right_fore_peak = Vector((0.06, -0.34, 0.88))
        right_upper_slash = Vector((-0.18, -0.72, -0.44))
        right_fore_slash = Vector((0.04, -0.88, -0.46))

    right_upper = right_upper_ready.lerp(right_upper_peak, windup).normalized()
    right_fore = right_fore_ready.lerp(right_fore_peak, windup).normalized()
    if slash > 0.0:
        right_upper = right_upper.lerp(right_upper_slash, slash).normalized()
        right_fore = right_fore.lerp(right_fore_slash, slash).normalized()
    aim_bone(armature, "RightArm", "RightForeArm", right_upper)
    aim_bone(armature, "RightForeArm", "RightHand", right_fore)

    left_upper_ready = Vector((0.30, -0.38, -0.87))
    left_fore_ready = Vector((-0.34, -0.88, 0.28))
    left_upper_peak = Vector((0.32, -0.20, -0.82))
    left_fore_peak = Vector((-0.30, -0.80, 0.48))
    if style == "heavy":
        left_upper_peak = Vector((0.44, -0.18, -0.72))
        left_fore_peak = Vector((-0.22, -0.94, 0.16))
    elif style == "slash":
        left_upper_peak = Vector((0.42, 0.16, -0.64))
        left_fore_peak = Vector((-0.28, -0.72, 0.56))
    left_upper = left_upper_ready.lerp(left_upper_peak, windup).normalized()
    left_fore = left_fore_ready.lerp(left_fore_peak, windup).normalized()
    if slash > 0.0:
        left_upper = left_upper.lerp(Vector((0.32, -0.42, -0.80)), slash).normalized()
        left_fore = left_fore.lerp(Vector((-0.34, -0.86, 0.24)), slash).normalized()
    aim_bone(armature, "LeftArm", "LeftForeArm", left_upper)
    aim_bone(armature, "LeftForeArm", "LeftHand", left_fore)

    if "Weapon_RightHand_Joint" in armature.pose.bones:
        blade_pitch = -8.0 * windup + 54.0 * slash
        rotate_bone(armature, "Weapon_RightHand_Joint", (1, 0, 0), blade_pitch)
    rotate_bone(armature, "Spine1", (0, 0, 1), -9.0 * windup + 18.0 * slash)
    rotate_bone(armature, "Head", (1, 0, 0), 3.0 * windup - 8.0 * slash)


def pose_hit(armature, hit):
    apply_combat_stance(armature, variant=-hit * 0.5, lean=-8.0 * hit)
    rotate_bone(armature, "Head", (0, 0, 1), hit * 3.0)


def build_action(armature, action_name, frames, pose_function):
    action = bpy.data.actions.new(action_name)
    action.use_fake_user = True
    armature.animation_data.action = action
    tracked = [armature.pose.bones[name] for name in TRACKED_BONES if name in armature.pose.bones]
    hips = armature.pose.bones.get("Hips")
    for pose_bone in armature.pose.bones:
        pose_bone.rotation_mode = "QUATERNION"
    for frame, parameter in frames:
        pose_function(armature, parameter)
        for pose_bone in tracked:
            pose_bone.keyframe_insert("rotation_quaternion", frame=frame, group=pose_bone.name)
        if hips:
            hips.keyframe_insert("location", frame=frame, group=hips.name)
    action.use_frame_range = True
    action.frame_start = frames[0][0]
    action.frame_end = frames[-1][0]
    return action


def build_actions(armature, melee_style=None):
    armature.animation_data_create()
    build_action(
        armature,
        "Idle",
        [(1, 0.0), (13, 0.25), (25, 0.5), (37, 0.75), (49, 1.0)],
        pose_idle,
    )
    build_action(
        armature,
        "Run",
        [(1, 0.0), (4, 0.125), (7, 0.25), (10, 0.375), (13, 0.5),
         (16, 0.625), (19, 0.75), (22, 0.875), (25, 1.0)],
        pose_run,
    )
    if melee_style:
        build_action(
            armature,
            "Fire",
            [(1, 0.0), (7, 0.45), (15, 0.95), (21, 1.0), (25, 1.4)],
            lambda current_armature, progress: pose_melee_attack(
                current_armature, progress, melee_style
            ),
        )
    else:
        build_action(
            armature,
            "Fire",
            [(1, 0.0), (3, 1.0), (6, 0.55), (10, 0.15), (14, 0.0)],
            pose_fire,
        )
    build_action(
        armature,
        "Hit",
        [(1, 0.0), (4, 1.0), (8, 0.45), (13, 0.0)],
        pose_hit,
    )
    armature.animation_data.action = None
    reset_pose(armature)
    armature["animation_clips"] = "Idle,Run,Fire,Hit"


def create_support_grip_bone(armature, bone_name, parent_name, rest_head):
    """在持枪手骨下增加随枪移动的左手握点，导出后由 Unity 的两段 IK 跟踪。"""
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="EDIT")
    edit_bone = armature.data.edit_bones.new(bone_name)
    edit_bone.head = rest_head
    edit_bone.tail = rest_head + Vector((0.0, -0.08, 0.0))
    edit_bone.parent = armature.data.edit_bones.get(parent_name)
    edit_bone.use_connect = False
    bpy.ops.object.mode_set(mode="OBJECT")


def attach_weapon(armature, weapon_spec):
    if not weapon_spec:
        return None
    weapon_fbx = Path(weapon_spec["fbx"])
    if not weapon_fbx.exists():
        raise RuntimeError("找不到武器源文件：" + str(weapon_fbx))
    bpy.ops.import_scene.fbx(filepath=str(weapon_fbx), automatic_bone_orientation=False)
    imported = [obj for obj in bpy.context.selected_objects if obj.type == "MESH"]
    if len(imported) != 1:
        raise RuntimeError("武器 FBX 应只包含一个网格：" + str(weapon_fbx))
    weapon = imported[0]
    weapon.name = weapon_spec.get("name", "MW67_Weapon")
    weapon.data.transform(weapon.matrix_world)
    weapon.matrix_world = Matrix.Identity(4)
    if weapon_spec.get("preserve_materials"):
        tint_preserved_materials(weapon)
    else:
        rebuild_material(weapon, weapon_spec, Path(weapon_spec["texture_dir"]))
        for role, source_name in weapon_spec["source_textures"].items():
            export_texture(
                source_name,
                weapon_spec["texture_prefix"],
                role,
                Path(weapon_spec["texture_dir"]),
            )

    action = bpy.data.actions.get("Idle")
    armature.animation_data.action = action
    bpy.context.scene.frame_set(13)
    update_scene()
    pose_bone = armature.pose.bones[weapon_spec["bone"]]
    bone_delta = pose_bone.matrix @ pose_bone.bone.matrix_local.inverted()
    if weapon_spec.get("bone_relative"):
        grip = pose_bone.head + Vector(weapon_spec.get("grip_offset", (0.0, 0.0, 0.0)))
        barrel_direction = Vector(weapon_spec.get("barrel_direction", (0.0, -1.0, 0.0))).normalized()
        rotation = Vector((0.0, -1.0, 0.0)).rotation_difference(barrel_direction).to_matrix().to_4x4()
        placement = Matrix.Translation(grip)
    else:
        target_direction = Vector(weapon_spec["blade_direction"]).normalized()
        rotation = Vector((0.0, -1.0, 0.0)).rotation_difference(target_direction).to_matrix().to_4x4()
        placement = Matrix.Translation(Vector(weapon_spec["grip_final"]))
    desired_pose_matrix = (
        placement
        @ rotation
        @ Matrix.Scale(weapon_spec["scale"], 4)
    )
    rest_matrix = bone_delta.inverted() @ desired_pose_matrix
    weapon.data.transform(rest_matrix)
    weapon.data.update()
    support_grip = weapon_spec.get("support_grip")
    support_target = None
    if support_grip is not None:
        support_target = placement @ rotation @ (Vector(support_grip) * weapon_spec["scale"])

    armature.animation_data.action = None
    reset_pose(armature)
    if support_target is not None:
        create_support_grip_bone(
            armature,
            weapon_spec["support_bone"],
            weapon_spec["bone"],
            bone_delta.inverted() @ support_target,
        )
    group = weapon.vertex_groups.new(name=weapon_spec["bone"])
    group.add(list(range(len(weapon.data.vertices))), 1.0, "REPLACE")
    modifier = weapon.modifiers.new("MW67武器蒙皮", "ARMATURE")
    modifier.object = armature
    weapon.parent = armature
    weapon.matrix_parent_inverse = Matrix.Identity(4)
    weapon.matrix_local = Matrix.Identity(4)
    bpy.ops.object.select_all(action="DESELECT")
    weapon.select_set(True)
    bpy.context.view_layer.objects.active = weapon
    apply_decimate(weapon, weapon_spec["lod0_ratio"])
    return weapon


def validate_support_grip_reach(armature, weapon_spec):
    """导出前抽查动作帧，保证左手握点没有超出两段手臂的实际可达距离。"""
    support_name = weapon_spec.get("support_bone") if weapon_spec else None
    if not support_name or support_name not in armature.pose.bones:
        return
    checks = {
        "Idle": (13, 25, 37),
        "Run": (4, 10, 16, 22),
        "Fire": (3, 7, 15),
        "Hit": (4, 8),
    }
    worst_ratio = 0.0
    worst_label = ""
    for action_name, frames in checks.items():
        action = bpy.data.actions.get(action_name)
        if not action:
            continue
        armature.animation_data.action = action
        for frame in frames:
            bpy.context.scene.frame_set(frame)
            update_scene()
            shoulder = armature.pose.bones["LeftArm"].head.copy()
            elbow = armature.pose.bones["LeftForeArm"].head.copy()
            wrist = armature.pose.bones["LeftHand"].head.copy()
            target = armature.pose.bones[support_name].head.copy()
            reach = (elbow - shoulder).length + (wrist - elbow).length
            distance = (target - shoulder).length
            ratio = distance / max(reach, 1e-5)
            if ratio > worst_ratio:
                worst_ratio = ratio
                worst_label = f"{action_name} 第 {frame} 帧"
            if ratio > 0.98:
                armature.animation_data.action = None
                reset_pose(armature)
                raise RuntimeError(
                    "左手握点超出可达范围："
                    f"{action_name} 第 {frame} 帧，肩到握点 {distance:.3f} 米，"
                    f"两段臂长 {reach:.3f} 米，比例 {ratio:.3f}"
                )
    armature.animation_data.action = None
    reset_pose(armature)
    print(
        "MW67_SUPPORT_REACH",
        Path(weapon_spec["fbx"]).name,
        "worst",
        f"{worst_ratio:.3f}",
        worst_label,
    )


def attach_shield(armature, shield_spec):
    """把 MW67 护板放大、叠出前凸面板并绑到左前臂，形成可随动作摆动的盾牌。"""
    if not shield_spec:
        return None
    shield_fbx = Path(shield_spec["fbx"])
    if not shield_fbx.exists():
        raise RuntimeError("找不到盾牌源文件：" + str(shield_fbx))
    bpy.ops.import_scene.fbx(filepath=str(shield_fbx), automatic_bone_orientation=False)
    imported = [obj for obj in bpy.context.selected_objects if obj.type == "MESH"]
    if len(imported) != 1:
        raise RuntimeError("盾牌 FBX 应只包含一个网格：" + str(shield_fbx))
    shield = imported[0]
    shield.data.transform(shield.matrix_world)
    shield.matrix_world = Matrix.Identity(4)
    points = [vertex.co for vertex in shield.data.vertices]
    center = Vector(
        (
            (min(point.x for point in points) + max(point.x for point in points)) * 0.5,
            (min(point.y for point in points) + max(point.y for point in points)) * 0.5,
            (min(point.z for point in points) + max(point.z for point in points)) * 0.5,
        )
    )
    shield.data.transform(Matrix.Translation(-center))
    size = Vector(shield_spec["size"])
    source_size = Vector(
        (
            max(point.x for point in points) - min(point.x for point in points),
            max(point.y for point in points) - min(point.y for point in points),
            max(point.z for point in points) - min(point.z for point in points),
        )
    )
    shield.data.transform(
        Matrix.Diagonal(
            Vector(
                (
                    size.x / max(source_size.x, 1e-5),
                    size.y / max(source_size.y, 1e-5),
                    size.z / max(source_size.z, 1e-5),
                    1.0,
                )
            )
        )
    )
    rebuild_plain_material(shield, shield_spec["material"], (0.16, 0.34, 0.46), 0.72, 0.48)

    front_panel = shield.copy()
    front_panel.data = shield.data.copy()
    bpy.context.collection.objects.link(front_panel)
    panel_scale = shield_spec["front_panel_scale"]
    front_panel.data.transform(
        Matrix.Translation(Vector(shield_spec["front_panel_offset"]))
        @ Matrix.Diagonal(Vector((panel_scale[0], panel_scale[1], panel_scale[2], 1.0)))
    )
    bpy.ops.object.select_all(action="DESELECT")
    shield.select_set(True)
    front_panel.select_set(True)
    bpy.context.view_layer.objects.active = shield
    bpy.ops.object.join()
    shield.name = shield_spec["name"]
    shield.data.name = shield_spec["name"] + "_Mesh"
    shield.data.update()

    armature.animation_data.action = bpy.data.actions.get("Idle")
    bpy.context.scene.frame_set(13)
    update_scene()
    pose_bone = armature.pose.bones[shield_spec["parent_bone"]]
    bone_delta = pose_bone.matrix @ pose_bone.bone.matrix_local.inverted()
    center_pose = pose_bone.head + Vector(shield_spec["center_offset"])
    rotation = Euler(
        tuple(math.radians(value) for value in shield_spec["rotation_euler"]),
        "XYZ",
    ).to_matrix().to_4x4()
    desired_pose_matrix = Matrix.Translation(center_pose) @ rotation
    rest_matrix = bone_delta.inverted() @ desired_pose_matrix
    shield.data.transform(rest_matrix)
    shield.data.update()

    armature.animation_data.action = None
    reset_pose(armature)
    group = shield.vertex_groups.new(name=shield_spec["parent_bone"])
    group.add(list(range(len(shield.data.vertices))), 1.0, "REPLACE")
    modifier = shield.modifiers.new("MW67盾牌蒙皮", "ARMATURE")
    modifier.object = armature
    shield.parent = armature
    shield.matrix_parent_inverse = Matrix.Identity(4)
    shield.matrix_local = Matrix.Identity(4)
    return shield


def export_fbx(armature, meshes, output_path):
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    for mesh_obj in meshes:
        mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.export_scene.fbx(
        filepath=str(output_path),
        use_selection=True,
        object_types={"MESH", "ARMATURE"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=True,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_bones=True,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        path_mode="AUTO",
        embed_textures=False,
    )


def render_preview(armature, meshes, action_name, frame, path, target_height):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = 512
    scene.render.resolution_y = 640
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    shading = scene.display.shading
    shading.light = "STUDIO"
    shading.color_type = "TEXTURE"
    shading.show_shadows = True
    shading.show_cavity = True
    shading.cavity_type = "WORLD"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = 0.35
    if not scene.world:
        scene.world = bpy.data.worlds.new("MW67预览环境")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.055, 0.065, 0.085, 1.0)
    for obj in bpy.data.objects:
        if obj.type == "MESH":
            obj.hide_render = obj not in meshes
    camera = bpy.data.objects.get("MW67PreviewCamera")
    if not camera:
        camera_data = bpy.data.cameras.new("MW67PreviewCamera")
        camera = bpy.data.objects.new("MW67PreviewCamera", camera_data)
        scene.collection.objects.link(camera)
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = target_height * 1.30
    center = Vector((0.0, -0.02, target_height * 0.50))
    camera.location = center + Vector((2.3, -4.6, target_height * 0.31))
    camera.rotation_euler = (center - camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = camera
    action = bpy.data.actions.get(action_name)
    armature.animation_data.action = action
    scene.frame_set(frame)
    update_scene()
    path.parent.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    armature.animation_data.action = None
    reset_pose(armature)


def build_variant(key):
    global POSE_STYLE
    config = CONFIGS[key]
    POSE_STYLE = {"arm_out": 0.30, "forearm_in": 0.34, "forearm_lift": 0.28, "lean": 4.0}
    POSE_STYLE.update(config.get("pose", {}))
    bpy.ops.wm.open_mainfile(filepath=str(config["blend"]))
    armature = bpy.data.objects.get(config["armature"])
    if not armature or armature.type != "ARMATURE":
        raise RuntimeError("找不到源骨架：" + config["armature"])
    armature.name = "MW67_Rig"
    armature.data.name = "MW67_RigData"
    meshes = []
    for mesh_spec in config["meshes"]:
        mesh_obj = bpy.data.objects.get(mesh_spec["source"])
        if not mesh_obj or mesh_obj.type != "MESH":
            raise RuntimeError("找不到源网格：" + mesh_spec["source"])
        meshes.append((mesh_obj, mesh_spec))
    keep = {armature, *(mesh_obj for mesh_obj, _ in meshes)}
    for obj in list(bpy.data.objects):
        if obj not in keep:
            bpy.data.objects.remove(obj, do_unlink=True)
    update_scene()
    texture_dir = Path(config.get("texture_dir", SOLDIER_TEXTURES))

    source_tris = 0
    material_names = []
    for mesh_obj, mesh_spec in meshes:
        source_tris += triangle_count(mesh_obj.data)
        rebuild_material(mesh_obj, mesh_spec, texture_dir)
        material_names.append(mesh_spec["material"])
        for role, source_name in mesh_spec["source_textures"].items():
            export_texture(source_name, mesh_spec["texture_prefix"], role, texture_dir)

    points = [mesh_obj.matrix_world @ vertex.co for mesh_obj in (item[0] for item in meshes) for vertex in mesh_obj.data.vertices]
    center_x = (min(point.x for point in points) + max(point.x for point in points)) * 0.5
    center_y = (min(point.y for point in points) + max(point.y for point in points)) * 0.5
    ground_z = min(point.z for point in points)
    armature.matrix_world = Matrix.Translation(Vector((-center_x, -center_y, -ground_z))) @ armature.matrix_world
    update_scene()
    points = [mesh_obj.matrix_world @ vertex.co for mesh_obj in (item[0] for item in meshes) for vertex in mesh_obj.data.vertices]
    source_height = max(point.z for point in points) - min(point.z for point in points)
    scale = config["target_height"] / source_height
    armature.scale = (scale, scale, scale)
    update_scene()

    melee_style = config.get("melee_style")
    build_actions(armature, melee_style)
    for mesh_obj, _ in meshes:
        normalize_weights(mesh_obj)
        if config.get("lod0_ratio", 1.0) < 0.999:
            bpy.ops.object.select_all(action="DESELECT")
            mesh_obj.select_set(True)
            bpy.context.view_layer.objects.active = mesh_obj
            apply_decimate(mesh_obj, config["lod0_ratio"])
    weapon = attach_weapon(armature, config.get("weapon"))
    validate_support_grip_reach(armature, config.get("weapon"))
    shield = attach_shield(armature, config.get("shield"))
    if shield:
        material_names.append(config["shield"]["material"])
    export_meshes = [mesh_obj for mesh_obj, _ in meshes]
    if weapon:
        export_meshes.append(weapon)
    if shield:
        export_meshes.append(shield)

    MODEL_OUTPUT.mkdir(parents=True, exist_ok=True)
    output_path = MODEL_OUTPUT / (config["output"] + ".fbx")
    export_fbx(armature, export_meshes, output_path)
    lod0_tris = sum(triangle_count(mesh_obj.data) for mesh_obj in export_meshes)

    lod_ratio = config["lod_ratio"]
    lod_meshes = []
    for mesh_obj, _ in meshes:
        duplicate = mesh_obj.copy()
        duplicate.data = mesh_obj.data.copy()
        duplicate.name = mesh_obj.name + "_LOD1"
        bpy.context.collection.objects.link(duplicate)
        lod_meshes.append(duplicate)
        bpy.ops.object.select_all(action="DESELECT")
        duplicate.select_set(True)
        bpy.context.view_layer.objects.active = duplicate
        apply_decimate(duplicate, lod_ratio)
        mesh_obj.hide_render = True
    if weapon:
        duplicate = weapon.copy()
        duplicate.data = weapon.data.copy()
        duplicate.name = weapon.name + "_LOD1"
        bpy.context.collection.objects.link(duplicate)
        lod_meshes.append(duplicate)
        bpy.ops.object.select_all(action="DESELECT")
        duplicate.select_set(True)
        bpy.context.view_layer.objects.active = duplicate
        apply_decimate(duplicate, config.get("weapon", {}).get("lod1_ratio", 0.55))
        weapon.hide_render = True
    if shield:
        duplicate = shield.copy()
        duplicate.data = shield.data.copy()
        duplicate.name = shield.name + "_LOD1"
        bpy.context.collection.objects.link(duplicate)
        lod_meshes.append(duplicate)
        bpy.ops.object.select_all(action="DESELECT")
        duplicate.select_set(True)
        bpy.context.view_layer.objects.active = duplicate
        apply_decimate(duplicate, config.get("shield", {}).get("lod1_ratio", 0.45))
        shield.hide_render = True
    lod_path = MODEL_OUTPUT / (config["output"] + "_lod1.fbx")
    export_fbx(armature, lod_meshes, lod_path)
    lod1_tris = sum(triangle_count(mesh_obj.data) for mesh_obj in lod_meshes)

    preview_specs = [("idle", "Idle", 13), ("run", "Run", 7)]
    if melee_style:
        preview_specs.extend((("fire", "Fire", 15), ("slash", "Fire", 25)))
    else:
        preview_specs.append(("fire", "Fire", 3))
    preview_specs.append(("hit", "Hit", 4))
    preview_paths = []
    for preview_name, action_name, frame in preview_specs:
        preview_path = PREVIEW_OUTPUT / f"{config['preview']}_{preview_name}.png"
        render_preview(armature, export_meshes, action_name, frame, preview_path, config["target_height"])
        preview_paths.append(str(preview_path))

    return {
        "key": key,
        "source_blend": str(config["blend"]),
        "armature": config["armature"],
        "source_meshes": [item[1]["source"] for item in meshes],
        "source_tris": source_tris,
        "lod0_tris": lod0_tris,
        "lod1_tris": lod1_tris,
        "target_height": config["target_height"],
        "scale": round(scale, 5),
        "materials": material_names,
        "weapon": config.get("weapon", {}).get("name", ""),
        "shield": config.get("shield", {}).get("name", ""),
        "melee_style": melee_style or "",
        "output": str(output_path),
        "output_lod1": str(lod_path),
        "previews": preview_paths,
    }


def main():
    keys = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else list(CONFIGS)
    records = []
    for key in keys:
        if key not in CONFIGS:
            raise RuntimeError("未知配置：" + key)
        record = build_variant(key)
        records.append(record)
        print(
            "MW67_EXPORTED",
            key,
            "tris",
            record["source_tris"],
            "->",
            record["lod0_tris"],
            "/",
            record["lod1_tris"],
            "scale",
            record["scale"],
        )
    RECORD_OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    RECORD_OUTPUT.write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding="utf-8")
    print("MW67_BUILD_DONE", len(records))


if __name__ == "__main__":
    main()
