import bpy, sys, io, math, mathutils, os, time
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
argv = sys.argv
fbx = argv[argv.index("--") + 1]
outdir = argv[argv.index("--") + 2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx, automatic_bone_orientation=False)
dg = bpy.context.evaluated_depsgraph_get()
CAND = [
 ("Helmet216", "M_Head_Head_Helmet_Heavy_Armor_216_3P_HD.mo"),
 ("Helmet216Visor", "M_Head_Head_Helmet_Heavy_Armor_216_3P_HD.mo.001"),
 ("Pack215", "M_DT_Heavy_Armor_215_3P_HD.mo.001"),
 ("ShieldGadget", "DT_Shield_01_3P_HD.mo"),
]
originals = list(bpy.data.objects)
for o in originals:
    o.hide_render = True
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.render.resolution_x = 512; scene.render.resolution_y = 512; scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
sh = scene.display.shading; sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sh.show_shadows = False; sh.show_cavity = True; sh.cavity_type = "WORLD"
scene.view_settings.view_transform = "Standard"; scene.view_settings.exposure = 0.6
w = bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.10,0.11,0.13,1)
cam_d = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cam_d); scene.collection.objects.link(cam); scene.camera = cam
cam_d.type = "ORTHO"
for tag, name in CAND:
    src = bpy.data.objects.get(name)
    ev = src.evaluated_get(dg)
    me = bpy.data.meshes.new_from_object(ev)
    me.transform(src.matrix_world)
    xs=[v.co.x for v in me.vertices]; ys=[v.co.y for v in me.vertices]; zs=[v.co.z for v in me.vertices]
    cx=(min(xs)+max(xs))/2; cy=(min(ys)+max(ys))/2; z0=min(zs)
    me.transform(mathutils.Matrix.Translation((-cx,-cy,-z0)))
    size=(max(xs)-min(xs), max(ys)-min(ys), max(zs)-min(zs))
    R=max(size); center=mathutils.Vector((0,0,size[2]*0.5))
    d=mathutils.Vector((0.85,-1.25,0.75)).normalized()
    cam.location = center + d*(R*4.0)
    cam.rotation_euler = (center-cam.location).to_track_quat("-Z","Y").to_euler()
    cam_d.ortho_scale = R*1.30
    obj = bpy.data.objects.new("probe_" + tag, me); scene.collection.objects.link(obj)
    scene.render.filepath = os.path.join(outdir, "_probe_%s.png" % tag)
    bpy.ops.render.render(write_still=True)
    print("PROBE", tag, "tris", sum(max(0,len(p.vertices)-2) for p in me.polygons), "size", [round(s,3) for s in size])
    bpy.data.objects.remove(obj, do_unlink=True)
print("DONE_PROBE")
