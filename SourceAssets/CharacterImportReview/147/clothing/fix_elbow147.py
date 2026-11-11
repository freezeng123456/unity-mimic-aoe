"""One bounded right-elbow smoothing candidate; keep 146 frozen and all UVs/materials."""
import bpy,bmesh,hashlib,json,importlib.util
from pathlib import Path
from mathutils import Vector
P=Path('/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project');O=P/'Builds/AssetResearch147/Clothing';O.mkdir(exist_ok=True,parents=True)
SRC=P/'Builds/AssetResearch146/Clothing/JanissaryClothed146.blend';OUT=O/'JanissaryClothed147.blend'
bpy.ops.wm.open_mainfile(filepath=str(SRC));bpy.context.preferences.filepaths.save_version=0
for im in bpy.data.images:
 if im.source=='FILE':im.filepath=bpy.path.abspath(im.filepath)
def digest(o):
 return hashlib.sha256(repr(([tuple(v.co) for v in o.data.vertices],[(p.vertices[:],p.material_index) for p in o.data.polygons],[(u.name,[tuple(x.uv) for x in u.data]) for u in o.data.uv_layers],[(g.name,g.index) for g in o.vertex_groups],[[(g.group,g.weight) for g in v.groups] for v in o.data.vertices])).encode()).hexdigest()
original={o.name:digest(o) for o in bpy.data.objects if o.type=='MESH'}
rig=bpy.data.objects['root'];rig_before=hashlib.sha256(repr([(b.name,b.parent.name if b.parent else None,tuple(v for row in b.matrix_local for v in row)) for b in rig.data.bones]).encode()).hexdigest()
coat=bpy.data.objects['Janissary146_LongCoat'];me=coat.data;n=len(me.vertices)//2
assert n==1101
uv_before={u.name:hashlib.sha256(repr([tuple(x.uv) for x in u.data]).encode()).hexdigest() for u in me.uv_layers}
# The final 8x18 outer vertices are the existing right sleeve courses.
# Limit work to the four courses surrounding the elbow, retaining armhole and cuff.
start=n-8*18;before=[v.co.copy() for v in me.vertices]
weights=[{coat.vertex_groups[g.group].name:g.weight for g in v.groups} for v in me.vertices]
field=[v.copy() for v in before[:n]];wf=[w.copy() for w in weights[:n]]
changed={}
for iteration in range(2):
 nxt=[v.copy() for v in field];nw=[w.copy() for w in wf]
 for k,strength in [(1,.14),(2,.34),(3,.34),(4,.14)]:
  for h in range(18):
   i=start+k*18+h;neighbors=[start+k*18+(h-1)%18,start+k*18+(h+1)%18,i-18,i+18]
   average=sum((field[j] for j in neighbors),Vector())/4
   nxt[i]=field[i].lerp(average,strength)
   merged={name:w*(1-strength*.6) for name,w in wf[i].items()}
   for j in neighbors:
    for name,w in wf[j].items():merged[name]=merged.get(name,0)+w*strength*.6/4
   picked=sorted(merged.items(),key=lambda item:-item[1])[:4];total=sum(v for k,v in picked);nw[i]={name:w/total for name,w in picked};changed[i]=True
 field,wf=nxt,nw
for i in changed:
 delta=field[i]-before[i]
 for vi in [i,i+n]:
  me.vertices[vi].co=before[vi]+delta
  for g in coat.vertex_groups:g.remove([vi])
  for name,w in wf[i].items():coat.vertex_groups[name].add([vi],w,'REPLACE')
me.update()
# Topology remains untouched; update derived normals only.
bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);bm.free();me.update()
assert uv_before=={u.name:hashlib.sha256(repr([tuple(x.uv) for x in u.data]).encode()).hexdigest() for u in me.uv_layers}
assert all(digest(bpy.data.objects[name])==value for name,value in original.items() if name!=coat.name)
report={'source':str(SRC.relative_to(P)),'sourceSha256':hashlib.sha256(SRC.read_bytes()).hexdigest(),'candidate':'One local right-elbow smoothing pass, four existing sleeve courses, two bounded iterations','rootCause':'Measured Idle reproduces sleeve elbow fold/self-overlap. Object-color renders exclude Hands_1 protrusion. White triangle appearance is specific to Unity close-up; final shading acceptance requires Unity readback.','changedOuterVertices':len(changed),'changedTotalVertices':len(changed)*2,'maxGeometryDisplacementMeters':max((field[i]-before[i]).length for i in changed),'allOtherMeshesUnchanged':True,'preservedParts':{name:digest(bpy.data.objects[name])==original[name] for name in ['Head_1','Hands_1','Eyeball1_1']},'uvUnchanged':True,'uvLayers':list(uv_before),'materials':[m.name for m in me.materials],'bones':len(rig.data.bones),'rigDigest':rig_before,'originalMeshDigests':original,'poseChecks':[]}
for im in bpy.data.images:
 if im.source=='FILE':im.filepath=bpy.path.relpath(im.filepath,start=str(O))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT))
# Reopen saved candidate to verify persistence, original donor integrity and modifiers.
bpy.ops.wm.open_mainfile(filepath=str(OUT));coat=bpy.data.objects['Janissary146_LongCoat'];rig=bpy.data.objects['root'];me=coat.data
assert all(digest(bpy.data.objects[name])==value for name,value in original.items() if name!=coat.name)
assert len(rig.data.bones)==67
report['readbackPreserved']=True;report['maxInfluences']=max(len(v.groups) for v in me.vertices);report['blendSha256']=hashlib.sha256(OUT.read_bytes()).hexdigest()
spec=importlib.util.spec_from_file_location('poses',P/'SourceAssets/CharacterImportReview/146/apply_unity_pose146.py');mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod);poses=mod.MeasuredPoses(rig)
report['poseChecks'].append(poses.apply('PreparingAttack','Ranged',.5));report['poseChecks'].append(poses.apply('Idle','Common',.5))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True;scene.render.resolution_x=900;scene.render.resolution_y=800;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Elbow diagnostic world');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.25,.28,.3,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.7;scene.view_settings.view_transform='AgX'
target=rig.matrix_world@rig.pose.bones['lowerarm_r'].head;target+=Vector((.03,0,.015))
for name,loc,energy,size in [('Key',(-3,-4,5),450,4),('Fill',(3,-2,3),180,3)]:
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(target-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=.62;cam.location=target+Vector((-3.4,-5.8,1.15));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath=str(O/'diagnostic-idle-elbow147.png');bpy.ops.render.render(write_still=True)
report['status']='LOCAL_CANDIDATE_READBACK_PASS_REQUIRES_UNITY_CLOSEUP'
(O/'elbow-fix-report.json').write_text(json.dumps(report,indent=2)+'\n');print(json.dumps(report,indent=2))
