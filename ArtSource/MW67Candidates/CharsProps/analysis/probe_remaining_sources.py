import json
import sys
from pathlib import Path

import bpy


def main():
    output = Path(sys.argv[sys.argv.index("--") + 1])
    root = Path(r"D:\图形资产\MW67\三角洲人物模型\干员+boss+小兵模型")
    sources = [
        ("soldiers", root / "小兵模型" / "无标题.blend"),
        ("raven", root / "boss模型" / "渡鸦" / "无标题.blend"),
        ("laotai", root / "boss模型" / "老太" / "无标题.blend"),
        ("doctor", root / "boss模型" / "博士" / "无标题.blend"),
        ("saiyide", root / "boss模型" / "赛医德" / "无标题.blend"),
    ]
    result = {}
    for key, blend_path in sources:
        bpy.ops.wm.open_mainfile(filepath=str(blend_path))
        texture_dir = blend_path.parent / "textures"
        items = []
        for obj in bpy.data.objects:
            if obj.type != "MESH":
                continue
            materials = []
            for slot in obj.material_slots:
                material = slot.material
                images = []
                if material and material.use_nodes:
                    for node in material.node_tree.nodes:
                        if node.type != "TEX_IMAGE" or not node.image:
                            continue
                        image_name = Path(node.image.name).name
                        candidates = [
                            image_name,
                            image_name.rsplit(".", 1)[0] + ".tga",
                            image_name.rsplit(".", 1)[0] + ".png",
                        ]
                        existing = next(
                            (str(texture_dir / name) for name in candidates if (texture_dir / name).exists()),
                            None,
                        )
                        images.append({"name": image_name, "existing": existing})
                materials.append(
                    {"name": material.name if material else None, "images": images}
                )
            items.append(
                {
                    "name": obj.name,
                    "parent": obj.parent.name if obj.parent else None,
                    "tris": sum(max(0, len(poly.vertices) - 2) for poly in obj.data.polygons),
                    "materials": materials,
                }
            )
        result[key] = {"blend": str(blend_path), "objects": items}
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print("PROBE_DONE", output)


if __name__ == "__main__":
    main()
