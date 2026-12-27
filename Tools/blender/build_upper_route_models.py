#!/usr/bin/env python3
"""用 Blender 4.5 制作多层路线模块，导出 FBX 供 Unity 运行时装配。"""

from __future__ import annotations

import math
import sys
from pathlib import Path


SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

from build_breach_models import (  # noqa: E402
    apply_and_join,
    box,
    create_materials,
    export_model,
    render_preview,
    reset_scene,
)


def diagonal_brace(name: str, start_x: float, start_z: float, end_x: float, end_z: float,
                   y: float, thickness: float, material):
    dx = end_x - start_x
    dz = end_z - start_z
    length = math.hypot(dx, dz)
    angle = -math.atan2(dz, dx)
    return box(name, ((start_x + end_x) * 0.5, y, (start_z + end_z) * 0.5),
               (length, thickness, thickness), material,
               rotation=(0.0, angle, 0.0), bevel=0.014)


def build_upper_route_rail(m):
    """4 米长、1 米高的可拼接护栏模块，原点在底部中心。"""
    # 远景护栏只保留扶手、中横杆、踢脚板、三根立柱和灯带。七个无倒角方盒正好 84 面，
    # 轮廓仍能读成一段完整护栏，避免为看不见的斜撑和柱脚灯付出近两千面。
    objects = [
        box("立柱左", (-1.86, 0.0, 0.51), (0.14, 0.16, 0.94), m["Steel"], bevel=0.0),
        box("立柱中", (0.0, 0.0, 0.51), (0.14, 0.16, 0.94), m["Steel"], bevel=0.0),
        box("立柱右", (1.86, 0.0, 0.51), (0.14, 0.16, 0.94), m["Steel"], bevel=0.0),
        box("顶扶手", (0.0, 0.0, 0.99), (3.96, 0.17, 0.13), m["Gunmetal"], bevel=0.0),
        box("中横杆", (0.0, 0.0, 0.62), (3.72, 0.085, 0.085), m["Metal"], bevel=0.0),
        box("踢脚板", (0.0, 0.0, 0.22), (3.76, 0.075, 0.25), m["GunDark"], bevel=0.0),
        box("顶部灯带", (0.0, -0.095, 0.91), (3.36, 0.032, 0.045), m["Lamp"], bevel=0.0),
    ]
    return apply_and_join("upper_route_rail", objects)


def build_upper_route_pier(m):
    """3 米高的模块化支撑塔，以双立柱、承台和斜撑保留桥下结构轮廓。"""
    # 远距离只看得清两条腿、顶承台和底部斜撑。五个无倒角方盒共 60 面，
    # 既保留支撑结构的剪影，也把原先 1296 面的细碎交叉撑压缩到预算内。
    objects = [
        box("左主腿", (-0.29, 0.0, 1.48), (0.16, 0.62, 2.86), m["Steel"], bevel=0.0),
        box("右主腿", (0.29, 0.0, 1.48), (0.16, 0.62, 2.86), m["Steel"], bevel=0.0),
        box("顶承台", (0.0, 0.0, 2.92), (0.84, 0.84, 0.16), m["GunDark"], bevel=0.0),
        box("底座", (0.0, 0.0, 0.075), (0.94, 0.94, 0.15), m["Steel"], bevel=0.0),
        box("底部斜撑", (0.0, -0.32, 0.86), (0.68, 0.075, 0.095),
            m["Metal"], rotation=(0.0, math.radians(42.0), 0.0), bevel=0.0),
    ]
    return apply_and_join("upper_route_pier", objects)


def build_portal_support_frame(m):
    """3 米高门式入口架，给星蚀门廊坡道增加独立的工业门架轮廓。"""
    objects = []
    for side in (-1, 1):
        x = side * 1.92
        objects.append(box("门架立柱" + str(side), (x, 0.0, 1.47), (0.28, 0.42, 2.94),
                           m["Steel"], bevel=0.045))
        objects.append(box("门架底座" + str(side), (x, 0.0, 0.08), (0.58, 0.66, 0.16),
                           m["GunDark"], bevel=0.040))
        objects.append(box("柱侧灯" + str(side), (x - side * 0.15, -0.225, 1.66),
                           (0.055, 0.035, 1.28), m["Lamp"], bevel=0.012))
        objects.append(diagonal_brace("门架斜撑" + str(side), x - side * 0.05, 2.10,
                                      x - side * 0.66, 2.72, -0.10, 0.11, m["Metal"]))
    objects.append(box("门架顶梁", (0.0, 0.0, 3.00), (4.28, 0.48, 0.32),
                       m["Gunmetal"], bevel=0.055))
    objects.append(box("顶梁灯带", (0.0, -0.255, 2.88), (3.25, 0.035, 0.060),
                       m["Lamp"], bevel=0.016))
    objects.append(box("中央警示牌", (0.0, -0.265, 3.04), (0.94, 0.040, 0.18),
                       m["Hazard"], bevel=0.025))
    objects.append(box("中央识别片", (0.0, -0.292, 3.04), (0.48, 0.020, 0.07),
                       m["Accent"], bevel=0.012))
    return apply_and_join("portal_support_frame", objects)


def main():
    only = set(sys.argv[sys.argv.index("--") + 1:]) if "--" in sys.argv else set()
    builders = [
        ("upper_route_rail", build_upper_route_rail, (4.8, -6.4, 2.4), (0.0, 0.0, 0.55), 5.6),
        ("upper_route_pier", build_upper_route_pier, (3.8, -5.2, 2.8), (0.0, 0.0, 1.45), 4.2),
        ("portal_support_frame", build_portal_support_frame, (5.0, -7.4, 3.4), (0.0, 0.0, 1.55), 6.1),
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


if __name__ == "__main__":
    main()
