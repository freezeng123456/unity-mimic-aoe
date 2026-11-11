import bpy,json,hashlib,sys
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Builds/AssetResearch145/BarbarossaRepair';SRC=ROOT/'Builds/AssetResearch144/Barbarossa/original/source/model.glb'
assert hashlib.sha256(SRC.read_bytes()).hexdigest()=='4e55ddc98b458536cfbf60e0ffa050b1f15615de33d4d65f41730241e870873b'
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.preferences.filepaths.save_version=0;bpy.ops.import_scene.gltf(filepath=str(SRC))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=24;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=scene.render.resolution_y=768;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.view_settings.view_transform='AgX'
world=bpy.data.worlds.new('Neutral review');world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.27,.3,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.6;scene.world=world
for n,loc,power in [('Key',(-2,-3,3),1000),('Fill',(3,-1,2),650),('Rim',(1,3,2),850)]:
 data=bpy.data.lights.new(n,'AREA');data.energy=power;data.size=2;o=bpy.data.objects.new(n,data);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('Contact inspection');camera=bpy.data.objects.new('Contact inspection',data);scene.collection.objects.link(camera);scene.camera=camera;data.type='ORTHO';data.ortho_scale=.75;target=Vector((.22,-.07,.29))
for name,loc in [('original-contact-front',(.3,-2,.4)),('original-contact-left',(2,-.5,.4)),('original-contact-top',(.2,-.2,2))]:
 camera.location=loc;camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(OUT/(name+'.png'));bpy.ops.render.render(write_still=True)
print('CONTACT145_INSPECT_OK')
