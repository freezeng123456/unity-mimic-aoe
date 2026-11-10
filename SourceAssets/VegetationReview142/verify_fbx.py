import bpy,json,sys,math
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]).resolve();result=[]
for candidate,expected in [('A_Lighting',13251),('B_Complementary',11933)]:
 if not (root/candidate/'TreeSmall02_142.fbx').is_file():continue
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 file=root/candidate/'TreeSmall02_142.fbx';bpy.ops.import_scene.fbx(filepath=str(file))
 meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
 triangles=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes)
 assert triangles==expected and len(meshes)==3
 assert all(o.data.uv_layers.active for o in meshes)
 uv_records=[]
 for o in meshes:
  uv=o.data.uv_layers[0]
  lo=[min(c.uv[i] for c in uv.data) for i in range(2)];hi=[max(c.uv[i] for c in uv.data) for i in range(2)]
  assert all(hi[i]-lo[i]>.1 for i in range(2)),o.name+' has degenerate UV0'
  o.data.calc_tangents(uvmap=uv.name)
  nonzero_tangents=sum(loop.tangent.length>.9 for loop in o.data.loops)
  assert nonzero_tangents>0,o.name+' has no usable tangents'
  uv_records.append({'object':o.name,'mesh':o.data.name,'uv0_name':uv.name,'uv0_min':lo,'uv0_max':hi,
   'nonzero_tangent_loops':nonzero_tangents,'total_loops':len(o.data.loops)})
 points=[o.matrix_world@Vector(p) for o in meshes for p in o.bound_box]
 assert all(math.isfinite(v) for o in meshes for p in o.data.vertices for v in p.co)
 result.append({'file':str(file),'meshes':len(meshes),'triangles':triangles,'uv_present_on_all_meshes':True,
 'bounds_min':[min(p[i] for p in points) for i in range(3)],'bounds_max':[max(p[i] for p in points) for i in range(3)],
 'mesh_names':[o.name for o in meshes],'material_names':[m.name for o in meshes for m in o.data.materials],'uv0_readback':uv_records})
(root/'fbx-readback.json').write_text(json.dumps(result,indent=2));print('FBX_READBACK_PASS',result,flush=True)
