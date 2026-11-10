"""Two causal leaf-material/coverage candidates; source layout and wood stay fixed."""
import bpy,json,sys
import numpy as np
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from wood_uv import promote_branch_uv
root=Path(sys.argv[sys.argv.index('--')+1]).resolve();root.mkdir(exist_ok=True)
project=Path.cwd();previous=project/'Builds/AssetResearch141/Trees'
author=bpy.data.materials['tree_small_02_leaves']
with bpy.data.libraries.load(str(previous/'Derived/TreeSmall02Cards141.blend'),link=False) as (source,dest):
 dest.objects=['Tree141_BakedLeaves','Tree141_Branches','Tree141_Trunk']
originals={obj.name:obj for obj in dest.objects}

def trim_transparent_rectangles(source,image):
 """Tighten card geometry to baked coverage, without changing texture pixels."""
 width,height=image.size;pixels=np.empty(width*height*4,dtype=np.float32);image.pixels.foreach_get(pixels)
 alpha=pixels.reshape(height,width,4)[:,:,3];bounds={}
 for row in range(2):
  for column in range(4):
   y,x=np.nonzero(alpha[row*height//2:(row+1)*height//2,column*width//4:(column+1)*width//4]>.01)
   bounds[(column,row)]=None if not len(x) else (
    max(0,int(x.min())-2)/(width//4),max(0,int(y.min())-2)/(height//2),
    min(width//4,int(x.max())+3)/(width//4),min(height//2,int(y.max())+3)/(height//2))
 vertices,faces,uvs=[],[],[];area_before=area_after=0.0;skipped=0
 uv_data=source.uv_layers.active.data
 for face in source.polygons:
  original_uv=[uv_data[i].uv for i in face.loop_indices]
  lo,hi=original_uv[0],original_uv[2]
  column=int(round(lo.x*4));row=int(round(lo.y*2));box=bounds[(column,row)]
  area_before+=face.area
  if box is None:skipped+=1;continue
  p=[source.vertices[v].co for v in face.vertices];du,dv=p[1]-p[0],p[3]-p[0]
  x0,y0,x1,y1=box;corners=[(x0,y0),(x1,y0),(x1,y1),(x0,y1)]
  first=len(vertices);vertices.extend(tuple(p[0]+du*x+dv*y) for x,y in corners)
  faces.append(tuple(range(first,first+4)));uvs.extend((lo.x+(hi.x-lo.x)*x,lo.y+(hi.y-lo.y)*y) for x,y in corners)
  area_after+=face.area*(x1-x0)*(y1-y0)
 mesh=bpy.data.meshes.new('142 coverage fitted cards');mesh.from_pydata(vertices,[],faces)
 layer=mesh.uv_layers.new(name='UVMap')
 for i,uv in enumerate(uvs):layer.data[i].uv=uv
 return mesh,{'empty_cards_removed':skipped,'card_rectangle_area_before':area_before,
              'card_rectangle_area_after':area_after,'rectangle_area_reduction':1-area_after/area_before,
              'coverage_padding_pixels':2,'image_pixels_changed':False}

records=[]
for candidate in ('A_Lighting','B_Complementary'):
 scene=bpy.data.scenes.new('Tree142 '+candidate);bpy.context.window.scene=scene
 collection=bpy.data.collections.new('tree_small_02_142_'+candidate);scene.collection.children.link(collection)
 material=author.copy();material.name='Tree142 '+candidate+' original leaf lighting'
 ns,ls=material.node_tree.nodes,material.node_tree.links
 group=next(n for n in ns if n.type=='GROUP')
 textures=root/'Textures'/candidate
 albedo=bpy.data.images.load(str(textures/'LeafAlbedo.png'),check_existing=True)
 normal=bpy.data.images.load(str(textures/'LeafNormal.png'),check_existing=True);normal.colorspace_settings.name='Non-Color'
 for n in list(ns):
  if n.type=='TEX_IMAGE':ns.remove(n)
 color=ns.new('ShaderNodeTexImage');color.image=albedo
 normal_node=ns.new('ShaderNodeTexImage');normal_node.image=normal
 ls.new(color.outputs['Color'],group.inputs['Diffuse']);ls.new(normal_node.outputs['Color'],group.inputs['Normal'])
 cutout=ns.new('ShaderNodeMath');cutout.operation='GREATER_THAN';cutout.inputs[1].default_value=.35
 ls.new(color.outputs['Alpha'],cutout.inputs[0]);ls.new(cutout.outputs[0],group.inputs['Alpha'])
 group.inputs['Rough'].default_value=(.85,.85,.85,1)
 objs=[]
 for name,source in originals.items():
  obj=source.copy();obj.data=source.data.copy();obj.name=name.replace('141','142')+'_'+candidate
  obj.hide_viewport=False;obj.hide_render=False;collection.objects.link(obj);objs.append(obj)
  if 'Leaves' in name:
   obj.data,trim_report=trim_transparent_rectangles(source.data,albedo)
   obj.data.materials.clear();obj.data.materials.append(material)
  elif 'Branches' in name:
   promote_branch_uv(obj.data)
 out=root/candidate;out.mkdir(exist_ok=True)
 bpy.ops.object.select_all(action='DESELECT')
 for obj in objs:obj.select_set(True)
 bpy.context.view_layer.objects.active=objs[0]
 bpy.data.libraries.write(str(out/'TreeSmall02_142.blend'),{scene},path_remap='ABSOLUTE',compress=True)
 bpy.ops.export_scene.fbx(filepath=str(out/'TreeSmall02_142.fbx'),use_selection=True,object_types={'MESH'},
  axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,use_mesh_modifiers=True,
  mesh_smooth_type='FACE',use_tspace=True,path_mode='STRIP',add_leaf_bones=False)
 tri=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in objs)
 assert tri<=20000
 records.append({'candidate':candidate,'triangles':tri,'vertices':sum(len(o.data.vertices) for o in objs),
  'original_gn_instances':2438,'maximum_cards_per_instance':2,'coverage_geometry':trim_report,
  'collection':collection.name,'normal_texture':'LeafNormal.png; Non-Color/OpenGL tangent',
  'alpha_cutoff':.35,'roughness':.85,'author_material_parameters':{k:group.inputs[k].default_value for k in ['Translucency','Specular','Hue','Saturation','Value']},
  'coverage':'complete cluster on each of 2 cards' if candidate=='A_Lighting' else 'each original UV island assigned to exactly one of 2 cards by projected surface area',
  'source_layout_and_wood_geometry_unchanged':True,'branch_uv0_promoted_from':'UV_map_01','runtime_imported':False})
(root/'candidates-report.json').write_text(json.dumps(records,indent=2))
print('TREE142_CANDIDATE_BUILD_PASS',json.dumps(records),flush=True)
