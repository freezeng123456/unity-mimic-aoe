"""Orthographic 3D cluster baking, preserving original images and UV islands."""
import bpy,bmesh,json,sys
from pathlib import Path
from collections import defaultdict
from mathutils import Matrix,Vector

out=Path(sys.argv[sys.argv.index('--')+1]).resolve();out.mkdir(parents=True,exist_ok=True)
project=Path.cwd(); previous=project/'Builds/AssetResearch141/Trees'
frames=json.loads((previous/'Baked/leaf-clusters-atlas.json').read_text())['frames']
source_material=bpy.data.materials['tree_small_02_leaves']
source_images=[n.image for n in source_material.node_tree.nodes if n.type=='TEX_IMAGE' and n.image]
images={tag:next(i for i in source_images if tag in i.name) for tag in ('_diff','_alpha','_nor')}

def islands(mesh):
 uv=mesh.uv_layers.active.data; edges=defaultdict(list)
 for face in mesh.polygons:
  p=[(mesh.loops[i].vertex_index,tuple(round(x,5) for x in uv[i].uv)) for i in face.loop_indices]
  for a,b in zip(p,p[1:]+p[:1]):edges[tuple(sorted((a,b)))].append(face.index)
 neighbors=defaultdict(set)
 for fs in edges.values():
  for f in fs:neighbors[f].update(fs)
 remaining=set(range(len(mesh.polygons))); result=[]
 while remaining:
  todo=[remaining.pop()]; found=[]
  while todo:
   f=todo.pop();found.append(f)
   for n in neighbors[f]:
    if n in remaining:remaining.remove(n);todo.append(n)
  result.append(found)
 return result

def bake_material(mode):
 mat=bpy.data.materials.new('142 '+mode+' bake');mat.use_nodes=True
 ns,ls=mat.node_tree.nodes,mat.node_tree.links;ns.clear()
 color=ns.new('ShaderNodeTexImage');color.image=images['_diff']
 alpha=ns.new('ShaderNodeTexImage');alpha.image=images['_alpha']
 emission=ns.new('ShaderNodeEmission');transparent=ns.new('ShaderNodeBsdfTransparent')
 mix=ns.new('ShaderNodeMixShader');output=ns.new('ShaderNodeOutputMaterial')
 if mode=='Albedo':ls.new(color.outputs['Color'],emission.inputs['Color'])
 else:
  tex=ns.new('ShaderNodeTexImage');tex.image=images['_nor']
  normal=ns.new('ShaderNodeNormalMap');ls.new(tex.outputs['Color'],normal.inputs['Color'])
  separate=ns.new('ShaderNodeSeparateXYZ');ls.new(normal.outputs['Normal'],separate.inputs[0])
  sign=ns.new('ShaderNodeMath');sign.operation='SIGN';ls.new(separate.outputs['Z'],sign.inputs[0])
  orient=ns.new('ShaderNodeVectorMath');orient.operation='SCALE'
  ls.new(normal.outputs['Normal'],orient.inputs[0]);ls.new(sign.outputs[0],orient.inputs['Scale'])
  scale=ns.new('ShaderNodeVectorMath');scale.operation='SCALE';scale.inputs['Scale'].default_value=.5
  ls.new(orient.outputs[0],scale.inputs[0])
  shift=ns.new('ShaderNodeVectorMath');shift.operation='ADD';shift.inputs[1].default_value=(.5,.5,.5)
  ls.new(scale.outputs[0],shift.inputs[0]);ls.new(shift.outputs[0],emission.inputs['Color'])
 ls.new(alpha.outputs['Color'],mix.inputs[0]);ls.new(transparent.outputs[0],mix.inputs[1])
 ls.new(emission.outputs[0],mix.inputs[2]);ls.new(mix.outputs[0],output.inputs['Surface'])
 return mat

assignments={}; audit={}
for letter in 'abcd':
 source=bpy.data.objects['tree_small_02_leaves_'+letter+'_LOD1'];mesh=source.data
 fs=[f for f in frames if f['letter']==letter];normals=[Vector(f['normal']) for f in fs]
 assign={}; counts=[0,0]
 for island in islands(mesh):
  scores=[sum(mesh.polygons[p].area*abs(mesh.polygons[p].normal.dot(n)) for p in island) for n in normals]
  chosen=0 if scores[0]>=scores[1] else 1
  counts[chosen]+=1
  for p in island:assign[p]=chosen
 assignments[letter]=assign;audit[letter]={'islands_per_card':counts,'source_faces':len(mesh.polygons)}

for candidate in ('A_Lighting','B_Complementary'):
 scene=bpy.data.scenes.new(candidate+' atlas');bpy.context.window.scene=scene
 scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=24
 scene.cycles.transparent_max_bounces=48;scene.render.film_transparent=True
 scene.render.resolution_x=2048;scene.render.resolution_y=1024;scene.render.resolution_percentage=100
 scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA';scene.render.image_settings.color_depth='8'
 objects=[]
 for frame in frames:
  source=bpy.data.objects[frame['source_object']];data=source.data.copy()
  if candidate=='B_Complementary':
   bm=bmesh.new();bm.from_mesh(data);bm.faces.ensure_lookup_table()
   remove=[f for f in bm.faces if assignments[frame['letter']][f.index]!=frame['view']]
   bmesh.ops.delete(bm,geom=remove,context='FACES');bm.to_mesh(data);bm.free()
  obj=bpy.data.objects.new(candidate+' '+frame['letter']+str(frame['view']),data)
  basis=Matrix((frame['u'],frame['v'],frame['normal']));scale=frame['extent']
  transform=basis.to_4x4()
  for a in range(3):
   for b in range(3):transform[a][b]/=scale
  column=frame['uv_min'][0]*4;row=frame['uv_min'][1]*2
  transform.translation=Vector((column+.5,row+.5,0))-(basis@Vector(frame['center']))/scale
  obj.matrix_world=transform;scene.collection.objects.link(obj);objects.append(obj)
 camera_data=bpy.data.cameras.new('Atlas camera');camera=bpy.data.objects.new('Atlas camera',camera_data)
 scene.collection.objects.link(camera);camera.location=(2,1,10);camera.rotation_euler=(0,0,0)
 camera_data.type='ORTHO';camera_data.sensor_fit='HORIZONTAL';camera_data.ortho_scale=4;scene.camera=camera
 dest=out/candidate;dest.mkdir(exist_ok=True)
 for mode in ('Albedo','Normal'):
  mat=bake_material(mode)
  for obj in objects:
   obj.data.materials.clear();obj.data.materials.append(mat)
   for p in obj.data.polygons:p.material_index=0
  scene.view_settings.view_transform='Standard' if mode=='Albedo' else 'Raw';scene.view_settings.look='None'
  scene.view_settings.exposure=0;scene.view_settings.gamma=1
  scene.render.filepath=str(dest/('Leaf'+mode+'.png'));bpy.ops.render.render(write_still=True,scene=scene.name)
(out/'bake-report.json').write_text(json.dumps({'source':bpy.data.filepath,'frames':frames,'resolution':[2048,1024],
 'normal_convention':'OpenGL tangent, +Y, original detail normals transformed into card basis; facing hemisphere',
 'partition':audit,'source_images_changed':False,'bake':'Cycles orthographic source mesh/UV albedo-alpha and tangent normals'},indent=2))
print('TREE142_ATLASES_PASS',audit,flush=True)
