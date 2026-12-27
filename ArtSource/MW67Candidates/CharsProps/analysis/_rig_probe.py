import bpy
arm=bpy.data.objects.get('DT_FireFlamer_01_3P_HD.ao')
for n in ['Hips','Spine','Spine1','Spine2','Neck','Head','RightShoulder','RightArm','RightForeArm','RightHand','LeftShoulder','LeftArm','LeftForeArm','LeftHand','RightUpLeg','RightLeg','RightFoot','LeftUpLeg','LeftLeg','LeftFoot']:
 b=arm.data.bones.get(n)
 if b:
  h=arm.matrix_world@b.head_local; t=arm.matrix_world@b.tail_local
  m=b.matrix_local.to_3x3()
  print(n, 'head', [round(x,3) for x in h], 'tail', [round(x,3) for x in t], 'X', [round(x,2) for x in m.col[0]], 'Y', [round(x,2) for x in m.col[1]], 'Z', [round(x,2) for x in m.col[2]])
