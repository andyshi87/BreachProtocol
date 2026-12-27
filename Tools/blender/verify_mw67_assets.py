"""回读导出的 MW67 FBX，检查动作、骨骼、网格面数与材质槽。"""

import json
import sys
from pathlib import Path

import bpy


def inspect_fbx(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), automatic_bone_orientation=False)
    meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    armatures = [obj for obj in bpy.data.objects if obj.type == "ARMATURE"]
    grip_parent = ""
    for armature in armatures:
        grip = armature.data.bones.get("Weapon_LeftHand_Grip_Joint")
        if grip:
            grip_parent = grip.parent.name if grip.parent else ""
            break
    return {
        "file": str(path),
        "bytes": path.stat().st_size,
        "meshes": len(meshes),
        "tris": sum(sum(max(0, len(poly.vertices) - 2) for poly in obj.data.polygons) for obj in meshes),
        "materials": sorted({slot.material.name for obj in meshes for slot in obj.material_slots if slot.material}),
        "mesh_names": sorted(obj.name for obj in meshes),
        "has_shield": any(obj.name.startswith("MW67_Shield") for obj in meshes),
        "armatures": len(armatures),
        "bones": max((len(obj.data.bones) for obj in armatures), default=0),
        "left_grip_parent": grip_parent,
        "actions": sorted(action.name for action in bpy.data.actions),
        "max_vertex_influences": max(
            (
                sum(1 for entry in vertex.groups if entry.weight > 1e-6)
                for obj in meshes
                for vertex in obj.data.vertices
            ),
            default=0,
        ),
    }


def main():
    arguments = sys.argv[sys.argv.index("--") + 1 :]
    output = Path(arguments[0])
    files = [Path(item) for item in arguments[1:]]
    records = [inspect_fbx(path) for path in files]
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding="utf-8")
    for record in records:
        print(
            "MW67_VERIFY",
            Path(record["file"]).name,
            "tris",
            record["tris"],
            "bones",
            record["bones"],
            "actions",
            ",".join(record["actions"]),
            "materials",
            ",".join(record["materials"]),
            "grip",
            record["left_grip_parent"] or "-",
            "shield",
            str(record["has_shield"]),
            "weights",
            record["max_vertex_influences"],
        )


if __name__ == "__main__":
    main()
