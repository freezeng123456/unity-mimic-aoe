"""Fit the licensed börk to the existing head and bind it to the head bone."""
import argparse
import bpy
import hashlib
import json
import sys
from pathlib import Path
from mathutils import Matrix, Vector

ROOT=Path(__file__).resolve().parents[3]
parser=argparse.ArgumentParser()
parser.add_argument('--source',type=Path,default=ROOT/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend')
parser.add_argument('--output',type=Path,default=ROOT/'Builds/AssetResearch146/Headwear')
parser.add_argument('--skip-preview',action='store_true',help='Reuse the existing head-fit views when fitting the same hat to the clothed base')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
out=args.output.resolve();out.mkdir(parents=True,exist_ok=True)
base=args.source.resolve()
hat_folder=ROOT/'Builds/AssetResearch145/JanissaryHat/Prepared'
source_sha=hashlib.sha256(base.read_bytes()).hexdigest()
bpy.ops.wm.open_mainfile(filepath=str(base))
bpy.context.preferences.filepaths.save_version=0
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
head=next(o for o in bpy.data.objects if o.type=='MESH' and o.data.name=='Head_1')
original_head=[tuple(v.co) for v in head.data.vertices]
existing=set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=str(hat_folder/'JanissaryBork145.fbx'))
hat=next(o for o in bpy.data.objects if o not in existing and o.type=='MESH')
hat.name='Janissary Bork'
points=[hat.matrix_world@v.co for v in hat.data.vertices]
inverse=rig.matrix_world.inverted()
offset=Vector((0,.04,1.83))
scale=1.05
hat.parent=rig;hat.matrix_parent_inverse=Matrix.Identity(4);hat.matrix_basis=Matrix.Identity(4)
for v,p in zip(hat.data.vertices,points):
    # Fit the tall source sculpt to the chosen early-eighteenth-century
    # silhouette: preserve the adult head opening, reduce the broad upper
    # flare and excess crown height, and retain the hanging rear cloth.
    q=p.copy()
    if abs(q.x)>.10:q.x=(1 if q.x>0 else -1)*(.10+(abs(q.x)-.10)*.35)
    if q.z>.06:q.z=.06+(q.z-.06)*.52
    v.co=inverse@(q*scale+offset)
hat.data.normals_split_custom_set([(0,0,0)]*len(hat.data.loops))
hat.vertex_groups.clear();group=hat.vertex_groups.new(name='head');group.add(list(range(len(hat.data.vertices))),1,'REPLACE')
modifier=hat.modifiers.new('Rigid headwear follows head','ARMATURE');modifier.object=rig
maps={}
for label in ['Albedo','Normal','Roughness']:
    im=bpy.data.images.load(str(hat_folder/('Bork145'+label+'.png')),check_existing=True)
    im.colorspace_settings.name='sRGB' if label=='Albedo' else 'Non-Color';maps[label]=im
for mat in hat.data.materials:
    name=mat.name;mat.use_nodes=True;n=mat.node_tree.nodes;links=mat.node_tree.links;n.clear()
    shader=n.new('ShaderNodeBsdfPrincipled');output=n.new('ShaderNodeOutputMaterial');links.new(shader.outputs['BSDF'],output.inputs['Surface'])
    if 'brass' in name.lower():
        shader.inputs['Base Color'].default_value=(.42,.25,.07,1);shader.inputs['Metallic'].default_value=.8;shader.inputs['Roughness'].default_value=.38
    else:
        shader.inputs['Sheen Weight'].default_value=.25
        for label,image in maps.items():
            node=n.new('ShaderNodeTexImage');node.image=image
            if label=='Normal':
                normal=n.new('ShaderNodeNormalMap');links.new(node.outputs['Color'],normal.inputs['Color']);links.new(normal.outputs['Normal'],shader.inputs['Normal'])
            else:links.new(node.outputs['Color'],shader.inputs['Base Color' if label=='Albedo' else 'Roughness'])
for im in bpy.data.images:
    if im.source=='FILE' and im.filepath:im.filepath=bpy.path.abspath(im.filepath)
assert original_head==[tuple(v.co) for v in head.data.vertices]
for other in list(bpy.data.objects):
    if other not in existing and other!=hat:bpy.data.objects.remove(other,do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'JanissaryHeadwear146.blend'),relative_remap=True)

# Actual evaluated head rotation: every hat vertex must follow the same bone
# transform. Skin and texture data of the head remain unchanged.
deps=bpy.context.evaluated_depsgraph_get()
def evaluated_points(obj):
    deps.update();ev=obj.evaluated_get(deps);mesh=ev.to_mesh()
    pts=[ev.matrix_world@v.co for v in mesh.vertices];ev.to_mesh_clear();return pts
rest=evaluated_points(hat)
bone=rig.pose.bones['head'];mode=bone.rotation_mode;old=bone.matrix_basis.copy()
rest_head_world=rig.matrix_world@bone.matrix
bone.rotation_mode='XYZ';bone.rotation_euler.z=.35
rotated=evaluated_points(hat)
head_delta=(rig.matrix_world@bone.matrix)@rest_head_world.inverted()
rigid_error=max((new-(head_delta@old_point)).length for old_point,new in zip(rest,rotated))
assert rigid_error<.00001
bone.matrix_basis=old;bone.rotation_mode=mode
deps.update()
movement=max((a-b).length for a,b in zip(rest,rotated))
assert movement>.03
report={'source':str(base.relative_to(ROOT)),'sourceSha256':source_sha,'hatSourceSha256':hashlib.sha256((hat_folder/'JanissaryBork145.fbx').read_bytes()).hexdigest(),'headGeometryUnchanged':True,'bone':'head','scale':scale,'offsetMeters':list(offset),'fitting':'Preserve +/-0.10m head opening; compress outer flare to35%, crown above0.06m to52%; recalculate surface normals. Original hat topology and UV retained.','vertices':len(hat.data.vertices),'headRotationRadians':.35,'maxHatVertexMovementMeters':movement,'maxRigidAttachmentErrorMeters':rigid_error,'productionInstalled':False}
(out/'headwear-fit.json').write_text(json.dumps(report,indent=2)+'\n')
if args.skip_preview:
    assert hashlib.sha256(base.read_bytes()).hexdigest()==source_sha
    print('HEADWEAR146_FIT',json.dumps(report))
    raise SystemExit(0)

# Cropped head-only fit inspection; the incomplete authoring base is not
# presented as a dressed or playable character.
for ob in bpy.data.objects:
    if ob.type=='MESH' and ob not in (hat,head) and 'Eyeball' not in ob.name:ob.hide_render=True
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=32
scene.render.threads_mode='FIXED';scene.render.threads=2
scene.world=bpy.data.worlds.new('Neutral fit world');scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.15,.18,.22,1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.7
scene.view_settings.view_transform='AgX';target=Vector((0,.01,1.89))
for loc,power in [((1,-2,1.5),170),((-1,-.5,.5),80),((0,1,1),100)]:
    data=bpy.data.lights.new('Soft light','AREA');data.energy=power;data.shape='DISK';data.size=1.5
    light=bpy.data.objects.new('Soft light',data);scene.collection.objects.link(light);light.location=target+Vector(loc)
    light.rotation_euler=(target-light.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('Headwear fit');data.type='ORTHO';data.ortho_scale=.70
camera=bpy.data.objects.new('Headwear fit',data);scene.collection.objects.link(camera);scene.camera=camera
scene.render.resolution_x=640;scene.render.resolution_y=640;scene.render.resolution_percentage=100
for name,loc in [('front',(0,-2,.06)),('side',(2,0,.06))]:
    camera.location=target+Vector(loc);camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(out/('headwear-fit-'+name+'.png'));bpy.ops.render.render(write_still=True)
assert hashlib.sha256(base.read_bytes()).hexdigest()==source_sha
print('HEADWEAR146_FIT',json.dumps(report))
