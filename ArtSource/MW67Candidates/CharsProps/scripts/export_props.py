import bpy, sys, io, math, mathutils, os, time, json
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
argv = sys.argv[sys.argv.index("--") + 1:]
fbx, out_dir, preview_dir, tex_dir, record_json = argv
SPECS = [
 {"id": "Prop_Helmet_HeavyArmor216", "src": "M_Head_Head_Helmet_Heavy_Armor_216_3P_HD.mo", "ratio": 0.80, "mat": "MW67_Helmet216",
  "base": "Prop_Helmet_HeavyArmor216_BaseColor.png", "normal": "Prop_Helmet_HeavyArmor216_Normal.png", "mra": "Prop_Helmet_HeavyArmor216_M.png"},
 {"id": "Prop_HelmetVisor216", "src": "M_Head_Head_Helmet_Heavy_Armor_216_3P_HD.mo.001", "ratio": 1.0, "mat": "MW67_HelmetVisor216",
  "base": None, "normal": None, "mra": None, "color": (0.50, 0.56, 0.63, 1.0)},
 {"id": "Prop_ShieldPlate", "src": "DT_Shield_01_3P_HD.mo", "ratio": 1.0, "mat": "MW67_ShieldPlate",
  "base": None, "normal": None, "mra": None, "color": (0.46, 0.50, 0.54, 1.0)},
]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx, automatic_bone_orientation=False)
dg = bpy.context.evaluated_depsgraph_get()
for o in bpy.data.objects: o.hide_render = True
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.render.resolution_x = 512; scene.render.resolution_y = 512; scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
sh = scene.display.shading; sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sh.show_shadows = False; sh.show_cavity = True; sh.cavity_type = "WORLD"
scene.view_settings.view_transform = "Standard"; scene.view_settings.exposure = 0.8
w = bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.085, 0.095, 0.115, 1)
cam_d = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cam_d); scene.collection.objects.link(cam); scene.camera = cam
cam_d.type = "ORTHO"
records = []
for spec in SPECS:
    src = bpy.data.objects.get(spec["src"])
    if src is None:
        print("MISS", spec["id"], spec["src"]); continue
    ev = src.evaluated_get(dg)
    me = bpy.data.meshes.new_from_object(ev)
    me.transform(src.matrix_world)
    tris_src = sum(max(0, len(p.vertices) - 2) for p in me.polygons)
    obj = bpy.data.objects.new(spec["id"], me); scene.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True); bpy.context.view_layer.objects.active = obj
    if spec.get("ratio", 1.0) < 0.999:
        md = obj.modifiers.new("Decimate", "DECIMATE"); md.ratio = spec["ratio"]; md.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=md.name)
    me = obj.data
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    cx = (min(xs) + max(xs)) / 2.0; cy = (min(ys) + max(ys)) / 2.0; z0 = min(zs)
    me.transform(mathutils.Matrix.Translation((-cx, -cy, -z0))); me.update()
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    bmin = [min(xs), min(ys), min(zs)]; bmax = [max(xs), max(ys), max(zs)]
    size = [bmax[k] - bmin[k] for k in range(3)]
    tris = sum(max(0, len(p.vertices) - 2) for p in me.polygons)
    # 干净材质
    mat = bpy.data.materials.new(spec["mat"]); mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    if spec.get("base"):
        bsdf.inputs["Metallic"].default_value = 0.35; bsdf.inputs["Roughness"].default_value = 0.45
        tb = nt.nodes.new("ShaderNodeTexImage"); tb.location = (-560, 240)
        tb.image = bpy.data.images.load(os.path.join(tex_dir, spec["base"])); tb.image.colorspace_settings.name = "sRGB"
        nt.links.new(tb.outputs["Color"], bsdf.inputs["Base Color"])
        tn = nt.nodes.new("ShaderNodeTexImage"); tn.location = (-820, -220)
        tn.image = bpy.data.images.load(os.path.join(tex_dir, spec["normal"])); tn.image.colorspace_settings.name = "Non-Color"
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.location = (-520, -220)
        nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    else:
        bsdf.inputs["Base Color"].default_value = spec["color"]
        mat.diffuse_color = spec["color"]
        bsdf.inputs["Metallic"].default_value = 0.5; bsdf.inputs["Roughness"].default_value = 0.42
    me.materials.clear(); me.materials.append(mat)
    uv_layers = [u.name for u in me.uv_layers]
    # 预览
    for o in bpy.data.objects:
        if o.type == "MESH": o.hide_render = (o is not obj)
    R = max(size)
    center = mathutils.Vector((0.0, 0.0, size[2] * 0.5))
    d = mathutils.Vector((0.85, -1.25, 0.75)).normalized()
    cam.location = center + d * (R * 3.5)
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam_d.ortho_scale = R * 1.22
    scene.render.filepath = os.path.join(preview_dir, spec["id"] + ".png")
    bpy.ops.render.render(write_still=True)
    # 导出
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True); bpy.context.view_layer.objects.active = obj
    out_fbx = os.path.join(out_dir, spec["id"] + ".fbx")
    bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, object_types={"MESH"},
        use_mesh_modifiers=True, mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False, bake_anim=False,
        axis_forward="-Z", axis_up="Y", apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True, path_mode="AUTO", embed_textures=False)
    mats = [{"name": mat.name}]
    if spec.get("base"): mats[0].update({"baseColor": "Textures/" + spec["base"], "normal": "Textures/" + spec["normal"], "mra": "Textures/" + spec["mra"]})
    records.append({"id": spec["id"], "export": out_fbx, "source": fbx, "source_object": spec["src"], "tris_before": tris_src, "tris": tris, "verts": len(me.vertices),
        "decimate_ratio": spec.get("ratio", 1.0), "size_blender_xyz": [round(v, 4) for v in size], "bounds_min_blender": [round(v, 4) for v in bmin], "bounds_max_blender": [round(v, 4) for v in bmax],
        "pivot": "底面中心（X/Y 居中，Z 最低点=0）", "uv_layers": uv_layers, "materials": mats})
    print("EXPORT_OK", spec["id"], "tris", tris_src, "->", tris, "size", [round(v, 4) for v in size], "uv", uv_layers, "bytes", os.path.getsize(out_fbx))
json.dump(records, open(record_json, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("DONE_PROPS")
