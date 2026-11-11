"""Offline contact-separation prototype. Original GLB/images remain read-only.
Rejected region-threshold experiment, hidden cap attempt, three-bone diagnostic rig.
"""
import bpy,bmesh,numpy as np,json,hashlib,math
from pathlib import Path
from mathutils import Vector,Quaternion
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Builds/AssetResearch145/BarbarossaRepair';SRC=ROOT/'Builds/AssetResearch144/Barbarossa/original/source/model.glb'
SHA='4e55ddc98b458536cfbf60e0ffa050b1f15615de33d4d65f41730241e870873b';assert hashlib.sha256(SRC.read_bytes()).hexdigest()==SHA
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.preferences.filepaths.save_version=0;bpy.ops.import_scene.gltf(filepath=str(SRC))
source=next(o for o in bpy.data.objects if o.type=='MESH');mesh=source.data;material=mesh.materials[0]
v=np.empty(len(mesh.vertices)*3);mesh.vertices.foreach_get('co',v);v=v.reshape(-1,3);mx=np.asarray(source.matrix_world);v=v@mx[:3,:3].T+mx[:3,3]
f=np.empty(len(mesh.loops),dtype=np.int32);mesh.loops.foreach_get('vertex_index',f);f=f.reshape(-1,3)
uv=np.empty(len(mesh.loops)*2);mesh.uv_layers.active.data.foreach_get('uv',uv);uv=uv.reshape(-1,3,2)
_,first,inverse=np.unique(np.rint(v/1e-6).astype(np.int64),axis=0,return_index=True,return_inverse=True);points=v[first];faces=inverse[f];centers=points[faces].mean(axis=1)
# Author coordinates are metres, +X is the character's left, front is -Y.
S=np.array((.18,.035,.535));E=np.array((.295,.025,.385));W=np.array((.15,-.105,.287));H=np.array((.08,-.165,.245))
def tube(p,a,b,r):
 t=np.clip(((p-a)@(b-a))/np.dot(b-a,b-a),0,1);return np.linalg.norm(p-(a+t[:,None]*(b-a)),axis=1)<=r
upper=tube(centers,S,E,.086)&(((centers-S)@(E-S))>0.003)&(centers[:,1]<.145)
fore=tube(centers,E,W,.069)
hand=tube(centers,W,H,.048)&(centers[:,2]>.209)&(centers[:,1]<-.112)
arm=(upper|fore|hand)&(centers[:,0]>.052)&(centers[:,2]>.209)
# Hand/body seam is behind the visible fingers; the waist plate is retained.
arm &= ~((centers[:,0]<.132)&(centers[:,1]>-.139)&(centers[:,2]<.295))
# The sheathed sword is a fixed waist attachment in the pose tests, not a swung blade.
P=np.array((.105,-.155,.215));G=np.array((.185,-.115,.08));T=np.array((.414,.24,-.185))
sword=(tube(centers,P,G,.031)|tube(centers,G,T,.032)|((np.linalg.norm(centers-G,axis=1)<.072)&(centers[:,1]<-.07)))&~arm
labels=np.where(arm,1,np.where(sword,2,0))
# Remove isolated classification specks: keep the seeded main arm and sword shells.
def keep_seed(mask,seed):
 ids=np.flatnonzero(mask);parent={int(x):int(x) for x in np.unique(faces[ids])}
 def find(x):
  while parent[x]!=x:parent[x]=parent[parent[x]];x=parent[x]
  return x
 for tri in faces[ids]:
  a=find(int(tri[0]))
  for x in tri[1:]:b=find(int(x));parent[b]=a
 roots=np.array([find(int(t[0])) for t in faces[ids]])
 at=ids[np.linalg.norm(centers[ids]-seed,axis=1).argmin()];root=find(int(faces[at,0]));result=np.zeros(len(mask),bool);result[ids[roots==root]]=True;return result
arm=keep_seed(labels==1,W);sword=keep_seed(labels==2,G);labels=np.where(arm,1,np.where(sword,2,0))
bvh=BVHTree.FromPolygons([Vector(p) for p in points],faces.tolist(),all_triangles=True)
report={'sourceSha256Before':SHA,'sourceTriangles':len(faces),'method':'Face-region separation in original coordinates; position seams welded only in derived geometry, original corner UVs retained; hidden holes capped. Explicit bone-distance weights confined to the geometrically separated part.','parts':[],'poses':[],'sourceImages':[]}
objects=[]
for index,name in [(0,'Body and clothing'),(1,'Separated left arm and hand'),(2,'Separated sheathed sword')]:
 ids=np.flatnonzero(labels==index);used=np.unique(faces[ids]);remap=np.full(len(points),-1,dtype=np.int32);remap[used]=np.arange(len(used))
 m=bpy.data.meshes.new(name);m.from_pydata(points[used].tolist(),[],remap[faces[ids]].tolist());m.update();layer=m.uv_layers.new(name='UVMap');layer.data.foreach_set('uv',uv[ids].ravel());m.materials.append(material)
 obj=bpy.data.objects.new(name,m);bpy.context.scene.collection.objects.link(obj);objects.append(obj)
 bm=bmesh.new();bm.from_mesh(m);edges=[e for e in bm.edges if e.is_boundary];boundary_before=len(edges)
 cap=bmesh.ops.holes_fill(bm,edges=edges,sides=0)['faces'];added_faces=len(cap)
 # Poke each hidden patch so its centre can provide a small palm/shoulder volume.
 result=bmesh.ops.poke(bm,faces=cap,offset=0,use_relative_offset=False,center_mode='MEAN_WEIGHTED');newfaces=result['faces'];newverts=result['verts'];luv=bm.loops.layers.uv.active
 for x in newverts:
  if index==1 and x.co.z<.32 and x.co.x<.17:x.co.y+=.006
 for face in newfaces:
  center=face.calc_center_median();query=center.copy()
  if index==0:query.x=-abs(query.x) # sample matching right-side clothing, same original atlas
  elif index==1 and center.z<.32:query.y=min(query.y,-.18);query.z=max(query.z,.235)
  nearest,normal,hit,distance=bvh.find_nearest(query);base=uv[hit].mean(axis=0)
  for loop in face.loops:
   offset=loop.vert.co-center;loop[luv].uv=(float(base[0]+offset.x*.004),float(base[1]+offset.z*.004))
  face.smooth=True
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free();m.update()
 for p in m.polygons:p.use_smooth=True
 report['parts'].append({'name':name,'sourceTriangles':int(len(ids)),'sourceVertices':int(len(used)),'newHiddenPatches':added_faces,'newCapTriangles':len(newfaces),'boundaryEdgesBeforeCapping':boundary_before,'vertices':len(m.vertices),'faces':len(m.polygons)})
 # Surface-membership evidence remains attached to the inspection object.
 obj['source_face_count']=len(ids);obj['hidden_cap_patches']=added_faces
bpy.data.objects.remove(source,do_unlink=True)
# Three bones only; no automatic heat weights and no body or sword deform modifier.
data=bpy.data.armatures.new('Left arm contact test');rig=bpy.data.objects.new('Left arm diagnostic rig',data);bpy.context.scene.collection.objects.link(rig);bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
for name,a,b,parent in [('upper_arm',S,E,None),('forearm',E,W,'upper_arm'),('hand',W,H,'forearm')]:
 bone=data.edit_bones.new(name);bone.head=a;bone.tail=b
 if parent:bone.parent=data.edit_bones[parent];bone.use_connect=True
bpy.ops.object.mode_set(mode='OBJECT');arm_obj=objects[1];groups={n:arm_obj.vertex_groups.new(name=n) for n in ('upper_arm','forearm','hand')}
def dist(p,a,b):
 t=max(0,min(1,float(np.dot(p-a,b-a)/np.dot(b-a,b-a))));return np.linalg.norm(p-(a+t*(b-a)))
for vertex in arm_obj.data.vertices:
 p=np.array(vertex.co);weights=np.array([math.exp(-dist(p,a,b)**2/.002) for a,b in ((S,E),(E,W),(W,H))]);weights/=weights.sum()
 for name,w in zip(groups,weights):
  if w>.0001:groups[name].add([vertex.index],float(w),'REPLACE')
mod=arm_obj.modifiers.new('Diagnostic left arm only','ARMATURE');mod.object=rig;mod.use_deform_preserve_volume=True
# Neutral source pose, raised-left-arm stress test, forward left-hand support preparation.
for frame,pose,upper_deg,fore_deg in [(1,'neutral',0,0),(31,'raised_arm',55,-12),(61,'support_ready',25,-45)]:
 bpy.context.scene.frame_set(frame)
 for name,angle in [('upper_arm',upper_deg),('forearm',fore_deg),('hand',0)]:
  bone=rig.pose.bones[name];bone.rotation_mode='QUATERNION';bone.rotation_quaternion=Quaternion((1,0,0),math.radians(angle));bone.keyframe_insert('rotation_quaternion',frame=frame)
 bpy.context.view_layer.update();deform=arm_obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();moved=np.array([p.co[:] for p in deform.vertices]);rest=np.array([p.co[:] for p in arm_obj.data.vertices]);arm_delta=float(np.linalg.norm(moved-rest,axis=1).max());arm_obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
 deltas={}
 for checked in (objects[0],objects[2]):
  evaluated=checked.evaluated_get(bpy.context.evaluated_depsgraph_get());evaluated_mesh=evaluated.to_mesh()
  delta=np.array([p.co[:] for p in evaluated_mesh.vertices])-np.array([p.co[:] for p in checked.data.vertices]);deltas[checked.name]=float(np.linalg.norm(delta,axis=1).max());evaluated.to_mesh_clear()
 report['poses'].append({'frame':frame,'name':pose,'armMaxDisplacement':arm_delta,'bodyMaxDisplacement':deltas[objects[0].name],'swordMaxDisplacement':deltas[objects[2].name],'scope':'Actual evaluated vertex readback; zero body motion is not visual/anatomical acceptance.'})
for image in bpy.data.images:
 if image.type=='IMAGE' and image.packed_file:report['sourceImages'].append({'name':image.name,'sha256':hashlib.sha256(bytes(image.packed_file.data)).hexdigest()})
scene=bpy.context.scene;scene.frame_start=1;scene.frame_end=61;scene.frame_set(1);scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=24;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=scene.render.resolution_y=768;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.view_settings.view_transform='AgX'
world=bpy.data.worlds.new('Neutral repair review');world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.24,.27,.3,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.6;scene.world=world
for n,loc,power in [('Key',(-2,-3,3),1000),('Fill',(3,-1,2),650),('Rim',(1,3,2),850)]:
 d=bpy.data.lights.new(n,'AREA');d.energy=power;d.size=2;o=bpy.data.objects.new(n,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
d=bpy.data.cameras.new('Repair view');camera=bpy.data.objects.new('Repair view',d);scene.collection.objects.link(camera);scene.camera=camera;d.type='ORTHO';d.ortho_scale=2.23;camera.location=(.15,-5.7,.08);target=Vector((0,0,0));camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Barbarossa-contact-repair.blend'),compress=True)
for frame,name in [(1,'neutral'),(31,'raised-arm'),(61,'support-ready')]:
 scene.frame_set(frame);scene.render.filepath=str(OUT/('repair-'+name+'.png'));bpy.ops.render.render(write_still=True)
scene.frame_set(1)
assert hashlib.sha256(SRC.read_bytes()).hexdigest()==SHA;report['sourceSha256After']=SHA;report['status']='VISUAL_FAIL_DO_NOT_USE';(OUT/'repair-report.json').write_text(json.dumps(report,indent=2)+'\n');print('REPAIR145_PROTOTYPE_SAVED',json.dumps(report),flush=True)
