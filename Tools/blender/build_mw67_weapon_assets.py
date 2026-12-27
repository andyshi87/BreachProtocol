"""从已授权的 MW67 地图素材中整理五把第一人称武器。

源文件只读。脚本把场景里的枪械网格独立出来，统一枪口朝向和握持原点，
再给缺少独立模型的定位补上瞄准镜、轨道组件或弹仓等可见部件。贴图由
Tools/art/prepare_mw67_weapon_textures.py 单独转换，避免把 GB 级场景
直接带进 Unity。
"""

from __future__ import annotations

import json
import math
import re
import shutil
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector


PROJECT = Path(__file__).resolve().parents[2]
TEQIN_BLEND = Path(r"G:\AI work\GAME\MW67WeaponExtract\特勤处.blend")
TIDAL_BLEND = Path(
    r"D:\图形资产\MW67\blender+ue地图模型文件\潮汐监狱\潮汐监狱主体区域.blend"
)

CANDIDATE_ROOT = PROJECT / "ArtSource" / "MW67Candidates" / "Weapons"
STAGING = CANDIDATE_ROOT / "exported"
PREVIEWS = CANDIDATE_ROOT / "previews"
RAW_TEXTURES = CANDIDATE_ROOT / "raw_textures"
RECORD_PATH = CANDIDATE_ROOT / "build_records.json"
MODEL_OUTPUT = PROJECT / "Assets" / "Resources" / "Models"

SOURCE_SPECS = {
    "mcx": (TEQIN_BLEND, "SM_BS_Military_Weapon_MCX_01_43"),
    "benelli": (TIDAL_BLEND, "SM_BS_Military_Weapon_BenelliM4Std_01_0"),
    "deagle": (TEQIN_BLEND, "SM_SafeHouse_Weapon_Deagle_9"),
    "uzi": (TEQIN_BLEND, "SM_SafeHouse_Weapon_Uzi_8"),
}

RAW_TEXTURE_SOURCES = [
    (
        TIDAL_BLEND,
        r"(T_BS_Military_Weapon_MCX_01_(C_HD|N_HD|MRA_HD)|"
        r"T_SM_BS_Military_Weapon_BenelliM4Std_01_(C_HD|N_HD|MRA_HD))\.png$",
    ),
    (
        TEQIN_BLEND,
        r"(T_BS_Military_Weapon_(Deagle_01|UziSkin_01)_(C_HD|N_HD))\.tga$",
    ),
]


def log(message: str) -> None:
    print(message, flush=True)


def reset_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)


def select_only(obj) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_transform(obj) -> None:
    select_only(obj)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def make_material(
    name: str,
    color: tuple[float, float, float],
    metallic: float,
    roughness: float,
    emission: tuple[float, float, float] | None = None,
    emission_strength: float = 0.0,
):
    material = bpy.data.materials.get(name)
    if material is None:
        material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    shader.inputs["Base Color"].default_value = (*color, 1.0)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    if emission is not None:
        if "Emission Color" in shader.inputs:
            shader.inputs["Emission Color"].default_value = (*emission, 1.0)
            shader.inputs["Emission Strength"].default_value = emission_strength
        elif "Emission" in shader.inputs:
            shader.inputs["Emission"].default_value = (*emission, 1.0)
    material.node_tree.links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    return material


def finish_hard_surface(obj, material, bevel: float = 0.002, segments: int = 2) -> None:
    apply_transform(obj)
    obj.data.materials.clear()
    obj.data.materials.append(material)
    if bevel > 0.0:
        modifier = obj.modifiers.new("边缘倒角", "BEVEL")
        modifier.width = bevel
        modifier.segments = segments
        modifier.limit_method = "ANGLE"
        modifier.angle_limit = math.radians(28.0)
        select_only(obj)
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    if len(obj.data.polygons) > 0:
        obj.data.polygons.foreach_set("use_smooth", [True] * len(obj.data.polygons))
    weighted = obj.modifiers.new("加权法线", "WEIGHTED_NORMAL")
    weighted.weight = 50
    if hasattr(weighted, "keep_sharp"):
        weighted.keep_sharp = True
    select_only(obj)
    bpy.ops.object.modifier_apply(modifier=weighted.name)
    obj.data.update()


def box(
    name: str,
    location,
    size,
    material,
    rotation=(0.0, 0.0, 0.0),
    bevel: float = 0.002,
):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    finish_hard_surface(obj, material, bevel)
    return obj


def cylinder(
    name: str,
    location,
    radius: float,
    depth: float,
    material,
    rotation=(0.0, 0.0, 0.0),
    vertices: int = 24,
    bevel: float = 0.0015,
):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=vertices,
        radius=radius,
        depth=depth,
        end_fill_type="NGON",
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.object
    obj.name = name
    finish_hard_surface(obj, material, bevel)
    return obj


def cylinder_between(name: str, start, end, radius: float, material, vertices: int = 20):
    start_v = Vector(start)
    end_v = Vector(end)
    direction = end_v - start_v
    midpoint = (start_v + end_v) * 0.5
    rotation = direction.to_track_quat("Z", "Y").to_euler()
    return cylinder(
        name,
        midpoint,
        radius,
        direction.length,
        material,
        rotation=rotation,
        vertices=vertices,
    )


def torus(
    name: str,
    location,
    major_radius: float,
    minor_radius: float,
    material,
    rotation=(math.radians(90.0), 0.0, 0.0),
):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_radius,
        minor_radius=minor_radius,
        major_segments=28,
        minor_segments=8,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.object
    obj.name = name
    finish_hard_surface(obj, material, bevel=0.0)
    return obj


def find_source_images(material):
    base_image = None
    normal_image = None
    if material and material.use_nodes and material.node_tree:
        for node in material.node_tree.nodes:
            if node.type != "TEX_IMAGE" or node.image is None:
                continue
            if "_N_" in node.image.name or "_N_" in node.image.filepath:
                normal_image = node.image
            elif "_C_" in node.image.name or "_C_" in node.image.filepath:
                base_image = node.image
    return base_image, normal_image


def make_preview_material(
    name: str,
    base_image,
    normal_image,
    tint: tuple[float, float, float],
    metallic: float,
    roughness: float,
):
    material = bpy.data.materials.get(name)
    if material is None:
        material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    material.node_tree.links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    if base_image is not None:
        texture = nodes.new("ShaderNodeTexImage")
        texture.image = base_image
        multiply = nodes.new("ShaderNodeMixRGB")
        multiply.blend_type = "MULTIPLY"
        multiply.inputs[0].default_value = 1.0
        multiply.inputs[2].default_value = (*tint, 1.0)
        material.node_tree.links.new(texture.outputs["Color"], multiply.inputs[1])
        material.node_tree.links.new(multiply.outputs["Color"], shader.inputs["Base Color"])
    else:
        shader.inputs["Base Color"].default_value = (*tint, 1.0)
    if normal_image is not None:
        normal_image.colorspace_settings.name = "Non-Color"
        texture = nodes.new("ShaderNodeTexImage")
        texture.image = normal_image
        normal_map = nodes.new("ShaderNodeNormalMap")
        material.node_tree.links.new(texture.outputs["Color"], normal_map.inputs["Color"])
        material.node_tree.links.new(normal_map.outputs["Normal"], shader.inputs["Normal"])
    return material


def load_source_object(key: str, slot_name: str, tint, metallic: float, roughness: float):
    source_path, object_name = SOURCE_SPECS[key]
    if not source_path.exists():
        raise RuntimeError("找不到 MW67 源文件：" + str(source_path))
    reset_scene()
    with bpy.data.libraries.load(str(source_path), link=False) as (src, dst):
        if object_name not in src.objects:
            raise RuntimeError("源文件缺少对象：" + object_name)
        dst.objects = [object_name]
    obj = dst.objects[0]
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    obj.data = obj.data.copy()
    source_material = obj.data.materials[0] if len(obj.data.materials) > 0 else None
    base_image, normal_image = find_source_images(source_material)
    preview_material = make_preview_material(
        slot_name, base_image, normal_image, tint, metallic, roughness
    )
    obj.data.materials.clear()
    obj.data.materials.append(preview_material)
    return obj


def normalize_source(
    obj,
    origin_after_rotation,
    rotate_z_degrees: float = 0.0,
) -> None:
    if abs(rotate_z_degrees) > 0.001:
        obj.data.transform(Matrix.Rotation(math.radians(rotate_z_degrees), 4, "Z"))
    obj.data.transform(
        Matrix.Translation(
            Vector(
                (
                    -origin_after_rotation[0],
                    -origin_after_rotation[1],
                    -origin_after_rotation[2],
                )
            )
        )
    )
    obj.data.update()


def join_parts(base_obj, parts, output_name: str):
    for part in parts:
        part.select_set(True)
    base_obj.select_set(True)
    bpy.context.view_layer.objects.active = base_obj
    bpy.ops.object.join()
    base_obj.name = output_name
    base_obj.data.name = output_name
    base_obj.data.update()
    return base_obj


def build_r7():
    obj = load_source_object("mcx", "MW67_MCX", (1.0, 1.0, 1.0), 0.72, 0.48)
    materials = build_materials()
    normalize_source(obj, (-0.00335, 0.20, 0.13))
    parts = [
        box("全息瞄具底座", (0.0, -0.100, 0.098), (0.048, 0.090, 0.022), materials["GunDark"], bevel=0.003),
        box("全息瞄具左壁", (-0.025, -0.100, 0.135), (0.007, 0.072, 0.054), materials["Gunmetal"], bevel=0.003),
        box("全息瞄具右壁", (0.025, -0.100, 0.135), (0.007, 0.072, 0.054), materials["Gunmetal"], bevel=0.003),
        box("全息瞄具上梁", (0.0, -0.100, 0.163), (0.057, 0.072, 0.007), materials["Gunmetal"], bevel=0.003),
        box("全息镜片", (0.0, -0.134, 0.135), (0.040, 0.004, 0.040), materials["Lens"], bevel=0.0),
        box("全息准星", (0.0, -0.137, 0.135), (0.006, 0.002, 0.006), materials["Sight"], bevel=0.0),
        box("右侧识别条", (0.0385, -0.115, 0.060), (0.004, 0.090, 0.009), materials["Accent"], bevel=0.001),
        box("左侧识别条", (-0.0420, -0.115, 0.060), (0.004, 0.090, 0.009), materials["Accent"], bevel=0.001),
    ]
    return join_parts(obj, parts, "fp_r7")


def build_s12():
    obj = load_source_object("benelli", "MW67_Benelli", (0.95, 0.97, 1.0), 0.68, 0.50)
    materials = build_materials()
    # 源模型枪口朝 +Y，旋转 180 度后与其他武器一致，枪口朝 -Y。
    normalize_source(obj, (-0.0100, 0.21, 0.105), rotate_z_degrees=180.0)
    parts = [
        box("弹仓挂板", (-0.016, 0.010, -0.020), (0.008, 0.200, 0.074), materials["GunDark"], bevel=0.003),
        box("红点支撑座", (0.0, -0.180, 0.045), (0.032, 0.062, 0.046), materials["GunDark"], bevel=0.003),
        box("红点瞄具底座", (0.0, -0.180, 0.073), (0.036, 0.070, 0.018), materials["GunDark"], bevel=0.003),
        box("红点左框", (-0.019, -0.180, 0.112), (0.007, 0.062, 0.060), materials["Gunmetal"], bevel=0.002),
        box("红点右框", (0.019, -0.180, 0.112), (0.007, 0.062, 0.060), materials["Gunmetal"], bevel=0.002),
        box("红点上框", (0.0, -0.180, 0.142), (0.046, 0.062, 0.007), materials["Gunmetal"], bevel=0.002),
        box("红点镜片", (0.0, -0.211, 0.113), (0.032, 0.004, 0.048), materials["Lens"], bevel=0.0),
        box("红点准星", (0.0, -0.214, 0.113), (0.005, 0.002, 0.005), materials["Sight"], bevel=0.0),
        box("右侧识别条", (0.028, -0.080, 0.020), (0.004, 0.085, 0.010), materials["Accent"], bevel=0.001),
    ]
    for index, y in enumerate((-0.070, -0.030, 0.010, 0.050, 0.090)):
        parts.append(
            cylinder(
                "备用霰弹" + str(index),
                (-0.027, y, -0.020),
                0.011,
                0.056,
                materials["Accent"],
                vertices=18,
                bevel=0.001,
            )
        )
        parts.append(
            cylinder(
                "备用霰弹底火" + str(index),
                (-0.027, y, -0.051),
                0.0125,
                0.010,
                materials["Gunmetal"],
                vertices=18,
                bevel=0.001,
            )
        )
    return join_parts(obj, parts, "fp_s12")


def build_p9():
    obj = load_source_object("deagle", "MW67_Deagle", (0.18, 0.20, 0.24), 0.78, 0.34)
    materials = build_materials()
    normalize_source(obj, (0.0, -0.020, 0.105))
    parts = [
        box("后照门亮点", (0.0, 0.058, 0.044), (0.010, 0.004, 0.004), materials["Sight"], bevel=0.0),
        box("准星亮点", (0.0, -0.150, 0.044), (0.005, 0.004, 0.005), materials["Sight"], bevel=0.0),
        box("右侧识别条", (0.020, -0.065, 0.014), (0.003, 0.070, 0.006), materials["Accent"], bevel=0.001),
        box("左侧识别条", (-0.020, -0.065, 0.014), (0.003, 0.070, 0.006), materials["Accent"], bevel=0.001),
        box("弹匣底板", (0.0, 0.049, -0.108), (0.034, 0.068, 0.009), materials["GunDark"], bevel=0.002),
    ]
    return join_parts(obj, parts, "fp_p9")


def build_v4():
    obj = load_source_object("uzi", "MW67_Uzi", (0.90, 0.94, 1.0), 0.70, 0.45)
    materials = build_materials()
    normalize_source(obj, (0.001, 0.0, 0.075))
    parts = [
        box("轨道左梁", (-0.024, -0.590, -0.023), (0.012, 0.420, 0.020), materials["Gunmetal"], bevel=0.002),
        box("轨道右梁", (0.024, -0.590, -0.023), (0.012, 0.420, 0.020), materials["Gunmetal"], bevel=0.002),
        cylinder(
            "轨道能量芯",
            (0.0, -0.590, -0.023),
            0.007,
            0.420,
            materials["Sight"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=16,
            bevel=0.0,
        ),
        cylinder(
            "轨道枪口座",
            (0.0, -0.815, -0.023),
            0.028,
            0.052,
            materials["Gunmetal"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=28,
            bevel=0.003,
        ),
        cylinder(
            "轨道枪口镜片",
            (0.0, -0.843, -0.023),
            0.019,
            0.006,
            materials["Lens"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=24,
            bevel=0.0,
        ),
        cylinder(
            "轨道瞄准镜筒",
            (0.0, -0.100, 0.078),
            0.027,
            0.280,
            materials["GunDark"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=28,
            bevel=0.002,
        ),
        cylinder(
            "轨道瞄准镜前环",
            (0.0, -0.245, 0.078),
            0.034,
            0.018,
            materials["Gunmetal"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=28,
            bevel=0.002,
        ),
        cylinder(
            "轨道瞄准镜后环",
            (0.0, 0.045, 0.078),
            0.034,
            0.018,
            materials["Gunmetal"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=28,
            bevel=0.002,
        ),
        cylinder(
            "轨道瞄准镜前片",
            (0.0, -0.256, 0.078),
            0.025,
            0.006,
            materials["Lens"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=24,
            bevel=0.0,
        ),
        cylinder(
            "轨道瞄准镜后片",
            (0.0, 0.056, 0.078),
            0.025,
            0.006,
            materials["Lens"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=24,
            bevel=0.0,
        ),
        box("轨道瞄具前座", (0.0, -0.170, 0.035), (0.034, 0.032, 0.075), materials["Gunmetal"], bevel=0.003),
        box("轨道瞄具后座", (0.0, -0.025, 0.035), (0.034, 0.032, 0.075), materials["Gunmetal"], bevel=0.003),
        box("电容仓左", (-0.031, -0.040, 0.008), (0.026, 0.130, 0.052), materials["GunDark"], bevel=0.003),
        box("电容仓右", (0.031, -0.040, 0.008), (0.026, 0.130, 0.052), materials["GunDark"], bevel=0.003),
        box("电容识别条左", (-0.046, -0.040, 0.008), (0.003, 0.088, 0.012), materials["Sight"], bevel=0.001),
        box("电容识别条右", (0.046, -0.040, 0.008), (0.003, 0.088, 0.012), materials["Sight"], bevel=0.001),
    ]
    for index, y in enumerate((-0.455, -0.515, -0.575, -0.635, -0.695, -0.755)):
        parts.append(
            torus(
                "轨道线圈" + str(index),
                (0.0, y, -0.023),
                0.034,
                0.007,
                materials["Gunmetal"],
            )
        )
    return join_parts(obj, parts, "fp_v4")


def build_awm():
    obj = load_source_object("mcx", "MW67_MCXRecon", (0.60, 0.68, 0.56), 0.72, 0.48)
    materials = build_materials()
    normalize_source(obj, (-0.00335, 0.20, 0.13))
    parts = [
        cylinder(
            "加长枪管",
            (0.0, -0.875, 0.043),
            0.014,
            0.350,
            materials["Gunmetal"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=24,
            bevel=0.002,
        ),
        cylinder(
            "枪管护套",
            (0.0, -0.815, 0.043),
            0.022,
            0.090,
            materials["GunDark"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=24,
            bevel=0.003,
        ),
        cylinder(
            "双室制退器",
            (0.0, -1.075, 0.043),
            0.028,
            0.090,
            materials["Gunmetal"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=24,
            bevel=0.004,
        ),
        torus("制退器后环", (0.0, -1.045, 0.043), 0.029, 0.006, materials["GunDark"]),
        torus("制退器前环", (0.0, -1.105, 0.043), 0.029, 0.006, materials["GunDark"]),
        cylinder(
            "高倍瞄准镜筒",
            (0.0, -0.070, 0.170),
            0.028,
            0.390,
            materials["GunDark"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=28,
            bevel=0.002,
        ),
        cylinder(
            "高倍镜物镜筒",
            (0.0, -0.295, 0.170),
            0.043,
            0.055,
            materials["Gunmetal"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=28,
            bevel=0.003,
        ),
        cylinder(
            "高倍镜目镜筒",
            (0.0, 0.145, 0.170),
            0.035,
            0.050,
            materials["Gunmetal"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=28,
            bevel=0.003,
        ),
        cylinder(
            "高倍镜前片",
            (0.0, -0.328, 0.170),
            0.034,
            0.006,
            materials["Lens"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=24,
            bevel=0.0,
        ),
        cylinder(
            "高倍镜后片",
            (0.0, 0.174, 0.170),
            0.027,
            0.006,
            materials["Lens"],
            rotation=(math.radians(90.0), 0.0, 0.0),
            vertices=24,
            bevel=0.0,
        ),
        box("高倍镜前座", (0.0, -0.235, 0.143), (0.036, 0.036, 0.112), materials["Gunmetal"], bevel=0.003),
        box("高倍镜后座", (0.0, -0.110, 0.143), (0.036, 0.036, 0.112), materials["Gunmetal"], bevel=0.003),
        torus("高倍镜前卡环", (0.0, -0.235, 0.170), 0.033, 0.006, materials["Gunmetal"]),
        torus("高倍镜后卡环", (0.0, -0.110, 0.170), 0.033, 0.006, materials["Gunmetal"]),
        box("精密枪托腮垫", (0.0, 0.185, 0.083), (0.046, 0.175, 0.026), materials["Polymer"], bevel=0.006),
        box("精密枪右侧识别条", (0.0385, -0.115, 0.060), (0.004, 0.085, 0.009), materials["Accent"], bevel=0.001),
        box("精密枪左侧识别条", (-0.0420, -0.115, 0.060), (0.004, 0.085, 0.009), materials["Accent"], bevel=0.001),
        cylinder_between(
            "两脚架左腿",
            (-0.028, -0.560, -0.020),
            (-0.115, -0.635, -0.185),
            0.0065,
            materials["GunDark"],
        ),
        cylinder_between(
            "两脚架右腿",
            (0.028, -0.560, -0.020),
            (0.115, -0.635, -0.185),
            0.0065,
            materials["GunDark"],
        ),
        box("两脚架左足", (-0.118, -0.638, -0.188), (0.026, 0.050, 0.010), materials["Polymer"], bevel=0.003),
        box("两脚架右足", (0.118, -0.638, -0.188), (0.026, 0.050, 0.010), materials["Polymer"], bevel=0.003),
        box("两脚架铰座", (0.0, -0.555, -0.015), (0.070, 0.042, 0.036), materials["Gunmetal"], bevel=0.003),
    ]
    return join_parts(obj, parts, "fp_awm")


def export_model(obj, output_name: str) -> dict:
    STAGING.mkdir(parents=True, exist_ok=True)
    select_only(obj)
    output_path = STAGING / (output_name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=str(output_path),
        use_selection=True,
        object_types={"MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=False,
        bake_anim=False,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        path_mode="STRIP",
        embed_textures=False,
    )
    mesh = obj.data
    triangles = sum(max(0, len(p.vertices) - 2) for p in mesh.polygons)
    points = [obj.matrix_world @ vertex.co for vertex in mesh.vertices]
    minimum = Vector(
        (
            min(p.x for p in points),
            min(p.y for p in points),
            min(p.z for p in points),
        )
    )
    maximum = Vector(
        (
            max(p.x for p in points),
            max(p.y for p in points),
            max(p.z for p in points),
        )
    )
    materials = [slot.material.name if slot.material else "" for slot in obj.material_slots]
    record = {
        "name": output_name,
        "file": str(output_path),
        "vertices": len(mesh.vertices),
        "triangles": triangles,
        "size": [round(value, 4) for value in (maximum - minimum)],
        "bounds_min": [round(value, 4) for value in minimum],
        "bounds_max": [round(value, 4) for value in maximum],
        "materials": materials,
    }
    log(
        "EXPORTED "
        + output_name
        + " tris="
        + str(triangles)
        + " size="
        + str(record["size"])
        + " materials="
        + ",".join(materials)
    )
    return record


def render_preview(obj, output_name: str) -> None:
    PREVIEWS.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    world = bpy.data.worlds.get("武器预览环境") or bpy.data.worlds.new("武器预览环境")
    scene.world = world
    world.color = (0.022, 0.028, 0.040)
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    try:
        scene.view_settings.look = "AgX - Medium High Contrast"
    except Exception:
        pass
    points = [obj.matrix_world @ vertex.co for vertex in obj.data.vertices]
    minimum = Vector(
        (
            min(p.x for p in points),
            min(p.y for p in points),
            min(p.z for p in points),
        )
    )
    maximum = Vector(
        (
            max(p.x for p in points),
            max(p.y for p in points),
            max(p.z for p in points),
        )
    )
    center = (minimum + maximum) * 0.5
    length = max(maximum.y - minimum.y, 0.25)
    height = max(maximum.z - minimum.z, 0.10)
    depth = max(maximum.x - minimum.x, 0.05)
    camera_data = bpy.data.cameras.new("武器预览相机")
    camera = bpy.data.objects.new("武器预览相机", camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera_data.type = "ORTHO"
    light_scale = max(0.25, min(1.5, length * length))

    def look_at(target_obj, target):
        target_obj.rotation_euler = (Vector(target) - target_obj.location).to_track_quat(
            "-Z", "Y"
        ).to_euler()

    lights = []
    for index, (position, energy, size) in enumerate(
        [
            (
                (
                    center.x - max(depth * 3.0, length * 0.7),
                    center.y - max(depth * 2.0, length * 0.4),
                    center.z + height * 2.8 + 0.35,
                ),
                48.0 * light_scale,
                max(length * 0.8, 0.35),
            ),
            (
                (
                    center.x + max(depth * 2.0, length * 0.3),
                    center.y + max(depth * 2.0, length * 0.35),
                    center.z + height * 2.0 + 0.25,
                ),
                30.0 * light_scale,
                max(length * 0.7, 0.30),
            ),
            (
                (
                    center.x - length * 0.2,
                    center.y - max(depth * 2.0, length * 0.35),
                    center.z - height * 1.5,
                ),
                18.0 * light_scale,
                max(length * 0.5, 0.25),
            ),
        ]
    ):
        light_data = bpy.data.lights.new("武器预览灯" + str(index), "AREA")
        light_data.energy = energy
        light_data.shape = "DISK"
        light_data.size = size
        light = bpy.data.objects.new("武器预览灯" + str(index), light_data)
        scene.collection.objects.link(light)
        light.location = position
        look_at(light, center)
        lights.append(light)

    def shoot(tag: str, camera_position, ortho_scale: float, resolution) -> None:
        scene.render.resolution_x, scene.render.resolution_y = resolution
        camera.location = camera_position
        look_at(camera, center)
        camera_data.ortho_scale = ortho_scale
        scene.render.filepath = str(PREVIEWS / (output_name + "_" + tag + ".png"))
        bpy.ops.render.render(write_still=True)

    side_distance = max(length * 2.2, 0.7)
    shoot(
        "side",
        (
            center.x - side_distance,
            center.y,
            center.z + max(height * 0.12, 0.02),
        ),
        max(length * 1.22, height * 3.0),
        (1200, 500),
    )
    shoot(
        "threequarter",
        (
            center.x - side_distance * 0.78,
            center.y - side_distance * 0.62,
            center.z + max(height * 0.95, length * 0.16),
        ),
        max(length * 1.28, height * 4.0),
        (1000, 720),
    )
    for light in lights:
        bpy.data.objects.remove(light, do_unlink=True)
    bpy.data.objects.remove(camera, do_unlink=True)


def extract_raw_textures(force: bool = False) -> None:
    RAW_TEXTURES.mkdir(parents=True, exist_ok=True)
    expected = [
        "T_BS_Military_Weapon_MCX_01_C_HD.png",
        "T_BS_Military_Weapon_MCX_01_N_HD.png",
        "T_BS_Military_Weapon_MCX_01_MRA_HD.png",
        "T_SM_BS_Military_Weapon_BenelliM4Std_01_C_HD.png",
        "T_SM_BS_Military_Weapon_BenelliM4Std_01_N_HD.png",
        "T_SM_BS_Military_Weapon_BenelliM4Std_01_MRA_HD.png",
        "T_BS_Military_Weapon_Deagle_01_C_HD.tga",
        "T_BS_Military_Weapon_Deagle_01_N_HD.tga",
        "T_BS_Military_Weapon_UziSkin_01_C_HD.tga",
        "T_BS_Military_Weapon_UziSkin_01_N_HD.tga",
    ]
    if not force and all((RAW_TEXTURES / name).exists() for name in expected):
        log("RAW_TEXTURES 已存在，跳过重复提取")
        return
    for source_path, pattern in RAW_TEXTURE_SOURCES:
        if not source_path.exists():
            raise RuntimeError("找不到枪械贴图源文件：" + str(source_path))
        reset_scene()
        with bpy.data.libraries.load(str(source_path), link=False) as (src, dst):
            names = [name for name in src.images if re.search(pattern, name, re.I)]
            dst.images = names
        for image in dst.images:
            if image is None:
                continue
            output_path = RAW_TEXTURES / image.name
            image.filepath_raw = str(output_path)
            image.save()
            log("RAW_TEXTURE " + str(output_path))


def build_materials():
    return {
        "Gunmetal": make_material("Gunmetal", (0.29, 0.34, 0.40), 0.78, 0.44),
        "GunDark": make_material("GunDark", (0.075, 0.090, 0.115), 0.62, 0.50),
        "Polymer": make_material("Polymer", (0.055, 0.060, 0.068), 0.04, 0.68),
        "Sight": make_material(
            "Sight",
            (0.04, 0.42, 0.62),
            0.10,
            0.30,
            emission=(0.10, 0.72, 1.0),
            emission_strength=4.0,
        ),
        "Accent": make_material(
            "Accent",
            (0.62, 0.20, 0.055),
            0.25,
            0.42,
            emission=(0.85, 0.24, 0.05),
            emission_strength=0.6,
        ),
        "Lens": make_material(
            "Lens",
            (0.035, 0.12, 0.22),
            0.08,
            0.12,
            emission=(0.03, 0.22, 0.38),
            emission_strength=0.55,
        ),
    }


def main() -> None:
    arguments = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    install = "--install" in arguments
    refresh_textures = "--refresh-textures" in arguments
    extract_raw_textures(force=refresh_textures)
    builders = [
        ("fp_r7", build_r7),
        ("fp_p9", build_p9),
        ("fp_s12", build_s12),
        ("fp_v4", build_v4),
        ("fp_awm", build_awm),
    ]
    records = []
    for output_name, builder in builders:
        reset_scene()
        obj = builder()
        record = export_model(obj, output_name)
        render_preview(obj, output_name)
        records.append(record)
    RECORD_PATH.write_text(
        json.dumps(records, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    log("BUILD_RECORD " + str(RECORD_PATH))
    if install:
        MODEL_OUTPUT.mkdir(parents=True, exist_ok=True)
        for record in records:
            source = Path(record["file"])
            destination = MODEL_OUTPUT / source.name
            shutil.copy2(source, destination)
            log("INSTALLED " + str(destination))


if __name__ == "__main__":
    main()
