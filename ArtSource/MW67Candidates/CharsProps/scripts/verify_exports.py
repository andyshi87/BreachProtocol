import bpy, sys, io, os, json, mathutils
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
argv = sys.argv[sys.argv.index("--") + 1:]
exp_dir, record_json = argv
names = ["Melee_WaterInkKnife", "Prop_Helmet_HeavyArmor216", "Prop_HelmetVisor216", "Prop_ShieldPlate"]
recs = []
for n in names:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    path = os.path.join(exp_dir, n + ".fbx")
    bpy.ops.import_scene.fbx(filepath=path, automatic_bone_orientation=False)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    tris = 0; verts = 0; mn = [1e18]*3; mx = [-1e18]*3
    for o in meshes:
        tris += sum(max(0, len(p.vertices)-2) for p in o.data.polygons); verts += len(o.data.vertices)
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            for k in range(3):
                mn[k] = min(mn[k], w[k]); mx[k] = max(mx[k], w[k])
    mats = []
    for m in bpy.data.materials:
        imgs = []
        if m.use_nodes and m.node_tree:
            for nd in m.node_tree.nodes:
                if nd.type == "TEX_IMAGE" and nd.image:
                    imgs.append({"name": nd.image.name, "filepath": nd.image.filepath, "exists": os.path.exists(bpy.path.abspath(nd.image.filepath)), "size": list(nd.image.size)})
        mats.append({"name": m.name, "images": imgs})
    size = [round(mx[k]-mn[k], 4) for k in range(3)]
    r = {"id": n, "file": path, "bytes": os.path.getsize(path), "meshes": len(meshes), "armatures": len(arms), "tris": tris, "verts": verts,
         "bounds_min_blender": [round(x, 4) for x in mn], "bounds_max_blender": [round(x, 4) for x in mx], "size_blender_xyz": size, "materials": mats}
    recs.append(r)
    print("VERIFY", n, "meshes", len(meshes), "arms", len(arms), "tris", tris, "verts", verts, "min", r["bounds_min_blender"], "max", r["bounds_max_blender"], "size", size)
    print("   MATS", [(m["name"], [(i["name"], i["exists"], i["size"]) for i in m["images"]]) for m in mats])
json.dump(recs, open(record_json, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("DONE_VERIFY")
