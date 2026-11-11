"""Read the exported FBX and render its baked maps in a fresh Blender scene."""
import bpy
import hashlib
import json
import math
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Builds/AssetResearch145/JanissaryHat/Prepared'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(OUT/'JanissaryBork145.fbx'))
meshes = [o for o in bpy.data.objects if o.type=='MESH' and len(o.data.vertices)]
assert len(meshes)==1
obj=meshes[0]; mesh=obj.data; mesh.calc_loop_triangles()
assert len(mesh.loop_triangles)==4935 and len(mesh.materials)==2
uv=mesh.uv_layers.active
assert uv and all(math.isfinite(c) for u in uv.data for c in u.uv)
assert all(math.isfinite(c) for v in mesh.vertices for c in v.co)
maps={}
for label,size in [('Albedo',1024),('Normal',1024),('Roughness',512)]:
    im=bpy.data.images.load(str(OUT/('Bork145'+label+'.png')))
    assert list(im.size)==[size,size]
    im.colorspace_settings.name='sRGB' if label=='Albedo' else 'Non-Color'
    maps[label]=im
for mat in mesh.materials:
    name=mat.name
    mat.use_nodes=True; n=mat.node_tree.nodes; links=mat.node_tree.links; n.clear()
    output=n.new('ShaderNodeOutputMaterial'); shader=n.new('ShaderNodeBsdfPrincipled')
    links.new(shader.outputs['BSDF'],output.inputs['Surface'])
    shader.inputs['Metallic'].default_value=.8 if 'brass' in name.lower() else 0
    if 'brass' in name.lower():
        # A small solid metal ornament uses its uniform material, without the
        # cloth atlas's sub-pixel islands or a nonexistent fabric normal detail.
        shader.inputs['Base Color'].default_value=(.42,.25,.07,1)
        shader.inputs['Roughness'].default_value=.38
        continue
    if 'brass' not in name.lower(): shader.inputs['Sheen Weight'].default_value=.25
    for label,image in maps.items():
        node=n.new('ShaderNodeTexImage');node.image=image
        if label=='Normal':
            normal=n.new('ShaderNodeNormalMap');links.new(node.outputs['Color'],normal.inputs['Color']);links.new(normal.outputs['Normal'],shader.inputs['Normal'])
        else: links.new(node.outputs['Color'],shader.inputs['Base Color' if label=='Albedo' else 'Roughness'])

scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24
scene.render.threads_mode='FIXED';scene.render.threads=2
scene.world=bpy.data.worlds.new('Neutral review world');scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.15,.18,.22,1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.7
scene.view_settings.view_transform='AgX'
center=sum((obj.matrix_world@Vector(v) for v in obj.bound_box),Vector())/8
for loc,power in [((1,-1.5,1.5),150),((-1,-.5,.5),90),((0,1,1.2),100)]:
    data=bpy.data.lights.new('Soft light','AREA');data.energy=power;data.shape='DISK';data.size=1.5
    light=bpy.data.objects.new('Soft light',data);scene.collection.objects.link(light)
    light.location=Vector(loc)+center;light.rotation_euler=(center-light.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('Readback camera');data.type='ORTHO';data.ortho_scale=.68
cam=bpy.data.objects.new('Readback camera',data);scene.collection.objects.link(cam);scene.camera=cam
cam.location=Vector((0,-2,.24))+center;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
scene.render.resolution_x=640;scene.render.resolution_y=640;scene.render.resolution_percentage=100
scene.render.filepath=str(OUT/'fbx-readback-front.png');bpy.ops.render.render(write_still=True)
files=['JanissaryBork145.fbx','JanissaryBork145.blend','Bork145Albedo.png','Bork145Normal.png','Bork145Roughness.png','fbx-readback-front.png']
report={'triangles':len(mesh.loop_triangles),'vertices':len(mesh.vertices),'materials':[m.name for m in mesh.materials],'uvFinite':True,'geometryFinite':True,'bakedMapsDecodedAndBoundToFelt':True,'brassMaterial':{'baseColorLinear':[.42,.25,.07],'metallic':.8,'roughness':.38,'usesClothAtlas':False},'render':'fbx-readback-front.png','files':[{'path':f,'bytes':(OUT/f).stat().st_size,'sha256':hashlib.sha256((OUT/f).read_bytes()).hexdigest()} for f in files]}
(OUT/'fbx-readback.json').write_text(json.dumps(report,indent=2)+'\n')
print('HAT145_FBX_READBACK_PASS',json.dumps(report))
