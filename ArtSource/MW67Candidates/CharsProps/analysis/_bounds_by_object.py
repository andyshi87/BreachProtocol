import bpy, sys, json, os, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
argv = sys.argv
fbx = argv[argv.index("--") + 1]
out_json = argv[argv.index("--") + 2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx, automatic_bone_orientation=False)
dg = bpy.context.evaluated_depsgraph_get()
def bnds(o):
    ev = o.evaluated_get(dg); me = ev.to_mesh()
    mn=[1e18]*3; mx=[-1e18]*3
    for v in me.vertices:
        w = o.matrix_world @ v.co
        for k in range(3):
            if w[k]<mn[k]: mn[k]=w[k]
            if w[k]>mx[k]: mx[k]=w[k]
    ev.to_mesh_clear()
    return [round(x,3) for x in mn], [round(x,3) for x in mx]
res=[]
for o in bpy.data.objects:
    if o.type!="MESH": continue
    mn,mx=bnds(o)
    res.append({"name":o.name,"parent":o.parent.name if o.parent else None,"parent_type":o.parent_type if o.parent else None,
        "tris":sum(max(0,len(p.vertices)-2) for p in o.data.polygons),"verts":len(o.data.vertices),
        "min":mn,"max":mx,"size":[round(mx[k]-mn[k],3) for k in range(3)],
        "mats":[s.material.name if s.material else None for s in o.material_slots],
        "vgroups":len(o.vertex_groups),"mods":[m.type for m in o.modifiers]})
res.sort(key=lambda r:r["parent"] or "")
json.dump(res, open(out_json,"w",encoding="utf-8"), ensure_ascii=False, indent=1)
for r in res:
    print("OBJ", r["parent"], "|", r["name"], "| tris", r["tris"], "| size", r["size"], "| min", r["min"], "| vg", r["vgroups"], "| mods", r["mods"], "| mats", r["mats"])
print("DONE_OBJECT_BOUNDS")
