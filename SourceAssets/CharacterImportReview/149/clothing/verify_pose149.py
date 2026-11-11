"""Apply all measured labor-source target poses and inspect finite skinned geometry."""
import bpy,json,math,importlib.util,hashlib
from pathlib import Path
P=Path(__file__).resolve().parents[4];OUT=P/'Builds/AssetResearch149/Clothing';source=P/'Builds/AssetResearch149/Motion/target-source-poses.json'
bpy.ops.wm.open_mainfile(filepath=str(OUT/'CoureurClothed149.blend'));rig=bpy.data.objects['root']
spec=importlib.util.spec_from_file_location('measured146',P/'SourceAssets/CharacterImportReview/146/apply_unity_pose146.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);poses=m.MeasuredPoses(rig,source)
results=[]
for f in poses.data['frames']:
 receipt=poses.apply(f['state'],f['variant'],f['phase']);d=bpy.context.evaluated_depsgraph_get();points=[]
 for o in bpy.context.scene.objects:
  if o.type=='MESH' and o.name.startswith('Coureur149_'):
   ev=o.evaluated_get(d);me=ev.to_mesh();points.extend(ev.matrix_world@v.co for v in me.vertices);ev.to_mesh_clear()
 receipt['finiteVertices']=all(math.isfinite(c) for p in points for c in p)
 receipt['worldBounds']=[[min(p[i] for p in points),max(p[i] for p in points)] for i in range(3)]
 receipt['reasonableExtent']=all(b-a<3 for a,b in receipt['worldBounds']);results.append(receipt)
assert all(x['finiteVertices'] and x['reasonableExtent'] for x in results)
(OUT/'all-labor-pose-checks.json').write_text(json.dumps({'status':'NUMERICAL_PASS','source':str(source.relative_to(P)),'sourceSha256':hashlib.sha256(source.read_bytes()).hexdigest(),'blendSha256':hashlib.sha256((OUT/'CoureurClothed149.blend').read_bytes()).hexdigest(),'frameCount':len(results),'frames':results},indent=2)+'\n')
print('COUREUR149_POSE_PASS',len(results),max(x['maxJointPositionErrorMeters'] for x in results))
