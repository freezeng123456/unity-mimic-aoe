"""Fresh-process, saved-file preservation and garment readback."""
import bpy,json,hashlib,math
from pathlib import Path
P=Path(__file__).resolve().parents[4];OUT=P/'Builds/AssetResearch149/Clothing'
scope={};source=(P/'SourceAssets/CharacterImportReview/145/extract_janissary_base145.py').read_text();exec(source[:source.index('assert sha_file(SOURCE)')].replace('ROOT = Path(__file__).resolve().parents[3]','ROOT = Path("'+str(P)+'")'),scope)
BASE=P/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend'
bpy.ops.wm.open_mainfile(filepath=str(BASE));base={n:scope['mesh_state'](bpy.data.objects[n]) for n in scope['PARTS']};r=scope['rig_state'](bpy.data.objects['root'])
def material_state(m):
 return {'name':m.name,'diffuse':list(m.diffuse_color),'nodes':[(n.name,n.type) for n in m.node_tree.nodes] if m.use_nodes else [],'links':[(l.from_node.name,l.from_socket.name,l.to_node.name,l.to_socket.name) for l in m.node_tree.links] if m.use_nodes else []}
base_m={m.name:material_state(m) for n in base for m in bpy.data.objects[n].data.materials}
bpy.ops.wm.open_mainfile(filepath=str(OUT/'CoureurClothed149.blend'));current={n:scope['mesh_state'](bpy.data.objects[n]) for n in base};rig=scope['rig_state'](bpy.data.objects['root'])
result={'status':'READBACK','preservedParts':{n:base[n]==current[n] for n in base},'preservedRig':r==rig,'preservedMaterials':{n:material_state(bpy.data.materials[n])==m for n,m in base_m.items()},'rig':rig,'clothing':[],'materials':[],'images':[]}
for o in bpy.context.scene.objects:
 if o.type!='MESH' or o.name in base:continue
 me=o.data;me.calc_loop_triangles();uv=[q.uv for q in me.uv_layers['AtlasUV149'].data];edges={tuple(sorted(e.vertices)):0 for e in me.edges}
 for p in me.polygons:
  for i,a in enumerate(p.vertices):edges[tuple(sorted((a,p.vertices[(i+1)%len(p.vertices)])))]+=1
 adjacency=[set() for _ in me.vertices]
 for e in me.edges:
  a,b=e.vertices;adjacency[a].add(b);adjacency[b].add(a)
 remaining=set(range(len(me.vertices)));components=0
 while remaining:
  stack=[remaining.pop()];components+=1
  while stack:
   v=stack.pop();near=adjacency[v]&remaining;remaining-=near;stack.extend(near)
 result['clothing'].append({'name':o.name,'vertices':len(me.vertices),'triangles':len(me.loop_triangles),'connectedComponents':components,'uvLayers':[u.name for u in me.uv_layers],'uvBounds':[[min(q[i] for q in uv),max(q[i] for q in uv)] for i in range(2)],'finiteUV':all(math.isfinite(c) for q in uv for c in q),'unweightedVertices':sum(not v.groups for v in me.vertices),'maxInfluences':max(len(v.groups) for v in me.vertices),'maxWeightSumError':max(abs(sum(g.weight for g in v.groups)-1) for v in me.vertices),'boundaryEdges':sum(x==1 for x in edges.values()),'overusedEdges':sum(x>2 for x in edges.values()),'looseEdges':sum(x==0 for x in edges.values()),'modifiers':[(m.type,m.object.name if m.type=='ARMATURE' and m.object else None) for m in o.modifiers],'materials':[m.name for m in me.materials]})
for m in bpy.data.materials:
 if not m.name.startswith('Coureur149_'):continue
 p=m.node_tree.nodes.get('Principled BSDF');mix=next((n for n in m.node_tree.nodes if n.type=='MIX_RGB'),None)
 result['materials'].append({'name':m.name,'baseColorLinear':list(mix.inputs[1].default_value) if mix else list(p.inputs['Base Color'].default_value),'roughness':p.inputs['Roughness'].default_value,'metallic':p.inputs['Metallic'].default_value,'sheenWeight':p.inputs['Sheen Weight'].default_value,'proceduralDetail':'GarmentUV noise 270 cloth / 120 leather, 0.0005m bump; Generated noise 14 with 9 percent variation'})
for im in bpy.data.images:
 if im.source=='FILE' and im.users:
  path=Path(bpy.path.abspath(im.filepath));result['images'].append({'name':im.name,'path':str(path),'exists':path.exists(),'packed':bool(im.packed_file),'sha256':hashlib.sha256(path.read_bytes()).hexdigest() if path.exists() else None})
result['clothingTriangles']=sum(x['triangles'] for x in result['clothing']);result['totalTriangles']=result['clothingTriangles']+sum(v['triangles'] for v in base.values());result['objects']=[(o.name,o.type) for o in bpy.context.scene.objects]
result['blendSha256']=hashlib.sha256((OUT/'CoureurClothed149.blend').read_bytes()).hexdigest();result['sourceSha256']=hashlib.sha256(BASE.read_bytes()).hexdigest()
result['technicalPass']=all(result['preservedParts'].values()) and result['preservedRig'] and all(result['preservedMaterials'].values()) and 0<result['clothingTriangles']<=12000 and all(x['finiteUV'] and all(-1e-5<=a<=b<=1.00001 for a,b in x['uvBounds']) and all(m.startswith('Coureur149_') for m in x['materials']) and x['unweightedVertices']==0 and x['maxInfluences']<=4 and x['maxWeightSumError']<1e-5 and x['overusedEdges']==0 and x['looseEdges']==0 for x in result['clothing']) and all(x['exists'] for x in result['images'])
result['continuousShirtPass']=next(x['connectedComponents'] for x in result['clothing'] if x['name']=='Coureur149_LinenShirt')==1
result['technicalPass']=result['technicalPass'] and result['continuousShirtPass']
result['status']='TECHNICAL_PASS' if result['technicalPass'] else 'TECHNICAL_FAIL'
(OUT/'readback.json').write_text(json.dumps(result,indent=2)+'\n');(OUT/'material-bindings.json').write_text(json.dumps({'blendSha256':result['blendSha256'],'atlasUV':'AtlasUV149','clothDetailUV':'GarmentUV','materials':result['materials'],'slots':{x['name']:x['materials'] for x in result['clothing']}},indent=2)+'\n')
print(json.dumps({k:result[k] for k in ['status','preservedParts','preservedRig','preservedMaterials','clothingTriangles','totalTriangles','blendSha256']},indent=2));assert result['technicalPass']
