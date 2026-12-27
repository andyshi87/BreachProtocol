#!/usr/bin/env python3
"""用 Blender 4.5 制作 P1 独立空间骨架专用工业构件，导出 FBX 供 Unity 运行时装配。

坐标约定与 build_upper_route_models.py 一致：Blender Z 向上，FBX 导出 axis_up="Y" axis_forward="-Z"，
因此 Blender (x, y, z) 对应 Unity 本地 (x, z, -y)，所有模型原点在底部中心。
"""

from __future__ import annotations

import math
import sys
from pathlib import Path


SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

import bpy  # noqa: E402

from build_breach_models import (  # noqa: E402
    apply_and_join,
    box,
    create_materials,
    export_model,
    render_preview,
    reset_scene,
)


def cylinder_z(name: str, location, radius: float, depth: float, material, vertices: int = 16, bevel: float = 0.02):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=vertices, radius=radius, depth=depth, location=location
    )
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(material)
    if bevel > 0.0:
        mod = obj.modifiers.new("倒角", "BEVEL")
        mod.width = bevel
        mod.segments = 1
        mod.limit_method = "ANGLE"
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj


def torus_ring(name: str, location, major_radius: float, minor_radius: float, material, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_torus_add(
        major_segments=20,
        minor_segments=6,
        major_radius=major_radius,
        minor_radius=minor_radius,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(material)
    return obj


def build_skeleton_pump_valve(m):
    """2.2m 长、1.35m 高的冷却泵组掩体，正面带阀轮与压力表。"""
    objects = [
        box("底座", (0.0, 0.0, 0.10), (2.20, 1.20, 0.20), m["Steel"], bevel=0.03),
        box("主体机箱", (0.0, 0.0, 0.66), (1.85, 1.02, 0.92), m["Reactor"], bevel=0.06),
        box("顶部压盖", (0.0, 0.0, 1.18), (2.02, 1.12, 0.14), m["GunDark"], bevel=0.03),
        box("正面护板", (0.0, -0.54, 0.70), (1.42, 0.08, 0.62), m["Cover"], bevel=0.02),
        box("警示条", (0.0, -0.59, 0.34), (1.58, 0.04, 0.12), m["Hazard"], bevel=0.012),
        box("顶部灯条", (0.0, -0.575, 1.17), (1.36, 0.03, 0.05), m["Lamp"], bevel=0.008),
        # 正面阀轮（竖直圆环，朝 -Y）
        torus_ring("阀轮", (-0.48, -0.63, 0.74), 0.22, 0.035, m["Accent"], rotation=(math.pi * 0.5, 0.0, 0.0)),
        box("阀轮横柄", (-0.48, -0.64, 0.74), (0.42, 0.035, 0.035), m["Metal"], bevel=0.006),
        box("阀轮竖柄", (-0.48, -0.64, 0.74), (0.035, 0.035, 0.42), m["Metal"], bevel=0.006),
        box("压力表方壳", (0.46, -0.60, 0.84), (0.26, 0.08, 0.26), m["Gunmetal"], bevel=0.03),
        box("压力表盘面", (0.46, -0.645, 0.84), (0.18, 0.02, 0.18), m["Lamp"], bevel=0.01),
        # 两侧进出管与法兰
        box("左接口管", (-1.08, 0.0, 0.76), (0.42, 0.34, 0.34), m["Metal"], bevel=0.03),
        box("右接口管", (1.08, 0.0, 0.76), (0.42, 0.34, 0.34), m["Metal"], bevel=0.03),
    ]
    return apply_and_join("skeleton_pump_valve", objects)


def build_skeleton_cargo_pallet(m):
    """2.4m x 1.8m 双层捆扎货箱组，高 1.45m。"""
    objects = [
        box("托盘底板", (0.0, 0.0, 0.07), (2.40, 1.80, 0.14), m["GunDark"], bevel=0.02),
        box("主货箱", (-0.32, 0.0, 0.76), (1.56, 1.62, 1.24), m["Cover"], bevel=0.05),
        box("侧挂箱", (0.80, 0.12, 0.56), (0.66, 1.32, 0.84), m["Reactor"], bevel=0.04),
        box("主箱顶盖", (-0.32, 0.0, 1.41), (1.66, 1.70, 0.10), m["Gunmetal"], bevel=0.02),
        box("捆扎带A", (-0.78, -0.83, 0.76), (0.10, 0.04, 1.16), m["Hazard"], bevel=0.008),
        box("捆扎带B", (0.14, -0.83, 0.76), (0.10, 0.04, 1.16), m["Hazard"], bevel=0.008),
        box("箱面识别灯", (-0.32, -0.84, 1.26), (0.62, 0.03, 0.05), m["Lamp"], bevel=0.008),
        box("箱面铭牌", (0.80, -0.56, 0.78), (0.34, 0.03, 0.22), m["Accent"], bevel=0.012),
    ]
    return apply_and_join("skeleton_cargo_pallet", objects)


def build_skeleton_catwalk_arch(m):
    """净跨 4.6m、高 3.3m 的工业龙门拱架（外观件，立柱碰撞由代码精确给定）。"""
    objects = []
    for side in (-1, 1):
        x = side * 2.25
        objects.append(box("拱架立柱" + str(side), (x, 0.0, 1.60), (0.28, 0.44, 3.20), m["Steel"], bevel=0.04))
        objects.append(box("拱架底座" + str(side), (x, 0.0, 0.09), (0.58, 0.68, 0.18), m["GunDark"], bevel=0.03))
        objects.append(box("立柱灯带" + str(side), (x - side * 0.155, -0.23, 1.72), (0.045, 0.03, 1.48), m["Lamp"], bevel=0.008))
        objects.append(box("斜撑" + str(side), (x - side * 0.42, 0.0, 2.78), (0.14, 0.16, 0.98), m["Metal"],
                           rotation=(0.0, side * math.radians(42.0), 0.0), bevel=0.015))
    objects.append(box("拱架主梁", (0.0, 0.0, 3.26), (4.96, 0.52, 0.30), m["Gunmetal"], bevel=0.045))
    objects.append(box("主梁灯带", (0.0, -0.275, 3.16), (3.60, 0.03, 0.055), m["Lamp"], bevel=0.008))
    objects.append(box("主梁警示牌", (0.0, -0.28, 3.34), (1.10, 0.04, 0.16), m["Hazard"], bevel=0.018))
    return apply_and_join("skeleton_catwalk_arch", objects)


def build_skeleton_coolant_tank(m):
    """直径 1.5m、高 2.8m 的立式冷却罐，带三道环形箍与侧向液位灯管。"""
    objects = [
        cylinder_z("罐底座", (0.0, 0.0, 0.12), 0.84, 0.24, m["GunDark"], vertices=20, bevel=0.03),
        cylinder_z("罐体", (0.0, 0.0, 1.46), 0.70, 2.44, m["Reactor"], vertices=20, bevel=0.04),
        cylinder_z("罐顶盖", (0.0, 0.0, 2.74), 0.76, 0.16, m["Gunmetal"], vertices=20, bevel=0.03),
        torus_ring("下箍环", (0.0, 0.0, 0.72), 0.72, 0.055, m["Steel"]),
        torus_ring("中箍环", (0.0, 0.0, 1.48), 0.72, 0.055, m["Steel"]),
        torus_ring("上箍环", (0.0, 0.0, 2.22), 0.72, 0.055, m["Steel"]),
        box("液位计管", (0.0, -0.73, 1.46), (0.14, 0.10, 1.56), m["Glass"], bevel=0.02),
        box("液位亮芯", (0.0, -0.79, 1.32), (0.06, 0.03, 1.12), m["Lamp"], bevel=0.008),
        box("泄压立管", (0.42, 0.0, 3.02), (0.16, 0.16, 0.48), m["Metal"], bevel=0.02),
    ]
    return apply_and_join("skeleton_coolant_tank", objects)


def main():
    only = set(sys.argv[sys.argv.index("--") + 1:]) if "--" in sys.argv else set()
    builders = [
        ("skeleton_pump_valve", build_skeleton_pump_valve, (3.4, -4.6, 2.7), (0.0, 0.0, 0.7), 3.6),
        ("skeleton_cargo_pallet", build_skeleton_cargo_pallet, (3.8, -4.8, 3.0), (0.0, 0.0, 0.75), 3.8),
        ("skeleton_catwalk_arch", build_skeleton_catwalk_arch, (5.2, -7.6, 4.0), (0.0, 0.0, 1.65), 6.4),
        ("skeleton_coolant_tank", build_skeleton_coolant_tank, (4.0, -5.6, 3.4), (0.0, 0.0, 1.5), 4.2),
    ]
    for name, builder, camera_location, target, ortho_scale in builders:
        if only and name not in only:
            continue
        reset_scene()
        materials = create_materials()
        obj = builder(materials)
        export_model(obj, name)
        try:
            render_preview(obj, name, camera_location, target, ortho_scale)
        except Exception as exc:
            print("PREVIEW_FAILED", name, repr(exc))
            # 预览失败不影响 FBX 导出，但把明确状态打进日志
            print("CONTINUE_WITHOUT_PREVIEW", name)


if __name__ == "__main__":
    main()
