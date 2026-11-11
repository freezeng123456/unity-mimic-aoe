"""Read-only reconstruction of saved Generic curves and final coureur grounding."""
import bpy,json,math,re,hashlib,importlib.util
from pathlib import Path
from mathutils import Matrix,Vector,Quaternion
ROOT=Path(__file__).resolve().parents[4]
OUT=ROOT/'Builds/AssetResearch149/Motion/Validation';OUT.mkdir(parents=True,exist_ok=True)
ASSETS=ROOT/'Builds/Tests/native-smoke-134-assets-nfm06274/project'
MOTION=ROOT/'Builds/AssetResearch149/Motion'
CHARACTER=ROOT/'Builds/AssetResearch149/Character/Coureur149.blend'
REFERENCE=MOTION/'target-source-poses.json'
REPORT=json.loads((MOTION/'worker-body-bake.json').read_text())
source_hash=hashlib.sha256(CHARACTER.read_bytes()).hexdigest()
reference=json.loads(REFERENCE.read_text())

def vector(text):
    return [float(v.strip()) for _,v in re.findall(r'([xyzw]):\s*([^,}]+)',text)]

def curves(text,section):
    match=re.search(r'^  '+section+r':\n(.*?)(?=^  m_\w+:)',text,re.M|re.S)
    assert match,section
    result={}
    for block in re.split(r'^  - curve:\n',match.group(1),flags=re.M)[1:]:
        path=re.search(r'^    path: (.+)$',block,re.M).group(1)
        keys=[]
        for k in re.finditer(r'        time: ([^\n]+)\n        value: (\{[^\n]+\})\n        inSlope: (\{[^\n]+\})\n        outSlope: (\{[^\n]+\})',block):
            keys.append({'time':float(k[1]),'value':vector(k[2]),'in':vector(k[3]),'out':vector(k[4])})
        assert len(keys)>=2,(section,path)
        result[path]=keys
    return result

def sample(keys,t,quaternion=False):
    if t<=keys[0]['time']:v=keys[0]['value']
    elif t>=keys[-1]['time']:v=keys[-1]['value']
    else:
        b=next(i for i,k in enumerate(keys) if k['time']>=t);a=b-1;ka,kb=keys[a],keys[b]
        dt=kb['time']-ka['time'];u=(t-ka['time'])/dt
        h00=2*u**3-3*u*u+1;h10=u**3-2*u*u+u;h01=-2*u**3+3*u*u;h11=u**3-u*u
        v=[h00*x+h10*dt*s+h01*y+h11*dt*r for x,s,y,r in zip(ka['value'],ka['out'],kb['value'],kb['in'])]
    return Quaternion((v[3],v[0],v[1],v[2])).normalized() if quaternion else Vector(v)

pose_data={'source':'Actual saved Generic AnimationClip position/rotation curves; cubic Hermite component interpolation and quaternion normalization; independently reconstructed without Unity Avatar','rest':reference['rest'],'frames':[]}
parsed={}
for item in REPORT['clips']:
    path=ASSETS/item['asset'];txt=path.read_text();ps=curves(txt,'m_PositionCurves');qs=curves(txt,'m_RotationCurves')
    assert len(ps)==len(qs)==68 and set(ps)==set(qs)
    parsed[item['name']]={'positions':ps,'rotations':qs,'sha256':hashlib.sha256(path.read_bytes()).hexdigest()}
    for phase in [0,.25,.5,.75,1]:
        time=phase*item['duration'];world={}
        for p in sorted(ps,key=lambda x:(x.count('/'),x)):
            local=Matrix.Translation(sample(ps[p],time))@sample(qs[p],time,True).to_matrix().to_4x4()
            parent=p.rsplit('/',1)[0] if '/' in p else None
            world[p]=(world[parent]@local) if parent else local
        pose_data['frames'].append({'state':item['state'],'variant':item['variant'],'clip':item['name'],'phase':phase,'bones':[{'name':b['name'],'path':b['path'],'world':[world[b['path']][r][c] for r in range(4) for c in range(4)]} for b in reference['rest']]})
output_poses=OUT/'independent-saved-curve-poses.json';output_poses.write_text(json.dumps(pose_data,indent=2)+'\n')
# Compare all body segment lengths and action boundaries in actual saved curves.
rest={b['path']:Matrix([b['world'][i:i+4] for i in range(0,16,4)]) for b in reference['rest']}
segments=[];feet=[]
for f in pose_data['frames']:
    m={b['path']:Matrix([b['world'][i:i+4] for i in range(0,16,4)]) for b in f['bones']}
    errors=[]
    for p in m:
        parent=p.rsplit('/',1)[0]
        if parent in m:
            original=(rest[p].translation-rest[parent].translation).length
            current=(m[p].translation-m[parent].translation).length
            errors.append((abs(current-original),p,original,current))
    high=max(errors)
    segments.append({'clip':f['clip'],'phase':f['phase'],'maxLengthDeltaMeters':high[0],'bone':high[1],'restLengthMeters':high[2],'posedLengthMeters':high[3]})
    ends=[m[next(p for p in m if p.endswith('/'+name))].translation for name in ['foot_l','foot_r']]
    center=(ends[0]+ends[1])*.5
    feet.append({'clip':f['clip'],'phase':f['phase'],'centerXZ':[center.x,center.z],'leftY':ends[0].y,'rightY':ends[1].y})

def end_error(a,b):
    aa=next(f for f in pose_data['frames'] if f['clip']==a and f['phase']==1)
    bb=next(f for f in pose_data['frames'] if f['clip']==b and f['phase']==0)
    return max(abs(x-y) for u,v in zip(aa['bones'],bb['bones']) for x,y in zip(u['world'],v['world']))
boundaries=[{'from':a,'to':b,'maxWorldMatrixDelta':end_error(a,b)} for a,b in [('AxeMeleePrepare','AxeMeleeStrike'),('AxeMeleeStrike','AxeMeleeRecover')]]
# Apply to final joined character, not the old shoe mesh or presentation pose.
bpy.ops.wm.open_mainfile(filepath=str(CHARACTER));rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
module_spec=importlib.util.spec_from_file_location('measured146',ROOT/'SourceAssets/CharacterImportReview/146/apply_unity_pose146.py');module=importlib.util.module_from_spec(module_spec);module_spec.loader.exec_module(module)
measured=module.MeasuredPoses(rig,output_poses)
clothing=bpy.data.objects['Coureur149_Clothing'];foot_indices={}
for side in ['l','r']:
    group=clothing.vertex_groups['foot_'+side].index
    foot_indices[side]=[v.index for v in clothing.data.vertices if (clothing.matrix_world@v.co).z<.125 and any(g.group==group and g.weight>.999 for g in v.groups)]
    assert len(foot_indices[side])>100
observed=[]
for f in pose_data['frames']:
    receipt=measured.apply(f['state'],f['variant'],f['phase']);deps=bpy.context.evaluated_depsgraph_get()
    ev=clothing.evaluated_get(deps);mesh=ev.to_mesh()
    points=[ev.matrix_world@v.co for v in mesh.vertices]
    shoe={side:[points[i] for i in ids] for side,ids in foot_indices.items()}
    feet_min={s:min(p.z for p in pts) for s,pts in shoe.items()}
    bounds=[[min(p[i] for p in points),max(p[i] for p in points)] for i in range(3)]
    receipt.update({'clip':f['clip'],'leftSoleMinZ':feet_min['l'],'rightSoleMinZ':feet_min['r'],'lowestSoleZ':min(feet_min.values()),'clothingBounds':bounds,'finiteVertices':all(math.isfinite(c) for p in points for c in p)})
    observed.append(receipt);ev.to_mesh_clear()
# Three grounded actual poses. Floor z=0, no actor shift, no pose alteration.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=760;scene.render.resolution_y=980;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('GroundAudit149');scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.30,.34,.38,1);scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.4
scene.view_settings.view_transform='AgX'
for name,loc,power,size in [('SoftKey',(-3,-4,5),550,4),('Fill',(3,-1,3),250,3),('Rim',(1,3,4),400,3)]:
    bpy.ops.object.light_add(type='AREA',location=loc);light=bpy.context.object;light.name=name;light.data.energy=power;light.data.shape='DISK';light.data.size=size;light.rotation_euler=(Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,0));plane=bpy.context.object;mat=bpy.data.materials.new('ActualGroundZ0');mat.diffuse_color=(.15,.165,.18,1);plane.data.materials.append(mat)
bpy.ops.object.camera_add(location=(2.4,-4.7,1.6));camera=bpy.context.object;scene.camera=camera;camera.data.type='ORTHO';camera.data.ortho_scale=2.45;camera.rotation_euler=(Vector((0,0,1))-camera.location).to_track_quat('-Z','Y').to_euler()
renders=[]
for state,variant,phase in [('Gather','Axe',.75),('Gather','Pick',.5),('Gather','Basket',.5)]:
    measured.apply(state,variant,phase);path=OUT/('grounded-'+variant.lower()+'.png');scene.render.filepath=str(path);bpy.ops.render.render(write_still=True);renders.append(str(path.relative_to(ROOT)))
assert hashlib.sha256(CHARACTER.read_bytes()).hexdigest()==source_hash
original_export=json.loads((MOTION/'target-retarget-loop-poses.json').read_text());unique_export=len({json.dumps(f['bones'],sort_keys=True) for f in original_export['frames']})
report={'status':'REQUIRES_FINAL_SHOE_GROUNDING_AND_BASKET_FOOT_ORIENTATION','poseSource':'Saved Generic .anim curves, separate from Unity Generic-on-Humanoid diagnostic export','originalPoseExportUniqueFrames':unique_export,'originalPoseExportSha256':hashlib.sha256((MOTION/'target-retarget-loop-poses.json').read_bytes()).hexdigest(),'characterSource':str(CHARACTER.relative_to(ROOT)),'characterSha256':source_hash,'characterUnchanged':True,'referenceRestPositionErrorMeters':measured.rest_error,'clipHashes':{k:v['sha256'] for k,v in parsed.items()},'frames':observed,'boneLengthChecks':segments,'footCenterChecks':feet,'meleeBoundaries':boundaries,'renders':renders,'shoeVertexSelection':'Final joined character vertices with foot_l/r weight > .999 and rest world Z < .125; includes shoe soles and adjoining lowest cloth, no donor Shoes'}
(OUT/'independent-ground-validation.json').write_text(json.dumps(report,indent=2)+'\n')
print('WORKER149_INDEPENDENT_CHECK',json.dumps({'frames':len(observed),'maxBoneLengthDelta':max(x['maxLengthDeltaMeters'] for x in segments),'groundMin':min(x['lowestSoleZ'] for x in observed),'groundMax':max(x['lowestSoleZ'] for x in observed),'boundaries':boundaries,'originalPoseUnique':unique_export}))
