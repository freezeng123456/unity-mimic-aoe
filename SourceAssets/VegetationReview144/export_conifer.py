"""Promote authored corner UV attributes and export unchanged author LODs.
No decimation, procedural crowns, texture painting or new leaf cards.
"""
import bpy,json,hashlib,struct,sys
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'Builds/AssetResearch144/Pine';SOURCE=OUT/'Source/fir_sapling_medium_1k.blend';RUNTIME=ROOT/'Assets/Frontier/Resources/Environment144'
variant=sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else 'c'
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
for image in bpy.data.images:
 if image.source=='FILE':image.filepath=str(OUT/'Source/textures'/Path(image.filepath).name)
reports=[]
for lod in ((1,2) if variant=='a' else (1,)):
 source=bpy.data.objects[f'fir_sapling_medium_{variant}_LOD{lod}'];mesh=source.data;uv_attr=mesh.attributes['UVMap']
 assert uv_attr.domain=='CORNER' and uv_attr.data_type=='FLOAT_VECTOR'
 scene=bpy.data.scenes.new('Conifer144 LOD'+str(lod));bpy.context.window.scene=scene;parts=[]
 origin=source.matrix_world.translation.copy();origin.z=0
 original_normals=[tuple(n.vector) for n in mesh.corner_normals]
 for role,slots in [('Needles',{1}),('Wood',{0,2})]:
  faces=[p for p in mesh.polygons if p.material_index in slots]
  used=sorted({v for p in faces for v in p.vertices});remap={v:i for i,v in enumerate(used)}
  vertices=[tuple(source.matrix_world@mesh.vertices[v].co-origin) for v in used]
  new=bpy.data.meshes.new('Conifer144_'+role+'_LOD'+str(lod));new.from_pydata(vertices,[],[[remap[v] for v in p.vertices] for p in faces]);new.update()
  uv=new.uv_layers.new(name='UVMap');normals=[];cursor=0
  for src,dst in zip(faces,new.polygons):
   dst.use_smooth=src.use_smooth
   mat=mesh.materials[src.material_index];mapping=next((n for n in mat.node_tree.nodes if n.type=='MAPPING'),None)
   scale=mapping.inputs['Scale'].default_value if mapping else (1,1,1)
   for loop in src.loop_indices:
    co=uv_attr.data[loop].vector;uv.data[cursor].uv=(co.x*scale[0],co.y*scale[1]);cursor+=1
    normals.append(tuple(source.matrix_world.to_3x3().inverted().transposed()@Vector(original_normals[loop])))
  new.normals_split_custom_set(normals);new.calc_tangents(uvmap='UVMap')
  mat=mesh.materials[1 if role=='Needles' else 0].copy();mat.name='Conifer144 '+role
  if role=='Wood':
   for n in mat.node_tree.nodes:
    if n.type=='MAPPING':n.inputs['Scale'].default_value=(1,1,1)
  new.materials.append(mat);obj=bpy.data.objects.new('Conifer144_'+role+'_LOD'+str(lod),new);scene.collection.objects.link(obj);parts.append(obj)
 # Set a stable grounded origin, preserving every relative vertex and dimension.
 bottom=min(v.co.z for o in parts for v in o.data.vertices)
 for o in parts:
  for v in o.data.vertices:v.co.z-=bottom
  o.data.update();o.data.calc_tangents(uvmap='UVMap')
 points=[v.co for o in parts for v in o.data.vertices];low=[min(p[a] for p in points) for a in range(3)];high=[max(p[a] for p in points) for a in range(3)]
 report={'sourceObject':source.name,'authorLOD':lod,'geometryPolicy':'Exact authored vertices/faces/normals grouped by surface; translation to grounded root only. Corner UVMap FLOAT_VECTOR promoted to UV0; original per-material Mapping scale applied once. No decimation.',
 'sourceTriangles':sum(len(p.vertices)-2 for p in mesh.polygons),'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in parts),'boundsBlender':{'min':low,'max':high},'radius':max((p.x*p.x+p.y*p.y)**.5 for p in points),
 'parts':[{'object':o.name,'mesh':o.data.name,'vertices':len(o.data.vertices),'triangles':sum(len(p.vertices)-2 for p in o.data.polygons),'uvMin':[min(l.uv[a] for l in o.data.uv_layers[0].data) for a in range(2)],'uvMax':[max(l.uv[a] for l in o.data.uv_layers[0].data) for a in range(2)]} for o in parts]}
 assert report['triangles']==report['sourceTriangles'] and report['triangles']<=20000
 # Save only the two exported surfaces and their dependent original maps.
 path=OUT/('FirSapling144.blend' if variant=='c' and lod==1 else variant.upper()+'_LOD'+str(lod)+'-review.blend')
 bpy.data.libraries.write(str(path),{scene},fake_user=True,compress=True)
 if variant=='c' and lod==1:
  bpy.ops.object.select_all(action='DESELECT')
  for o in parts:o.select_set(True)
  bpy.context.view_layer.objects.active=parts[0]
  bpy.ops.export_scene.fbx(filepath=str(RUNTIME/'FirSapling144.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,use_mesh_modifiers=True,mesh_smooth_type='OFF',use_tspace=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP',embed_textures=False)
 reports.append(report)
(OUT/('variant-'+variant+'-report.json')).write_text(json.dumps(reports,indent=2))
if variant=='c':(OUT/'export-report.json').write_text(json.dumps(reports,indent=2))
print('CONIFER144_EXPORT',json.dumps(reports),flush=True)
