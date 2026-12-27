"""检查工程内武器 FBX 的网格、材质和尺寸，供 MW67 敌人挂件分配使用。"""

from __future__ import annotations

import json
import sys
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT = Path(__file__).resolve().parents[2]
MODEL_DIR = PROJECT / "Assets" / "Resources" / "Models"
OUTPUT = PROJECT / "ArtSource" / "MW67Candidates" / "Adapted" / "weapon_sources.json"


def inspect(path: Path) -> dict:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), automatic_bone_orientation=False)
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    points = [
        obj.matrix_world @ vertex.co
        for obj in meshes
        for vertex in obj.data.vertices
    ]
    minimum = Vector((min(point.x for point in points), min(point.y for point in points),
                      min(point.z for point in points)))
    maximum = Vector((max(point.x for point in points), max(point.y for point in points),
                      max(point.z for point in points)))
    materials = sorted({
        slot.material.name if slot.material else ""
        for obj in meshes
        for slot in obj.material_slots
    })
    return {
        "file": str(path),
        "meshes": [obj.name for obj in meshes],
        "triangles": sum(len(poly.vertices) - 2 for obj in meshes for poly in obj.data.polygons),
        "bounds_min": [round(value, 4) for value in minimum],
        "bounds_max": [round(value, 4) for value in maximum],
        "size": [round(value, 4) for value in (maximum - minimum)],
        "materials": materials,
    }


def main() -> None:
    paths = [Path(arg) for arg in sys.argv[sys.argv.index("--") + 1:]] if "--" in sys.argv else sorted(
        MODEL_DIR.glob("fp_*.fbx"))
    records = [inspect(path) for path in paths]
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding="utf-8")
    for record in records:
        print("WEAPON_SOURCE", Path(record["file"]).name, record["triangles"], record["size"],
              record["materials"])


if __name__ == "__main__":
    main()
