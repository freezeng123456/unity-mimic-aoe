import bpy,json,hashlib
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parents[4]
p=root/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend'
bpy.ops.wm.open_mainfile(filepath=str(p))
a={'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'objects':[],'rig':[]}
for o in bpy.data.objects:
 if o.type=='MESH':
  cs=[o.matrix_world@v.co for v in o.data.vertices]
  ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); ms=ev.to_mesh(); ec=[o.matrix_world@v.co for v in ms.vertices]; ev.to_mesh_clear()
  a['objects'].append({'name':o.name,'bounds':[[min(v[i] for v in cs) for i in range(3)],[max(v[i] for v in cs) for i in range(3)]],'evaluated_bounds':[[min(v[i] for v in ec) for i in range(3)],[max(v[i] for v in ec) for i in range(3)]],'materials':[m.name for m in o.data.materials]})
 if o.type=='ARMATURE':
  for b in o.pose.bones:
   if 'head' in b.name.lower() or 'neck' in b.name.lower(): a['rig'].append({'bone':b.name,'pose_world':[list(r) for r in o.matrix_world@b.matrix],'rest_world':[list(r) for r in o.matrix_world@b.bone.matrix_local]})
print(json.dumps(a,indent=2))
(root/'Builds/AssetResearch148/Hat/base-inspection.json').write_text(json.dumps(a,indent=2))
