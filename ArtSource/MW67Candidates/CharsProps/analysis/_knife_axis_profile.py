import bpy, sys, io, math
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
argv = sys.argv
fbx = argv[argv.index("--") + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx, automatic_bone_orientation=False)
o = [x for x in bpy.data.objects if x.type == "MESH"][0]
me = o.data
vs = [o.matrix_world @ v.co for v in me.vertices]
mn = [min(v[k] for v in vs) for k in range(3)]; mx = [max(v[k] for v in vs) for k in range(3)]
print("BOUNDS", [round(x,3) for x in mn], [round(x,3) for x in mx], "obj_rot", [round(math.degrees(a),1) for a in o.rotation_euler], "scale", [round(s,4) for s in o.scale])
# 长轴为X，按X分成12段统计截面尺寸与顶点数
NB=14
for i in range(NB):
    a = mn[0] + (mx[0]-mn[0])*i/NB; b = mn[0] + (mx[0]-mn[0])*(i+1)/NB
    seg = [v for v in vs if a <= v[0] <= b]
    if not seg: print("BIN", i, round(a,2), round(b,2), "empty"); continue
    sy = max(v[1] for v in seg)-min(v[1] for v in seg); sz = max(v[2] for v in seg)-min(v[2] for v in seg)
    cy = sum(v[1] for v in seg)/len(seg); cz = sum(v[2] for v in seg)/len(seg)
    print("BIN", i, "x", round(a,2), "~", round(b,2), "n", len(seg), "dy", round(sy,3), "dz", round(sz,3), "cy", round(cy,3), "cz", round(cz,3))
print("MATS", [(m.name, [(n.type, n.image.name if n.type=="TEX_IMAGE" and n.image else None) for n in m.node_tree.nodes if n.type in ("TEX_IMAGE","BSDF_PRINCIPLED")]) for m in bpy.data.materials])
