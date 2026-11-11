"""Measure the rejected prototype, record failure, optionally remove its Blend.
Never treats zero body motion as an anatomical or visual pass.
"""
import bpy,numpy as np,json,hashlib,sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Builds/AssetResearch145/BarbarossaRepair';SRC=ROOT/'Builds/AssetResearch144/Barbarossa/original/source/model.glb';BLEND=OUT/'Barbarossa-contact-repair.blend'
SHA='4e55ddc98b458536cfbf60e0ffa050b1f15615de33d4d65f41730241e870873b';assert hashlib.sha256(SRC.read_bytes()).hexdigest()==SHA
blend_hash=hashlib.sha256(BLEND.read_bytes()).hexdigest();blend_bytes=BLEND.stat().st_size;bpy.ops.wm.open_mainfile(filepath=str(BLEND))
parts=[o for o in bpy.data.objects if o.type=='MESH'];report={'status':'VISUAL_FAIL_DO_NOT_USE','sourceSha256Before':SHA,'failedBlendSha256':blend_hash,'failedBlendBytes':blend_bytes,'failures':['Part of the original left hand remains attached to the waist.','Selected sleeve is incomplete; raising the arm tears shoulder/upper-arm surfaces.','Floating fragments and unclosed cut boundaries remain.'],'parts':[],'poseReadback':[],'nextStep':'Discard this region-threshold segmentation and its binding. Restart from the original GLB with manually traced anatomical boundaries and a rebuilt continuous shoulder/armpit/sleeve/wrist/hand shell; reconstruct the hidden palm and waist surfaces before posing or LOD.'}
def vertices(mesh):
 a=np.empty(len(mesh.vertices)*3);mesh.vertices.foreach_get('co',a);return a.reshape(-1,3)
def topology(mesh,coords=None):
 mesh.calc_loop_triangles();a=np.empty(len(mesh.loop_triangles)*3,dtype=np.int32);mesh.loop_triangles.foreach_get('vertices',a);f=a.reshape(-1,3)
 if coords is not None:
  _,first,inverse=np.unique(np.rint(coords/1e-6).astype(np.int64),axis=0,return_index=True,return_inverse=True);f=inverse[f]
 e=np.sort(np.concatenate((f[:,[0,1]],f[:,[1,2]],f[:,[2,0]])),axis=1);_,counts=np.unique(e,axis=0,return_counts=True)
 return {'triangles':len(f),'boundaryEdges':int((counts==1).sum()),'overusedEdges':int((counts>2).sum())}
for o in parts:
 report['parts'].append({'name':o.name,'vertices':len(o.data.vertices),**topology(o.data),'armatureModifiers':[m.object.name for m in o.modifiers if m.type=='ARMATURE' and m.object]})
rest={o.name:vertices(o.data) for o in parts}
for frame in (1,31,61):
 bpy.context.scene.frame_set(frame);bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get();record={'frame':frame,'measuredMaxVertexDisplacement':{}}
 for o in parts:
  evaluated=o.evaluated_get(dep);m=evaluated.to_mesh();v=vertices(m);assert len(v)==len(rest[o.name]);record['measuredMaxVertexDisplacement'][o.name]=float(np.linalg.norm(v-rest[o.name],axis=1).max());evaluated.to_mesh_clear()
 report['poseReadback'].append(record)
# Source-coordinate samples from the original 144 audit plus the visible finger region.
report['handRegionNearestSurfaceAssignments']=[]
for query in ((.097149,-.149213,.223596),(.045,-.18,.23),(.07,-.20,.25),(.12,-.14,.27)):
 nearest=[]
 for o in parts:
  v=rest[o.name];d=np.linalg.norm(v-np.array(query),axis=1);i=int(d.argmin());nearest.append({'part':o.name,'point':v[i].tolist(),'distance':float(d[i])})
 report['handRegionNearestSurfaceAssignments'].append({'query':query,'nearest':sorted(nearest,key=lambda x:x['distance'])})
# Measure original virtual-weld baseline separately; pre-existing boundaries are
# not misreported as newly introduced defects.
bpy.ops.import_scene.gltf(filepath=str(SRC));original=next(o for o in bpy.context.scene.objects if o.type=='MESH' and o not in parts);original_coords=vertices(original.data);mx=np.asarray(original.matrix_world);original_coords=original_coords@mx[:3,:3].T+mx[:3,3]
report['sourceVirtualWeldTopology']=topology(original.data,original_coords)
report['sourceSha256After']=hashlib.sha256(SRC.read_bytes()).hexdigest();assert report['sourceSha256After']==SHA
report['originalImagesUnchanged']={i.name:hashlib.sha256(bytes(i.packed_file.data)).hexdigest() for i in bpy.data.images if i.type=='IMAGE' and i.packed_file}
report['bodyZeroMotionInterpretation']='Measured isolation of the incorrectly selected part only. It does not establish successful hand separation, complete anatomy, usable animation or visual acceptance.'
report['failedBlendRemoved']=False
if '--cleanup' in sys.argv:
 removed=[]
 for p in OUT.iterdir():
  if p.suffix=='.blend' or p.name.endswith('.blend1'):removed.append({'name':p.name,'bytes':p.stat().st_size});p.unlink()
 report['failedBlendRemoved']=True;report['removedReproducibleFiles']=removed
(OUT/'failure-audit.json').write_text(json.dumps(report,indent=2)+'\n')
old=json.loads((OUT/'repair-report.json').read_text());old['status']=report['status'];old['visualFailures']=report['failures'];old['poseReadback']=report['poseReadback'];old['failedBlendRemoved']=report['failedBlendRemoved'];old['nextStep']=report['nextStep'];(OUT/'repair-report.json').write_text(json.dumps(old,indent=2)+'\n')
print('REPAIR145_VISUAL_FAIL_AUDITED',json.dumps(report),flush=True)
