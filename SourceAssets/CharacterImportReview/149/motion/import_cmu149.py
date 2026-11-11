"""Read five explicitly selected CMU ASF/AMC trials, make Blender/FBX previews.

ASF convention checked against the CMU-linked James McCann viewer's
Skeleton.cpp: local rotation C * R(dof) * inverse(C), inherited down hierarchy.
This imports original capture, not a resource-specific animation adaptation.
"""
from pathlib import Path
import bpy, math, json, hashlib, re
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[4]
OUT = ROOT / 'Builds/AssetResearch149/Motion'
FPS = 60
SCALE = (1/.45)*2.54/100
UP = Matrix.Rotation(math.pi/2, 3, 'X')
UPI = UP.inverted()
JOBS = {'80_05':'digging a hole', '80_07':'hanging picture',
        '80_09':'planting a flower', '80_20':'planting', '80_71':'chopping wood'}

def rotate(order, values):
    m = Matrix.Identity(3)
    for axis, value in zip(order, values):
        m = Matrix.Rotation(math.radians(value), 3, axis[-1].upper()) @ m
    return m

def asf(path):
    text = path.read_text()
    bones = {}
    for block in re.findall(r'\bbegin\b(.*?)\bend\b', text.split(':bonedata')[1].split(':hierarchy')[0], re.S):
        b = {'dof': []}
        for line in block.splitlines():
            fields = line.split()
            if not fields: continue
            key = fields[0]
            if key == 'name': b['name'] = fields[1]
            elif key == 'direction': b['direction'] = Vector(map(float, fields[1:]))
            elif key == 'length': b['length'] = float(fields[1])*SCALE
            elif key == 'axis': b['C'] = rotate(fields[4].lower(), list(map(float, fields[1:4])))
            elif key == 'dof': b['dof'] = fields[1:]
        bones[b['name']] = b
    for line in text.split(':hierarchy')[1].splitlines():
        fields = line.split()
        if len(fields)>1:
            for child in fields[1:]: bones[child]['parent'] = fields[0]
    ordered = []
    def visit(parent):
        for name, b in bones.items():
            if b['parent'] == parent:
                ordered.append(name); visit(name)
    visit('root')
    assert len(ordered) == len(bones) and len(bones)>=25
    return bones, ordered

def amc(path):
    frames = []; current = None
    for line in path.read_text().splitlines():
        fields = line.split()
        if not fields or fields[0][0] in '#:': continue
        if fields[0].isdigit():
            current = {'frame': int(fields[0]), 'values': {}}; frames.append(current)
        else: current['values'][fields[0]] = list(map(float, fields[1:]))
    assert [f['frame'] for f in frames] == list(range(1,len(frames)+1))
    return frames

BONES, ORDER = asf(OUT/'80.asf')

def evaluate(values):
    root = values.get('root', [0]*6)
    positions = {'root': Vector(root[:3])*SCALE}
    rotations = {'root': rotate('xyz',root[3:])}
    endpoints = {'root': positions['root']}
    for name in ORDER:
        b = BONES[name]; parent = b['parent']
        c = b['C']; local = c @ rotate(b['dof'],values.get(name,[0]*len(b['dof']))) @ c.inverted()
        rotations[name] = rotations[parent] @ local
        positions[name] = endpoints[parent]
        endpoints[name] = positions[name] + rotations[name] @ (b['direction']*b['length'])
    return ({n: UP@v for n,v in positions.items()},
            {n: UP@v for n,v in endpoints.items()},
            {n: UP@m@UPI for n,m in rotations.items()})

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = FPS
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1
arm = bpy.data.armatures.new('CMU80_skeleton149')
rig = bpy.data.objects.new('CMU80',arm)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
heads, tails, _ = evaluate({})
for name in ['root']+ORDER:
    bone = arm.edit_bones.new(name)
    bone.head = heads[name]
    bone.tail = tails[name] if name!='root' else Vector((0,0,.10))
    if name!='root': bone.parent = arm.edit_bones[BONES[name]['parent']]
    bone.use_connect = False
bpy.ops.object.mode_set(mode='OBJECT')
rest = {b.name:b.matrix_local.copy() for b in arm.bones}
rest_rot = {n:m.to_3x3() for n,m in rest.items()}
rig.animation_data_create()
summaries = []
samples = {}

for tag, description in JOBS.items():
    frames = amc(OUT/(tag+'.amc'))
    action = bpy.data.actions.new(tag+' '+description)
    rig.animation_data.action = action
    previous = {}
    key_samples = sorted(set(round((len(frames)-1)*f)+1 for f in [0,.2,.4,.6,.8,1]))
    samples[tag] = []
    max_length_error = 0
    for frame in frames:
        number = frame['frame']
        head, tail, rotations = evaluate(frame['values'])
        desired = {}
        for name in ['root']+ORDER:
            matrix = (rotations[name] @ rest_rot[name]).to_4x4()
            matrix.translation = head[name]
            desired[name] = matrix
            parent = BONES[name]['parent'] if name!='root' else None
            basis = rest[name].inverted() @ (rest[parent] @ desired[parent].inverted() if parent else Matrix.Identity(4)) @ matrix
            q = basis.to_quaternion()
            if name in previous and q.dot(previous[name])<0:q.negate()
            previous[name] = q.copy()
            pose = rig.pose.bones[name]
            pose.rotation_mode = 'QUATERNION'
            pose.rotation_quaternion = q
            pose.keyframe_insert('rotation_quaternion',frame=number,group=name)
            if name=='root':
                pose.location = basis.to_translation()
                pose.keyframe_insert('location',frame=number,group=name)
            else:
                max_length_error = max(max_length_error,abs((tail[name]-head[name]).length-BONES[name]['length']))
        if number in key_samples:
            samples[tag].append({'frame':number,'seconds':(number-1)/FPS,
                                 'heads':{n:list(v) for n,v in head.items()},
                                 'tails':{n:list(v) for n,v in tail.items()}})
    action.use_fake_user = True
    scene.frame_start,scene.frame_end = 1,len(frames)
    scene.frame_set(1)
    bpy.context.view_layer.update()
    # Verify the keyed Blender skeleton against the independent ASF chain.
    error = 0
    for number in key_samples:
        scene.frame_set(number)
        bpy.context.view_layer.update()
        head,tail,_ = evaluate(frames[number-1]['values'])
        for name in ORDER:
            error=max(error,(rig.pose.bones[name].head-head[name]).length,
                      (rig.pose.bones[name].tail-tail[name]).length)
    assert error<.0001,(tag,error)
    fbx = OUT/(tag+'-source149.fbx')
    bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True,object_types={'ARMATURE'},
        global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',
        axis_forward='-Z',axis_up='Y',use_space_transform=True,bake_space_transform=False,
        use_armature_deform_only=False,add_leaf_bones=False,bake_anim=True,
        bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,bake_anim_step=1,bake_anim_simplify_factor=0)
    summary={'trial':tag,'description':description,'frames':len(frames),'fps':FPS,
        'durationSeconds':(len(frames)-1)/FPS,'sourceSha256':hashlib.sha256((OUT/(tag+'.amc')).read_bytes()).hexdigest(),
        'fbxSha256':hashlib.sha256(fbx.read_bytes()).hexdigest(),'maxBlenderJointErrorMeters':error,
        'maxBoneLengthErrorMeters':max_length_error,'previewFrames':key_samples}
    summaries.append(summary)
    print('CMU149_IMPORTED',json.dumps(summary),flush=True)

bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'CMU80-source149.blend'))
(OUT/'cmu-import.json').write_text(json.dumps({'status':'PASS','fps':FPS,'scaleMeters':SCALE,
    'sourceSkeletonBones':len(BONES),'exportBonesIncludingRoot':len(BONES)+1,'blenderCoordinates':'Z up, metres; X=CMU X, Y=-CMU Z, Z=CMU Y',
    'mathReference':'CMU-linked amc_viewer.r1806 / Library/Skeleton.cpp ordered_rotation and build_pose',
    'fingerPolicy':'Original finger/thumb channels retained in raw source only; CMU says they are not captured. Do not use them as finger-motion evidence.',
    'trials':summaries},indent=2)+'\n')
(OUT/'cmu-samples.json').write_text(json.dumps(samples,separators=(',',':'))+'\n')
