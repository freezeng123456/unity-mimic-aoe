import bpy,json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'Builds/AssetResearch144/Pine'
bpy.ops.wm.open_mainfile(filepath=str(OUT/'Source/fir_sapling_medium_1k.blend'))
r={'objects':[],'materials':[],'images':[]}
for o in bpy.data.objects:
 d={'name':o.name,'type':o.type,'hide_render':o.hide_render,'collections':[c.name for c in o.users_collection],'location':list(o.location),'dimensions':list(o.dimensions),'modifiers':[]}
 if o.type=='MESH':d.update(vertices=len(o.data.vertices),faces=len(o.data.polygons),triangles=sum(len(p.vertices)-2 for p in o.data.polygons),uv=[u.name for u in o.data.uv_layers],materials=[m.name if m else None for m in o.data.materials])
 for m in o.modifiers:
  q={'name':m.name,'type':m.type,'show_render':m.show_render,'show_viewport':m.show_viewport}
  if m.type=='NODES':
   q.update(group=m.node_group.name if m.node_group else None)
   try:q['inputs']={k:str(m[k]) for k in m.keys()}
   except TypeError:q['inputs']='no IDProperties'
  d['modifiers'].append(q)
 r['objects'].append(d)
for m in bpy.data.materials:
 nodes=[]
 if m.node_tree:
  for n in m.node_tree.nodes:
   nodes.append({'name':n.name,'type':n.type,'group':n.node_tree.name if n.type=='GROUP' and n.node_tree else None,'image':n.image.name if n.type=='TEX_IMAGE' and n.image else None,'inputs':{i.name:list(i.default_value) if hasattr(i.default_value,'__len__') and not isinstance(i.default_value,str) else i.default_value for i in n.inputs if hasattr(i,'default_value') and not i.is_linked}})
 r['materials'].append({'name':m.name,'nodes':nodes})
for i in bpy.data.images:r['images'].append({'name':i.name,'path':i.filepath,'size':list(i.size),'channels':i.channels})
(OUT/'source-inspection.json').write_text(json.dumps(r,indent=2,default=str))
print(json.dumps({'objects':r['objects'],'images':r['images']},indent=2))
