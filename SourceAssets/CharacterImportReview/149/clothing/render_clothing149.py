"""Diagnostic views only. Preserve final source Blend unchanged."""
import bpy,json,importlib.util
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[4];OUT=P/'Builds/AssetResearch149/Clothing'
bpy.ops.wm.open_mainfile(filepath=str(OUT/'CoureurClothed149.blend'));rig=bpy.data.objects['root']
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True;scene.render.resolution_x=760;scene.render.resolution_y=980;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Review149');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.32,.36,.4,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.35;scene.view_settings.view_transform='AgX'
def area(name,loc,energy,size):
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft key',(-3,-4,5),500,4);area('Cool fill',(3,-2,3),250,3);area('Rim',(1,3,4),500,3)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,.018));ground=bpy.context.object;m=bpy.data.materials.new('Review149Ground');m.diffuse_color=(.14,.155,.16,1);ground.data.materials.append(m)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=2.22
spec=importlib.util.spec_from_file_location('measured146',P/'SourceAssets/CharacterImportReview/146/apply_unity_pose146.py');module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module);measured=module.MeasuredPoses(rig,P/'Builds/AssetResearch149/Motion/target-source-poses.json');receipts=[]
def aim(bone,child,target):
 pb=rig.pose.bones[bone];end=rig.pose.bones[child];v=(rig.matrix_world@end.head)-(rig.matrix_world@pb.head);q=v.rotation_difference(Vector(target).normalized());wm=q.to_matrix().to_4x4()@(rig.matrix_world@pb.matrix);wm.translation=rig.matrix_world@pb.head;pb.matrix=rig.matrix_world.inverted()@wm;bpy.context.view_layer.update()
def pose(kind):
 measured.restore()
 if kind=='neutral':
  for side,s in [('l',1),('r',-1)]:aim('upperarm_'+side,'lowerarm_'+side,(s*.11,.015,-.27));aim('lowerarm_'+side,'hand_'+side,(s*.04,-.045,-.28))
 else:receipts.append(measured.apply(*{'chop':('SourceProbe','80_71-source149',.10),'dig':('SourceProbe','80_05-source149',.55),'hammer':('SourceProbe','80_07-source149',.25),'gather':('SourceProbe','LagunaGather149',.40)}[kind]))
shots=[('neutral-front','neutral',(0,-5,1.3)),('neutral-side','neutral',(5,-.3,1.3)),('neutral-back','neutral',(0,5,1.3)),('actual-chop-raised','chop',(3,-5,1.4)),('actual-dig','dig',(2.5,-5,1.45)),('actual-hammer','hammer',(2.5,-5,1.45)),('actual-gather-bend','gather',(2.5,-5,1.45))]
for name,kind,loc in shots:
 pose(kind);cam.location=loc;cam.rotation_euler=(Vector((0,0,.98))-cam.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(OUT/(name+'.png'));bpy.ops.render.render(write_still=True)
(OUT/'pose-checks.json').write_text(json.dumps({'poseSource':'Builds/AssetResearch149/Motion/target-source-poses.json','note':'Actual measured target 67-bone shared-rig CMU/Laguna labor poses. Neutral arm lowering is an authored presentation pose.','restJointError':measured.rest_error,'frames':receipts},indent=2)+'\n')
print('COUREUR149_RENDERS_PASS')
