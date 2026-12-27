import bpy
import json
import os
import sys


def vec(values):
    return [round(float(value), 4) for value in values]


def main():
    output = sys.argv[sys.argv.index("--") + 1]
    result = {
        "file": bpy.data.filepath,
        "objects": [],
        "actions": [action.name for action in bpy.data.actions],
        "images": [
            {
                "name": image.name,
                "size": list(image.size),
                "packed": bool(image.packed_file),
                "filepath": image.filepath,
            }
            for image in bpy.data.images
        ],
    }
    for obj in bpy.data.objects:
        item = {
            "name": obj.name,
            "type": obj.type,
            "parent": obj.parent.name if obj.parent else None,
            "location": vec(obj.location),
            "scale": vec(obj.scale),
            "dimensions": vec(obj.dimensions),
        }
        if obj.type == "MESH":
            item["verts"] = len(obj.data.vertices)
            item["tris"] = sum(max(0, len(poly.vertices) - 2) for poly in obj.data.polygons)
            item["materials"] = [slot.material.name if slot.material else None for slot in obj.material_slots]
            item["vertex_groups"] = len(obj.vertex_groups)
            item["modifiers"] = [modifier.type for modifier in obj.modifiers]
            item["uv_layers"] = [layer.name for layer in obj.data.uv_layers]
        elif obj.type == "ARMATURE":
            item["bones"] = [bone.name for bone in obj.data.bones]
        result["objects"].append(item)
    with open(output, "w", encoding="utf-8") as handle:
        json.dump(result, handle, ensure_ascii=False, indent=1)
    print("INSPECT_OK", output, "objects", len(result["objects"]), "actions", len(result["actions"]))


main()
