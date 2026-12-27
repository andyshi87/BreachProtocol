import bpy
for on in ['M_HS_Heavy_Armor_216_3P_HD.mo','M_HS_Heavy_Armor_216_3P_HD.mo.001','DT_FireFlamer_01_3P_HD.mo']:
 o=bpy.data.objects[on]
 print('OBJ',on)
 for s in o.material_slots:
  m=s.material; print(' MAT',m.name)
  if m and m.use_nodes:
   for n in m.node_tree.nodes:
    if n.type=='TEX_IMAGE' and n.image: print('  TEX',n.image.name,n.image.filepath)
