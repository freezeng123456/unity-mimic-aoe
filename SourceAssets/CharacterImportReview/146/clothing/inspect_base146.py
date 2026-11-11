import bpy,json
from pathlib import Path
P=Path('/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project')
bpy.ops.wm.open_mainfile(filepath=str(P/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend'))
r=bpy.data.objects['root']
d={'bones':{},'meshes':{}}
for b in r.data.bones:
 d['bones'][b.name]={'head':list(r.matrix_world@b.head_local),'tail':list(r.matrix_world@b.tail_local),'parent':b.parent.name if b.parent else None}
for o in bpy.data.objects:
 if o.type=='MESH':
  v=[o.matrix_world@v.co for v in o.data.vertices]
  d['meshes'][o.name]={'bounds':[[min(p[i] for p in v) for i in range(3)],[max(p[i] for p in v) for i in range(3)]]}
with bpy.data.libraries.load(str(P/'Builds/AssetResearch141/French/Bound/FrenchCandidate141.blend'),link=False) as (a,b):b.objects=[n for n in a.objects if n in ['Jacket.001','Trousers_1','Shoes1_2']]
for o in b.objects:
 if o and o.type=='MESH':
  v=[o.matrix_world@v.co for v in o.data.vertices]
  d['meshes'][o.name]={'bounds':[[min(p[i] for p in v) for i in range(3)],[max(p[i] for p in v) for i in range(3)]], 'vertices':len(v),'groups':[g.name for g in o.vertex_groups]}
(P/'Builds/AssetResearch146/Clothing/base-inspection.json').write_text(json.dumps(d,indent=2))
print(json.dumps(d,indent=2))
