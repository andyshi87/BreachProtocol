import bpy
for n in ['DT_FireFlamer_01_3P_HD.ao','DT_FireFlamer_01_3P_HD.mo']:
 o=bpy.data.objects[n]; print(n,'parent',o.parent.name if o.parent else None,'local',[[round(v,2) for v in r] for r in o.matrix_local], 'pinv', [[round(v,2) for v in r] for r in o.matrix_parent_inverse])
