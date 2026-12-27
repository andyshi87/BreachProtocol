import bpy, sys
sys.path.insert(0, r'G:\AI work\GAME\BreachProtocolUnity\Tools\blender')
import build_mw67_assets as m
arm=bpy.data.objects['DT_FireFlamer_01_3P_HD.ao']
m.build_actions(arm)
arm.animation_data.action=bpy.data.actions['Idle']
bpy.context.scene.frame_set(13)
bpy.context.view_layer.update()
for n in ['RightHand','Weapon_RightHand_Joint','RightForeArm','Head']:
 pb=arm.pose.bones[n]
 print(n, 'head', [round(v,3) for v in (arm.matrix_world @ pb.head)], 'matrixT', [round(v,3) for v in (arm.matrix_world @ pb.matrix).translation])
