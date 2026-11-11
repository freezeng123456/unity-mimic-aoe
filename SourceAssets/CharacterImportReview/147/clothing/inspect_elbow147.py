import bpy,json,importlib.util
from pathlib import Path
from mathutils import Vector
P=Path('/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project');O=P/'Builds/AssetResearch147/Clothing'
bpy.ops.wm.open_mainfile(filepath=str(P/'Builds/AssetResearch146/Clothing/JanissaryClothed146.blend'))
spec=importlib.util.spec_from_file_location('poses',P/'SourceAssets/CharacterImportReview/146/apply_unity_pose146.py');mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod);poses=mod.MeasuredPoses(bpy.data.objects['root']);poses.apply('Idle','Common',.5)
rig=bpy.data.objects['root']
print('BONES',[(n,list(rig.matrix_world@rig.pose.bones[n].head)) for n in ['upperarm_r','lowerarm_r','hand_r']])
print('OBJECTS',[(o.name,len(o.data.vertices),[m.name for m in o.data.materials],list(o.dimensions)) for o in bpy.data.objects if o.type=='MESH'])
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True;scene.render.resolution_x=900;scene.render.resolution_y=800;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Elbow diagnostic world');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.25,.28,.3,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.7;scene.view_settings.view_transform='AgX'
target=rig.matrix_world@rig.pose.bones['lowerarm_r'].head;target+=Vector((.03,0,.015))
for name,loc,energy,size in [('Key',(-3,-4,5),450,4),('Fill',(3,-2,3),180,3)]:
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(target-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=.62;cam.location=target+Vector((-3.4,-5.8,1.15));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath=str(O/'diagnostic-idle-elbow146.png');bpy.ops.render.render(write_still=True)
def mat(name,c):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);return m
for name,c in [('Hands_1',(.01,.9,1)),('Janissary146_LongCoat',(.6,.01,.01)),('Janissary146_InnerChest',(.01,.8,.01))]:
 o=bpy.data.objects[name];o.data.materials.clear();o.data.materials.append(mat(name+'Diagnostic',c))
 for p in o.data.polygons:p.material_index=0
scene.render.filepath=str(O/'diagnostic-idle-object-colors146.png');bpy.ops.render.render(write_still=True)
