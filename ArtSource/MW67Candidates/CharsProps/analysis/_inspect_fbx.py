import bpy, sys, json, os
argv = sys.argv
fbx = argv[argv.index('--') + 1]
out_json = argv[argv.index('--') + 2]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx, automatic_bone_orientation=False)

def world_bounds(objs):
    import mathutils
    mn = [float('inf')]*3
    mx = [float('-inf')]*3
    dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        if o.type != 'MESH':
            continue
        try:
            ev = o.evaluated_get(dg)
            me = ev.to_mesh()
            for v in me.vertices:
                w = o.matrix_world @ v.co
                for k in range(3):
                    mn[k] = min(mn[k], w[k]); mx[k] = max(mx[k], w[k])
            ev.to_mesh_clear()
        except Exception:
            pass
    if mn[0] == float('inf'):
        return None
    return {'min': [round(x,4) for x in mn], 'max': [round(x,4) for x in mx], 'size': [round(mx[k]-mn[k],4) for k in range(3)]}

objects = []
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
armatures = [o for o in bpy.data.objects if o.type == 'ARMATURE']
for o in bpy.data.objects:
    if o.type == 'MESH':
        me = o.data
        mats = []
        for slot in o.material_slots:
            m = slot.material
            if not m: continue
            imgs = []
            if m.use_nodes and m.node_tree:
                for n in m.node_tree.nodes:
                    if n.type == 'TEX_IMAGE' and n.image:
                        imgs.append({'name': n.image.name, 'size': list(n.image.size), 'filepath': n.image.filepath})
            mats.append({'name': m.name, 'images': imgs})
        objects.append({'name': o.name, 'verts': len(me.vertices), 'polys': len(me.polygons), 'tris': sum(max(0, len(p.vertices)-2) for p in me.polygons), 'materials': mats, 'parent': o.parent.name if o.parent else None})
arm_info = []
for a in armatures:
    arm_info.append({'name': a.name, 'bones': [b.name for b in a.data.bones]})
actions = []
for act in bpy.data.actions:
    fr = act.frame_range
    actions.append({'name': act.name, 'frame_start': round(fr[0],1), 'frame_end': round(fr[1],1), 'fcurves': len(act.fcurves)})
images = [{'name': img.name, 'size': list(img.size), 'filepath': img.filepath, 'packed': bool(img.packed_file)} for img in bpy.data.images if img.source != 'VIEWER']
result = {
    'file': fbx,
    'size_mb': round(os.path.getsize(fbx)/1048576, 2),
    'mesh_count': len(meshes),
    'armature_count': len(armatures),
    'total_verts': sum(len(o.data.vertices) for o in meshes),
    'total_polys': sum(len(o.data.polygons) for o in meshes),
    'total_tris': sum(sum(max(0, len(p.vertices)-2) for p in o.data.polygons) for o in meshes),
    'bounds': world_bounds(meshes),
    'armatures': [{'name': a['name'], 'bone_count': len(a['bones']), 'sample_bones': a['bones'][:40]} for a in arm_info] if False else [{'name': a['name'], 'bone_count': len(a['bones']), 'sample_bones': a['bones'][:45]} for a in arm_info],
    'actions': actions,
    'objects': objects[:200],
    'images': images[:80],
}
with open(out_json, 'w', encoding='utf-8') as f:
    json.dump(result, f, ensure_ascii=False, indent=1)
print('INSPECT_OK', os.path.basename(fbx), 'meshes', result['mesh_count'], 'arms', result['armature_count'], 'verts', result['total_verts'], 'tris', result['total_tris'], 'actions', len(actions), 'bounds', result['bounds'])
