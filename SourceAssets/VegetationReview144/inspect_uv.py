import bpy,json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'Builds/AssetResearch144/Pine'
bpy.ops.wm.open_mainfile(filepath=str(OUT/'Source/fir_sapling_medium_1k.blend'))
o=bpy.data.objects['fir_sapling_medium_a_LOD2']
r={'attributes':[{'name':a.name,'type':a.data_type,'domain':a.domain,'length':len(a.data)} for a in o.data.attributes],'materials':[]}
for m in o.data.materials:
 n=m.node_tree
 r['materials'].append({'name':m.name,'attributes':[{'name':x.name,'attribute':x.attribute_name} for x in n.nodes if x.type=='ATTRIBUTE'],'links':[{'from':l.from_node.name+'.'+l.from_socket.name,'to':l.to_node.name+'.'+l.to_socket.name} for l in n.links],'ramp':[{ 'name':x.name,'stops':[(e.position,list(e.color)) for e in x.color_ramp.elements]} for x in n.nodes if x.type=='VALTORGB']})
(OUT/'source-uv-materials.json').write_text(json.dumps(r,indent=2))
print(json.dumps(r,indent=2))
