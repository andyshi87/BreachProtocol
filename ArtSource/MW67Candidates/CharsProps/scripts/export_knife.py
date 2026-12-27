import bpy, sys, io, math, mathutils, os, time, json
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
argv = sys.argv[sys.argv.index("--") + 1:]
fbx, out_fbx, preview_png, tex_dir, record_json = argv
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx, automatic_bone_orientation=False)
o = [x for x in bpy.data.objects if x.type == "MESH"][0]
for x in list(bpy.data.objects):
    if x is not o:
        bpy.data.objects.remove(x, do_unlink=True)
me = o.data
me.transform(o.matrix_world)
o.matrix_world = mathutils.Matrix.Identity(4)
xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
mn = [min(xs), min(ys), min(zs)]; mx = [max(xs), max(ys), max(zs)]
src_len = mx[0] - mn[0]
src_size = [mx[k] - mn[k] for k in range(3)]
TARGET_LEN = 0.72
s = TARGET_LEN / src_len
grip_x = mn[0] + src_len * 0.775
cy = (mn[1] + mx[1]) / 2.0
cz = (mn[2] + mx[2]) / 2.0
tris_before = sum(max(0, len(p.vertices) - 2) for p in me.polygons)
# 源：长轴 X（刀尖在 -X）、宽 Y、厚 Z；转为：刀尖朝 Blender -Y（Unity +Z）、宽朝 Z、厚朝 X，握柄中心为原点
M = mathutils.Matrix(((0, 0, s, -s * cz), (s, 0, 0, -s * grip_x), (0, s, 0, -s * cy), (0, 0, 0, 1)))
me.transform(M)
me.update()
o.name = "Melee_WaterInkKnife"; me.name = "Melee_WaterInkKnife"
xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
bmin = [min(xs), min(ys), min(zs)]; bmax = [max(xs), max(ys), max(zs)]
size = [bmax[k] - bmin[k] for k in range(3)]
# 材质：新建干净节点树，仅接 BaseColor + Normal，贴图指向 exported/Textures
mat = bpy.data.materials.new("MW67_WaterInkKnife"); mat.use_nodes = True
nt = mat.node_tree
bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
bsdf.inputs["Metallic"].default_value = 0.8
bsdf.inputs["Roughness"].default_value = 0.32
base = nt.nodes.new("ShaderNodeTexImage"); base.location = (-560, 260)
base.image = bpy.data.images.load(os.path.join(tex_dir, "Melee_WaterInkKnife_BaseColor.png"))
base.image.colorspace_settings.name = "sRGB"
nt.links.new(base.outputs["Color"], bsdf.inputs["Base Color"])
nrm = nt.nodes.new("ShaderNodeTexImage"); nrm.location = (-820, -200)
nrm.image = bpy.data.images.load(os.path.join(tex_dir, "Melee_WaterInkKnife_Normal.png"))
nrm.image.colorspace_settings.name = "Non-Color"
nm = nt.nodes.new("ShaderNodeNormalMap"); nm.location = (-520, -200)
nt.links.new(nrm.outputs["Color"], nm.inputs["Color"])
nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
me.materials.clear(); me.materials.append(mat)
uv_layers = [u.name for u in me.uv_layers]
# 预览：Workbench + 纹理色
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.render.resolution_x = 512; scene.render.resolution_y = 512; scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False
sh = scene.display.shading; sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sh.show_shadows = False; sh.show_cavity = True; sh.cavity_type = "WORLD"
scene.view_settings.view_transform = "Standard"; scene.view_settings.exposure = 1.05
w = bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.085, 0.095, 0.115, 1)
cam_d = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cam_d); scene.collection.objects.link(cam); scene.camera = cam
cam_d.type = "ORTHO"
R = max(size)
center = mathutils.Vector(((bmin[0] + bmax[0]) / 2, (bmin[1] + bmax[1]) / 2, (bmin[2] + bmax[2]) / 2))
d = mathutils.Vector((1.0, -0.82, 0.55)).normalized()
cam.location = center + d * (R * 3.0)
cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
cam_d.ortho_scale = R * 1.0
scene.render.filepath = preview_png
bpy.ops.render.render(write_still=True)
# 导出 FBX（沿用 build_breach_models.export_model 参数）
for ob in bpy.data.objects: ob.select_set(False)
o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.export_scene.fbx(filepath=out_fbx, use_selection=True, object_types={"MESH"},
    use_mesh_modifiers=True, mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False, bake_anim=False,
    axis_forward="-Z", axis_up="Y", apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True, path_mode="AUTO", embed_textures=False)
rec = {"id": "Melee_WaterInkKnife", "export": out_fbx, "source": fbx, "tris": tris_before, "verts": len(me.vertices),
       "size_blender_xyz": [round(v, 4) for v in size], "bounds_min_blender": [round(v, 4) for v in bmin], "bounds_max_blender": [round(v, 4) for v in bmax],
       "source_size": [round(v, 3) for v in src_size], "source_length": round(src_len, 3), "target_length_m": TARGET_LEN, "scale": round(s, 6),
       "pivot": "握柄中心；刀尖朝 Blender -Y（对应 Unity 本地 +Z），握柄尾端朝 Blender +Y", "uv_layers": uv_layers,
       "materials": [{"name": mat.name, "baseColor": "Textures/Melee_WaterInkKnife_BaseColor.png", "normal": "Textures/Melee_WaterInkKnife_Normal.png", "mra": "Textures/Melee_WaterInkKnife_MRA.png"}]}
json.dump(rec, open(record_json, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("EXPORT_OK", os.path.basename(out_fbx), "bytes", os.path.getsize(out_fbx), "tris", tris_before, "size", [round(v, 4) for v in size], "uv", uv_layers)
