"""Read back the saved editable character and verify preserved donor data."""
import bpy,json,hashlib,math
from pathlib import Path
P=Path('/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project');OUT=P/'Builds/AssetResearch146/Clothing'
scope={};source=(P/'SourceAssets/CharacterImportReview/145/extract_janissary_base145.py').read_text();exec(source[:source.index('assert sha_file(SOURCE)')].replace('ROOT = Path(__file__).resolve().parents[3]','ROOT = Path("'+str(P)+'")'),scope)
bpy.ops.wm.open_mainfile(filepath=str(P/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend'))
base={n:scope['mesh_state'](bpy.data.objects[n]) for n in scope['PARTS']};r=scope['rig_state'](bpy.data.objects['root'])
bpy.ops.wm.open_mainfile(filepath=str(OUT/'JanissaryClothed146.blend'))
current={n:scope['mesh_state'](bpy.data.objects[n]) for n in scope['PARTS']};rig=scope['rig_state'](bpy.data.objects['root'])
result={'status':'TECHNICAL_READBACK','visualAcceptance':'Reviewed separately from donor preservation and mesh counts','preservedParts':{n:base[n]==current[n] for n in base},'preservedRig':r==rig,'rig':rig,'clothing':[],'materials':[],'images':[]}
for o in bpy.context.scene.objects:
 if o.type!='MESH' or o.name in base:continue
 me=o.data;me.calc_loop_triangles();uv=[q.uv for q in me.uv_layers.active.data];edges={tuple(sorted(e.vertices)):0 for e in me.edges}
 for p in me.polygons:
  for i,a in enumerate(p.vertices):edges[tuple(sorted((a,p.vertices[(i+1)%len(p.vertices)])))]+=1
 result['clothing'].append({'name':o.name,'vertices':len(me.vertices),'triangles':len(me.loop_triangles),'uvBounds':[[min(q[i] for q in uv),max(q[i] for q in uv)] for i in range(2)],'finiteUV':all(math.isfinite(c) for q in uv for c in q),'unweightedVertices':sum(not v.groups for v in me.vertices),'maxInfluences':max(len(v.groups) for v in me.vertices),'boundaryEdges':sum(x==1 for x in edges.values()),'overusedEdges':sum(x>2 for x in edges.values()),'looseEdges':sum(x==0 for x in edges.values()),'modifiers':[(m.type,m.object.name if m.type=='ARMATURE' and m.object else None) for m in o.modifiers],'materials':[m.name for m in me.materials]})
for m in bpy.data.materials:
 if not m.name.startswith('Janissary146'):continue
 p=m.node_tree.nodes.get('Principled BSDF');mix=next((n for n in m.node_tree.nodes if n.type=='MIX_RGB'),None)
 result['materials'].append({'name':m.name,'baseColorLinear':list(mix.inputs[1].default_value) if mix else list(p.inputs['Base Color'].default_value),'roughness':p.inputs['Roughness'].default_value,'metallic':p.inputs['Metallic'].default_value,'sheenWeight':p.inputs['Sheen Weight'].default_value,'clothProceduralDetail':'UV Noise scale 210, 0.0007 m bump; Generated noise 9 at 13 percent color variation. Root can bake independently.' if 'leather' not in m.name else 'UV Noise scale 150, 0.0005 m bump.'})
for im in bpy.data.images:
 if im.source=='FILE' and im.users:
  path=Path(bpy.path.abspath(im.filepath));result['images'].append({'name':im.name,'path':str(path),'exists':path.exists(),'packed':bool(im.packed_file),'sha256':hashlib.sha256(path.read_bytes()).hexdigest() if path.exists() else None})
result['clothingTriangles']=sum(x['triangles'] for x in result['clothing']);result['totalTriangles']=result['clothingTriangles']+6298
result['blendSha256']=hashlib.sha256((OUT/'JanissaryClothed146.blend').read_bytes()).hexdigest();result['sourceSha256']=hashlib.sha256((P/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend').read_bytes()).hexdigest()
result['objects']=[(o.name,o.type) for o in bpy.context.scene.objects]
result['sourceFrenchSha256']=hashlib.sha256((P/'Builds/AssetResearch141/French/Bound/FrenchCandidate141.blend').read_bytes()).hexdigest()
coat=bpy.data.objects['Janissary146_LongCoat'];n=len(coat.data.vertices)//2
result['coatLayerMaxDistanceMeters']=max((coat.data.vertices[i].co-coat.data.vertices[i+n].co).length for i in range(n))
result['technicalPass']=result['coatLayerMaxDistanceMeters']<.0046 and all(result['preservedParts'].values()) and result['preservedRig'] and result['clothingTriangles']<=8000 and result['totalTriangles']<=15000 and all(x['finiteUV'] and x['unweightedVertices']==0 and x['maxInfluences']<=4 and x['overusedEdges']==0 for x in result['clothing'])
result['status']='TECHNICAL_PASS' if result['technicalPass'] else 'TECHNICAL_FAIL'
(OUT/'readback.json').write_text(json.dumps(result,indent=2));(OUT/'material-bindings.json').write_text(json.dumps({'blendSha256':result['blendSha256'],'atlasUV':'AtlasUV146','clothDetailUV':'GarmentUV','materials':result['materials'],'slots':{x['name']:x['materials'] for x in result['clothing']}},indent=2))
print(json.dumps(result,indent=2))
assert all(result['preservedParts'].values()) and result['preservedRig']
assert result['clothingTriangles']<=8000 and result['totalTriangles']<=15000
assert all(x['finiteUV'] and x['unweightedVertices']==0 and x['maxInfluences']<=4 and x['overusedEdges']==0 for x in result['clothing'])

assert result['sourceSha256']=='79db819bfd3ae274461fcde3d4062a47931ef5651c92e49280536f84d06a4742'
assert result['sourceFrenchSha256']=='49a97cb948675adbadf978a8ee2745c1bd3567d2dd369b691d473eea6bf2fb26'

assert result['technicalPass']
