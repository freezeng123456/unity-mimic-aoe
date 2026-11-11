"""Bake new clothes to one portable atlas and export the fitted character."""
import argparse
import bpy
import hashlib
import json
import numpy as np
import os
import sys
from pathlib import Path

ROOT=Path(__file__).resolve().parents[3]
parser=argparse.ArgumentParser()
parser.add_argument('--source',type=Path,required=True)
parser.add_argument('--output',type=Path,default=ROOT/'Builds/AssetResearch149/Character')
parser.add_argument('--family',default='Coureur149',help='Clothing object prefix and exported file stem')
parser.add_argument('--team-mask-material',action='append',default=[],help='Exact material names included in the team tint mask')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
source=args.source.resolve();out=args.output.resolve();out.mkdir(parents=True,exist_ok=True)
family=args.family
textures=out/'Textures';textures.mkdir(exist_ok=True)
source_sha=hashlib.sha256(source.read_bytes()).hexdigest()
bpy.ops.wm.open_mainfile(filepath=str(source));bpy.context.preferences.filepaths.save_version=0
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
clothes=[o for o in bpy.data.objects if o.type=='MESH' and o.name.startswith(family+'_')]
assert clothes and all(o.data.uv_layers.get('AtlasUV149') for o in clothes)
head=bpy.data.objects['Head_1'];head_before=[tuple(v.co) for v in head.data.vertices]
bpy.ops.object.select_all(action='DESELECT')
for ob in clothes:ob.select_set(True)
bpy.context.view_layer.objects.active=max(clothes,key=lambda o:len(o.data.vertices))
bpy.ops.object.join();body=bpy.context.object;body.name=family+'_Clothing';mesh=body.data
expected_meshes={'Head_1','Hands_1','Eyeball1_1',family+'_Clothing'}
assert {o.name for o in bpy.data.objects if o.type=='MESH'}==expected_meshes, 'Unexpected helper mesh in export'
mesh.uv_layers.active_index=mesh.uv_layers.find('AtlasUV149')
mesh.uv_layers.active.active_render=True
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=16
scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.bake.use_selected_to_active=False;scene.render.bake.margin=16
scene.render.bake.use_clear=True
original_materials=list(dict.fromkeys(mesh.materials))
assert set(args.team_mask_material)<=set(mat.name for mat in original_materials), 'Unknown team mask material'

def bake(label,size,property_name=None,normal=False):
    im=bpy.data.images.new(family+'_'+label,width=size,height=size,alpha=False)
    im.colorspace_settings.name='sRGB' if label=='Albedo' else 'Non-Color'
    restores=[]
    for mat in original_materials:
        n=mat.node_tree.nodes;links=mat.node_tree.links
        target=n.new('ShaderNodeTexImage');target.image=im;n.active=target
        if not normal:
            shader=next(x for x in n if x.type=='BSDF_PRINCIPLED')
            output=next(x for x in n if x.type=='OUTPUT_MATERIAL' and x.is_active_output)
            connection=output.inputs['Surface'].links[0].from_socket
            emission=n.new('ShaderNodeEmission')
            if label=='TeamMask':
                value=1 if mat.name in args.team_mask_material else 0
                emission.inputs['Color'].default_value=(value,value,value,1)
            else:
                value=shader.inputs[property_name]
                if value.is_linked:links.new(value.links[0].from_socket,emission.inputs['Color'])
                else:
                    v=value.default_value
                    emission.inputs['Color'].default_value=(v,v,v,1) if isinstance(v,(float,int)) else v
            links.new(emission.outputs[0],output.inputs['Surface']);restores.append((mat,output,connection,emission))
    bpy.ops.object.bake(type='NORMAL' if normal else 'EMIT')
    for mat,output,connection,emission in restores:
        mat.node_tree.links.new(connection,output.inputs['Surface']);mat.node_tree.nodes.remove(emission)
    if label in ['Albedo','Normal','TeamMask']:
        im.filepath_raw=str(textures/(family+'_'+label+'.png'));im.save()
    return im

albedo=bake('Albedo',2048,'Base Color')
normal=bake('Normal',2048,normal=True)
metal=bake('Metal',1024,'Metallic');rough=bake('Roughness',1024,'Roughness')
m=np.empty(len(metal.pixels),dtype=np.float32);metal.pixels.foreach_get(m)
r=np.empty(len(rough.pixels),dtype=np.float32);rough.pixels.foreach_get(r)
packed=np.zeros_like(m).reshape((-1,4));packed[:,0]=m.reshape((-1,4))[:,0];packed[:,3]=1-r.reshape((-1,4))[:,0]
smooth=bpy.data.images.new(family+'_MetalSmooth',width=1024,height=1024,alpha=True)
smooth.colorspace_settings.name='Non-Color';smooth.pixels.foreach_set(packed.reshape(-1));smooth.filepath_raw=str(textures/(family+'_MetalSmooth.png'));smooth.save()
if args.team_mask_material:bake('TeamMask',1024)
# Packing is complete; avoid retaining generated temporary bake buffers in Blend.
for mat_source in original_materials:
    for node in list(mat_source.node_tree.nodes):
        if node.type=='TEX_IMAGE' and node.image in (metal,rough):mat_source.node_tree.nodes.remove(node)
bpy.data.images.remove(metal);bpy.data.images.remove(rough)
mat=bpy.data.materials.new(family+' ClothingAtlas');mat.use_nodes=True
n=mat.node_tree.nodes;links=mat.node_tree.links;shader=n.get('Principled BSDF')
for label,im in [('Albedo',albedo),('Normal',normal),('MetalSmooth',smooth)]:
    node=n.new('ShaderNodeTexImage');node.image=im
    if label=='Albedo':links.new(node.outputs['Color'],shader.inputs['Base Color'])
    elif label=='Normal':
        convert=n.new('ShaderNodeNormalMap');links.new(node.outputs['Color'],convert.inputs['Color']);links.new(convert.outputs['Normal'],shader.inputs['Normal'])
    else:
        separate=n.new('ShaderNodeSeparateColor');links.new(node.outputs['Color'],separate.inputs['Color']);links.new(separate.outputs['Red'],shader.inputs['Metallic'])
        invert=n.new('ShaderNodeMath');invert.operation='SUBTRACT';invert.inputs[0].default_value=1;links.new(node.outputs['Alpha'],invert.inputs[1]);links.new(invert.outputs[0],shader.inputs['Roughness'])
mesh.materials.clear();mesh.materials.append(mat)
for face in mesh.polygons:face.material_index=0
for uv in list(mesh.uv_layers):
    if uv.name!='AtlasUV149':mesh.uv_layers.remove(uv)
assert head_before==[tuple(v.co) for v in head.data.vertices]
for im in bpy.data.images:
    if im.source=='FILE' and im.filepath:im.filepath=bpy.path.abspath(im.filepath)
bpy.ops.object.select_all(action='DESELECT')
for ob in bpy.data.objects:
    if ob.type in {'MESH','ARMATURE'}:ob.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/(family+'.fbx')),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=True,axis_forward='-Z',axis_up='Y',path_mode='AUTO')
for im in bpy.data.images:
    if im.source=='FILE' and im.filepath:im.filepath='//'+os.path.relpath(bpy.path.abspath(im.filepath),out)
bpy.ops.wm.save_as_mainfile(filepath=str(out/(family+'.blend')),relative_remap=False)
parts=[]
for ob in bpy.data.objects:
    if ob.type!='MESH':continue
    ob.data.calc_loop_triangles()
    parts.append({'name':ob.name,'triangles':len(ob.data.loop_triangles),'vertices':len(ob.data.vertices),'materials':[x.name for x in ob.data.materials],'uv':[x.name for x in ob.data.uv_layers]})
assert hashlib.sha256(source.read_bytes()).hexdigest()==source_sha
report={'source':str(source.relative_to(ROOT)),'sourceSha256':source_sha,'sourceUnchanged':True,'headGeometryUnchanged':True,'bones':len(rig.data.bones),'parts':parts,'triangles':sum(p['triangles'] for p in parts),'clothesAtlasSize':[2048,2048],'metalSmoothSize':[1024,1024],'packedChannels':'R=metallic A=smoothness','status':'EXPORTED_REQUIRES_UNITY_VISUAL_REVIEW'}
(out/'export-report.json').write_text(json.dumps(report,indent=2)+'\n')
print(family.upper()+'_EXPORTED',json.dumps(report))
