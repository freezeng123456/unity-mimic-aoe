"""Two fixed offline cameras, author LOD1/LOD2, original texture material inputs."""
import bpy,json,sys
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'Builds/AssetResearch144/Pine'
args=sys.argv[sys.argv.index('--')+1:];lod=int(args[0]);variant=args[1] if len(args)>1 else 'a';path=OUT/('FirSapling144.blend' if variant=='c' and lod==1 else variant.upper()+'_LOD'+str(lod)+'-review.blend')
bpy.ops.wm.open_mainfile(filepath=str(path))
objects=[o for o in bpy.data.objects if o.type=='MESH' and o.name.startswith('Conifer144_')]
scene=bpy.data.scenes.new('Conifer144 comparison');bpy.context.window.scene=scene
if variant!='a':
 info=json.loads((OUT/('variant-'+variant+'-report.json')).read_text())[0];scale=8.861017227172852/info['boundsBlender']['max'][2]
 for o in objects:o.scale*=scale
for o in objects:scene.collection.objects.link(o);o.hide_render=False;o.hide_set(False)
report=json.loads((OUT/'variant-a-report.json').read_text())[0];low=Vector(report['boundsBlender']['min']);high=Vector(report['boundsBlender']['max']);center=(low+high)*.5
world=bpy.data.worlds.new('Neutral daylight');world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.55,.62,.72,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.45;scene.world=world
for name,offset,power,size in [('Daylight key',(8,-12,15),5000,8),('Soft fill',(-10,6,10),2800,10)]:
 data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;o=bpy.data.objects.new(name,data);scene.collection.objects.link(o);o.location=center+Vector(offset);o.rotation_euler=(center-o.location).to_track_quat('-Z','Y').to_euler()
mesh=bpy.data.meshes.new('Review ground');mesh.from_pydata([(-30,-30,-.02),(30,-30,-.02),(30,30,-.02),(-30,30,-.02)],[],[(0,1,2,3)]);o=bpy.data.objects.new('Review ground',mesh);scene.collection.objects.link(o);mat=bpy.data.materials.new('Neutral gray');mat.diffuse_color=(.18,.20,.19,1);mesh.materials.append(mat)
data=bpy.data.cameras.new('Review camera');camera=bpy.data.objects.new('Review camera',data);scene.collection.objects.link(camera);data.type='ORTHO';data.ortho_scale=11.6;scene.camera=camera
scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=24;scene.cycles.use_denoising=True;scene.cycles.transparent_max_bounces=256;scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=768;scene.render.resolution_y=768;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.view_settings.view_transform='AgX';scene.render.film_transparent=False
for view,offset in [('front',(0,-24,.6)),('rts',(18,-24,26))]:
 camera.location=center+Vector(offset);camera.rotation_euler=(center-camera.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(OUT/(f'author-lod{lod}-{view}.png' if variant=='a' else f'author-{variant}-lod{lod}-{view}.png'));bpy.ops.render.render(write_still=True)
print('CONIFER144_RENDER_PASS',lod,flush=True)
