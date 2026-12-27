import bpy, sys, io, math, time, mathutils
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
argv = sys.argv
fbx = argv[argv.index("--") + 1]
outdir = argv[argv.index("--") + 2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx, automatic_bone_orientation=False)
o = [x for x in bpy.data.objects if x.type == "MESH"][0]
for x in list(bpy.data.objects):
    if x.type != "MESH": bpy.data.objects.remove(x, do_unlink=True)
# 应用世界矩阵并把网格中心移到 z=0
o.data.transform(o.matrix_world); o.matrix_world = mathutils.Matrix.Identity(4)
mn = [min(v.co[k] for v in o.data.vertices) for k in range(3)]; mx = [max(v.co[k] for v in o.data.vertices) for k in range(3)]
cx=(mn[0]+mx[0])/2; cy=(mn[1]+mx[1])/2; cz=(mn[2]+mx[2])/2
o.data.transform(mathutils.Matrix.Translation((-cx,-cy,-cz)))
print("CENTERED size", [round(mx[k]-mn[k],3) for k in range(3)])
# 材质：连彩色贴图到 Base Color（导入已连），把第一个节点确认为彩色
mat = o.data.materials[0]
for n in mat.node_tree.nodes:
    if n.type == "TEX_IMAGE":
        print("TEXNODE", n.name, n.image.name if n.image else None, "size", list(n.image.size) if n.image else None, "linked", n.outputs[0].is_linked)
scene = bpy.context.scene
scene.render.resolution_x = 512; scene.render.resolution_y = 512; scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
# 世界背景
w = bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.08,0.09,0.11,1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.0
cam_d = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cam_d); scene.collection.objects.link(cam); scene.camera = cam
cam_d.type = "ORTHO"; cam_d.ortho_scale = 18.5
cam.location = (0, 0, 4); cam.rotation_euler = (0, 0, 0)
# 1) Workbench
try:
    t=time.time(); scene.render.engine = "BLENDER_WORKBENCH"
    sh = scene.display.shading; sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sh.show_shadows = False; sh.show_cavity = True; sh.cavity_type = "WORLD"
    scene.render.filepath = outdir + "\\_probe_workbench_front.png"
    bpy.ops.render.render(write_still=True); print("WORKBENCH_OK", round(time.time()-t,1))
except Exception as e:
    print("WORKBENCH_FAIL", repr(e))
# 2) EEVEE 带灯
try:
    t=time.time(); scene.render.engine = "BLENDER_EEVEE_NEXT"
    for i,(loc,rot,en) in enumerate([((3,-4,5),(0,0,0),1400),((-4,3,2),(0,0,0),600)]):
        ld=bpy.data.lights.new("L%d"%i,"AREA"); ld.energy=en; ld.size=4
        lo=bpy.data.objects.new("L%d"%i,ld); scene.collection.objects.link(lo); lo.location=loc
        lo.rotation_euler = (mathutils.Vector((0,0,0))-lo.location).to_track_quat("-Z","Y").to_euler()
    scene.render.filepath = outdir + "\\_probe_eevee_front.png"
    bpy.ops.render.render(write_still=True); print("EEVEE_OK", round(time.time()-t,1))
except Exception as e:
    print("EEVEE_FAIL", repr(e))
