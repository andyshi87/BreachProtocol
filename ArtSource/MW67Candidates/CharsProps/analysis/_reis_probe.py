import bpy
arm=bpy.data.objects.get('M_Reis_220_3P_HD.ao'); print('ARM',arm.name,len(arm.data.bones))
for o in bpy.data.objects:
 if o.type!='MESH': continue
 print('OBJ',o.name,len(o.data.vertices),sum(len(p.vertices)-2 for p in o.data.polygons),'parent',o.parent.name if o.parent else None)
 for s in o.material_slots:
  m=s.material; print(' MAT',m.name if m else None)
  if m and m.use_nodes:
   for n in m.node_tree.nodes:
    if n.type=='TEX_IMAGE' and n.image: print('  TEX',n.image.name,'packed',bool(n.image.packed_file),'path',n.image.filepath)
