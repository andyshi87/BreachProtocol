import bpy, sys
p=sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=p)
ms=[o for o in bpy.data.objects if o.type=='MESH']; zs=[(o.matrix_world@v.co).z for o in ms for v in o.data.vertices]
print('HEIGHT',round(max(zs)-min(zs),3),'MESHES',len(ms),'TRIS',sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in ms))
