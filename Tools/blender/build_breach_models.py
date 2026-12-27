#!/usr/bin/env python3
"""用 Blender 4.5 生成《破阵协议》的硬表面低模样板并导出 FBX。"""

from __future__ import annotations

import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector


ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets" / "Resources" / "Models"
PREVIEWS = ROOT / "ArtSource" / "BlenderPreviews"


def reset_scene() -> None:
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    # 同一进程连续生成多个带骨模型时，假用户 Action 会残留并进入下一次 FBX 导出。
    for action in list(bpy.data.actions):
        action.use_fake_user = False
        bpy.data.actions.remove(action)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)


def make_material(name: str, color: tuple[float, float, float], metallic: float, roughness: float,
                  emission: tuple[float, float, float] | None = None, strength: float = 0.0):
    material = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    material.use_nodes = True
    material.diffuse_color = (*color, 1.0)
    node = material.node_tree.nodes.get("Principled BSDF")
    if node:
        node.inputs["Base Color"].default_value = (*color, 1.0)
        node.inputs["Metallic"].default_value = metallic
        node.inputs["Roughness"].default_value = roughness
        if emission:
            node.inputs["Emission Color"].default_value = (*emission, 1.0)
            node.inputs["Emission Strength"].default_value = strength
    return material


def create_mesh_object(name: str, vertices, faces, material):
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material)
    return obj


def ring_rect(hx: float, hy: float, chamfer: float, cx: float = 0.0, cy: float = 0.0):
    c = min(chamfer, hx * 0.75, hy * 0.75)
    return [
        (cx - hx + c, cy - hy), (cx + hx - c, cy - hy),
        (cx + hx, cy - hy + c), (cx + hx, cy + hy - c),
        (cx + hx - c, cy + hy), (cx - hx + c, cy + hy),
        (cx - hx, cy + hy - c), (cx - hx, cy - hy + c),
    ]


def ring_ellipse(rx: float, ry: float, segments: int = 16, cx: float = 0.0, cy: float = 0.0):
    return [
        (cx + math.cos(i * math.tau / segments) * rx, cy + math.sin(i * math.tau / segments) * ry)
        for i in range(segments)
    ]


def loft(name: str, sections, material, axis: str = "Z"):
    """沿指定轴放样；sections 为 (轴坐标, 二维轮廓点) 列表。"""
    verts = []
    count = len(sections[0][1])
    for t, profile in sections:
        if len(profile) != count:
            raise ValueError("放样截面的点数必须一致")
        for u, v in profile:
            if axis == "Z":
                verts.append((u, v, t))
            elif axis == "Y":
                verts.append((u, t, v))
            else:
                verts.append((t, u, v))
    faces = []
    for s in range(len(sections) - 1):
        base = s * count
        nxt = (s + 1) * count
        for i in range(count):
            j = (i + 1) % count
            faces.append((base + i, base + j, nxt + j, nxt + i))
    faces.append(tuple(reversed(range(count))))
    faces.append(tuple((len(sections) - 1) * count + i for i in range(count)))
    return create_mesh_object(name, verts, faces, material)


def add_bevel(obj, width: float, segments: int = 2):
    if width <= 0:
        return obj
    mod = obj.modifiers.new("倒角", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(28)
    mod.harden_normals = True
    return obj


def smooth_hard_surface(obj, angle: float = 48.0):
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    obj.data.set_sharp_from_angle(angle=math.radians(angle))
    weighted = obj.modifiers.new("加权法线", "WEIGHTED_NORMAL")
    weighted.keep_sharp = True
    weighted.weight = 50
    return obj


def box(name: str, location, size, material, rotation=(0.0, 0.0, 0.0), bevel: float = 0.025,
        smooth_angle: float = 46.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    add_bevel(obj, min(bevel, min(size) * 0.42), 2)
    smooth_hard_surface(obj, smooth_angle)
    return obj


def ellipsoid(name: str, location, scale, material, segments: int = 20, rings: int = 12,
              rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1.0,
                                         location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def tube_between(name: str, start, end, radius_start: float, radius_end: float, material,
                 segments: int = 14, rounded_ends: bool = True, bulge: float = 1.0):
    start = Vector(start)
    end = Vector(end)
    direction = end - start
    length = direction.length
    if length <= 1e-5:
        raise ValueError("导管长度必须大于零")
    axis = direction.normalized()
    helper = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
    side = axis.cross(helper).normalized()
    up = axis.cross(side).normalized()
    if rounded_ends:
        ts = [0.0, 0.035, 0.10, 0.28, 0.5, 0.72, 0.90, 0.965, 1.0]
        factors = [0.34, 0.72, 0.92, 1.0, 1.0, 1.0, 0.92, 0.72, 0.34]
    else:
        ts = [0.0, 1.0]
        factors = [1.0, 1.0]
    verts = []
    for t, factor in zip(ts, factors):
        center = start + direction * t
        radius = (radius_start + (radius_end - radius_start) * t) * factor * bulge
        for i in range(segments):
            angle = i * math.tau / segments
            point = center + side * (math.cos(angle) * radius) + up * (math.sin(angle) * radius)
            verts.append(tuple(point))
    faces = []
    for section in range(len(ts) - 1):
        base = section * segments
        nxt = (section + 1) * segments
        for i in range(segments):
            j = (i + 1) % segments
            faces.append((base + i, base + j, nxt + j, nxt + i))
    faces.append(tuple(reversed(range(segments))))
    faces.append(tuple((len(ts) - 1) * segments + i for i in range(segments)))
    obj = create_mesh_object(name, verts, faces, material)
    smooth_hard_surface(obj, 70.0)
    return obj


def ring_torus(name: str, location, major_radius: float, minor_radius: float, material,
               rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=major_radius, minor_radius=minor_radius,
                                     major_segments=20, minor_segments=8, location=location,
                                     rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def ground_ribbon(name: str, points, width: float, height: float, material, z: float = 0.015,
                  closed: bool = False):
    """沿地面折线生成薄带，用少量三角面代替大量独立地面刻度。"""
    pts = [Vector((float(point[0]), float(point[1]), 0.0)) for point in points]
    count = len(pts)
    if count < 2:
        raise ValueError("地面折线至少需要两个点")
    normals = []
    for index in range(count):
        if closed:
            previous = pts[(index - 1) % count]
            following = pts[(index + 1) % count]
        else:
            previous = pts[max(0, index - 1)]
            following = pts[min(count - 1, index + 1)]
        tangent = following - previous
        if tangent.length_squared < 1e-10:
            tangent = Vector((1.0, 0.0, 0.0))
        tangent.normalize()
        normals.append(Vector((tangent.y, -tangent.x, 0.0)))
    vertices = []
    for point, normal in zip(pts, normals):
        outer = point + normal * (width * 0.5)
        inner = point - normal * (width * 0.5)
        vertices.extend([
            (outer.x, outer.y, z), (outer.x, outer.y, z + height),
            (inner.x, inner.y, z + height), (inner.x, inner.y, z),
        ])
    faces = []
    segment_count = count if closed else count - 1
    for index in range(segment_count):
        following = (index + 1) % count
        a = index * 4
        b = following * 4
        faces.extend([
            (a + 1, b + 1, b + 2, a + 2),
            (a, b, b + 1, a + 1),
            (a + 3, b + 3, b + 2, a + 2),
        ])
    if not closed:
        faces.append((0, 3, 2, 1))
        last = (count - 1) * 4
        faces.append((last, last + 1, last + 2, last + 3))
    return create_mesh_object(name, vertices, faces, material)


def transform_objects(objects, location, rotation=(0.0, 0.0, 0.0)):
    matrix = Matrix.Translation(Vector(location)) @ Euler(rotation, "XYZ").to_matrix().to_4x4()
    for obj in objects:
        obj.matrix_world = matrix @ obj.matrix_world
    return objects


def assign_vertex_group(obj, bone_name: str):
    """给随手臂或头部刚性运动的附件预置骨骼组，合并后不被自动分区覆盖。"""
    group = obj.vertex_groups.get(bone_name) or obj.vertex_groups.new(name=bone_name)
    group.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    return obj


def box_between(name: str, start, end, width: float, depth: float, material, bevel: float = 0.02,
                smooth_angle: float = 46.0):
    """沿两点建立方梁，局部 Z 指向末端，适合握柄、枪管和甲片骨架。"""
    start = Vector(start)
    end = Vector(end)
    direction = end - start
    length = direction.length
    if length <= 1e-5:
        raise ValueError("方梁长度必须大于零")
    obj = box(name, (0.0, 0.0, 0.0), (width, depth, length), material, bevel=bevel,
              smooth_angle=smooth_angle)
    obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    obj.location = (start + end) * 0.5
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return obj


def blade_between(name: str, start, end, root_width: float, root_depth: float, material):
    """用四段截面做低模刀身，根部留厚、前段收窄，末端保留单点切线轮廓。"""
    start = Vector(start)
    end = Vector(end)
    direction = end - start
    length = direction.length
    if length <= 1e-5:
        raise ValueError("刀身长度必须大于零")
    obj = loft(name, [
        (0.0, ring_rect(root_width * 0.46, root_depth * 0.50, root_width * 0.16)),
        (length * 0.16, ring_rect(root_width * 0.58, root_depth * 0.46, root_width * 0.12)),
        (length * 0.72, ring_rect(root_width * 0.50, root_depth * 0.34, root_width * 0.10)),
        (length * 0.92, ring_rect(root_width * 0.30, root_depth * 0.24, root_width * 0.07)),
        (length, ring_rect(root_width * 0.05, root_depth * 0.12, root_width * 0.01)),
    ], material, "Z")
    obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    obj.location = start
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return obj


def apply_and_join(name: str, objects):
    objects = [obj for obj in objects if obj and obj.name in bpy.data.objects]
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        for modifier in list(obj.modifiers):
            try:
                bpy.ops.object.modifier_apply(modifier=modifier.name)
            except RuntimeError:
                obj.modifiers.remove(modifier)
    active = objects[0]
    bpy.context.view_layer.objects.active = active
    bpy.ops.object.join()
    active.name = name
    active.data.name = name + "Mesh"
    bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR", center="MEDIAN")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.00005)
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    ensure_uv(active)
    return active


def ensure_uv(obj):
    """所有导出模型都保留可寻址 UV，便于后续替换正式贴图。"""
    if obj.type != "MESH":
        return
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.018,
                             area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")


def decimate_copy(obj, ratio: float, name: str):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    duplicate = obj.copy()
    duplicate.data = obj.data.copy()
    bpy.context.collection.objects.link(duplicate)
    duplicate.name = name
    duplicate.data.name = name + "Mesh"
    bpy.ops.object.select_all(action="DESELECT")
    duplicate.select_set(True)
    bpy.context.view_layer.objects.active = duplicate
    modifier = duplicate.modifiers.new("远景减面", "DECIMATE")
    modifier.ratio = ratio
    modifier.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    ensure_uv(duplicate)
    return duplicate


def create_materials():
    return {
        "Gunmetal": make_material("Gunmetal", (0.11, 0.15, 0.20), 0.82, 0.30),
        "GunDark": make_material("GunDark", (0.025, 0.032, 0.045), 0.74, 0.33),
        "Polymer": make_material("Polymer", (0.035, 0.038, 0.044), 0.05, 0.62),
        "Accent": make_material("Accent", (0.95, 0.26, 0.04), 0.25, 0.34, (1.0, 0.20, 0.02), 2.0),
        "Sight": make_material("Sight", (0.12, 0.72, 1.0), 0.1, 0.22, (0.10, 0.85, 1.0), 2.8),
        "Glass": make_material("Glass", (0.035, 0.12, 0.18), 0.25, 0.18, (0.03, 0.28, 0.40), 0.55),
        "Lens": make_material("Lens", (0.004, 0.012, 0.020), 0.0, 0.86),
        "Armor": make_material("Armor", (0.16, 0.22, 0.31), 0.68, 0.36),
        "Fabric": make_material("Fabric", (0.032, 0.042, 0.058), 0.02, 0.82),
        "Mark": make_material("Mark", (1.0, 0.08, 0.025), 0.2, 0.32, (1.0, 0.05, 0.01), 2.6),
        "Metal": make_material("Metal", (0.34, 0.41, 0.50), 0.88, 0.25),
        "Cover": make_material("Cover", (0.20, 0.26, 0.35), 0.55, 0.42),
        "Steel": make_material("Steel", (0.105, 0.14, 0.20), 0.78, 0.35),
        "Hazard": make_material("Hazard", (0.94, 0.42, 0.055), 0.18, 0.44, (0.95, 0.30, 0.02), 0.75),
        "Lamp": make_material("Lamp", (0.10, 0.68, 1.0), 0.1, 0.20, (0.10, 0.82, 1.0), 3.2),
        "Reactor": make_material("Reactor", (0.12, 0.18, 0.25), 0.72, 0.40),
    }


def add_pistol_grip(objects, m, origin_y: float, origin_z: float, prefix: str, hx: float = 0.017, hy: float = 0.024):
    """带棱角的战术握把：沿局部 -Z 四段放样后整体后倾 17°，不再是粗圆管。"""
    local = []
    local.append(loft(prefix + "主体", [
        (0.012, ring_rect(hx * 1.08, hy * 0.92, 0.008, 0.0, 0.0)),
        (-0.045, ring_rect(hx, hy, 0.008, 0.0, -0.003)),
        (-0.115, ring_rect(hx * 1.02, hy * 1.06, 0.008, 0.0, -0.006)),
        (-0.150, ring_rect(hx * 1.12, hy * 1.12, 0.009, 0.0, -0.007)),
    ], m["Polymer"], "Z"))
    for i in range(4):
        local.append(box(prefix + "防滑纹" + str(i), (0.0, -hy - 0.0005, -0.040 - i * 0.025),
                         (hx * 1.45, 0.004, 0.007), m["GunDark"], bevel=0.0015))
    local.append(box(prefix + "底盖", (0.0, -0.007, -0.154), (hx * 2.2, hy * 2.2, 0.012),
                     m["GunDark"], bevel=0.004))
    transform_objects(local, (0.0, origin_y, origin_z), (math.radians(17), 0.0, 0.0))
    objects.extend(local)


def add_trigger_guard(objects, m, y_front: float, y_rear: float, z_top: float, drop: float, prefix: str):
    objects.append(box(prefix + "前柱", (0.0, y_front, z_top - drop * 0.5), (0.008, 0.008, drop),
                       m["Gunmetal"], bevel=0.002))
    objects.append(box(prefix + "底梁", (0.0, (y_front + y_rear) * 0.5, z_top - drop),
                       (0.008, abs(y_front - y_rear), 0.008), m["Gunmetal"], bevel=0.002))
    objects.append(box(prefix + "后弧", (0.0, y_rear, z_top - drop * 0.55), (0.008, 0.008, drop * 0.9),
                       m["Gunmetal"], rotation=(math.radians(-18), 0, 0), bevel=0.002))
    objects.append(box(prefix + "扳机", (0.0, (y_front + y_rear) * 0.5 + 0.012, z_top - drop * 0.45),
                       (0.007, 0.010, drop * 0.52), m["Gunmetal"], rotation=(math.radians(18), 0, 0), bevel=0.002))


def add_holo_sight(objects, m, center_y: float, base_z: float, prefix: str):
    """方形全息瞄具：护框四角倒角、内嵌玻璃、极小准星，视轴中心在 base_z + 0.046。"""
    sight_z = base_z + 0.046
    objects.append(box(prefix + "底座", (0.0, center_y, base_z + 0.007), (0.044, 0.092, 0.014),
                       m["GunDark"], bevel=0.004))
    for side in (-1, 1):
        objects.append(box(prefix + "侧护壁" + str(side), (side * 0.024, center_y, sight_z - 0.004),
                           (0.008, 0.084, 0.058), m["Gunmetal"], bevel=0.003))
    objects.append(box(prefix + "顶护桥", (0.0, center_y, sight_z + 0.026), (0.056, 0.086, 0.007),
                       m["Gunmetal"], bevel=0.003))
    objects.append(box(prefix + "镜片", (0.0, center_y - 0.012, sight_z), (0.040, 0.004, 0.044),
                       m["Glass"], bevel=0.001))
    objects.append(ellipsoid(prefix + "准星点", (0.0, center_y - 0.014, sight_z), (0.0026, 0.002, 0.0026),
                             m["Sight"], 8, 6))
    objects.append(box(prefix + "调节钮", (0.031, center_y + 0.020, sight_z - 0.012), (0.010, 0.018, 0.018),
                       m["GunDark"], bevel=0.002))


def build_rifle(m):
    objects = []
    # 上机匣宽度收至 6.6 厘米，八棱切面加独立防尘盖、抛壳窗与拉机柄。
    receiver = loft("机匣外壳", [
        (0.150, ring_rect(0.031, 0.039, 0.012, 0.0, 0.026)),
        (0.060, ring_rect(0.034, 0.043, 0.013, 0.0, 0.026)),
        (-0.140, ring_rect(0.034, 0.043, 0.013, 0.0, 0.026)),
        (-0.320, ring_rect(0.032, 0.040, 0.012, 0.0, 0.028)),
    ], m["Gunmetal"], "Y")
    objects.append(receiver)
    objects.append(loft("下机匣", [
        (0.125, ring_rect(0.026, 0.024, 0.008, 0.0, -0.010)),
        (-0.060, ring_rect(0.028, 0.026, 0.008, 0.0, -0.012)),
        (-0.300, ring_rect(0.027, 0.024, 0.008, 0.0, -0.010)),
    ], m["GunDark"], "Y"))

    # 细长浮动护木，两侧散热长槽与细橙标。
    handguard = loft("护木外壳", [
        (-0.325, ring_rect(0.030, 0.034, 0.012, 0.0, 0.029)),
        (-0.370, ring_rect(0.031, 0.036, 0.012, 0.0, 0.029)),
        (-0.610, ring_rect(0.030, 0.034, 0.012, 0.0, 0.029)),
        (-0.665, ring_rect(0.026, 0.029, 0.010, 0.0, 0.029)),
    ], m["GunDark"], "Y")
    objects.append(handguard)
    for i in range(6):
        y = -0.385 - i * 0.045
        for side in (-1, 1):
            objects.append(box("护木散热槽" + str(side) + str(i), (side * 0.031, y, 0.032),
                               (0.004, 0.026, 0.010), m["Metal"], bevel=0.0015))
    for side in (-1, 1):
        objects.append(box("护木细识别条" + str(side), (side * 0.032, -0.505, 0.017),
                           (0.004, 0.130, 0.006), m["Accent"], bevel=0.0015))
        objects.append(box("护木侧甲片" + str(side), (side * 0.035, 0.0 - 0.505, 0.039),
                           (0.005, 0.215, 0.012), m["Gunmetal"], bevel=0.002))
    # 护木前端金属箍圈与导气箍。
    objects.append(loft("护木前端金属箍", [
        (-0.660, ring_rect(0.0275, 0.0305, 0.010, 0.0, 0.029)),
        (-0.635, ring_rect(0.0315, 0.0365, 0.011, 0.0, 0.029)),
    ], m["Metal"], "Y"))

    # 细长不锈钢枪管（直径 2.6cm）+ 多瓣消焰制退器。
    objects.append(tube_between("枪管", (0, -0.66, 0.034), (0, -0.925, 0.034), 0.0135, 0.0125,
                                m["Metal"], 16, False))
    objects.append(box("导气箍", (0, -0.630, 0.034), (0.034, 0.038, 0.046), m["Gunmetal"], bevel=0.006))
    objects.append(tube_between("制退器套筒", (0, -0.905, 0.034), (0, -0.985, 0.034), 0.020, 0.018,
                                m["Gunmetal"], 8, False))
    objects.append(tube_between("枪口内孔", (0, -0.984, 0.034), (0, -0.990, 0.034), 0.010, 0.010,
                                m["GunDark"], 12, False))
    for i in range(2):
        y = -0.930 - i * 0.026
        for side in (-1, 1):
            objects.append(box("制退侧孔" + str(side) + str(i), (side * 0.019, y, 0.034),
                               (0.004, 0.014, 0.016), m["GunDark"], bevel=0.001))
    objects.append(tube_between("枪口细橙环", (0, -0.966, 0.034), (0, -0.970, 0.034), 0.020, 0.020,
                                m["Accent"], 12, False))

    # 骨架伸缩托：细圆支杆、薄托底板与贴腮板。
    objects.append(tube_between("上托杆", (0, 0.145, 0.038), (0, 0.385, 0.040), 0.011, 0.010, m["Metal"], 10, False))
    objects.append(tube_between("下托杆", (0, 0.140, -0.004), (0, 0.365, 0.008), 0.009, 0.008, m["Gunmetal"], 10, False))
    objects.append(box("托腮薄垫", (0, 0.290, 0.063), (0.034, 0.145, 0.020), m["Polymer"],
                       rotation=(math.radians(-4), 0, 0), bevel=0.006))
    objects.append(box("托底板", (0, 0.395, 0.023), (0.038, 0.022, 0.128), m["Polymer"],
                       rotation=(math.radians(-6), 0, 0), bevel=0.008))
    objects.append(box("托底橡胶垫", (0, 0.409, 0.023), (0.034, 0.008, 0.118), m["GunDark"],
                       rotation=(math.radians(-6), 0, 0), bevel=0.003))

    add_pistol_grip(objects, m, 0.048, -0.018, "战术握把", 0.016, 0.023)
    add_trigger_guard(objects, m, -0.005, -0.115, -0.028, 0.042, "扳机护圈")
    objects.append(box("弹匣井", (0.0, -0.180, -0.018), (0.058, 0.095, 0.056), m["Gunmetal"], bevel=0.008))
    magazine_sections = []
    for i in range(6):
        t = i / 5.0
        z = -0.038 - t * 0.205
        y = -0.180 - math.sin(t * math.pi * 0.65) * 0.036
        magazine_sections.append((z, ring_rect(0.015, 0.033 - t * 0.003, 0.005, 0.0, y)))
    objects.append(loft("弧形聚合物弹匣", magazine_sections, m["Polymer"], "Z"))
    for side in (-1, 1):
        objects.append(box("弹匣加强筋" + str(side), (side * 0.016, -0.182, -0.125), (0.004, 0.012, 0.155),
                           m["GunDark"], rotation=(math.radians(-7), 0, 0), bevel=0.001))
    objects.append(box("弹匣底托", (0.0, -0.214, -0.248), (0.036, 0.072, 0.014), m["Gunmetal"],
                       rotation=(math.radians(-14), 0, 0), bevel=0.003))

    # 导轨齿细密、抛壳窗、快慢机与双侧拉机柄。
    objects.append(box("上导轨基座", (0, -0.115, 0.071), (0.032, 0.545, 0.010), m["GunDark"], bevel=0.002))
    for i in range(18):
        objects.append(box("导轨齿" + str(i), (0, 0.140 - i * 0.031, 0.079),
                           (0.034, 0.013, 0.008), m["Gunmetal"], bevel=0.0015))
    objects.append(box("抛壳窗", (0.0345, -0.075, 0.035), (0.004, 0.082, 0.024), m["GunDark"], bevel=0.002))
    objects.append(box("枪机拉柄杆", (0.042, 0.025, 0.045), (0.016, 0.018, 0.010), m["Metal"], bevel=0.003))
    objects.append(box("快慢机拨杆", (0.035, 0.010, -0.004), (0.010, 0.030, 0.010), m["Metal"],
                       rotation=(math.radians(32), 0, 0), bevel=0.002))
    objects.append(box("弹匣释放钮", (0.036, -0.118, -0.006), (0.007, 0.016, 0.014), m["Accent"], bevel=0.002))

    # 全息瞄具视轴中心 Z = 0.072 + 0.046 = 0.118。
    add_holo_sight(objects, m, -0.020, 0.080, "全息瞄具")
    objects.append(box("折叠前准星座", (0, -0.600, 0.074), (0.028, 0.024, 0.016), m["Gunmetal"], bevel=0.003))
    objects.append(box("微型前准星", (0, -0.602, 0.088), (0.004, 0.006, 0.014), m["Metal"], bevel=0.001))
    return apply_and_join("fp_r7", objects)


def build_pistol(m):
    objects = []
    slide = loft("P-9套筒", [
        (0.20, ring_rect(0.038, 0.045, 0.014, 0.0, 0.080)),
        (0.10, ring_rect(0.050, 0.055, 0.017, 0.0, 0.078)),
        (-0.10, ring_rect(0.052, 0.058, 0.018, 0.0, 0.078)),
        (-0.30, ring_rect(0.046, 0.050, 0.015, 0.0, 0.082)),
        (-0.38, ring_rect(0.034, 0.038, 0.011, 0.0, 0.086)),
    ], m["Gunmetal"], "Y")
    objects.append(slide)
    objects.append(loft("P-9下机匣", [
        (0.16, ring_rect(0.034, 0.042, 0.012, 0.0, 0.025)),
        (0.04, ring_rect(0.046, 0.052, 0.016, 0.0, 0.018)),
        (-0.18, ring_rect(0.043, 0.047, 0.014, 0.0, 0.024)),
        (-0.30, ring_rect(0.032, 0.038, 0.011, 0.0, 0.036)),
    ], m["GunDark"], "Y"))

    for side in (-1, 1):
        objects.append(box("套筒侧甲" + str(side), (side * 0.055, -0.055, 0.084),
                           (0.012, 0.300, 0.074), m["GunDark"], bevel=0.010))
        objects.append(box("套筒识别条" + str(side), (side * 0.063, -0.045, 0.096),
                           (0.008, 0.155, 0.014), m["Accent"], bevel=0.004))
        for i in range(5):
            objects.append(box("套筒防滑齿" + str(side) + str(i),
                               (side * 0.063, 0.105 + i * 0.021, 0.094),
                               (0.010, 0.010, 0.052), m["GunDark"], bevel=0.003))
        objects.append(box("前导轨齿" + str(side), (side * 0.045, -0.292, 0.026),
                           (0.014, 0.060, 0.020), m["Gunmetal"], bevel=0.005))

    objects.append(tube_between("枪管", (0, -0.33, 0.086), (0, -0.405, 0.086),
                                0.027, 0.024, m["Metal"], 16, False))
    objects.append(tube_between("枪口配重", (0, -0.39, 0.086), (0, -0.435, 0.086),
                                0.035, 0.033, m["GunDark"], 16, True))
    objects.append(tube_between("枪口内芯", (0, -0.435, 0.086), (0, -0.447, 0.086),
                                0.020, 0.019, m["Gunmetal"], 14, False))
    objects.append(tube_between("复进簧导杆", (0, -0.315, 0.036), (0, -0.405, 0.036),
                                0.017, 0.015, m["Metal"], 12, False))

    objects.append(tube_between("握把", (0, 0.115, 0.005), (0, 0.178, -0.172),
                                0.042, 0.047, m["Polymer"], 16))
    objects.append(box("握把背板", (0, 0.195, -0.105), (0.058, 0.022, 0.160),
                       m["GunDark"], rotation=(math.radians(-17), 0, 0), bevel=0.015))
    for i in range(4):
        objects.append(box("握把纹理" + str(i), (0, 0.205, -0.035 - i * 0.035),
                           (0.052, 0.012, 0.012), m["Metal"],
                           rotation=(math.radians(-17), 0, 0), bevel=0.004))
    objects.append(tube_between("扳机护圈前", (0, 0.020, -0.035), (0, -0.085, -0.062),
                                0.010, 0.010, m["Gunmetal"], 10))
    objects.append(tube_between("扳机护圈后", (0, -0.085, -0.062), (0, -0.135, -0.018),
                                0.010, 0.010, m["Gunmetal"], 10))
    objects.append(tube_between("扳机", (0, -0.060, -0.036), (0, -0.070, -0.078),
                                0.007, 0.006, m["Accent"], 10))

    objects.append(box("弹匣底板", (0, 0.188, -0.195), (0.058, 0.092, 0.028),
                       m["Metal"], rotation=(math.radians(-17), 0, 0), bevel=0.009))
    objects.append(box("弹匣释放钮", (0.060, 0.035, 0.018), (0.016, 0.036, 0.034),
                       m["Accent"], bevel=0.006))
    objects.append(box("空仓挂机柄", (-0.062, 0.010, 0.070), (0.014, 0.075, 0.018),
                       m["Metal"], bevel=0.005))
    objects.append(box("抛壳窗", (0.060, -0.065, 0.102), (0.010, 0.085, 0.030),
                       m["GunDark"], bevel=0.006))

    objects.append(box("后照门座", (0, 0.128, 0.137), (0.070, 0.070, 0.030),
                       m["GunDark"], bevel=0.010))
    for side in (-1, 1):
        objects.append(box("后照门" + str(side), (side * 0.021, 0.126, 0.166),
                           (0.018, 0.018, 0.034), m["Gunmetal"], bevel=0.005))
        objects.append(box("后照门亮点" + str(side), (side * 0.021, 0.118, 0.166),
                           (0.008, 0.006, 0.008), m["Sight"], bevel=0.002))
    objects.append(box("准星座", (0, -0.348, 0.136), (0.050, 0.050, 0.034),
                       m["GunDark"], bevel=0.010))
    objects.append(box("准星", (0, -0.353, 0.162), (0.012, 0.014, 0.026),
                       m["Sight"], bevel=0.004))
    objects.append(box("顶部识别槽", (0, -0.085, 0.143), (0.034, 0.120, 0.012),
                       m["GunDark"], bevel=0.004))
    return apply_and_join("fp_p9", objects)


def build_shotgun(m):
    objects = []
    # 上下分体机匣：上半金属机匣 + 下半扳机座，宽 6.4cm。
    objects.append(loft("霰弹枪机匣", [
        (0.165, ring_rect(0.030, 0.036, 0.011, 0.0, 0.035)),
        (0.060, ring_rect(0.032, 0.040, 0.012, 0.0, 0.035)),
        (-0.150, ring_rect(0.032, 0.040, 0.012, 0.0, 0.035)),
        (-0.255, ring_rect(0.029, 0.035, 0.010, 0.0, 0.038)),
    ], m["Gunmetal"], "Y"))
    objects.append(loft("霰弹枪下机匣", [
        (0.135, ring_rect(0.025, 0.020, 0.007, 0.0, -0.004)),
        (-0.035, ring_rect(0.027, 0.022, 0.007, 0.0, -0.006)),
        (-0.230, ring_rect(0.026, 0.020, 0.007, 0.0, -0.002)),
    ], m["GunDark"], "Y"))
    for side in (-1, 1):
        objects.append(box("机匣铣削侧槽" + str(side), (side * 0.032, -0.035, 0.042),
                           (0.004, 0.155, 0.024), m["GunDark"], bevel=0.002))
    objects.append(box("抛壳窗", (0.032, -0.090, 0.050), (0.005, 0.078, 0.022), m["GunDark"], bevel=0.002))

    # 上枪管 + 下管式弹仓：直径 3.6cm 与 2.8cm，不再是大铁筒。
    objects.append(tube_between("霰弹枪枪管", (0, -0.245, 0.062), (0, -0.955, 0.062),
                                0.0195, 0.0175, m["Metal"], 18, False))
    objects.append(tube_between("管式弹仓", (0, -0.235, 0.012), (0, -0.860, 0.012),
                                0.0145, 0.0140, m["Gunmetal"], 14, False))
    objects.append(loft("枪管护套段", [
        (-0.310, ring_rect(0.024, 0.025, 0.009, 0.0, 0.062)),
        (-0.740, ring_rect(0.022, 0.023, 0.008, 0.0, 0.062)),
    ], m["GunDark"], "Y"))
    for i in range(7):
        y = -0.335 - i * 0.058
        for side in (-1, 1):
            objects.append(box("护套散热孔" + str(side) + str(i), (side * 0.024, y, 0.065),
                               (0.004, 0.026, 0.009), m["Metal"], bevel=0.001))
    # 弹仓帽与枪口战术喉缩管。
    objects.append(tube_between("弹仓前帽", (0, -0.852, 0.012), (0, -0.905, 0.012),
                                0.019, 0.018, m["Gunmetal"], 14, False))
    objects.append(loft("枪管弹仓连接箍", [
        (-0.905, ring_rect(0.022, 0.040, 0.010, 0.0, 0.037)),
        (-0.885, ring_rect(0.022, 0.042, 0.010, 0.0, 0.037)),
    ], m["GunDark"], "Y"))
    objects.append(tube_between("战术喉缩管", (0, -0.945, 0.062), (0, -1.025, 0.062),
                                0.023, 0.021, m["Gunmetal"], 10, False))
    objects.append(tube_between("枪口暗孔", (0, -1.024, 0.062), (0, -1.030, 0.062),
                                0.012, 0.012, m["GunDark"], 12, False))
    for i in range(3):
        y = -0.968 - i * 0.019
        for side in (-1, 1):
            objects.append(box("喉缩泄压孔" + str(side) + str(i), (side * 0.021, y, 0.062),
                               (0.004, 0.010, 0.012), m["GunDark"], bevel=0.001))
    objects.append(tube_between("喉缩细橙环", (0, -0.952, 0.062), (0, -0.957, 0.062),
                                0.023, 0.023, m["Accent"], 12, False))

    # 泵动护木：扁平多边形截面 + 竖向防滑棱。
    objects.append(loft("泵动护木", [
        (-0.735, ring_rect(0.029, 0.034, 0.010, 0.0, -0.004)),
        (-0.695, ring_rect(0.035, 0.041, 0.012, 0.0, -0.006)),
        (-0.525, ring_rect(0.036, 0.042, 0.012, 0.0, -0.006)),
        (-0.475, ring_rect(0.030, 0.034, 0.010, 0.0, -0.002)),
    ], m["Polymer"], "Y"))
    for i in range(8):
        y = -0.680 + i * 0.026
        for side in (-1, 1):
            objects.append(box("泵动防滑棱" + str(side) + str(i), (side * 0.036, y, -0.006),
                               (0.006, 0.009, 0.062), m["GunDark"], bevel=0.002))
    for side in (-1, 1):
        objects.append(box("泵动细橙线" + str(side), (side * 0.039, -0.600, -0.006),
                           (0.004, 0.118, 0.005), m["Accent"], bevel=0.001))

    # 合成材料战术托，带后倾握把和细贴腮板。
    objects.append(loft("霰弹枪枪托", [
        (0.165, ring_rect(0.026, 0.036, 0.010, 0.0, 0.030)),
        (0.270, ring_rect(0.027, 0.042, 0.011, 0.0, 0.016)),
        (0.400, ring_rect(0.027, 0.050, 0.012, 0.0, -0.006)),
        (0.465, ring_rect(0.028, 0.054, 0.012, 0.0, -0.014)),
    ], m["Polymer"], "Y"))
    objects.append(box("托贴腮薄板", (0, 0.335, 0.046), (0.040, 0.155, 0.016), m["GunDark"],
                       rotation=(math.radians(-5), 0, 0), bevel=0.005))
    objects.append(box("托底缓冲垫", (0, 0.476, -0.014), (0.052, 0.020, 0.118), m["GunDark"],
                       rotation=(math.radians(-8), 0, 0), bevel=0.007))
    add_pistol_grip(objects, m, 0.058, -0.018, "霰弹枪握把", 0.017, 0.024)
    add_trigger_guard(objects, m, -0.012, -0.112, -0.026, 0.044, "霰弹枪扳机护圈")
    objects.append(box("装填口护框", (0.0, -0.055, -0.028), (0.046, 0.095, 0.010), m["Metal"], bevel=0.003))

    # 机匣顶轨 + 同款全息瞄具（视轴 Z = 0.094 + 0.046 = 0.140）。
    objects.append(box("机匣顶轨", (0, -0.015, 0.083), (0.032, 0.290, 0.010), m["GunDark"], bevel=0.002))
    for i in range(10):
        objects.append(box("顶轨齿" + str(i), (0, 0.120 - i * 0.030, 0.091),
                           (0.034, 0.013, 0.008), m["Gunmetal"], bevel=0.0015))
    add_holo_sight(objects, m, -0.015, 0.094, "霰弹枪全息镜")
    objects.append(box("前准星片", (0, -0.895, 0.089), (0.006, 0.012, 0.018), m["Metal"], bevel=0.002))
    objects.append(box("前准星点", (0, -0.898, 0.098), (0.004, 0.004, 0.006), m["Sight"], bevel=0.001))

    # 侧挂四发备用弹壳：红色弹壳改用 Accent 小比例，底部金属弹底。
    objects.append(box("侧挂弹壳卡座", (-0.039, -0.010, -0.004), (0.014, 0.185, 0.026), m["GunDark"], bevel=0.004))
    for i in range(4):
        y = 0.055 - i * 0.043
        objects.append(tube_between("备用弹壳" + str(i), (-0.047, y, -0.020), (-0.047, y, 0.052),
                                    0.0105, 0.0105, m["Accent"], 10, False))
        objects.append(tube_between("备用弹底" + str(i), (-0.047, y, -0.028), (-0.047, y, -0.019),
                                    0.011, 0.011, m["Metal"], 10, False))
    return apply_and_join("fp_s12", objects)


def build_sniper(m):
    """AWM 风格栓动反器材狙击步枪：细重型枪管、凹槽制退器、精密变倍镜、底盘骨架托与枪栓。"""
    objects = []
    # 上下机匣：宽 6.2cm，长度 0.44m，强调锐利倒角。
    objects.append(loft("狙击机匣上壳", [
        (0.170, ring_rect(0.029, 0.037, 0.011, 0.0, 0.032)),
        (0.080, ring_rect(0.031, 0.041, 0.012, 0.0, 0.032)),
        (-0.180, ring_rect(0.031, 0.041, 0.012, 0.0, 0.032)),
        (-0.280, ring_rect(0.028, 0.037, 0.011, 0.0, 0.034)),
    ], m["Gunmetal"], "Y"))
    objects.append(loft("狙击铝合金底盘", [
        (0.150, ring_rect(0.026, 0.026, 0.008, 0.0, -0.008)),
        (0.020, ring_rect(0.029, 0.030, 0.009, 0.0, -0.012)),
        (-0.290, ring_rect(0.028, 0.028, 0.009, 0.0, -0.010)),
    ], m["GunDark"], "Y"))
    for side in (-1, 1):
        objects.append(box("底盘侧护板" + str(side), (side * 0.029, -0.085, -0.004),
                           (0.006, 0.255, 0.042), m["Armor"], bevel=0.004))
        objects.append(box("侧板细橙条" + str(side), (side * 0.033, -0.095, -0.006),
                           (0.003, 0.120, 0.006), m["Accent"], bevel=0.001))

    # 细长八角重型枪管（直径 2.6cm，带散热凹槽）+ 双室制退器。
    objects.append(tube_between("狙击重型枪管", (0, -0.275, 0.040), (0, -0.995, 0.040),
                                0.0165, 0.0125, m["Metal"], 10, False))
    objects.append(tube_between("枪管根部套箍", (0, -0.275, 0.040), (0, -0.345, 0.040),
                                0.025, 0.024, m["Gunmetal"], 12, False))
    for i in range(6):
        y = -0.385 - i * 0.088
        objects.append(tube_between("枪管散热环" + str(i), (0, y, 0.040), (0, y - 0.022, 0.040),
                                    0.0168 - i * 0.0004, 0.0168 - i * 0.0004, m["GunDark"], 12, False))
    objects.append(box("枪口制退器主体", (0, -1.055, 0.040), (0.056, 0.125, 0.042), m["Gunmetal"], bevel=0.006))
    for i in range(3):
        y = -1.018 - i * 0.034
        for side in (-1, 1):
            objects.append(box("制退器侧泄气室" + str(side) + str(i), (side * 0.028, y, 0.040),
                               (0.004, 0.019, 0.024), m["GunDark"], bevel=0.001))
    objects.append(box("制退器前挡板", (0, -1.116, 0.040), (0.058, 0.012, 0.044), m["Metal"], bevel=0.003))
    objects.append(tube_between("枪口内膛", (0, -1.122, 0.040), (0, -1.126, 0.040),
                                0.010, 0.010, m["GunDark"], 12, False))

    # 镂空枪托（后托框架 + 贴腮垫 + 托底板）。
    objects.append(loft("后托握把连接段", [
        (0.150, ring_rect(0.027, 0.034, 0.010, 0.0, 0.026)),
        (0.245, ring_rect(0.024, 0.032, 0.009, 0.0, 0.026)),
    ], m["Gunmetal"], "Y"))
    for side in (-1, 1):
        objects.append(tube_between("骨架托上梁" + str(side), (side * 0.016, 0.240, 0.045),
                                    (side * 0.016, 0.505, 0.042), 0.009, 0.009, m["Gunmetal"], 8, False))
        objects.append(tube_between("骨架托下梁" + str(side), (side * 0.016, 0.240, -0.020),
                                    (side * 0.016, 0.505, -0.026), 0.009, 0.009, m["Gunmetal"], 8, False))
    objects.append(box("贴腮垫块", (0, 0.360, 0.064), (0.046, 0.195, 0.022), m["Polymer"],
                       rotation=(math.radians(-2), 0, 0), bevel=0.007))
    objects.append(box("可调托底板", (0, 0.518, 0.010), (0.048, 0.024, 0.134), m["Polymer"], bevel=0.008))
    objects.append(box("托底橡胶垫", (0, 0.533, 0.010), (0.044, 0.010, 0.124), m["GunDark"], bevel=0.003))
    objects.append(box("托底微调旋钮", (0.028, 0.495, -0.025), (0.012, 0.016, 0.016), m["Metal"], bevel=0.003))

    add_pistol_grip(objects, m, 0.055, -0.020, "狙击握把", 0.016, 0.023)
    add_trigger_guard(objects, m, -0.005, -0.125, -0.030, 0.046, "狙击扳机护圈")
    objects.append(box("狙击弹匣井", (0.0, -0.175, -0.022), (0.052, 0.105, 0.050), m["Gunmetal"], bevel=0.007))
    objects.append(loft("狙击双排弹匣", [
        (-0.040, ring_rect(0.014, 0.036, 0.005, 0.0, -0.175)),
        (-0.185, ring_rect(0.013, 0.034, 0.005, 0.0, -0.180)),
    ], m["Polymer"], "Z"))
    objects.append(box("弹匣金属底托", (0.0, -0.192, -0.188), (0.033, 0.068, 0.012), m["Metal"], bevel=0.003))

    # 枪栓拉柄：从机匣右侧伸出弯柄，末端圆形球头。
    objects.append(tube_between("枪栓柄", (0.031, 0.045, 0.042), (0.078, 0.068, 0.030),
                                0.0065, 0.006, m["Metal"], 10, False))
    objects.append(ellipsoid("枪栓球头", (0.084, 0.073, 0.028), (0.012, 0.012, 0.012), m["GunDark"], 12, 8))
    objects.append(box("抛壳窗框", (0.031, 0.005, 0.042), (0.004, 0.105, 0.026), m["GunDark"], bevel=0.002))

    # 顶部皮卡汀尼导轨（视轴基座高 0.082）。
    objects.append(box("狙击顶导轨", (0, -0.090, 0.079), (0.034, 0.500, 0.010), m["GunDark"], bevel=0.002))
    for i in range(16):
        objects.append(box("狙击导轨齿" + str(i), (0, 0.145 - i * 0.031, 0.087),
                           (0.036, 0.013, 0.008), m["Gunmetal"], bevel=0.0015))

    # 精密变倍瞄准镜：前后镜管、变倍环、三枚金属调节旋钮、遮光罩与深蓝镜片。
    scope_z = 0.152
    objects.append(tube_between("瞄准镜主镜管", (0, -0.290, scope_z), (0, 0.155, scope_z),
                                0.021, 0.021, m["GunDark"], 20, False))
    objects.append(tube_between("瞄准镜物镜锥", (0, -0.290, scope_z), (0, -0.425, scope_z),
                                0.021, 0.035, m["Gunmetal"], 20, False))
    objects.append(tube_between("瞄准镜遮光罩", (0, -0.425, scope_z), (0, -0.490, scope_z),
                                0.035, 0.036, m["GunDark"], 20, False))
    objects.append(ellipsoid("物镜蓝镜片", (0, -0.488, scope_z), (0.030, 0.005, 0.030), m["Glass"], 20, 10))
    objects.append(tube_between("瞄准镜目镜锥", (0, 0.155, scope_z), (0, 0.225, scope_z),
                                0.021, 0.029, m["Gunmetal"], 20, False))
    objects.append(tube_between("目镜胶圈", (0, 0.225, scope_z), (0, 0.248, scope_z),
                                0.030, 0.030, m["Polymer"], 20, False))
    objects.append(ellipsoid("目镜镜片", (0, 0.248, scope_z), (0.025, 0.004, 0.025), m["Glass"], 16, 8))
    objects.append(tube_between("变倍倍率环", (0, -0.055, scope_z), (0, 0.020, scope_z),
                                0.027, 0.027, m["GunDark"], 20, False))
    for y in (-0.205, 0.095):
        objects.append(tube_between("镜环卡箍" + str(y), (0, y - 0.012, scope_z), (0, y + 0.012, scope_z),
                                    0.025, 0.025, m["Metal"], 16, False))
        objects.append(box("镜环底座" + str(y), (0, y, (scope_z + 0.090) * 0.5),
                           (0.036, 0.034, scope_z - 0.090), m["Gunmetal"], bevel=0.004))
    # 顶钮与两侧风偏钮（位于镜管中段 y=-0.018 处）。
    objects.append(tube_between("风偏调节顶钮", (0, -0.018, scope_z + 0.018), (0, -0.018, scope_z + 0.044),
                                0.016, 0.016, m["Gunmetal"], 12, False))
    for side in (-1, 1):
        objects.append(tube_between("风偏调节侧钮" + str(side),
                                    (side * 0.020, -0.018, scope_z), (side * 0.044, -0.018, scope_z),
                                    0.014, 0.014, m["Gunmetal"], 12, False))

    # 收拢的两脚架（贴合护木下沿，不做悬空刺穿）。
    for side in (-1, 1):
        objects.append(tube_between("收拢脚架腿" + str(side),
                                    (side * 0.022, -0.370, -0.002), (side * 0.024, -0.655, 0.004),
                                    0.0065, 0.0055, m["Metal"], 8, False))
        objects.append(box("脚架爪垫" + str(side), (side * 0.024, -0.658, 0.004),
                           (0.012, 0.018, 0.012), m["GunDark"], bevel=0.002))
    objects.append(box("脚架铰链座", (0, -0.355, 0.000), (0.048, 0.038, 0.024), m["Gunmetal"], bevel=0.005))
    return apply_and_join("fp_awm", objects)


def build_railgun(m):
    objects = []
    receiver = loft("轨道步枪机匣", [
        (0.34, ring_rect(0.048, 0.060, 0.018, 0.0, 0.060)),
        (0.16, ring_rect(0.060, 0.075, 0.022, 0.0, 0.060)),
        (-0.12, ring_rect(0.068, 0.082, 0.024, 0.0, 0.065)),
        (-0.46, ring_rect(0.060, 0.070, 0.020, 0.0, 0.070)),
        (-0.68, ring_rect(0.046, 0.050, 0.016, 0.0, 0.075)),
    ], m["Gunmetal"], "Y")
    objects.append(receiver)
    for side in (-1, 1):
        objects.append(box("机匣侧甲" + str(side), (side * 0.071, -0.04, 0.072),
                           (0.018, 0.35, 0.105), m["GunDark"], bevel=0.014))
        objects.append(box("机匣侧甲灯" + str(side), (side * 0.082, -0.10, 0.088),
                           (0.008, 0.17, 0.018), m["Accent"], bevel=0.005))
        objects.append(box("后散热片" + str(side), (side * 0.076, 0.18, 0.070),
                           (0.022, 0.075, 0.060), m["Metal"], bevel=0.010))

    objects.append(box("轨道左梁", (-0.036, -0.80, 0.086), (0.022, 0.86, 0.038),
                       m["Metal"], bevel=0.008))
    objects.append(box("轨道右梁", (0.036, -0.80, 0.086), (0.022, 0.86, 0.038),
                       m["Metal"], bevel=0.008))
    objects.append(box("轨道能量芯", (0.0, -0.78, 0.086), (0.018, 0.80, 0.014),
                       m["Sight"], bevel=0.004))
    for i in range(6):
        y = -0.43 - i * 0.115
        objects.append(tube_between("磁轨线圈" + str(i), (0, y, 0.086),
                                    (0, y - 0.042, 0.086), 0.070, 0.070,
                                    m["Gunmetal"], 14, False))
        objects.append(box("线圈护片" + str(i), (0.0, y - 0.02, 0.152),
                           (0.130, 0.028, 0.018), m["GunDark"], bevel=0.005))
    for side in (-1, 1):
        objects.append(box("导轨前叉" + str(side), (side * 0.045, -1.235, 0.086),
                           (0.030, 0.13, 0.050), m["Gunmetal"], bevel=0.010))
        objects.append(box("导轨前叉灯" + str(side), (side * 0.045, -1.305, 0.086),
                           (0.016, 0.035, 0.022), m["Sight"], bevel=0.004))
        objects.append(tube_between("收拢脚架" + str(side),
                                    (side * 0.062, -0.96, 0.042),
                                    (side * 0.064, -0.66, 0.045),
                                    0.008, 0.007, m["Gunmetal"], 8, False))
    objects.append(box("轨道桥接座", (0.0, -0.62, 0.086), (0.125, 0.12, 0.105),
                       m["GunDark"], bevel=0.020))

    objects.append(tube_between("上托杆", (0, 0.26, 0.100), (0, 0.48, 0.095),
                                0.024, 0.018, m["Gunmetal"], 14))
    objects.append(tube_between("下托杆", (0, 0.25, -0.010), (0, 0.45, 0.030),
                                0.022, 0.017, m["Gunmetal"], 14))
    objects.append(box("轨道枪托底板", (0, 0.505, 0.066), (0.078, 0.055, 0.200),
                       m["Polymer"], bevel=0.026))
    objects.append(box("轨道枪贴腮垫", (0, 0.36, 0.142), (0.064, 0.19, 0.042),
                       m["Polymer"], rotation=(math.radians(-3), 0, 0), bevel=0.016))
    objects.append(box("枪托缓冲块", (0, 0.525, 0.066), (0.056, 0.026, 0.150),
                       m["Polymer"], bevel=0.012))
    objects.append(box("枪托缓冲垫条", (0, 0.539, 0.066), (0.048, 0.008, 0.135),
                       m["Accent"], bevel=0.004))
    objects.append(tube_between("轨道枪握把", (0, 0.065, -0.020), (0, 0.125, -0.175),
                                0.038, 0.043, m["Polymer"], 16))
    objects.append(tube_between("扳机护圈", (0, -0.005, -0.055), (0, -0.105, -0.080),
                                0.010, 0.010, m["Gunmetal"], 10))
    objects.append(tube_between("扳机护圈后", (0, -0.105, -0.080), (0, -0.145, -0.035),
                                0.010, 0.010, m["Gunmetal"], 10))
    objects.append(tube_between("轨道枪扳机", (0, -0.068, -0.055), (0, -0.078, -0.095),
                                0.008, 0.006, m["Sight"], 10))

    for side in (-1, 1):
        for z in (0.036, 0.082):
            x = side * 0.087
            objects.append(tube_between("电容罐" + str(side) + str(z),
                                        (x, 0.08, z), (x, 0.30, z),
                                        0.027, 0.027, m["Metal"], 14, False))
            objects.append(tube_between("电容箍" + str(side) + str(z),
                                        (x, 0.17, z), (x, 0.20, z),
                                        0.032, 0.032, m["Accent"], 14, False))

    objects.append(tube_between("瞄准镜筒", (0, 0.16, 0.178), (0, -0.29, 0.178),
                                0.049, 0.056, m["GunDark"], 20, False))
    for y, radius in ((0.155, 0.062), (-0.285, 0.067)):
        objects.append(tube_between("瞄准镜环" + str(y), (0, y - 0.022, 0.178),
                                    (0, y + 0.022, 0.178), radius, radius,
                                    m["Gunmetal"], 20, False))
    # 镜环是实心圆柱，遮光片必须凸出端面；近黑镜片负责压住金属端盖。
    objects.append(tube_between("前镜口遮光片", (0, -0.328, 0.178), (0, -0.312, 0.178),
                                0.050, 0.050, m["Lens"], 24, False))
    objects.append(tube_between("后镜口遮光片", (0, 0.184, 0.178), (0, 0.201, 0.178),
                                0.048, 0.048, m["Lens"], 24, False))
    for y in (-0.18, 0.05):
        objects.append(box("镜座" + str(y), (0, y, 0.125), (0.070, 0.070, 0.055),
                           m["Gunmetal"], bevel=0.014))
    objects.append(box("顶部识别条", (0, -0.38, 0.135), (0.030, 0.19, 0.016),
                       m["Accent"], bevel=0.005))
    objects.append(tube_between("前背带环", (-0.063, -0.63, 0.060),
                                (-0.080, -0.60, 0.060), 0.020, 0.020,
                                m["Metal"], 12, False))
    objects.append(tube_between("后背带环", (0.052, 0.27, 0.100),
                                (0.064, 0.31, 0.100), 0.019, 0.019,
                                m["Metal"], 12, False))
    return apply_and_join("fp_v4", objects)


def build_reactor_pylon(m):
    objects = []
    shell = loft("能源塔主壳", [
        (0.00, ring_rect(0.78, 0.52, 0.16)),
        (0.22, ring_rect(0.76, 0.50, 0.15)),
        (0.46, ring_rect(0.54, 0.36, 0.12)),
        (1.15, ring_rect(0.39, 0.30, 0.10)),
        (2.65, ring_rect(0.34, 0.27, 0.09)),
        (3.42, ring_rect(0.47, 0.35, 0.11)),
        (3.70, ring_rect(0.28, 0.23, 0.08)),
        (4.15, ring_rect(0.16, 0.14, 0.05)),
    ], m["Reactor"], "Z")
    objects.append(shell)
    for side in (-1, 1):
        objects.append(box("基座斜撑" + str(side), (side * 0.55, 0.0, 0.73),
                           (0.22, 0.62, 1.38), m["Steel"],
                           rotation=(0, math.radians(side * 10), 0), bevel=0.055))
        objects.append(box("基座加强块" + str(side), (side * 0.68, 0.0, 0.18),
                           (0.42, 0.90, 0.25), m["GunDark"], bevel=0.060))
        objects.append(tube_between("侧面管线" + str(side),
                                    (side * 0.58, 0.17, 0.34),
                                    (side * 0.42, 0.12, 3.35),
                                    0.060, 0.052, m["Metal"], 16))
        objects.append(box("前导向灯" + str(side), (side * 0.23, -0.36, 2.10),
                           (0.060, 0.035, 1.36), m["Lamp"], bevel=0.018))
        objects.append(box("后散热栅" + str(side), (side * 0.22, 0.36, 1.40),
                           (0.18, 0.06, 0.74), m["GunDark"], bevel=0.030))
    for y in (-0.47, 0.47):
        objects.append(box("散热器外罩" + str(y), (0, y, 1.24),
                           (0.78, 0.16, 0.84), m["Steel"], bevel=0.055))
        objects.append(box("警示裙板" + str(y), (0, y * 1.10, 0.44),
                           (1.14, 0.07, 0.20), m["Hazard"], bevel=0.026))
    for z, radius in ((1.27, 0.57), (2.45, 0.50)):
        objects.append(ring_torus("能源环" + str(z), (0, 0, z), radius, 0.070,
                                  m["Metal"]))
        objects.append(ring_torus("能源环灯" + str(z), (0, 0, z + 0.045),
                                  radius * 0.92, 0.022, m["Lamp"]))
    objects.append(box("横向励磁梁", (0, 0, 3.20), (2.72, 0.24, 0.22),
                       m["GunDark"], bevel=0.060))
    objects.append(box("横梁识别条", (0, -0.132, 3.20), (1.28, 0.030, 0.080),
                       m["Accent"], bevel=0.020))
    for side in (-1, 1):
        objects.append(tube_between("横梁斜撑" + str(side),
                                    (side * 1.18, 0.0, 3.18),
                                    (side * 0.36, 0.0, 2.66),
                                    0.050, 0.044, m["Steel"], 12, False))
        objects.append(box("端部信标座" + str(side), (side * 1.31, 0.0, 3.20),
                           (0.22, 0.32, 0.32), m["Steel"], bevel=0.045))
        objects.append(ellipsoid("端部信标" + str(side), (side * 1.31, -0.17, 3.21),
                                 (0.070, 0.045, 0.070), m["Lamp"], 16, 10))
    objects.append(box("塔身铭牌", (0, -0.38, 2.92), (0.42, 0.055, 0.28),
                       m["GunDark"], bevel=0.035))
    objects.append(box("塔身铭牌灯", (0, -0.415, 2.92), (0.25, 0.024, 0.055),
                       m["Accent"], bevel=0.010))
    objects.append(tube_between("顶部导体", (0, 0, 4.06), (0, 0, 4.40),
                                0.090, 0.060, m["Metal"], 14, False))
    objects.append(ellipsoid("顶部警示灯", (0, 0, 4.46), (0.115, 0.115, 0.120),
                             m["Lamp"], 16, 10))
    return apply_and_join("reactor_pylon", objects)


def build_service_console(m):
    objects = []
    cabinet = loft("控制台机柜", [
        (0.00, ring_rect(1.02, 0.40, 0.10)),
        (0.18, ring_rect(1.00, 0.39, 0.10)),
        (1.15, ring_rect(0.94, 0.34, 0.09)),
        (1.52, ring_rect(0.90, 0.30, 0.08)),
        (1.88, ring_rect(0.78, 0.24, 0.07)),
    ], m["Reactor"], "Z")
    objects.append(cabinet)
    objects.append(box("斜面操作台", (0, -0.35, 1.20), (1.62, 0.42, 0.10),
                       m["GunDark"], rotation=(math.radians(-18), 0, 0), bevel=0.026))
    objects.append(box("键盘托架", (0, -0.61, 1.10), (1.38, 0.26, 0.07),
                       m["Gunmetal"], bevel=0.020))
    objects.append(box("主屏框", (0, -0.31, 1.59), (1.52, 0.12, 0.43),
                       m["GunDark"], rotation=(math.radians(-4), 0, 0), bevel=0.030))
    objects.append(box("主屏", (-0.40, -0.386, 1.59), (0.64, 0.024, 0.27),
                       m["Sight"], rotation=(math.radians(-4), 0, 0), bevel=0.012))
    objects.append(box("副屏", (0.40, -0.386, 1.59), (0.64, 0.024, 0.27),
                       m["Lamp"], rotation=(math.radians(-4), 0, 0), bevel=0.012))
    objects.append(box("屏幕中隔", (0, -0.405, 1.59), (0.055, 0.035, 0.34),
                       m["Gunmetal"], bevel=0.010))
    for side in (-1, 1):
        objects.append(box("侧柜门" + str(side), (side * 0.965, -0.02, 0.67),
                           (0.055, 0.58, 0.84), m["Steel"], bevel=0.026))
        objects.append(box("侧柜通风格" + str(side), (side * 1.00, -0.02, 0.50),
                           (0.025, 0.42, 0.38), m["GunDark"], bevel=0.020))
        objects.append(box("侧柜灯" + str(side), (side * 1.018, -0.02, 0.83),
                           (0.018, 0.25, 0.035), m["Accent"], bevel=0.006))
        objects.append(tube_between("落地线缆" + str(side),
                                    (side * 0.72, 0.30, 0.90),
                                    (side * 0.86, 0.63, 0.10),
                                    0.032, 0.028, m["GunDark"], 12))
    for i in range(5):
        objects.append(box("功能键" + str(i), (-0.56 + i * 0.28, -0.60, 1.155),
                           (0.16, 0.08, 0.035), m["Accent"] if i == 4 else m["Lamp"],
                           rotation=(math.radians(-18), 0, 0), bevel=0.010))
    objects.append(tube_between("控制台天线", (0.70, 0.20, 1.82),
                                (0.82, 0.23, 2.55), 0.017, 0.012,
                                m["Metal"], 12, False))
    objects.append(ellipsoid("控制台天线灯", (0.82, 0.23, 2.57),
                             (0.032, 0.032, 0.036), m["Accent"], 14, 8))
    objects.append(box("控制台底座", (0, 0.05, 0.075), (2.18, 1.05, 0.15),
                       m["GunDark"], bevel=0.045))
    return apply_and_join("service_console", objects)


def build_wall_ventilation_fan(m):
    objects = []
    center_z = 1.32
    objects.append(box("排风机安装背板", (0, 0.18, center_z), (2.16, 0.18, 2.16),
                       m["GunDark"], bevel=0.080))
    objects.append(box("排风机顶部压梁", (0, 0.06, 2.30), (2.34, 0.32, 0.16),
                       m["Steel"], bevel=0.045))
    objects.append(box("排风机底部托梁", (0, 0.06, 0.34), (2.34, 0.32, 0.16),
                       m["Steel"], bevel=0.045))
    for side in (-1, 1):
        objects.append(box("排风机侧立柱" + str(side), (side * 1.02, 0.06, center_z),
                           (0.18, 0.32, 1.92), m["Steel"], bevel=0.050))
        objects.append(box("排风机角撑" + str(side), (side * 1.12, 0.00, center_z),
                           (0.12, 0.20, 1.72), m["Metal"],
                           rotation=(0, math.radians(side * 4), 0), bevel=0.035))
        objects.append(box("排风机侧警示板" + str(side), (side * 1.14, -0.12, 1.16),
                           (0.050, 0.14, 0.46), m["Hazard"], bevel=0.018))
        objects.append(box("排风机侧状态灯" + str(side), (side * 1.15, -0.12, 1.84),
                           (0.045, 0.10, 0.20), m["Lamp"], bevel=0.014))
        objects.append(box("排风机侧线槽" + str(side), (side * 1.11, 0.10, 0.72),
                           (0.10, 0.30, 0.52), m["Gunmetal"], bevel=0.025))
    objects.append(tube_between("排风机风筒", (0, 0.28, center_z), (0, -0.16, center_z),
                                0.92, 0.92, m["Gunmetal"], 24, False))
    objects.append(ring_torus("排风机外圈", (0, -0.19, center_z), 0.91, 0.095,
                              m["Steel"], (math.radians(90), 0, 0)))
    objects.append(ring_torus("排风机内圈", (0, -0.25, center_z), 0.73, 0.040,
                              m["Metal"], (math.radians(90), 0, 0)))
    objects.append(ring_torus("排风机橙色识别环", (0, -0.265, center_z), 0.84, 0.025,
                              m["Accent"], (math.radians(90), 0, 0)))
    for blade in range(8):
        angle = blade * math.tau / 8.0 + math.radians(16)
        radius = 0.39
        x = math.sin(angle) * radius
        z = center_z + math.cos(angle) * radius
        objects.append(box("排风机叶片" + str(blade), (x, -0.34, z), (0.18, 0.065, 0.64),
                           m["GunDark"], rotation=(0, angle, math.radians(17)),
                           bevel=0.035))
        objects.append(box("排风机叶片根" + str(blade), (x * 0.62, -0.39, center_z + (z - center_z) * 0.62),
                           (0.14, 0.050, 0.30), m["Metal"],
                           rotation=(0, angle, math.radians(17)), bevel=0.024))
    objects.append(tube_between("排风机轮毂", (0, -0.10, center_z), (0, -0.42, center_z),
                                0.20, 0.17, m["Metal"], 18, True))
    objects.append(tube_between("排风机轮毂盖", (0, -0.42, center_z), (0, -0.50, center_z),
                                0.16, 0.11, m["Accent"], 18, True))
    for bar in (-0.58, -0.29, 0.0, 0.29, 0.58):
        objects.append(box("排风机前格栅竖" + str(bar), (bar, -0.48, center_z),
                           (0.045, 0.045, 1.55), m["Metal"], bevel=0.012))
    for bar in (-0.48, -0.16, 0.16, 0.48):
        objects.append(box("排风机前格栅横" + str(bar), (0, -0.50, center_z + bar),
                           (1.68, 0.040, 0.045), m["Metal"], bevel=0.012))
    objects.append(ring_torus("排风机格栅中心圈", (0, -0.53, center_z), 0.30, 0.035,
                              m["Steel"], (math.radians(90), 0, 0)))
    objects.append(box("排风机铭牌座", (0.72, -0.22, 0.55), (0.36, 0.12, 0.24),
                       m["GunDark"], bevel=0.035))
    objects.append(box("排风机铭牌灯", (0.72, -0.30, 0.55), (0.22, 0.045, 0.055),
                       m["Lamp"], bevel=0.012))
    return apply_and_join("wall_ventilation_fan", objects)


def build_gantry_light(m):
    objects = []
    objects.append(box("吊灯轨道座", (0, 0, 0.0), (1.86, 0.54, 0.18),
                       m["GunDark"], bevel=0.050))
    objects.append(box("吊灯轨道滑块", (0, 0, -0.14), (0.82, 0.36, 0.18),
                       m["Steel"], bevel=0.040))
    for side in (-1, 1):
        objects.append(tube_between("吊灯吊杆" + str(side), (side * 0.56, 0, -0.18),
                                    (side * 0.66, 0, -0.68), 0.050, 0.044,
                                    m["Metal"], 14, False))
        objects.append(box("吊灯端盖" + str(side), (side * 0.78, 0, -0.94),
                           (0.18, 0.54, 0.34), m["Steel"], bevel=0.045))
        objects.append(tube_between("吊灯转轴" + str(side), (side * 0.86, 0, -0.94),
                                    (side * 1.00, 0, -0.94), 0.085, 0.085,
                                    m["Accent"], 16, True))
        objects.append(tube_between("吊灯拉索" + str(side), (side * 0.40, 0.20, -0.10),
                                    (side * 0.55, 0.20, -0.80), 0.018, 0.016,
                                    m["GunDark"], 10, False))
    objects.append(loft("吊灯灯罩外壳", [
        (-0.62, ring_rect(0.68, 0.25, 0.075)),
        (-0.76, ring_rect(0.75, 0.29, 0.085)),
        (-0.98, ring_rect(0.68, 0.26, 0.080)),
        (-1.08, ring_rect(0.57, 0.22, 0.070)),
    ], m["GunDark"], "Z"))
    objects.append(box("吊灯透镜", (0, 0, -1.105), (1.12, 0.35, 0.055),
                       m["Lamp"], bevel=0.024))
    objects.append(box("吊灯底部压框", (0, 0, -1.15), (1.30, 0.42, 0.075),
                       m["Steel"], bevel=0.026))
    objects.append(box("吊灯后散热片", (0, 0.20, -0.74), (1.22, 0.12, 0.24),
                       m["Metal"], bevel=0.030))
    for rib in range(7):
        x = -0.54 + rib * 0.18
        objects.append(box("吊灯散热鳍片" + str(rib), (x, 0.28, -0.74),
                           (0.055, 0.11, 0.32), m["Steel"], bevel=0.015))
    for bar in (-0.42, -0.21, 0.0, 0.21, 0.42):
        objects.append(box("吊灯防眩格栅竖" + str(bar), (bar, -0.07, -1.17),
                           (0.035, 0.37, 0.045), m["Metal"], bevel=0.010))
    for bar in (-0.12, 0.12):
        objects.append(box("吊灯防眩格栅横" + str(bar), (0, bar, -1.17),
                           (1.18, 0.035, 0.045), m["Metal"], bevel=0.010))
    objects.append(box("吊灯警示眉板", (0, -0.30, -0.80), (0.84, 0.060, 0.15),
                       m["Hazard"], bevel=0.026))
    objects.append(box("吊灯识别灯条", (0, -0.335, -0.80), (0.52, 0.030, 0.045),
                       m["Accent"], bevel=0.012))
    for pivot in (-0.54, 0.54):
        objects.append(tube_between("吊灯铰接销" + str(pivot), (pivot, -0.20, -0.94),
                                    (pivot, -0.29, -0.94), 0.070, 0.060,
                                    m["Metal"], 14, True))
    return apply_and_join("gantry_light", objects)


def build_cargo_locker(m):
    objects = []
    objects.append(box("储物柜底座", (0, 0.02, 0.14), (2.46, 1.02, 0.28),
                       m["GunDark"], bevel=0.065))
    objects.append(box("储物柜背板", (0, 0.42, 1.18), (2.28, 0.14, 1.96),
                       m["Steel"], bevel=0.040))
    for side in (-1, 1):
        objects.append(box("储物柜侧立板" + str(side), (side * 1.10, -0.02, 1.20),
                           (0.20, 0.90, 2.10), m["Steel"], bevel=0.060))
        objects.append(box("储物柜顶角护板" + str(side), (side * 1.10, -0.40, 2.11),
                           (0.26, 0.20, 0.30), m["Metal"], bevel=0.050))
        objects.append(box("储物柜底脚" + str(side), (side * 0.98, 0.0, 0.06),
                           (0.46, 0.78, 0.12), m["Metal"], bevel=0.030))
        objects.append(tube_between("储物柜侧扶手" + str(side), (side * 1.25, -0.30, 0.72),
                                    (side * 1.25, -0.30, 1.88), 0.045, 0.045,
                                    m["Metal"], 14, True))
    objects.append(box("储物柜顶梁", (0, -0.04, 2.24), (2.42, 0.98, 0.22),
                       m["GunDark"], bevel=0.060))
    objects.append(box("储物柜中层隔板", (0, -0.06, 1.12), (2.16, 0.84, 0.14),
                       m["Gunmetal"], bevel=0.035))
    for side in (-1, 1):
        objects.append(box("储物柜下层门" + str(side), (side * 0.50, -0.50, 0.66),
                           (0.88, 0.10, 0.76), m["Cover"], bevel=0.035))
        objects.append(box("储物柜门把手" + str(side), (side * 0.30, -0.58, 0.68),
                           (0.20, 0.055, 0.055), m["Accent"], bevel=0.014))
        objects.append(box("储物柜门牌" + str(side), (side * 0.66, -0.57, 0.85),
                           (0.22, 0.035, 0.10), m["Lamp"], bevel=0.012))
        for vent in range(3):
            objects.append(box("储物柜下门通风格" + str(side) + "_" + str(vent),
                               (side * 0.52, -0.565, 0.46 + vent * 0.09),
                               (0.52, 0.040, 0.035), m["GunDark"], bevel=0.010))
    objects.append(loft("储物柜上层补给箱", [
        (0.00, ring_rect(0.98, 0.36, 0.085)),
        (0.08, ring_rect(1.02, 0.39, 0.090)),
        (0.64, ring_rect(0.98, 0.36, 0.085)),
        (0.73, ring_rect(0.88, 0.31, 0.075)),
    ], m["Cover"], "Z"))
    # 上层箱体单独抬高到隔板上方，避免与下层柜门重叠。
    crate = objects[-1]
    crate.location.z += 1.24
    objects.append(box("补给箱顶盖", (0, -0.01, 2.10), (1.86, 0.76, 0.14),
                       m["Steel"], bevel=0.050))
    for side in (-1, 1):
        objects.append(box("补给箱锁扣" + str(side), (side * 0.72, -0.42, 1.91),
                           (0.20, 0.10, 0.32), m["Metal"], bevel=0.030))
        objects.append(box("补给箱锁扣灯" + str(side), (side * 0.72, -0.48, 1.98),
                           (0.11, 0.045, 0.055), m["Accent"], bevel=0.012))
        objects.append(box("补给箱绑带" + str(side), (side * 0.52, -0.03, 1.68),
                           (0.11, 0.80, 0.72), m["Hazard"], bevel=0.020))
    objects.append(tube_between("补给箱提手", (-0.30, -0.03, 2.19), (0.30, -0.03, 2.19),
                                0.052, 0.052, m["Metal"], 16, True))
    for side in (-1, 1):
        objects.append(tube_between("储物柜气瓶" + str(side), (side * 1.34, 0.20, 0.42),
                                    (side * 1.34, 0.20, 1.72), 0.17, 0.17,
                                    m["Reactor"], 18, True))
        objects.append(tube_between("储物柜气瓶顶盖" + str(side), (side * 1.34, 0.20, 1.70),
                                    (side * 1.34, 0.20, 1.86), 0.11, 0.08,
                                    m["Metal"], 16, True))
        objects.append(box("储物柜气瓶箍" + str(side), (side * 1.34, 0.20, 1.10),
                           (0.42, 0.42, 0.12), m["GunDark"], bevel=0.030))
    objects.append(box("储物柜顶部状态牌", (0, -0.50, 2.24), (0.84, 0.07, 0.14),
                       m["GunDark"], bevel=0.026))
    objects.append(box("储物柜顶部状态灯", (0, -0.55, 2.24), (0.52, 0.035, 0.055),
                       m["Lamp"], bevel=0.014))
    return apply_and_join("cargo_locker", objects)


def simple_rifle(m, location, yaw_degrees: float):
    objects = []
    objects.append(box("敌用机匣", (0, 0, 0), (0.075, 0.36, 0.120), m["Gunmetal"], bevel=0.025))
    objects.append(tube_between("敌用枪管", (0, -0.20, 0.032), (0, -0.60, 0.032), 0.026, 0.021,
                                m["Metal"], 14))
    objects.append(tube_between("敌用护木", (0, -0.20, 0.026), (0, -0.43, 0.026), 0.046, 0.040,
                                m["GunDark"], 12))
    objects.append(box("敌用枪托", (0, 0.27, 0.005), (0.064, 0.18, 0.105), m["Polymer"],
                       rotation=(-4, 0, 0), bevel=0.024))
    objects.append(box("敌用弹匣", (0, -0.015, -0.145), (0.052, 0.095, 0.190), m["GunDark"],
                       rotation=(-9, 0, 0), bevel=0.022))
    objects.append(box("敌用橙条", (0.042, -0.30, 0.032), (0.010, 0.190, 0.020), m["Accent"], bevel=0.005))
    objects.append(box("敌用瞄具", (0, -0.08, 0.108), (0.050, 0.125, 0.045), m["GunDark"], bevel=0.014))
    transform_objects(objects, location, (0.0, 0.0, math.radians(yaw_degrees)))
    return objects


def build_enemy(m, include_rifle: bool = True):
    objects = []
    # 腰腹和胸廓使用连续放样，肩宽、腰窄、胸厚形成人形轮廓。
    objects.append(loft("腰腹内衬", [
        (0.76, ring_rect(0.19, 0.125, 0.065)),
        (0.88, ring_rect(0.22, 0.140, 0.070)),
        (0.98, ring_rect(0.20, 0.132, 0.065)),
        (1.06, ring_rect(0.185, 0.125, 0.060)),
    ], m["Fabric"], "Z"))
    objects.append(loft("胸甲主体", [
        (0.98, ring_rect(0.190, 0.130, 0.065)),
        (1.12, ring_rect(0.245, 0.158, 0.075)),
        (1.34, ring_rect(0.315, 0.185, 0.090)),
        (1.50, ring_rect(0.300, 0.170, 0.085)),
        (1.62, ring_rect(0.220, 0.132, 0.070)),
        (1.68, ring_rect(0.170, 0.110, 0.055)),
    ], m["Armor"], "Z"))
    for side in (-1, 1):
        objects.append(box("胸侧装甲" + str(side), (side * 0.135, -0.165, 1.34),
                           (0.190, 0.060, 0.270), m["Armor"],
                           rotation=(math.radians(5), 0, math.radians(side * 7)), bevel=0.040))
        objects.append(box("胸侧识别灯" + str(side), (side * 0.145, -0.202, 1.370),
                           (0.090, 0.016, 0.026), m["Mark"],
                           rotation=(0, 0, math.radians(side * 7)), bevel=0.008))
        objects.append(box("腹侧甲片" + str(side), (side * 0.110, -0.138, 1.04),
                           (0.150, 0.052, 0.150), m["Armor"],
                           rotation=(math.radians(8), 0, math.radians(side * 4)), bevel=0.032))
    objects.append(box("胸骨脊", (0, -0.192, 1.34), (0.046, 0.030, 0.305), m["GunDark"], bevel=0.018))
    objects.append(ellipsoid("胸核", (0, -0.215, 1.355), (0.045, 0.022, 0.045), m["Sight"], 16, 10))
    for i in range(3):
        objects.append(box("胸甲下散热格" + str(i), (0, -0.206, 1.055 + i * 0.050),
                           (0.170, 0.020, 0.024), m["GunDark"], bevel=0.006))

    objects.append(loft("腰带", [
        (0.765, ring_rect(0.225, 0.145, 0.060)),
        (0.825, ring_rect(0.238, 0.152, 0.060)),
        (0.870, ring_rect(0.228, 0.146, 0.060)),
    ], m["GunDark"], "Z"))
    for x in (-0.25, 0.25):
        objects.append(box("腰包" + str(x), (x, -0.03, 0.80), (0.095, 0.140, 0.165), m["Polymer"],
                           bevel=0.030))
    objects.append(box("腰扣", (0, -0.160, 0.825), (0.105, 0.040, 0.080), m["Metal"], bevel=0.018))
    objects.append(box("腰扣灯", (0, -0.185, 0.825), (0.040, 0.014, 0.020), m["Mark"], bevel=0.006))

    # 背包和双储能罐打破正面与侧面的平板轮廓。
    objects.append(loft("背包壳", [
        (1.06, ring_rect(0.145, 0.075, 0.045, 0.0, 0.205)),
        (1.18, ring_rect(0.205, 0.105, 0.060, 0.0, 0.225)),
        (1.47, ring_rect(0.190, 0.100, 0.055, 0.0, 0.225)),
        (1.62, ring_rect(0.135, 0.075, 0.045, 0.0, 0.205)),
    ], m["GunDark"], "Z"))
    for side in (-1, 1):
        x = side * 0.135
        objects.append(tube_between("背罐" + str(side), (x, 0.285, 1.10), (x, 0.285, 1.50),
                                    0.055, 0.055, m["Metal"], 16, False))
        objects.append(ellipsoid("背罐顶" + str(side), (x, 0.285, 1.51), (0.059, 0.059, 0.055),
                                 m["Armor"], 16, 10))
        objects.append(ellipsoid("背罐底" + str(side), (x, 0.285, 1.09), (0.059, 0.059, 0.050),
                                 m["Armor"], 16, 10))
        objects.append(tube_between("背罐管" + str(side), (x, 0.265, 1.54),
                                    (side * 0.08, 0.19, 1.62), 0.020, 0.016, m["Accent"], 10))
        objects.append(tube_between("背包天线" + str(side),
                                    (side * 0.17, 0.30, 1.58),
                                    (side * 0.23, 0.34, 2.05),
                                    0.014, 0.010, m["GunDark"], 10, False))
        objects.append(ellipsoid("背包天线灯" + str(side),
                                 (side * 0.23, 0.34, 2.07),
                                 (0.025, 0.025, 0.030), m["Mark"], 12, 8))

    # 肩甲、上臂和前臂用连续胶囊，肘部和肩峰再叠加曲面护甲。
    objects.append(tube_between("颈部", (0, 0.0, 1.61), (0, -0.005, 1.78), 0.105, 0.100,
                                m["Fabric"], 16, False))
    objects.append(loft("护颈甲", [
        (1.60, ring_rect(0.235, 0.165, 0.070)),
        (1.68, ring_rect(0.205, 0.145, 0.060)),
        (1.765, ring_rect(0.155, 0.115, 0.050)),
    ], m["Steel"], "Z"))
    for side in (-1, 1):
        shoulder = (side * 0.36, -0.005, 1.51)
        elbow = (side * 0.50, -0.14 if side < 0 else -0.11, 1.25)
        objects.append(ellipsoid("肩甲" + str(side), shoulder, (0.170, 0.165, 0.145), m["Armor"], 20, 12,
                                 rotation=(0, math.radians(side * 10), 0)))
        objects.append(box("肩峰灯" + str(side), (side * 0.43, -0.025, 1.625),
                           (0.100, 0.070, 0.026), m["Mark"],
                           rotation=(0, math.radians(side * 12), 0), bevel=0.009))
        objects.append(box("肩甲前叠片" + str(side), (side * 0.405, -0.120, 1.490),
                           (0.185, 0.060, 0.170), m["Armor"],
                           rotation=(math.radians(18), 0, math.radians(side * 8)), bevel=0.036))
        objects.append(box("肩甲后叠片" + str(side), (side * 0.400, 0.115, 1.500),
                           (0.175, 0.055, 0.155), m["Armor"],
                           rotation=(math.radians(-14), 0, math.radians(side * 8)), bevel=0.032))
        objects.append(tube_between("上臂" + str(side), shoulder, elbow, 0.095, 0.082,
                                    m["Fabric"], 16))
        objects.append(ellipsoid("肘甲" + str(side), elbow, (0.100, 0.105, 0.095), m["Armor"], 16, 10))
    left_hand = (-0.225, -0.535, 1.245)
    right_hand = (0.185, -0.325, 1.225)
    left_elbow = (-0.50, -0.16, 1.26)
    right_elbow = (0.49, -0.10, 1.24)
    objects.append(tube_between("左前臂", left_elbow, left_hand, 0.082, 0.068, m["Fabric"], 16))
    objects.append(tube_between("右前臂", right_elbow, right_hand, 0.083, 0.070, m["Fabric"], 16))
    objects.append(tube_between("左腕甲", (-0.40, -0.30, 1.255), (-0.31, -0.41, 1.250),
                                0.090, 0.086, m["Armor"], 16, False))
    objects.append(tube_between("右腕甲", (0.39, -0.18, 1.238), (0.30, -0.25, 1.232),
                                0.090, 0.086, m["Armor"], 16, False))
    objects.append(ellipsoid("左前臂甲", (-0.36, -0.35, 1.25), (0.085, 0.085, 0.145), m["Armor"], 16, 10,
                             rotation=(math.radians(42), 0, math.radians(55))))
    objects.append(ellipsoid("右前臂甲", (0.35, -0.22, 1.23), (0.086, 0.086, 0.145), m["Armor"], 16, 10,
                             rotation=(math.radians(52), 0, math.radians(-38))))
    objects.append(ellipsoid("左手套", left_hand, (0.072, 0.078, 0.070), m["GunDark"], 16, 10))
    objects.append(ellipsoid("右手套", right_hand, (0.075, 0.078, 0.072), m["GunDark"], 16, 10))

    # 头盔由圆壳、下颌护面、发光护目镜和侧耳模块组合。
    objects.append(ellipsoid("头盔", (0, -0.005, 1.895), (0.245, 0.235, 0.245), m["Armor"], 24, 14))
    objects.append(ellipsoid("下颌护面", (0, -0.170, 1.815), (0.178, 0.098, 0.135), m["GunDark"], 20, 12))
    objects.append(ellipsoid("护目镜", (0, -0.238, 1.900), (0.165, 0.040, 0.057), m["Mark"], 20, 12))
    objects.append(box("头盔眉脊", (0, -0.198, 1.975), (0.345, 0.090, 0.050), m["Armor"],
                       rotation=(math.radians(-12), 0, 0), bevel=0.024))
    objects.append(box("头盔顶脊", (0, 0.010, 2.110), (0.065, 0.300, 0.045), m["GunDark"], bevel=0.018))
    objects.append(box("呼吸面罩", (0, -0.250, 1.760), (0.135, 0.055, 0.070), m["Metal"], bevel=0.020))
    for side in (-1, 1):
        x = side * 0.235
        objects.append(tube_between("耳部模块" + str(side), (x - side * 0.04, 0.005, 1.89),
                                    (x + side * 0.045, 0.005, 1.89), 0.085, 0.072, m["GunDark"], 14, False))
        objects.append(tube_between("耳部灯环" + str(side), (x + side * 0.030, 0.005, 1.89),
                                    (x + side * 0.043, 0.005, 1.89), 0.062, 0.062, m["Accent"], 14, False))
        objects.append(tube_between("呼吸管" + str(side), (side * 0.105, -0.245, 1.735),
                                    (side * 0.13, -0.155, 1.58), 0.016, 0.018, m["GunDark"], 10))

    # 髋甲与腿部保持左右微差，避免机械镜像的积木感。
    for side in (-1, 1):
        objects.append(ellipsoid("髋甲" + str(side), (side * 0.245, -0.005, 0.755),
                                 (0.090, 0.145, 0.175), m["Armor"], 16, 10,
                                 rotation=(0, math.radians(side * 7), 0)))
        hip = (side * 0.145, 0.0, 0.76)
        knee = (side * 0.175 + (0.018 if side < 0 else 0.0), -0.040, 0.435)
        ankle = (side * 0.175, 0.010, 0.135)
        objects.append(tube_between("大腿" + str(side), hip, knee, 0.112, 0.094, m["Fabric"], 18))
        objects.append(ellipsoid("腿侧甲" + str(side),
                                 (side * 0.250, -0.005, 0.612),
                                 (0.052, 0.090, 0.165), m["Armor"], 16, 10,
                                 rotation=(0, math.radians(side * 7), 0)))
        objects.append(ellipsoid("护膝" + str(side), (knee[0], -0.105, knee[2]),
                                 (0.105, 0.100, 0.112), m["Armor"], 16, 10))
        objects.append(tube_between("小腿" + str(side), knee, ankle, 0.092, 0.078, m["Fabric"], 18))
        objects.append(loft("胫甲" + str(side), [
            (0.135, ring_rect(0.075, 0.050, 0.035, side * 0.175, -0.074)),
            (0.245, ring_rect(0.083, 0.058, 0.038, side * 0.175, -0.088)),
            (0.375, ring_rect(0.078, 0.052, 0.035, side * 0.175, -0.080)),
        ], m["Armor"], "Z"))
        objects.append(box("战靴" + str(side), (side * 0.175, -0.040, 0.075),
                           (0.155, 0.320, 0.135), m["GunDark"], bevel=0.045))
        objects.append(ellipsoid("靴头" + str(side), (side * 0.175, -0.205, 0.080),
                                 (0.088, 0.125, 0.073), m["Armor"], 16, 10))
        objects.append(box("靴底" + str(side), (side * 0.175, -0.040, 0.020),
                           (0.170, 0.340, 0.040), m["Polymer"], bevel=0.018))
        objects.append(box("胫甲识别条" + str(side), (side * 0.175, -0.136, 0.285),
                           (0.085, 0.020, 0.050), m["Accent"], bevel=0.007))
        objects.append(box("靴面扣具" + str(side), (side * 0.175, -0.160, 0.140),
                           (0.125, 0.035, 0.040), m["Metal"], bevel=0.012))

    if include_rifle:
        rifle = simple_rifle(m, (0.025, -0.405, 1.245), -56.0)
        for obj in rifle:
            assign_vertex_group(obj, "Weapon")
        objects.extend(rifle)
    return apply_and_join("enemy_assault", objects)


def rig_mesh(mesh_obj, name: str, melee: bool = False):
    """为角色样板建立可播放骨架，并用顶点区域权重生成四组动作。"""
    armature_data = bpy.data.armatures.new(name + "RigData")
    armature = bpy.data.objects.new(name + "Rig", armature_data)
    bpy.context.collection.objects.link(armature)
    bpy.context.view_layer.objects.active = armature
    armature.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")

    def add_bone(bone_name, head, tail, parent=None):
        bone = armature_data.edit_bones.new(bone_name)
        bone.head = head
        bone.tail = tail
        if parent:
            bone.parent = armature_data.edit_bones[parent]
        return bone

    add_bone("Pelvis", (0, 0, 0.70), (0, 0, 0.96))
    add_bone("Spine", (0, 0, 0.96), (0, 0, 1.64), "Pelvis")
    add_bone("Head", (0, 0, 1.64), (0, 0, 2.15), "Spine")
    add_bone("Arm.L", (-0.36, 0, 1.52), (-0.52, -0.12, 1.15), "Spine")
    add_bone("Arm.R", (0.36, 0, 1.52), (0.52, -0.12, 1.15), "Spine")
    # 长枪独立挂在胸肩之间，不跟单骨骼手臂一起大幅摆动，开火只做短促后坐。
    add_bone("Weapon", (0.05, -0.30, 1.25), (0.05, -0.95, 1.25), "Spine")
    add_bone("Leg.L", (-0.16, 0, 0.74), (-0.18, 0, 0.12), "Pelvis")
    add_bone("Leg.R", (0.16, 0, 0.74), (0.18, 0, 0.12), "Pelvis")
    bpy.ops.object.mode_set(mode="OBJECT")

    groups = {}
    for bone_name in ("Pelvis", "Spine", "Head", "Arm.L", "Arm.R", "Weapon", "Leg.L", "Leg.R"):
        groups[bone_name] = mesh_obj.vertex_groups.get(bone_name) or mesh_obj.vertex_groups.new(name=bone_name)
    for vertex in mesh_obj.data.vertices:
        if any(group.weight > 0.0001 for group in vertex.groups):
            continue
        x, y, z = vertex.co
        if z > 1.68:
            group = "Head"
        elif z < 0.84:
            group = "Leg.L" if x < 0.0 else "Leg.R"
        elif z < 1.00:
            group = "Pelvis"
        elif abs(x) > 0.34 and z > 1.02:
            group = "Arm.L" if x < 0.0 else "Arm.R"
        else:
            group = "Spine"
        groups[group].add([vertex.index], 1.0, "REPLACE")

    modifier = mesh_obj.modifiers.new("角色骨架", "ARMATURE")
    modifier.object = armature
    mesh_obj.parent = armature

    armature.animation_data_create()
    for pose_bone in armature.pose.bones:
        pose_bone.rotation_mode = "XYZ"

    def build_action(action_name, frames):
        action = bpy.data.actions.new(action_name)
        armature.animation_data.action = action
        for frame, rotations in frames:
            for pose_bone in armature.pose.bones:
                pose_bone.rotation_euler = (0.0, 0.0, 0.0)
            for bone_name, rotation in rotations.items():
                armature.pose.bones[bone_name].rotation_euler = Euler(rotation, "XYZ")
            for pose_bone in armature.pose.bones:
                pose_bone.keyframe_insert(data_path="rotation_euler", frame=frame, group=pose_bone.name)
        action.use_frame_range = True
        action.frame_start = 1
        action.frame_end = frames[-1][0]
        action.use_fake_user = True
        return action

    build_action("Idle", [
        (1, {"Spine": (0.012, 0.0, 0.016), "Head": (-0.010, 0.0, -0.012),
             "Arm.L": (0.025, 0.0, 0.018), "Arm.R": (-0.018, 0.0, -0.012),
             "Weapon": (0.008, 0.0, 0.0)}),
        (24, {"Spine": (-0.010, 0.0, -0.014), "Head": (0.016, 0.0, 0.012),
              "Arm.L": (-0.018, 0.0, -0.012), "Arm.R": (0.016, 0.0, 0.008),
              "Weapon": (0.018, 0.0, 0.008)}),
        (48, {"Spine": (0.012, 0.0, 0.016), "Head": (-0.010, 0.0, -0.012),
              "Arm.L": (0.025, 0.0, 0.018), "Arm.R": (-0.018, 0.0, -0.012),
              "Weapon": (0.008, 0.0, 0.0)}),
    ])
    if melee:
        build_action("Run", [
            (1, {"Leg.L": (0.52, 0.0, 0.0), "Leg.R": (-0.52, 0.0, 0.0),
                 "Spine": (0.14, 0.0, 0.065), "Head": (-0.07, 0.0, -0.04),
                 "Arm.L": (-0.14, 0.0, 0.06), "Arm.R": (0.16, 0.0, -0.05)}),
            (7, {"Leg.L": (0.0, 0.0, 0.0), "Leg.R": (0.0, 0.0, 0.0),
                 "Spine": (0.17, 0.0, 0.0), "Head": (-0.09, 0.0, 0.0),
                 "Arm.L": (-0.05, 0.0, 0.02), "Arm.R": (0.05, 0.0, -0.02)}),
            (13, {"Leg.L": (-0.52, 0.0, 0.0), "Leg.R": (0.52, 0.0, 0.0),
                  "Spine": (0.14, 0.0, -0.065), "Head": (-0.07, 0.0, 0.04),
                  "Arm.L": (0.16, 0.0, -0.05), "Arm.R": (-0.14, 0.0, 0.06)}),
            (19, {"Leg.L": (0.0, 0.0, 0.0), "Leg.R": (0.0, 0.0, 0.0),
                  "Spine": (0.17, 0.0, 0.0), "Head": (-0.09, 0.0, 0.0),
                  "Arm.L": (0.05, 0.0, -0.02), "Arm.R": (-0.05, 0.0, 0.02)}),
            (25, {"Leg.L": (0.52, 0.0, 0.0), "Leg.R": (-0.52, 0.0, 0.0),
                  "Spine": (0.14, 0.0, 0.065), "Head": (-0.07, 0.0, -0.04),
                  "Arm.L": (-0.14, 0.0, 0.06), "Arm.R": (0.16, 0.0, -0.05)}),
        ])
    else:
        build_action("Run", [
            (1, {"Leg.L": (0.50, 0.0, 0.0), "Leg.R": (-0.50, 0.0, 0.0),
                 "Spine": (0.13, 0.0, 0.060), "Head": (-0.07, 0.0, -0.04),
                 "Arm.L": (-0.055, 0.0, 0.035), "Arm.R": (-0.025, 0.0, -0.018),
                 "Weapon": (0.020, 0.0, 0.012)}),
            (7, {"Leg.L": (0.0, 0.0, 0.0), "Leg.R": (0.0, 0.0, 0.0),
                 "Spine": (0.17, 0.0, 0.0), "Head": (-0.09, 0.0, 0.0),
                 "Arm.L": (-0.015, 0.0, 0.010), "Arm.R": (-0.010, 0.0, -0.006),
                 "Weapon": (0.034, 0.0, 0.0)}),
            (13, {"Leg.L": (-0.50, 0.0, 0.0), "Leg.R": (0.50, 0.0, 0.0),
                  "Spine": (0.13, 0.0, -0.060), "Head": (-0.07, 0.0, 0.04),
                  "Arm.L": (0.010, 0.0, -0.008), "Arm.R": (0.020, 0.0, 0.014),
                  "Weapon": (0.018, 0.0, -0.010)}),
            (19, {"Leg.L": (0.0, 0.0, 0.0), "Leg.R": (0.0, 0.0, 0.0),
                  "Spine": (0.17, 0.0, 0.0), "Head": (-0.09, 0.0, 0.0),
                  "Arm.L": (-0.015, 0.0, 0.010), "Arm.R": (-0.010, 0.0, -0.006),
                  "Weapon": (0.034, 0.0, 0.0)}),
            (25, {"Leg.L": (0.50, 0.0, 0.0), "Leg.R": (-0.50, 0.0, 0.0),
                  "Spine": (0.13, 0.0, 0.060), "Head": (-0.07, 0.0, -0.04),
                  "Arm.L": (-0.055, 0.0, 0.035), "Arm.R": (-0.025, 0.0, -0.018),
                  "Weapon": (0.020, 0.0, 0.012)}),
        ])
    if melee:
        build_action("Fire", [
            (1, {"Arm.L": (-0.95, 0.0, 0.20), "Arm.R": (-1.15, 0.0, -0.18), "Spine": (-0.10, 0.0, -0.12)}),
            (4, {"Arm.L": (-0.45, 0.0, 0.45), "Arm.R": (0.55, 0.0, -0.55), "Spine": (0.18, 0.0, 0.26)}),
            (8, {"Arm.L": (-0.35, 0.0, 0.18), "Arm.R": (-0.45, 0.0, -0.12), "Spine": (0.06, 0.0, 0.05)}),
        ])
    else:
        build_action("Fire", [
            (1, {"Arm.L": (-0.035, 0.0, 0.025), "Arm.R": (-0.045, 0.0, -0.030),
                 "Spine": (-0.035, 0.0, 0.015), "Head": (0.025, 0.0, -0.010),
                 "Weapon": (-0.095, 0.012, 0.012)}),
            (4, {"Arm.L": (-0.020, 0.0, 0.018), "Arm.R": (-0.030, 0.0, -0.020),
                 "Spine": (-0.012, 0.0, 0.008), "Head": (0.010, 0.0, -0.005),
                 "Weapon": (-0.045, 0.006, 0.006)}),
            (8, {"Arm.L": (0.0, 0.0, 0.0), "Arm.R": (0.0, 0.0, 0.0),
                 "Spine": (0.0, 0.0, 0.0), "Head": (0.0, 0.0, 0.0), "Weapon": (0.0, 0.0, 0.0)}),
        ])
    build_action("Hit", [
        (1, {"Spine": (0.0, 0.0, 0.0), "Head": (0.0, 0.0, 0.0)}),
        (5, {"Spine": (0.18, 0.08, 0.025), "Head": (0.15, 0.0, -0.025),
             "Arm.L": (0.10, 0.0, 0.08), "Arm.R": (0.08, 0.0, -0.07),
             "Weapon": (-0.035, 0.015, 0.0)}),
        (16, {"Spine": (0.0, 0.0, 0.0), "Head": (0.0, 0.0, 0.0)}),
    ])
    armature.animation_data.action = None
    armature["animation_clips"] = "Idle,Run,Fire,Hit"
    return armature


def build_enemy_animated(m):
    return rig_mesh(build_enemy(m), "enemy_assault")


def build_enemy_lod1(m):
    source = build_enemy(m)
    low_poly = decimate_copy(source, 0.16, "enemy_assault_lod1")
    return rig_mesh(low_poly, "enemy_assault_lod1")


def build_enemy_melee(m):
    return rig_mesh(build_enemy(m, include_rifle=False), "enemy_melee", melee=True)


def build_enemy_melee_lod1(m):
    source = build_enemy(m, include_rifle=False)
    low_poly = decimate_copy(source, 0.16, "enemy_melee_lod1")
    return rig_mesh(low_poly, "enemy_melee_lod1", melee=True)


def build_enemy_melee_flame_mesh(m):
    """炽刃突袭兵：右手长刃、右肩刃冠和背部双排热管组成偏斜的攻击轮廓。"""
    objects = [build_enemy(m, include_rifle=False)]
    right_weapon = [
        box_between("炽刃握柄", (0.17, -0.19, 1.19), (0.20, -0.44, 1.23),
                    0.078, 0.078, m["GunDark"], bevel=0.018),
        box_between("炽刃护手", (0.055, -0.43, 1.28), (0.34, -0.38, 1.18),
                    0.072, 0.080, m["Metal"], bevel=0.016),
        blade_between("炽刃刀身", (0.20, -0.42, 1.23), (0.29, -1.55, 1.69),
                      0.155, 0.058, m["Mark"]),
        blade_between("炽刃刀脊", (0.20, -0.36, 1.25), (0.28, -1.42, 1.65),
                      0.058, 0.075, m["GunDark"]),
        box_between("炽刃右肩尖冠", (0.46, 0.01, 1.58), (0.69, 0.04, 2.01),
                    0.145, 0.120, m["Armor"], bevel=0.032),
        box_between("炽刃右肩尖冠灯", (0.535, -0.055, 1.70), (0.67, -0.030, 1.96),
                    0.038, 0.026, m["Mark"], bevel=0.009),
    ]
    for obj in right_weapon:
        assign_vertex_group(obj, "Arm.R")
    objects.extend(right_weapon)
    for side in (-1, 1):
        objects.append(box_between("炽刃背排热管" + str(side),
                                   (side * 0.12, 0.31, 1.42), (side * 0.17, 0.42, 1.88),
                                   0.115, 0.115, m["GunDark"], bevel=0.025))
        objects.append(box("炽刃热管口" + str(side), (side * 0.17, 0.42, 1.90),
                           (0.14, 0.14, 0.055), m["Mark"], bevel=0.018))
    objects.append(ellipsoid("炽刃背部炉核", (0.0, 0.375, 1.38), (0.135, 0.075, 0.135),
                             m["Mark"], 16, 10))
    objects.append(box("炽刃胸脊灯", (0.0, -0.224, 1.39), (0.075, 0.040, 0.42),
                       m["Mark"], bevel=0.018))
    crown = loft("炽刃斜角冠", [
        (2.04, ring_rect(0.185, 0.125, 0.050, 0.0, -0.020)),
        (2.22, ring_rect(0.095, 0.070, 0.030, 0.045, -0.010)),
        (2.42, ring_rect(0.030, 0.026, 0.012, 0.110, 0.000)),
    ], m["Gunmetal"], "Z")
    assign_vertex_group(crown, "Head")
    objects.append(crown)
    return apply_and_join("enemy_melee_flame", objects)


def build_enemy_melee_frost_mesh(m):
    """霜甲重卫：右侧长柄破冰锤、左侧塔盾和加厚肩甲强调缓慢重击。"""
    objects = [build_enemy(m, include_rifle=False)]
    right_weapon = [
        box_between("霜锤长柄", (0.20, -0.15, 1.05), (0.12, -0.94, 2.01),
                    0.092, 0.092, m["GunDark"], bevel=0.022),
        box("霜锤主头", (0.12, -0.95, 1.96), (0.94, 0.42, 0.40), m["Armor"], bevel=0.075),
        box("霜锤左击面", (-0.37, -0.95, 1.96), (0.085, 0.34, 0.31), m["Mark"], bevel=0.022),
        box("霜锤右击面", (0.61, -0.95, 1.96), (0.085, 0.34, 0.31), m["Mark"], bevel=0.022),
        box("霜锤顶盖", (0.12, -0.95, 2.19), (0.66, 0.34, 0.105), m["Gunmetal"], bevel=0.026),
        box("霜锤正面冰芯", (0.12, -1.185, 1.96), (0.58, 0.055, 0.13), m["Mark"], bevel=0.020),
        box("霜锤底缘", (0.12, -0.95, 1.735), (0.56, 0.30, 0.075), m["GunDark"], bevel=0.020),
    ]
    for obj in right_weapon:
        assign_vertex_group(obj, "Arm.R")
    objects.extend(right_weapon)
    left_weapon = [
        box("霜卫盾背板", (-0.46, -0.59, 1.37), (0.97, 0.10, 1.18), m["GunDark"],
            rotation=(0.0, math.radians(-3), math.radians(-4)), bevel=0.070),
        box("霜卫塔盾", (-0.46, -0.665, 1.37), (0.86, 0.15, 1.05), m["Armor"],
            rotation=(0.0, math.radians(-3), math.radians(-4)), bevel=0.065),
        box("霜卫盾脊", (-0.46, -0.752, 1.37), (0.105, 0.035, 0.80), m["Mark"],
            rotation=(0.0, math.radians(-3), math.radians(-4)), bevel=0.016),
        box("霜卫盾横梁", (-0.46, -0.756, 1.39), (0.59, 0.035, 0.085), m["Mark"],
            rotation=(0.0, math.radians(-3), math.radians(-4)), bevel=0.016),
        box("霜卫盾上齿", (-0.46, -0.62, 1.965), (0.30, 0.13, 0.17), m["Gunmetal"],
            rotation=(0.0, 0.0, math.radians(-4)), bevel=0.035),
        box("霜卫盾下齿", (-0.46, -0.62, 0.805), (0.30, 0.13, 0.17), m["Gunmetal"],
            rotation=(0.0, 0.0, math.radians(-4)), bevel=0.035),
    ]
    for obj in left_weapon:
        assign_vertex_group(obj, "Arm.L")
    objects.extend(left_weapon)
    for side in (-1, 1):
        armor = ellipsoid("霜卫厚肩甲" + str(side), (side * 0.49, -0.01, 1.57),
                          (0.235, 0.225, 0.185), m["Armor"], 18, 11,
                          rotation=(0.0, math.radians(side * 10), 0.0))
        assign_vertex_group(armor, "Arm.L" if side < 0 else "Arm.R")
        objects.append(armor)
    objects.append(tube_between("霜卫背部冷媒罐", (0.0, 0.36, 1.10), (0.0, 0.36, 1.72),
                                0.115, 0.115, m["Gunmetal"], 12, False))
    for z in (1.22, 1.58):
        objects.append(ring_torus("霜卫冷媒罐束环" + str(z), (0.0, 0.36, z), 0.118, 0.022,
                                  m["Mark"], rotation=(0.0, 0.0, 0.0)))
    brow = box("霜卫重眉甲", (0.0, -0.258, 2.005), (0.41, 0.085, 0.11), m["Armor"],
               rotation=(math.radians(-8), 0.0, 0.0), bevel=0.030)
    assign_vertex_group(brow, "Head")
    objects.append(brow)
    return apply_and_join("enemy_melee_frost", objects)


def build_enemy_melee_shock_mesh(m):
    """雷影双刃：左右薄刃、外翻肩鳍和双叉头冠形成轻快而尖锐的轮廓。"""
    objects = [build_enemy(m, include_rifle=False)]
    for side, hand_x, tip_x, tip_y, tip_z in (
            (1, 0.20, 0.26, -1.42, 1.57),
            (-1, -0.25, -0.34, -1.60, 1.65)):
        suffix = "右" if side > 0 else "左"
        bone = "Arm.R" if side > 0 else "Arm.L"
        hand_y = -0.32 if side > 0 else -0.54
        hand_z = 1.225 if side > 0 else 1.245
        weapon = [
            box_between("雷刃" + suffix + "握柄", (hand_x - side * 0.015, hand_y + 0.15, hand_z - 0.04),
                        (hand_x, hand_y - 0.10, hand_z + 0.02), 0.068, 0.068, m["GunDark"], bevel=0.016),
            box_between("雷刃" + suffix + "护手", (hand_x - 0.14, hand_y - 0.08, hand_z + 0.05),
                        (hand_x + 0.14, hand_y - 0.05, hand_z - 0.05), 0.060, 0.070, m["Metal"],
                        bevel=0.015),
            blade_between("雷刃" + suffix + "刀身", (hand_x, hand_y - 0.08, hand_z + 0.015),
                          (tip_x, tip_y, tip_z), 0.120, 0.046, m["Mark"]),
            blade_between("雷刃" + suffix + "刀脊", (hand_x, hand_y - 0.03, hand_z + 0.025),
                          (tip_x, tip_y + 0.12, tip_z - 0.035), 0.050, 0.060, m["GunDark"]),
        ]
        for obj in weapon:
            assign_vertex_group(obj, bone)
        objects.extend(weapon)
        fin = box_between("雷影肩鳍" + suffix, (side * 0.46, 0.02, 1.53),
                          (side * 0.73, 0.08, 1.93), 0.125, 0.085, m["Gunmetal"], bevel=0.026)
        assign_vertex_group(fin, bone)
        objects.append(fin)
    objects.append(box("雷影背部电容", (0.0, 0.355, 1.39), (0.34, 0.16, 0.48),
                       m["GunDark"], bevel=0.050))
    for z in (1.26, 1.52):
        objects.append(box("雷影电容束带" + str(z), (0.0, 0.447, z), (0.37, 0.035, 0.060),
                           m["Mark"], bevel=0.014))
    objects.append(box("雷影胸芯上刃", (0.0, -0.228, 1.48), (0.085, 0.040, 0.20),
                       m["Mark"], bevel=0.018))
    objects.append(box("雷影胸芯下刃", (0.0, -0.228, 1.24), (0.085, 0.040, 0.20),
                       m["Mark"], bevel=0.018))
    for side in (-1, 1):
        crown = blade_between("雷影分叉头冠" + str(side), (side * 0.165, -0.01, 2.02),
                              (side * 0.285, 0.015, 2.46), 0.135, 0.085, m["Gunmetal"])
        assign_vertex_group(crown, "Head")
        objects.append(crown)
        lamp = box_between("雷影头冠灯" + str(side), (side * 0.18, -0.095, 2.09),
                           (side * 0.265, -0.070, 2.38), 0.036, 0.028, m["Mark"], bevel=0.008)
        assign_vertex_group(lamp, "Head")
        objects.append(lamp)
    return apply_and_join("enemy_melee_shock", objects)


def build_enemy_melee_flame(m):
    return rig_mesh(build_enemy_melee_flame_mesh(m), "enemy_melee_flame", melee=True)


def build_enemy_melee_flame_lod1(m):
    source = build_enemy_melee_flame_mesh(m)
    low_poly = decimate_copy(source, 0.25, "enemy_melee_flame_lod1")
    return rig_mesh(low_poly, "enemy_melee_flame_lod1", melee=True)


def build_enemy_melee_frost(m):
    return rig_mesh(build_enemy_melee_frost_mesh(m), "enemy_melee_frost", melee=True)


def build_enemy_melee_frost_lod1(m):
    source = build_enemy_melee_frost_mesh(m)
    low_poly = decimate_copy(source, 0.25, "enemy_melee_frost_lod1")
    return rig_mesh(low_poly, "enemy_melee_frost_lod1", melee=True)


def build_enemy_melee_shock(m):
    return rig_mesh(build_enemy_melee_shock_mesh(m), "enemy_melee_shock", melee=True)


def build_enemy_melee_shock_lod1(m):
    source = build_enemy_melee_shock_mesh(m)
    low_poly = decimate_copy(source, 0.25, "enemy_melee_shock_lod1")
    return rig_mesh(low_poly, "enemy_melee_shock_lod1", melee=True)


def build_enemy_rifleman_mesh(m):
    """步枪兵：长枪管、高倍瞄镜、测距仪和单侧高肩甲突出远程标记。"""
    objects = [build_enemy(m, include_rifle=False)]
    rifle = [
        box_between("步枪兵枪托", (0.18, 0.08, 1.24), (0.18, -0.27, 1.28),
                    0.088, 0.145, m["Polymer"], bevel=0.024),
        box_between("步枪兵机匣", (0.18, -0.24, 1.29), (0.18, -0.73, 1.31),
                    0.090, 0.145, m["Gunmetal"], bevel=0.022),
        tube_between("步枪兵护木", (0.18, -0.69, 1.31), (0.18, -1.16, 1.32),
                     0.047, 0.040, m["GunDark"], 10, False),
        tube_between("步枪兵长枪管", (0.18, -1.10, 1.33), (0.18, -1.64, 1.34),
                     0.027, 0.022, m["Metal"], 8, False),
        ring_torus("步枪兵枪口箍", (0.18, -1.59, 1.34), 0.055, 0.018, m["Mark"],
                   rotation=(math.radians(90), 0.0, 0.0)),
        box_between("步枪兵瞄镜", (0.18, -0.40, 1.43), (0.18, -0.84, 1.45),
                    0.078, 0.080, m["GunDark"], bevel=0.020),
        ellipsoid("步枪兵前镜片", (0.18, -0.875, 1.45), (0.052, 0.028, 0.052),
                  m["Sight"], 14, 8),
        box("步枪兵弹匣", (0.18, -0.42, 1.12), (0.065, 0.145, 0.235), m["GunDark"],
            rotation=(math.radians(-9), 0.0, 0.0), bevel=0.020),
        tube_between("步枪兵左支架", (0.18, -1.06, 1.24), (0.055, -1.28, 0.98),
                     0.020, 0.016, m["Metal"], 8, False),
        tube_between("步枪兵右支架", (0.18, -1.06, 1.24), (0.305, -1.28, 0.98),
                     0.020, 0.016, m["Metal"], 8, False),
    ]
    for obj in rifle:
        assign_vertex_group(obj, "Weapon")
    objects.extend(rifle)
    left_shoulder = ellipsoid("步枪兵高肩甲", (-0.48, -0.01, 1.59), (0.225, 0.205, 0.185),
                              m["Armor"], 18, 11)
    assign_vertex_group(left_shoulder, "Arm.L")
    objects.append(left_shoulder)
    objects.append(box("步枪兵背部测距仪", (0.0, 0.365, 1.51), (0.30, 0.15, 0.31),
                       m["GunDark"], bevel=0.050))
    objects.append(box("步枪兵测距灯", (0.0, 0.452, 1.55), (0.19, 0.035, 0.075),
                       m["Sight"], bevel=0.016))
    for z in (1.40, 1.63):
        objects.append(box("步枪兵测距仪束带" + str(z), (0.0, 0.45, z), (0.34, 0.035, 0.050),
                           m["Mark"], bevel=0.012))
    range_finder = box("步枪兵头盔测距窗", (-0.17, -0.268, 1.97), (0.135, 0.045, 0.075),
                       m["Sight"], rotation=(math.radians(-8), 0.0, 0.0), bevel=0.018)
    assign_vertex_group(range_finder, "Head")
    objects.append(range_finder)
    return apply_and_join("enemy_rifleman", objects)


def build_enemy_rifleman(m):
    return rig_mesh(build_enemy_rifleman_mesh(m), "enemy_rifleman")


def build_enemy_rifleman_lod1(m):
    source = build_enemy_rifleman_mesh(m)
    low_poly = decimate_copy(source, 0.25, "enemy_rifleman_lod1")
    return rig_mesh(low_poly, "enemy_rifleman_lod1")


def build_enemy_heavy_mesh(m):
    """重装兵：加宽肩甲、背部双罐、胸盾和重机枪形成正面压迫轮廓。"""
    objects = [build_enemy(m, include_rifle=False)]
    objects.append(box("重装兵胸盾", (0.0, -0.225, 1.34), (0.66, 0.15, 0.58),
                       m["Armor"], bevel=0.085))
    objects.append(box("重装兵胸盾脊", (0.0, -0.318, 1.34), (0.10, 0.055, 0.44),
                       m["GunDark"], bevel=0.024))
    objects.append(box("重装兵胸灯", (0.0, -0.352, 1.44), (0.30, 0.035, 0.075),
                       m["Mark"], bevel=0.016))
    for side in (-1, 1):
        shoulder = ellipsoid("重装兵厚肩甲" + str(side), (side * 0.50, 0.0, 1.59),
                             (0.285, 0.255, 0.220), m["Armor"], 18, 11,
                             rotation=(0.0, math.radians(side * 10), 0.0))
        assign_vertex_group(shoulder, "Arm.L" if side < 0 else "Arm.R")
        objects.append(shoulder)
        outer = box("重装兵肩外甲" + str(side), (side * 0.66, 0.01, 1.55),
                    (0.20, 0.52, 0.38), m["Armor"],
                    rotation=(math.radians(-4), math.radians(side * 8), math.radians(side * 11)),
                    bevel=0.060)
        assign_vertex_group(outer, "Arm.L" if side < 0 else "Arm.R")
        objects.append(outer)
        objects.append(tube_between("重装兵背罐" + str(side),
                                    (side * 0.18, 0.385, 1.03), (side * 0.18, 0.385, 1.74),
                                    0.115, 0.115, m["Gunmetal"], 12, False))
        for z in (1.18, 1.58):
            objects.append(ring_torus("重装兵背罐束环" + str(side) + str(z),
                                      (side * 0.18, 0.385, z), 0.122, 0.026, m["Mark"]))
    left_guard = box_between("重装兵左臂盾板", (-0.50, -0.08, 1.26),
                             (-0.225, -0.535, 1.245), 0.235, 0.165, m["Armor"], bevel=0.050)
    assign_vertex_group(left_guard, "Arm.L")
    objects.append(left_guard)
    weapon = [
        box_between("重装兵机枪机匣", (0.24, -0.14, 1.20), (0.24, -0.69, 1.23),
                    0.225, 0.245, m["Gunmetal"], bevel=0.055),
        tube_between("重装兵机枪护筒", (0.24, -0.62, 1.23), (0.24, -1.22, 1.25),
                     0.135, 0.105, m["GunDark"], 12, False),
        ellipsoid("重装兵机炮弹鼓", (0.24, -0.25, 1.04), (0.185, 0.185, 0.225),
                  m["Armor"], 16, 10),
    ]
    for index, (dx, dz) in enumerate(((-0.075, 0.055), (0.075, 0.055), (0.0, -0.075))):
        weapon.append(tube_between("重装兵炮管" + str(index),
                                   (0.24 + dx, -1.08, 1.24 + dz), (0.24 + dx, -1.56, 1.24 + dz),
                                   0.040, 0.035, m["Metal"], 8, False))
    weapon.append(ring_torus("重装兵枪口箍", (0.24, -1.25, 1.24), 0.142, 0.036, m["Mark"],
                             rotation=(math.radians(90), 0.0, 0.0)))
    for obj in weapon:
        assign_vertex_group(obj, "Weapon")
    objects.extend(weapon)
    brow = box("重装兵重眉甲", (0.0, -0.258, 2.005), (0.43, 0.090, 0.12),
               m["Armor"], rotation=(math.radians(-8), 0.0, 0.0), bevel=0.032)
    assign_vertex_group(brow, "Head")
    objects.append(brow)
    return apply_and_join("enemy_heavy", objects)


def build_enemy_heavy(m):
    return rig_mesh(build_enemy_heavy_mesh(m), "enemy_heavy")


def build_enemy_heavy_lod1(m):
    source = build_enemy_heavy_mesh(m)
    low_poly = decimate_copy(source, 0.25, "enemy_heavy_lod1")
    return rig_mesh(low_poly, "enemy_heavy_lod1")


def build_boss_standard_mesh(m):
    """标准首领：对称双机炮、背部双环和双叉高冠，用于无尽与首领连战。"""
    objects = [build_enemy(m, include_rifle=False)]
    objects.append(box("标准首领胸盾", (0.0, -0.215, 1.35), (0.82, 0.18, 0.68),
                       m["Armor"], bevel=0.090))
    objects.append(box("标准首领胸盾脊", (0.0, -0.320, 1.35), (0.12, 0.060, 0.52),
                       m["Gunmetal"], bevel=0.028))
    objects.append(ellipsoid("标准首领胸芯", (0.0, -0.365, 1.39), (0.155, 0.060, 0.155),
                             m["Mark"], 18, 11))
    objects.append(ring_torus("标准首领胸环", (0.0, -0.395, 1.39), 0.245, 0.052,
                              m["Metal"], rotation=(math.radians(90), 0.0, 0.0)))
    for side in (-1, 1):
        shoulder = ellipsoid("标准首领肩甲" + str(side), (side * 0.53, 0.01, 1.61),
                             (0.265, 0.245, 0.225), m["Armor"], 18, 11,
                             rotation=(0.0, math.radians(side * 10), 0.0))
        assign_vertex_group(shoulder, "Arm.L" if side < 0 else "Arm.R")
        objects.append(shoulder)
        fin = box_between("标准首领肩冠" + str(side), (side * 0.54, 0.02, 1.70),
                          (side * 0.69, 0.04, 2.12), 0.145, 0.115, m["Gunmetal"], bevel=0.032)
        assign_vertex_group(fin, "Arm.L" if side < 0 else "Arm.R")
        objects.append(fin)
        arm_weapon = [
            tube_between("标准首领臂炮" + str(side),
                         (side * 0.51, -0.25, 1.18), (side * 0.51, -1.08, 1.18),
                         0.155, 0.110, m["Gunmetal"], 12, False),
            tube_between("标准首领臂炮芯" + str(side),
                         (side * 0.51, -0.88, 1.18), (side * 0.51, -1.18, 1.18),
                         0.065, 0.055, m["Mark"], 10, False),
            ring_torus("标准首领臂炮口" + str(side), (side * 0.51, -1.08, 1.18),
                       0.145, 0.036, m["Armor"], rotation=(math.radians(90), 0.0, 0.0)),
        ]
        for obj in arm_weapon:
            assign_vertex_group(obj, "Weapon")
        objects.extend(arm_weapon)
        skirt = box("标准首领裙甲" + str(side), (side * 0.255, 0.02, 0.72),
                    (0.20, 0.34, 0.46), m["Armor"],
                    rotation=(0.0, math.radians(side * 8), 0.0), bevel=0.050)
        assign_vertex_group(skirt, "Pelvis")
        objects.append(skirt)
    objects.append(ring_torus("标准首领背环", (0.0, 0.50, 1.50), 0.38, 0.055,
                              m["Gunmetal"], rotation=(math.radians(90), 0.0, 0.0)))
    objects.append(ring_torus("标准首领背环光芯", (0.0, 0.535, 1.50), 0.235, 0.035,
                              m["Mark"], rotation=(math.radians(90), 0.0, 0.0)))
    crown = loft("标准首领高冠", [
        (1.98, ring_rect(0.265, 0.180, 0.075, 0.0, 0.005)),
        (2.15, ring_rect(0.175, 0.120, 0.055, 0.0, 0.005)),
        (2.38, ring_rect(0.080, 0.060, 0.028, 0.0, 0.005)),
        (2.57, ring_rect(0.025, 0.022, 0.010, 0.0, 0.005)),
    ], m["Gunmetal"], "Z")
    assign_vertex_group(crown, "Head")
    objects.append(crown)
    crown_light = box("标准首领冠灯", (0.0, -0.170, 2.30), (0.060, 0.040, 0.42),
                      m["Mark"], bevel=0.015)
    assign_vertex_group(crown_light, "Head")
    objects.append(crown_light)
    return apply_and_join("boss_standard", objects)


def build_boss_standard(m):
    return rig_mesh(build_boss_standard_mesh(m), "boss_standard")


def build_boss_standard_lod1(m):
    source = build_boss_standard_mesh(m)
    low_poly = decimate_copy(source, 0.27, "boss_standard_lod1")
    return rig_mesh(low_poly, "boss_standard_lod1")


def build_boss_breacher_mesh(m):
    """破城者：左侧破门塔盾和右侧转管机炮构成非对称正面轮廓。"""
    objects = [build_enemy(m, include_rifle=False)]
    objects.append(box("破城者胸甲堡垒", (0.0, -0.205, 1.36), (0.78, 0.17, 0.66),
                       m["Armor"], bevel=0.085))
    objects.append(box("破城者胸甲下缘", (0.0, -0.300, 1.075), (0.59, 0.085, 0.125),
                       m["Gunmetal"], bevel=0.030))
    objects.append(box("破城者胸芯上横", (0.0, -0.305, 1.47), (0.34, 0.040, 0.075),
                       m["Mark"], bevel=0.018))
    objects.append(box("破城者胸芯竖梁", (0.0, -0.308, 1.36), (0.075, 0.040, 0.30),
                       m["Mark"], bevel=0.018))
    objects.append(ellipsoid("破城者胸芯", (0.0, -0.335, 1.36), (0.105, 0.040, 0.105),
                             m["Mark"], 16, 10))
    for side in (-1, 1):
        objects.append(box("破城者胸甲肋" + str(side), (side * 0.275, -0.300, 1.34),
                           (0.14, 0.065, 0.50), m["Gunmetal"],
                           rotation=(0.0, math.radians(side * 5), math.radians(side * 7)), bevel=0.035))
        objects.append(box("破城者肩塔" + str(side), (side * 0.57, 0.085, 1.79),
                           (0.31, 0.52, 0.50), m["Armor"],
                           rotation=(math.radians(-5), math.radians(side * 7), math.radians(side * 8)),
                           bevel=0.070))
        objects.append(box("破城者肩塔灯" + str(side), (side * 0.605, -0.200, 1.80),
                           (0.15, 0.045, 0.085), m["Mark"], bevel=0.020))
    shield = [
        box("破城者盾背板", (-0.51, -0.49, 1.27), (0.94, 0.12, 1.52), m["GunDark"],
            rotation=(math.radians(-2), math.radians(3), math.radians(-3)), bevel=0.090),
        box("破城者破门塔盾", (-0.51, -0.575, 1.27), (0.83, 0.16, 1.37), m["Armor"],
            rotation=(math.radians(-2), math.radians(3), math.radians(-3)), bevel=0.080),
        box("破城者盾面竖脊", (-0.51, -0.675, 1.27), (0.125, 0.040, 1.00), m["Gunmetal"],
            rotation=(math.radians(-2), math.radians(3), math.radians(-3)), bevel=0.024),
        box("破城者盾面上梁", (-0.51, -0.680, 1.58), (0.57, 0.040, 0.090), m["Mark"],
            rotation=(math.radians(-2), math.radians(3), math.radians(-3)), bevel=0.018),
        box("破城者盾面下梁", (-0.51, -0.665, 0.94), (0.57, 0.040, 0.090), m["Mark"],
            rotation=(math.radians(-2), math.radians(3), math.radians(-3)), bevel=0.018),
        box_between("破城者盾顶撞角", (-0.84, -0.57, 1.96), (-0.28, -0.59, 2.03),
                    0.14, 0.15, m["Gunmetal"], bevel=0.032),
        box_between("破城者盾底撞角", (-0.82, -0.55, 0.57), (-0.31, -0.57, 0.49),
                    0.14, 0.15, m["Gunmetal"], bevel=0.032),
    ]
    for obj in shield:
        assign_vertex_group(obj, "Arm.L")
    objects.extend(shield)
    cannon = [
        ellipsoid("破城者机炮机匣", (0.53, -0.20, 1.21), (0.245, 0.31, 0.25),
                  m["Armor"], 18, 11),
        ellipsoid("破城者机炮弹鼓", (0.53, -0.03, 1.18), (0.23, 0.21, 0.25),
                  m["GunDark"], 16, 10),
        tube_between("破城者机炮主筒", (0.53, -0.25, 1.21), (0.53, -0.67, 1.21),
                     0.175, 0.155, m["Gunmetal"], 12, False),
    ]
    for index, (dx, dz) in enumerate(((-0.095, 0.075), (0.095, 0.075), (-0.095, -0.075),
                                      (0.095, -0.075), (0.0, 0.0))):
        cannon.append(tube_between("破城者炮管" + str(index),
                                   (0.53 + dx, -0.59, 1.21 + dz), (0.53 + dx, -1.39, 1.21 + dz),
                                   0.050, 0.045, m["Metal"], 8, False))
    cannon.append(ring_torus("破城者机炮口箍", (0.53, -1.34, 1.21), 0.155, 0.040,
                             m["Mark"], rotation=(math.radians(90), 0.0, 0.0)))
    for obj in cannon:
        assign_vertex_group(obj, "Weapon")
    objects.extend(cannon)
    objects.append(ellipsoid("破城者背部熔炉", (0.0, 0.385, 1.45), (0.32, 0.15, 0.34),
                             m["GunDark"], 18, 11))
    objects.append(ring_torus("破城者背部炉环", (0.0, 0.505, 1.45), 0.235, 0.055,
                              m["Mark"], rotation=(math.radians(90), 0.0, 0.0)))
    crown = loft("破城者高冠", [
        (1.96, ring_rect(0.285, 0.195, 0.080, 0.0, 0.010)),
        (2.14, ring_rect(0.190, 0.130, 0.060, 0.0, 0.010)),
        (2.38, ring_rect(0.080, 0.060, 0.030, 0.0, 0.010)),
        (2.57, ring_rect(0.025, 0.022, 0.010, 0.0, 0.010)),
    ], m["Gunmetal"], "Z")
    assign_vertex_group(crown, "Head")
    objects.append(crown)
    crown_light = box("破城者冠脊灯", (0.0, -0.155, 2.30), (0.060, 0.040, 0.42),
                      m["Mark"], bevel=0.015)
    assign_vertex_group(crown_light, "Head")
    objects.append(crown_light)
    return apply_and_join("boss_breacher", objects)


def build_boss_breacher(m):
    return rig_mesh(build_boss_breacher_mesh(m), "boss_breacher")


def build_boss_breacher_lod1(m):
    source = build_boss_breacher_mesh(m)
    low_poly = decimate_copy(source, 0.27, "boss_breacher_lod1")
    return rig_mesh(low_poly, "boss_breacher_lod1")


def build_boss_molten_overlord_mesh(m):
    """熔核主宰：胸口炉环、双肩高烟囱和双臂喷口突出核心过载状态。"""
    objects = [build_enemy(m, include_rifle=False)]
    objects.append(box("熔核主宰炉膛外框", (0.0, -0.205, 1.37), (0.74, 0.18, 0.70),
                       m["GunDark"], bevel=0.095))
    objects.append(ellipsoid("熔核主宰炉心", (0.0, -0.325, 1.38), (0.235, 0.075, 0.235),
                             m["Mark"], 18, 11))
    objects.append(ring_torus("熔核主宰炉膛箍", (0.0, -0.370, 1.38), 0.285, 0.055,
                              m["Metal"], rotation=(math.radians(90), 0.0, 0.0)))
    for side in (-1, 1):
        objects.append(box("熔核主宰胸肋" + str(side), (side * 0.29, -0.300, 1.36),
                           (0.14, 0.065, 0.54), m["Armor"],
                           rotation=(0.0, math.radians(side * 8), math.radians(side * 5)), bevel=0.040))
        chimney = tube_between("熔核主宰肩烟囱" + str(side),
                               (side * 0.53, 0.06, 1.60), (side * 0.58, 0.15, 2.43),
                               0.145, 0.105, m["GunDark"], 12, False)
        assign_vertex_group(chimney, "Spine")
        objects.append(chimney)
        chimney_ring = ring_torus("熔核主宰烟囱口" + str(side), (side * 0.58, 0.15, 2.45),
                                  0.132, 0.040, m["Mark"])
        assign_vertex_group(chimney_ring, "Spine")
        objects.append(chimney_ring)
        vent = box("熔核主宰肩导流罩" + str(side), (side * 0.54, 0.01, 1.77),
                   (0.28, 0.48, 0.24), m["Armor"],
                   rotation=(math.radians(-8), math.radians(side * 10), math.radians(side * 6)),
                   bevel=0.060)
        assign_vertex_group(vent, "Spine")
        objects.append(vent)
        arm_gun = [
            tube_between("熔核主宰臂喷筒" + str(side),
                         (side * 0.50, -0.23, 1.19), (side * 0.50, -1.00, 1.19),
                         0.145, 0.105, m["Gunmetal"], 12, False),
            tube_between("熔核主宰喷口芯" + str(side),
                         (side * 0.50, -0.82, 1.19), (side * 0.50, -1.06, 1.19),
                         0.070, 0.060, m["Mark"], 10, False),
            ring_torus("熔核主宰喷口箍" + str(side), (side * 0.50, -1.00, 1.19),
                       0.135, 0.035, m["Armor"], rotation=(math.radians(90), 0.0, 0.0)),
        ]
        bone = "Arm.L" if side < 0 else "Arm.R"
        for obj in arm_gun:
            assign_vertex_group(obj, bone)
        objects.extend(arm_gun)
    for side in (-1, 1):
        objects.append(tube_between("熔核主宰背回流管" + str(side),
                                    (side * 0.20, 0.34, 1.10), (side * 0.25, 0.43, 1.80),
                                    0.052, 0.045, m["GunDark"], 10, False))
    crown = [
        blade_between("熔核主宰中央炉冠", (0.0, 0.0, 2.02), (0.0, 0.02, 2.68),
                      0.18, 0.12, m["Gunmetal"]),
        blade_between("熔核主宰左冠", (-0.18, 0.0, 2.00), (-0.39, 0.02, 2.43),
                      0.13, 0.10, m["Armor"]),
        blade_between("熔核主宰右冠", (0.18, 0.0, 2.00), (0.39, 0.02, 2.43),
                      0.13, 0.10, m["Armor"]),
        box("熔核主宰冠灯", (0.0, -0.125, 2.33), (0.070, 0.045, 0.48),
            m["Mark"], bevel=0.016),
    ]
    for obj in crown:
        assign_vertex_group(obj, "Head")
    objects.extend(crown)
    return apply_and_join("boss_molten_overlord", objects)


def build_boss_molten_overlord(m):
    return rig_mesh(build_boss_molten_overlord_mesh(m), "boss_molten_overlord")


def build_boss_molten_overlord_lod1(m):
    source = build_boss_molten_overlord_mesh(m)
    low_poly = decimate_copy(source, 0.27, "boss_molten_overlord_lod1")
    return rig_mesh(low_poly, "boss_molten_overlord_lod1")


def build_boss_storm_marshal_mesh(m):
    objects = [build_enemy(m, include_rifle=False)]
    # 专属冠脊、背部光环和双肩轨道炮让最终首领与普通首领有明显轮廓差异。
    objects.append(ring_torus("天穹背部光环", (0.0, 0.40, 1.48), 0.48, 0.055, m["Metal"],
                              rotation=(math.radians(90), 0, 0)))
    objects.append(ring_torus("天穹光环内芯", (0.0, 0.42, 1.48), 0.30, 0.025, m["Sight"],
                              rotation=(math.radians(90), 0, 0)))
    for side in (-1, 1):
        objects.append(box("天穹肩炮机匣" + str(side), (side * 0.53, 0.02, 1.67),
                           (0.28, 0.48, 0.27), m["Gunmetal"],
                           rotation=(math.radians(-8), 0, math.radians(side * 5)), bevel=0.055))
        objects.append(tube_between("天穹肩炮外轨" + str(side),
                                    (side * 0.53, -0.18, 1.70), (side * 0.53, -0.96, 1.70),
                                    0.085, 0.070, m["GunDark"], 16, False))
        objects.append(tube_between("天穹肩炮能量轨" + str(side),
                                    (side * 0.53, -0.26, 1.76), (side * 0.53, -0.91, 1.76),
                                    0.022, 0.018, m["Sight"], 12, False))
        objects.append(tube_between("天穹肩炮口" + str(side),
                                    (side * 0.53, -0.92, 1.70), (side * 0.53, -1.03, 1.70),
                                    0.105, 0.095, m["Metal"], 16, False))
        objects.append(box("天穹肩甲翼" + str(side), (side * 0.50, 0.08, 1.90),
                           (0.17, 0.38, 0.42), m["Armor"],
                           rotation=(math.radians(-14), 0, math.radians(side * 18)), bevel=0.060))
        objects.append(box("天穹肩甲灯" + str(side), (side * 0.58, -0.02, 1.98),
                           (0.045, 0.22, 0.045), m["Mark"],
                           rotation=(0, 0, math.radians(side * 18)), bevel=0.012))
        objects.append(box("天穹裙甲" + str(side), (side * 0.25, -0.02, 0.67),
                           (0.19, 0.34, 0.52), m["Armor"],
                           rotation=(0, math.radians(side * 8), 0), bevel=0.045))
        objects.append(box("天穹小腿推进器" + str(side), (side * 0.22, 0.09, 0.28),
                           (0.17, 0.22, 0.38), m["GunDark"], bevel=0.040))
        objects.append(box("天穹推进器灯" + str(side), (side * 0.22, 0.205, 0.25),
                           (0.07, 0.025, 0.18), m["Accent"], bevel=0.010))
    objects.append(loft("天穹高冠", [
        (1.96, ring_rect(0.25, 0.17, 0.08)),
        (2.10, ring_rect(0.16, 0.11, 0.06)),
        (2.27, ring_rect(0.055, 0.05, 0.025)),
    ], m["Metal"], "Z"))
    objects.append(box("天穹额冠核心", (0.0, -0.25, 2.04), (0.24, 0.05, 0.17),
                       m["Sight"], rotation=(math.radians(-12), 0, 0), bevel=0.035))
    objects.append(ellipsoid("天穹胸核", (0.0, -0.225, 1.40), (0.095, 0.045, 0.095),
                             m["Mark"], 20, 12))
    objects.append(box("天穹胸甲上翼", (0.0, -0.20, 1.55), (0.58, 0.055, 0.12),
                       m["Armor"], bevel=0.035))
    objects.append(box("天穹胸甲下翼", (0.0, -0.20, 1.19), (0.44, 0.050, 0.10),
                       m["Armor"], bevel=0.030))
    return apply_and_join("boss_storm_marshal", objects)


def build_boss_storm_marshal(m):
    return rig_mesh(build_boss_storm_marshal_mesh(m), "boss_storm_marshal")


def build_boss_storm_marshal_lod1(m):
    source = build_boss_storm_marshal_mesh(m)
    low_poly = decimate_copy(source, 0.28, "boss_storm_marshal_lod1")
    return rig_mesh(low_poly, "boss_storm_marshal_lod1")


def build_boss_eclipse_warden_mesh(m):
    """星蚀典狱长：用高冠、双星蚀环和不对称肩刃建立独立剪影。"""
    objects = [build_enemy(m, include_rifle=False)]

    # 背后双层蚀环比第 15 关的背部光环更高、更宽，并在四个方向伸出星刃。
    objects.append(ring_torus("星蚀外环", (0.0, 0.46, 1.66), 0.72, 0.060, m["Metal"],
                              rotation=(math.radians(90), 0, 0)))
    objects.append(ring_torus("星蚀内环", (0.0, 0.51, 1.66), 0.46, 0.032, m["Mark"],
                              rotation=(math.radians(90), 0, 0)))
    objects.append(box("星蚀上刃", (0.0, 0.46, 2.45), (0.15, 0.10, 0.42),
                       m["Gunmetal"], bevel=0.030))
    objects.append(box("星蚀下刃", (0.0, 0.46, 0.88), (0.18, 0.10, 0.34),
                       m["Gunmetal"], bevel=0.030))
    objects.append(box("星蚀左刃", (-0.83, 0.46, 1.66), (0.42, 0.10, 0.14),
                       m["Gunmetal"], bevel=0.030))
    objects.append(box("星蚀右刃", (0.83, 0.46, 1.66), (0.42, 0.10, 0.14),
                       m["Gunmetal"], bevel=0.030))
    objects.append(box("星蚀上刃芯", (0.0, 0.395, 2.43), (0.050, 0.035, 0.27),
                       m["Mark"], bevel=0.010))
    objects.append(box("星蚀左刃芯", (-0.82, 0.395, 1.66), (0.27, 0.035, 0.050),
                       m["Mark"], bevel=0.010))
    objects.append(box("星蚀右刃芯", (0.82, 0.395, 1.66), (0.27, 0.035, 0.050),
                       m["Mark"], bevel=0.010))

    # 高冠从额头一直延伸到头顶上方，左右副角形成明显的不对称尖塔轮廓。
    objects.append(loft("星蚀高冠", [
        (1.93, ring_rect(0.275, 0.190, 0.085)),
        (2.10, ring_rect(0.190, 0.125, 0.060)),
        (2.31, ring_rect(0.110, 0.080, 0.040)),
        (2.61, ring_rect(0.040, 0.032, 0.016)),
    ], m["Metal"], "Z"))
    objects.append(box("星蚀额冠核心", (0.0, -0.248, 2.08), (0.22, 0.060, 0.20),
                       m["Mark"], rotation=(math.radians(-8), 0, 0), bevel=0.030))
    objects.append(box("星蚀冠脊灯", (0.0, -0.155, 2.43), (0.050, 0.035, 0.24),
                       m["Mark"], bevel=0.010))

    for side in (-1, 1):
        # 外翻的副角和肩刃让正面和斜侧面都能一眼区分。
        objects.append(box("星蚀副冠" + str(side), (side * 0.32, -0.02, 2.22),
                           (0.11, 0.15, 0.64), m["Armor"],
                           rotation=(0, math.radians(side * 29), 0), bevel=0.028))
        objects.append(box("星蚀副冠灯" + str(side), (side * 0.36, -0.125, 2.24),
                           (0.040, 0.045, 0.34), m["Mark"],
                           rotation=(0, math.radians(side * 29), 0), bevel=0.010))
        objects.append(box("星蚀肩甲巨刺" + str(side), (side * 0.68, 0.02, 2.05),
                           (0.22, 0.44, 0.64), m["Armor"],
                           rotation=(0, math.radians(side * 28), 0), bevel=0.050))
        objects.append(box("星蚀肩甲高刃" + str(side), (side * 0.84, 0.02, 2.30),
                           (0.10, 0.22, 0.62), m["Gunmetal"],
                           rotation=(0, math.radians(side * 37), 0), bevel=0.025))
        objects.append(box("星蚀肩刃芯" + str(side), (side * 0.79, -0.145, 2.13),
                           (0.040, 0.060, 0.40), m["Mark"],
                           rotation=(0, math.radians(side * 33), 0), bevel=0.010))
        objects.append(box("星蚀肩甲叠翼" + str(side), (side * 0.58, -0.02, 1.78),
                           (0.28, 0.52, 0.20), m["Armor"],
                           rotation=(0, math.radians(side * 12), 0), bevel=0.050))
        objects.append(box("星蚀肩甲前灯" + str(side), (side * 0.61, -0.285, 1.80),
                           (0.18, 0.035, 0.055), m["Mark"], bevel=0.012))
        objects.append(box("星蚀胫骨星刃" + str(side), (side * 0.30, 0.02, 0.35),
                           (0.12, 0.24, 0.56), m["Gunmetal"],
                           rotation=(0, math.radians(side * 12), 0), bevel=0.035))
        objects.append(box("星蚀裙甲长片" + str(side), (side * 0.26, 0.09, 0.67),
                           (0.17, 0.26, 0.58), m["Armor"],
                           rotation=(0, math.radians(side * 10), 0), bevel=0.040))

    # 胸核与四向棱刺构成星蚀标记，避免只靠整体换色区分首领。
    objects.append(ellipsoid("星蚀胸核", (0.0, -0.232, 1.38), (0.115, 0.050, 0.115),
                             m["Mark"], 20, 12))
    objects.append(box("星蚀胸核上刺", (0.0, -0.218, 1.55), (0.070, 0.040, 0.14),
                       m["Mark"], bevel=0.015))
    objects.append(box("星蚀胸核下刺", (0.0, -0.218, 1.21), (0.070, 0.040, 0.14),
                       m["Mark"], bevel=0.015))
    objects.append(box("星蚀胸核左刺", (-0.13, -0.218, 1.38), (0.13, 0.040, 0.060),
                       m["Mark"], bevel=0.015))
    objects.append(box("星蚀胸核右刺", (0.13, -0.218, 1.38), (0.13, 0.040, 0.060),
                       m["Mark"], bevel=0.015))

    return apply_and_join("boss_eclipse_warden", objects)


def build_boss_eclipse_warden(m):
    return rig_mesh(build_boss_eclipse_warden_mesh(m), "boss_eclipse_warden")


def build_boss_eclipse_warden_lod1(m):
    source = build_boss_eclipse_warden_mesh(m)
    low_poly = decimate_copy(source, 0.28, "boss_eclipse_warden_lod1")
    return rig_mesh(low_poly, "boss_eclipse_warden_lod1")


def build_eclipse_halo_outer(m):
    """星蚀外环：八枚金属节块、四向星刃与一条发光内缘，替代运行时 24 个方块。"""
    objects = [
        ring_torus("星蚀外环骨架", (0.0, 0.0, 0.0), 1.62, 0.070, m["Gunmetal"]),
        ring_torus("星蚀外环光芯", (0.0, 0.0, 0.082), 1.62, 0.026, m["Mark"]),
    ]
    for index in range(8):
        angle = index * math.tau / 8.0
        x = math.cos(angle) * 1.62
        y = math.sin(angle) * 1.62
        objects.append(box("星蚀外环节块" + str(index), (x, y, 0.0), (0.36, 0.20, 0.15),
                           m["Armor"], rotation=(0.0, 0.0, angle + math.pi * 0.5), bevel=0.040))
        objects.append(box("星蚀外环节灯" + str(index), (x, y, 0.090), (0.19, 0.065, 0.032),
                           m["Mark"], rotation=(0.0, 0.0, angle + math.pi * 0.5), bevel=0.010))
    for index in range(4):
        angle = index * math.pi * 0.5
        radius = 1.92
        x = math.cos(angle) * radius
        y = math.sin(angle) * radius
        objects.append(box("星蚀外环星刃" + str(index), (x, y, 0.0), (0.58, 0.16, 0.12),
                           m["Gunmetal"], rotation=(0.0, 0.0, angle), bevel=0.032))
        objects.append(box("星蚀外环星刃芯" + str(index), (x, y, 0.078), (0.39, 0.055, 0.034),
                           m["Mark"], rotation=(0.0, 0.0, angle), bevel=0.010))
    return apply_and_join("eclipse_halo_outer", objects)


def build_eclipse_halo_inner(m):
    """星蚀内环：细光轨配四枚重锁块，与宽外环错开后仍能读出双环层次。"""
    objects = [
        ring_torus("星蚀内环光轨", (0.0, 0.0, 0.0), 1.27, 0.052, m["Mark"]),
    ]
    for index in range(4):
        angle = index * math.pi * 0.5 + math.pi * 0.25
        x = math.cos(angle) * 1.27
        y = math.sin(angle) * 1.27
        objects.append(box("星蚀内环锁块" + str(index), (x, y, 0.0), (0.30, 0.15, 0.13),
                           m["Armor"], rotation=(0.0, 0.0, angle + math.pi * 0.5), bevel=0.034))
        objects.append(box("星蚀内环锁灯" + str(index), (x, y, 0.078), (0.14, 0.050, 0.030),
                           m["Mark"], rotation=(0.0, 0.0, angle + math.pi * 0.5), bevel=0.009))
    return apply_and_join("eclipse_halo_inner", objects)


def build_melee_recognition_ring(m):
    """近战兵种脚下识别环：暗色底座、细光带、八枚刻度与四枚压块。"""
    radius = 0.68
    points = [(math.cos(index * math.tau / 24.0) * radius,
               math.sin(index * math.tau / 24.0) * radius) for index in range(24)]
    objects = [
        ground_ribbon("近战识别环底座", points, 0.14, 0.026, m["Armor"], z=0.012, closed=True),
        ground_ribbon("近战识别环光带", points, 0.046, 0.028, m["Mark"], z=0.024, closed=True),
    ]
    for index in range(8):
        angle = index * math.tau / 8.0
        x = math.cos(angle) * radius
        y = math.sin(angle) * radius
        objects.append(box("近战识别环刻度" + str(index), (x, y, 0.055), (0.16, 0.045, 0.026),
                           m["Mark"], rotation=(0.0, 0.0, angle + math.pi * 0.5), bevel=0.0))
    for index in range(4):
        angle = index * math.pi * 0.5 + math.pi * 0.25
        x = math.cos(angle) * radius
        y = math.sin(angle) * radius
        objects.append(box("近战识别环压块" + str(index), (x, y, 0.035), (0.22, 0.11, 0.050),
                           m["Armor"], rotation=(0.0, 0.0, angle + math.pi * 0.5), bevel=0.0))
    return apply_and_join("melee_recognition_ring", objects)


def _sector_arc_points(radius: float, half_angle_degrees: float, segments: int):
    half_angle = math.radians(half_angle_degrees)
    return [(math.sin(-half_angle + half_angle * 2.0 * index / segments) * radius,
             -math.cos(-half_angle + half_angle * 2.0 * index / segments) * radius)
            for index in range(segments + 1)]


def build_melee_warning(name: str, radius: float, half_angle_degrees: float, m, arc_width: float = 0.20,
                        inner_scale: float = 0.60, rail_width: float = 0.13, chevron_count: int = 1):
    """元素近战扇形预警：外弧、内弧、分段侧边和朝前箭头保持低面数分件。"""
    half_angle = math.radians(half_angle_degrees)
    outer_arc = _sector_arc_points(radius, half_angle_degrees, 28)
    objects = [
        ground_ribbon(name + "外弧底座", outer_arc, arc_width, 0.024, m["Armor"], z=0.012),
        ground_ribbon(name + "外弧光带", outer_arc, arc_width * 0.38, 0.028, m["Mark"], z=0.026),
    ]
    inner_arc = _sector_arc_points(radius * inner_scale, half_angle_degrees * 0.58, 16)
    objects.extend([
        ground_ribbon(name + "内弧底座", inner_arc, arc_width * 0.55, 0.020, m["Armor"], z=0.012),
        ground_ribbon(name + "内弧光带", inner_arc, arc_width * 0.21, 0.026, m["Mark"], z=0.024),
    ])
    for side in (-1, 1):
        angle = side * half_angle
        direction = (math.sin(angle), -math.cos(angle))
        for index, (near, far) in enumerate(((0.22, 0.36), (0.40, 0.54), (0.58, 0.72), (0.76, 0.90))):
            start = (direction[0] * radius * near, direction[1] * radius * near)
            end = (direction[0] * radius * far, direction[1] * radius * far)
            suffix = ("左" if side < 0 else "右") + str(index)
            objects.append(ground_ribbon(name + "侧边底座" + suffix, [start, end], rail_width, 0.024,
                                         m["Armor"], z=0.012))
            objects.append(ground_ribbon(name + "侧边光带" + suffix, [start, end], rail_width * 0.40, 0.028,
                                         m["Mark"], z=0.026))
    for index in range(chevron_count):
        setback = radius * 0.14 * index
        chevron = [(-radius * 0.20, -radius * 0.36 + setback), (0.0, -radius * 0.56 + setback),
                   (radius * 0.20, -radius * 0.36 + setback)]
        objects.extend([
            ground_ribbon(name + "箭头底座" + str(index), chevron, arc_width * 0.70, 0.024,
                          m["Armor"], z=0.012),
            ground_ribbon(name + "箭头光带" + str(index), chevron, arc_width * 0.275, 0.028,
                          m["Mark"], z=0.026),
        ])
    for index, factor in enumerate((-0.5, 0.0, 0.5)):
        angle = half_angle * factor
        start = (math.sin(angle) * radius * 0.82, -math.cos(angle) * radius * 0.82)
        end = (math.sin(angle) * radius * 0.95, -math.cos(angle) * radius * 0.95)
        objects.append(ground_ribbon(name + "距离刻度" + str(index), [start, end], 0.070, 0.028,
                                     m["Mark"], z=0.030))
    return apply_and_join(name, objects)


def build_melee_warning_flame(m):
    return build_melee_warning("melee_warning_flame", 2.90, 62.0, m)


def build_melee_warning_frost(m):
    return build_melee_warning("melee_warning_frost", 3.40, 85.0, m, arc_width=0.24, inner_scale=0.66,
                               rail_width=0.16, chevron_count=1)


def build_melee_warning_shock(m):
    return build_melee_warning("melee_warning_shock", 2.75, 70.0, m, arc_width=0.16, inner_scale=0.50,
                               rail_width=0.10, chevron_count=2)


def build_cover(m):
    objects = []
    objects.append(loft("掩体主壳", [
        (0.00, ring_rect(1.68, 0.66, 0.18)),
        (0.10, ring_rect(1.70, 0.68, 0.20)),
        (0.48, ring_rect(1.64, 0.63, 0.20)),
        (0.74, ring_rect(1.52, 0.55, 0.18)),
        (0.90, ring_rect(1.35, 0.46, 0.16)),
        (0.99, ring_rect(1.16, 0.36, 0.14)),
        (1.03, ring_rect(0.98, 0.29, 0.12)),
    ], m["Cover"], "Z"))
    # 前后斜插装甲板顶部内收，形成明显斜面。
    for front in (-1, 1):
        y = front * 0.525
        for side in (-1, 1):
            objects.append(box("斜面装甲" + str(front) + str(side),
                               (side * 0.68, y, 0.535), (1.28, 0.100, 0.620), m["Armor"],
                               rotation=(math.radians(-front * 15), 0, 0), bevel=0.055, smooth_angle=42))
            objects.append(box("装甲切角条" + str(front) + str(side),
                               (side * 1.22, front * 0.445, 0.775), (0.380, 0.090, 0.090), m["Steel"],
                               rotation=(math.radians(-front * 15), 0, 0), bevel=0.030))
        objects.append(box("正面观察槽" + str(front), (0, front * 0.615, 0.650),
                           (0.700, 0.050, 0.130), m["GunDark"],
                           rotation=(math.radians(-front * 15), 0, 0), bevel=0.038))
        objects.append(box("警示带" + str(front), (0, front * 0.490, 0.255),
                           (2.36, 0.035, 0.115), m["Hazard"],
                           rotation=(math.radians(-front * 7), 0, 0), bevel=0.018))
    for side in (-1, 1):
        objects.append(ellipsoid("侧护耳" + str(side), (side * 1.56, 0, 0.575),
                                 (0.225, 0.510, 0.480), m["Cover"], 20, 12))
        objects.append(box("侧护耳装甲" + str(side), (side * 1.68, 0, 0.580),
                           (0.120, 0.720, 0.560), m["Armor"], bevel=0.055))
        objects.append(box("识别灯" + str(side), (side * 1.19, -0.605, 0.800),
                           (0.210, 0.035, 0.070), m["Lamp"], bevel=0.020))
        objects.append(box("后识别灯" + str(side), (side * 1.19, 0.605, 0.800),
                           (0.210, 0.035, 0.070), m["Accent"], bevel=0.020))
        objects.append(box("底脚" + str(side), (side * 1.28, 0, 0.055),
                           (0.460, 1.22, 0.110), m["GunDark"], bevel=0.035))
    objects.append(tube_between("顶部护梁", (-1.25, 0.0, 1.045), (1.25, 0.0, 1.045),
                                0.110, 0.110, m["Steel"], 18))
    for side in (-1, 1):
        objects.append(tube_between("护梁端箍" + str(side), (side * 1.27, 0.0, 1.045),
                                    (side * 1.19, 0.0, 1.045), 0.125, 0.125, m["Accent"], 18, False))
    for x in (-0.95, -0.32, 0.32, 0.95):
        for front in (-1, 1):
            objects.append(tube_between("斜面板铆钉" + str(x) + str(front),
                                        (x, front * 0.605, 0.50), (x, front * 0.635, 0.50),
                                        0.045, 0.039, m["Metal"], 12, False))
    objects.append(box("中央铭牌", (0, -0.646, 0.515), (0.500, 0.028, 0.150), m["Steel"], bevel=0.024))
    objects.append(box("铭牌橙线", (0, -0.666, 0.515), (0.330, 0.014, 0.032), m["Accent"], bevel=0.006))
    return apply_and_join("cover_barricade", objects)


def build_door_frame(m):
    objects = []
    for side in (-1, 1):
        x = side * 2.58
        objects.append(loft("门柱" + str(side), [
            (0.00, ring_rect(0.36, 0.32, 0.11, x, 0.0)),
            (0.24, ring_rect(0.34, 0.30, 0.11, x, 0.0)),
            (0.48, ring_rect(0.25, 0.24, 0.08, x, 0.0)),
            (1.50, ring_rect(0.225, 0.225, 0.075, x, 0.0)),
            (2.66, ring_rect(0.250, 0.245, 0.085, x, 0.0)),
            (3.12, ring_rect(0.33, 0.31, 0.11, x, 0.0)),
        ], m["Steel"], "Z"))
        objects.append(box("门柱底靴" + str(side), (x, 0, 0.16), (0.82, 0.74, 0.32), m["GunDark"], bevel=0.075))
        objects.append(box("内侧警示板" + str(side), (x - side * 0.27, 0, 0.70),
                           (0.045, 0.36, 0.48), m["Hazard"], bevel=0.020))
        objects.append(box("内侧下警示板" + str(side), (x - side * 0.27, 0, 1.35),
                           (0.045, 0.36, 0.22), m["Hazard"], bevel=0.018))
        objects.append(box("门柱灯带" + str(side), (x - side * 0.285, 0, 2.07),
                           (0.045, 0.085, 1.02), m["Lamp"], bevel=0.018))
        objects.append(tube_between("外侧管线" + str(side), (x + side * 0.31, 0.05, 0.55),
                                    (x + side * 0.31, 0.05, 2.92), 0.058, 0.052,
                                    m["Metal"], 14, False))
        for z in (0.82, 1.62, 2.42):
            objects.append(tube_between("管箍" + str(side) + str(z), (x + side * 0.31, 0.05, z - 0.035),
                                        (x + side * 0.31, 0.05, z + 0.035), 0.078, 0.078,
                                        m["GunDark"], 14, False))
        objects.append(box("外接线盒" + str(side), (x + side * 0.32, -0.03, 1.82),
                           (0.16, 0.28, 0.34), m["GunDark"], bevel=0.045))
        objects.append(box("外接盒灯" + str(side), (x + side * 0.41, -0.03, 1.83),
                           (0.020, 0.080, 0.075), m["Accent"], bevel=0.010))
        # 顶部转角斜撑，给门框形成工业机库的轮廓。
        objects.append(box("上角斜撑" + str(side), (side * 2.14, 0.0, 2.91),
                           (0.190, 0.42, 0.86), m["Steel"],
                           rotation=(0, math.radians(side * 43), 0), bevel=0.050))

    beam_rings = []
    for x in (-2.95, -2.78, -2.30, -1.40, -0.45, 0.0, 0.45, 1.40, 2.30, 2.78, 2.95):
        flare = 1.0 + max(0.0, (abs(x) - 2.25) / 0.70) * 0.18
        beam_rings.append((x, ring_rect(0.245 * flare, 0.225 * flare, 0.090, 0.0, 3.13)))
    objects.append(loft("顶梁", beam_rings, m["Steel"], "X"))
    objects.append(box("顶梁警示正", (0, -0.255, 3.13), (3.30, 0.045, 0.210), m["Hazard"], bevel=0.025))
    objects.append(box("顶梁警示背", (0, 0.255, 3.13), (3.30, 0.045, 0.210), m["Hazard"], bevel=0.025))
    objects.append(box("顶梁灯正", (0, -0.265, 3.00), (3.60, 0.045, 0.060), m["Lamp"], bevel=0.018))
    objects.append(box("顶梁灯背", (0, 0.265, 3.00), (3.60, 0.045, 0.060), m["Lamp"], bevel=0.018))
    objects.append(box("中央识别牌", (0, -0.285, 3.25), (1.10, 0.050, 0.240), m["GunDark"], bevel=0.040))
    objects.append(box("中央识别灯", (0, -0.318, 3.25), (0.620, 0.020, 0.055), m["Accent"], bevel=0.012))
    for x in (-2.35, -1.30, -0.55, 0.55, 1.30, 2.35):
        for front in (-1, 1):
            objects.append(tube_between("顶梁铆钉" + str(x) + str(front),
                                        (x, front * 0.26, 3.34), (x, front * 0.30, 3.34),
                                        0.050, 0.043, m["Metal"], 12, False))
    return apply_and_join("door_frame", objects)


def export_model(obj, name: str, rigged: bool = False):
    OUTPUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    if rigged:
        for child in obj.children_recursive:
            child.select_set(True)
    bpy.context.view_layer.objects.active = obj
    path = OUTPUT / (name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        object_types={"MESH", "ARMATURE"} if rigged else {"MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=rigged,
        bake_anim=rigged,
        bake_anim_use_all_actions=rigged,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_bones=rigged,
        bake_anim_force_startend_keying=rigged,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        path_mode="AUTO",
    )
    mesh_obj = obj
    if rigged:
        mesh_obj = next((child for child in obj.children_recursive if child.type == "MESH"), None)
    if mesh_obj is None:
        raise RuntimeError("模型没有可导出的网格：" + name)
    mesh = mesh_obj.data
    triangles = sum(max(0, len(poly.vertices) - 2) for poly in mesh.polygons)
    bounds = [mesh_obj.matrix_world @ Vector(corner) for corner in mesh_obj.bound_box]
    minimum = Vector((min(v.x for v in bounds), min(v.y for v in bounds), min(v.z for v in bounds)))
    maximum = Vector((max(v.x for v in bounds), max(v.y for v in bounds), max(v.z for v in bounds)))
    print(f"EXPORTED {name}: verts={len(mesh.vertices)} tris={triangles} "
          f"size=({maximum.x-minimum.x:.2f},{maximum.y-minimum.y:.2f},{maximum.z-minimum.z:.2f}) "
          f"materials={len(mesh.materials)} uv={len(mesh.uv_layers)} rigged={rigged} -> {path}")


def render_preview(obj, name: str, camera_location, target, ortho_scale: float):
    PREVIEWS.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = 960
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.display.shading.light = "STUDIO"
    scene.display.shading.studio_light = "paint.sl"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "BOTH"
    scene.display.shading.show_specular_highlight = True
    scene.display.shading.background_type = "VIEWPORT"
    scene.display.shading.background_color = (0.025, 0.035, 0.05)
    bpy.ops.object.camera_add(location=camera_location)
    camera = bpy.context.object
    direction = Vector(target) - camera.location
    camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = ortho_scale
    scene.camera = camera
    obj.hide_render = False
    scene.render.filepath = str(PREVIEWS / (name + ".png"))
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(camera, do_unlink=True)
    print("PREVIEW", scene.render.filepath)


def main():
    reset_scene()
    materials = create_materials()
    only = set(sys.argv[sys.argv.index("--") + 1:]) if "--" in sys.argv else set()
    builders = [
        ("fp_r7", build_rifle, (0.78, -1.45, 0.66), (0.0, -0.16, 0.02), 1.28, False),
        ("fp_p9", build_pistol, (0.62, -1.10, 0.55), (0.0, -0.12, 0.03), 0.96, False),
        ("fp_s12", build_shotgun, (0.86, -1.68, 0.70), (0.0, -0.20, 0.04), 1.52, False),
        ("fp_v4", build_railgun, (0.78, -1.85, 0.82), (0.0, -0.38, 0.07), 1.78, False),
        ("fp_awm", build_sniper, (0.92, -1.80, 0.78), (0.0, -0.25, 0.05), 1.78, False),
        ("enemy_assault", build_enemy_animated, (1.70, -3.30, 1.55), (0.0, -0.05, 1.05), 2.75, True),
        ("enemy_assault_lod1", build_enemy_lod1, (1.70, -3.30, 1.55), (0.0, -0.05, 1.05), 2.75, True),
        ("enemy_melee", build_enemy_melee, (1.70, -3.30, 1.55), (0.0, -0.05, 1.05), 2.75, True),
        ("enemy_melee_lod1", build_enemy_melee_lod1, (1.70, -3.30, 1.55), (0.0, -0.05, 1.05), 2.75, True),
        ("enemy_melee_flame", build_enemy_melee_flame, (2.35, -4.90, 1.95), (0.0, -0.30, 1.28), 3.65, True),
        ("enemy_melee_flame_lod1", build_enemy_melee_flame_lod1, (2.35, -4.90, 1.95), (0.0, -0.30, 1.28), 3.65, True),
        ("enemy_melee_frost", build_enemy_melee_frost, (2.45, -5.00, 1.95), (-0.05, -0.30, 1.28), 3.85, True),
        ("enemy_melee_frost_lod1", build_enemy_melee_frost_lod1, (2.45, -5.00, 1.95), (-0.05, -0.30, 1.28), 3.85, True),
        ("enemy_melee_shock", build_enemy_melee_shock, (2.35, -5.00, 1.95), (0.0, -0.30, 1.30), 3.80, True),
        ("enemy_melee_shock_lod1", build_enemy_melee_shock_lod1, (2.35, -5.00, 1.95), (0.0, -0.30, 1.30), 3.80, True),
        ("enemy_rifleman", build_enemy_rifleman, (2.45, -5.05, 2.00), (0.0, -0.38, 1.30), 4.05, True),
        ("enemy_rifleman_lod1", build_enemy_rifleman_lod1, (2.45, -5.05, 2.00), (0.0, -0.38, 1.30), 4.05, True),
        ("enemy_heavy", build_enemy_heavy, (2.65, -5.25, 2.08), (0.0, -0.34, 1.34), 4.35, True),
        ("enemy_heavy_lod1", build_enemy_heavy_lod1, (2.65, -5.25, 2.08), (0.0, -0.34, 1.34), 4.35, True),
        ("boss_standard", build_boss_standard, (2.90, -5.55, 2.32), (0.0, -0.24, 1.38), 5.00, True),
        ("boss_standard_lod1", build_boss_standard_lod1, (2.90, -5.55, 2.32), (0.0, -0.24, 1.38), 5.00, True),
        ("boss_breacher", build_boss_breacher, (2.85, -5.45, 2.25), (0.0, -0.25, 1.34), 4.85, True),
        ("boss_breacher_lod1", build_boss_breacher_lod1, (2.85, -5.45, 2.25), (0.0, -0.25, 1.34), 4.85, True),
        ("boss_molten_overlord", build_boss_molten_overlord, (2.90, -5.55, 2.35), (0.0, -0.18, 1.38), 5.05, True),
        ("boss_molten_overlord_lod1", build_boss_molten_overlord_lod1, (2.90, -5.55, 2.35), (0.0, -0.18, 1.38), 5.05, True),
        ("boss_storm_marshal", build_boss_storm_marshal, (2.30, -4.20, 1.90), (0.0, -0.05, 1.20), 3.85, True),
        ("boss_storm_marshal_lod1", build_boss_storm_marshal_lod1, (2.30, -4.20, 1.90), (0.0, -0.05, 1.20), 3.85, True),
        ("boss_eclipse_warden", build_boss_eclipse_warden, (2.55, -4.65, 2.15), (0.0, 0.02, 1.25), 4.35, True),
        ("boss_eclipse_warden_lod1", build_boss_eclipse_warden_lod1, (2.55, -4.65, 2.15), (0.0, 0.02, 1.25), 4.35, True),
        ("eclipse_halo_outer", build_eclipse_halo_outer, (2.35, -4.70, 2.35), (0.0, 0.0, 0.0), 4.90, False),
        ("eclipse_halo_inner", build_eclipse_halo_inner, (2.35, -4.70, 2.35), (0.0, 0.0, 0.0), 4.90, False),
        ("melee_recognition_ring", build_melee_recognition_ring, (2.10, -3.00, 3.20), (0.0, 0.0, 0.05), 2.45, False),
        ("melee_warning_flame", build_melee_warning_flame, (5.20, -7.20, 7.40), (0.0, 0.35, 0.05), 8.70, False),
        ("melee_warning_frost", build_melee_warning_frost, (5.80, -8.00, 8.20), (0.0, 0.40, 0.05), 10.10, False),
        ("melee_warning_shock", build_melee_warning_shock, (5.00, -7.00, 7.10), (0.0, 0.35, 0.05), 8.40, False),
        ("cover_barricade", build_cover, (3.10, -4.60, 2.15), (0.0, 0.0, 0.55), 4.15, False),
        ("door_frame", build_door_frame, (5.40, -8.00, 3.50), (0.0, 0.0, 1.70), 7.25, False),
        ("reactor_pylon", build_reactor_pylon, (4.60, -7.60, 3.75), (0.0, 0.0, 2.15), 5.75, False),
        ("service_console", build_service_console, (3.50, -4.80, 2.55), (0.0, 0.0, 1.18), 3.55, False),
        ("wall_ventilation_fan", build_wall_ventilation_fan, (3.80, -5.30, 2.40), (0.0, 0.0, 1.32), 3.90, False),
        ("gantry_light", build_gantry_light, (2.90, -4.60, 1.90), (0.0, 0.0, -0.55), 3.25, False),
        ("cargo_locker", build_cargo_locker, (4.60, -7.20, 3.00), (0.0, 0.0, 1.18), 4.50, False),
    ]
    for name, builder, camera_location, target, ortho_scale, rigged in builders:
        if only and name not in only:
            continue
        reset_scene()
        materials = create_materials()
        obj = builder(materials)
        export_model(obj, name, rigged)
        try:
            render_preview(obj, name, camera_location, target, ortho_scale)
        except Exception as exc:
            print("PREVIEW_FAILED", name, repr(exc))


if __name__ == "__main__":
    main()
