import bpy,json,sys
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1])
result={}
for mat in list(bpy.data.materials)+list(bpy.data.node_groups):
 if hasattr(mat,'use_nodes') and not mat.use_nodes: continue
 if hasattr(mat,'use_nodes') and 'leaves' not in mat.name: continue
 if not hasattr(mat,'node_tree') and mat.name!='tree_small_02_leaves': continue
 tree=mat.node_tree if hasattr(mat,'node_tree') else mat
 nodes=[]
 for n in tree.nodes:
  defaults={}
  for i in n.inputs:
   if not i.is_linked and hasattr(i,'default_value'):
    v=i.default_value
    try: defaults[i.name]=list(v)
    except TypeError: defaults[i.name]=v if isinstance(v,(str,int,float,bool)) else str(v)
  nodes.append({'name':n.name,'type':n.type,'defaults':defaults,'image':n.image.filepath if n.type=='TEX_IMAGE' and n.image else None,'space':getattr(n,'space',None),'operation':getattr(n,'operation',None)})
 links=[(l.from_node.name,l.from_socket.name,l.to_node.name,l.to_socket.name) for l in tree.links]
 result[('material:' if hasattr(mat,'node_tree') else 'group:')+mat.name]={'nodes':nodes,'links':links}
out.write_text(json.dumps(result,indent=2))
print(json.dumps(result,indent=2))
