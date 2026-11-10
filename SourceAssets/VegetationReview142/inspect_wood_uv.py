import bpy,json,sys
from pathlib import Path

def span(data):
 if not data:return None
 return {'min':[min(v[i] for v in data) for i in range(len(data[0]))], 'max':[max(v[i] for v in data) for i in range(len(data[0]))]}

def mesh_report(obj):
 mesh=obj.data;groups={}
 for idx,mat in enumerate(mesh.materials):
  polys=[p for p in mesh.polygons if p.material_index==idx];loops=[i for p in polys for i in p.loop_indices]
  groups[mat.name]={'polygons':len(polys),'uv_layers':{uv.name:span([list(uv.data[i].uv) for i in loops]) for uv in mesh.uv_layers}}
 attrs=[]
 for a in mesh.attributes:
  sample=[]
  if a.name.startswith('.') or a.name in ['position','material_index']:continue
  for v in a.data:
   if hasattr(v,'vector'):sample.append(list(v.vector))
   elif hasattr(v,'value') and isinstance(v.value,(float,int)):sample.append([v.value])
  attrs.append({'name':a.name,'type':a.data_type,'domain':a.domain,'range':span(sample)})
 return {'object':obj.name,'mesh':mesh.name,'active_uv':mesh.uv_layers.active.name if mesh.uv_layers.active else None,'groups':groups,'attributes':attrs}

result={'source':bpy.data.filepath,'meshes':[],'wood_materials':{}}
for obj in bpy.data.objects:
 if obj.type=='MESH' and (obj.name in ['tree_small_02_LOD1'] or 'Branch' in obj.name or 'Trunk' in obj.name):result['meshes'].append(mesh_report(obj))
for mat in bpy.data.materials:
 if not mat.use_nodes or not ('branches' in mat.name or 'trunk' in mat.name):continue
 result['wood_materials'][mat.name]={'nodes':[{'name':n.name,'type':n.type,'attribute':getattr(n,'attribute_name',None),'uv_map':getattr(n,'uv_map',None),'image':n.image.filepath if n.type=='TEX_IMAGE' and n.image else None}for n in mat.node_tree.nodes],
 'links':[[l.from_node.name,l.from_socket.name,l.to_node.name,l.to_socket.name]for l in mat.node_tree.links]}
path=Path(sys.argv[sys.argv.index('--')+1]);path.write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
