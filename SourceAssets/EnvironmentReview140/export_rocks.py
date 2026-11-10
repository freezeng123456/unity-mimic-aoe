import bpy, json, os, sys
from pathlib import Path
from mathutils import Matrix
args=sys.argv[sys.argv.index('--')+1:]
source=Path(args[0]);output=Path(args[1]);report=Path(args[2])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(source))
meshes=[]
for obj in bpy.data.objects:
 if obj.type=='MESH':
  count=sum(len(p.vertices)-2 for p in obj.data.polygons)
  meshes.append((obj,count))
print('SOURCE_MESHES',[(o.name,o.data.name,n) for o,n in meshes],flush=True)
chosen=[];records=[]
for wanted,name in [(5000,'RockA_Low'),(10589,'RockB_Low')]:
 candidates=[(o,n) for o,n in meshes if n==wanted]
 if len(candidates)!=1:raise RuntimeError('Ambiguous source triangle count '+str(wanted))
 obj,count=candidates[0]
 bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
 original=obj.name
 # Apply authored placement into the geometry before making a standalone mesh.
 obj.data.transform(obj.matrix_world);obj.matrix_world=Matrix.Identity(4)
 modifier=obj.modifiers.new('Game LOD collapse','DECIMATE');modifier.ratio=2000/count;modifier.use_collapse_triangulate=True
 bpy.ops.object.modifier_apply(modifier=modifier.name)
 tri=obj.modifiers.new('Triangulate','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=tri.name)
 obj.name=name;obj.data.name=name
 obj.data.update()
 chosen.append(obj)
 records.append({'source_object':original,'source_triangles':count,'output_name':name,'triangles':len(obj.data.polygons),'vertices':len(obj.data.vertices),'uv_layers':len(obj.data.uv_layers)})
bpy.ops.object.select_all(action='DESELECT')
for obj in chosen:obj.select_set(True)
output.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(output),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,global_scale=1,bake_anim=False,use_mesh_modifiers=True,mesh_smooth_type='FACE',path_mode='STRIP',add_leaf_bones=False)
report.write_text(json.dumps({'source':str(source),'output':str(output),'meshes':records},indent=2))
print('ROCK_EXPORT140_PASS',records,flush=True)
