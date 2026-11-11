"""Independent FBX readback and actual evaluated skeleton preview sheets."""
from pathlib import Path
import bpy, json, math, sys
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[4]
OUT = ROOT/'Builds/AssetResearch149/Motion'
samples = json.loads((OUT/'cmu-samples.json').read_text())
report = json.loads((OUT/'cmu-import.json').read_text())
CYCLES = '--work-cycle-review' in sys.argv
CYCLE_FRAMES = {'80_71': (643,749), '80_07': (625,652), '80_05': (555,723)}
checks=[]
for trial in ([] if CYCLES else report['trials']):
    tag=trial['trial']
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene;scene.render.fps=60
    # Blender's default anim_offset=1 adds a frame to the FBX's existing start.
    bpy.ops.import_scene.fbx(filepath=str(OUT/(tag+'-source149.fbx')),use_anim=True,anim_offset=0)
    rigs=[o for o in scene.objects if o.type=='ARMATURE'];assert len(rigs)==1
    rig=rigs[0];assert len(rig.data.bones)==31
    delta=0
    for sample in samples[tag]:
        scene.frame_set(sample['frame']);bpy.context.view_layer.update()
        for name,point in sample['heads'].items():
            delta=max(delta,(rig.matrix_world@rig.pose.bones[name].head-Vector(point)).length)
    assert delta<.0001,(tag,delta)
    checks.append({'trial':tag,'maxReadbackHeadErrorMeters':delta,'bones':len(rig.data.bones),'sampledFrames':len(samples[tag])})
    print('CMU149_FBX_READBACK',checks[-1],flush=True)

bpy.ops.wm.open_mainfile(filepath=str(OUT/'CMU80-source149.blend'),load_ui=False,use_scripts=False)
scene=bpy.context.scene;rig=bpy.data.objects['CMU80']
scene.render.engine='BLENDER_WORKBENCH';scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=1800;scene.render.resolution_y=760;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG';scene.render.film_transparent=False
scene.world=bpy.data.worlds.new('PreviewWorld');scene.world.color=(.12,.14,.17)
shade=scene.display.shading;shade.light='STUDIO';shade.color_type='MATERIAL';shade.background_type='WORLD';shade.show_shadows=True
scene.view_settings.view_transform='Standard'
bpy.ops.object.camera_add(location=(0,-22,8));camera=bpy.context.object;scene.camera=camera
camera.data.type='ORTHO';camera.data.ortho_scale=14.2
camera.rotation_euler=(Vector((0,0,1))-camera.location).to_track_quat('-Z','Y').to_euler()
materials={}
for key,color in [('left',(.16,.64,.95,1)),('right',(.95,.43,.14,1)),('mid',(.74,.78,.79,1)),('floor',(.3,.33,.36,1))]:
    m=bpy.data.materials.new(key);m.diffuse_color=color;materials[key]=m

def tube(a,b,color,r=.018):
    vec=b-a
    if vec.length<1e-6:return
    bpy.ops.mesh.primitive_cylinder_add(vertices=8,radius=r,depth=vec.length,location=(a+b)*.5)
    o=bpy.context.object;o.rotation_euler=vec.to_track_quat('Z','Y').to_euler();o.data.materials.append(materials[color]);o['preview']=True
def ball(p,r,color):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,radius=r,location=p)
    o=bpy.context.object;o.data.materials.append(materials[color]);o['preview']=True
def label(text,p):
    bpy.ops.object.text_add(location=p);o=bpy.context.object;o.data.body=text;o.data.align_x='CENTER';o.data.size=.14
    o.rotation_euler=camera.rotation_euler;o.data.materials.append(materials['mid']);o['preview']=True

for trial in report['trials']:
    tag=trial['trial']
    if CYCLES and tag not in CYCLE_FRAMES:continue
    for ob in list(scene.objects):
        if ob.get('preview'):bpy.data.objects.remove(ob,do_unlink=True)
    action=bpy.data.actions[tag+' '+trial['description']];rig.animation_data.action=action
    if hasattr(action,'slots') and len(action.slots):rig.animation_data.action_slot=action.slots[0]
    first,last=CYCLE_FRAMES[tag] if CYCLES else (1,trial['frames'])
    times=[round((last-first)*i/11)+first for i in range(12)]
    for index,frame in enumerate(times):
        scene.frame_set(frame);bpy.context.view_layer.update()
        center=rig.matrix_world@rig.pose.bones['root'].head
        shift=Vector(((index%6-2.5)*2.18,0,(1-index//6)*2.8))-Vector((center.x,center.y,0))
        for b in rig.pose.bones:
            if b.name=='root' or any(x in b.name for x in ('finger','thumb')):continue
            color='left' if b.name.startswith('l') and b.name not in ('lowerback','lowerneck') else 'right' if b.name.startswith('r') else 'mid'
            a=rig.matrix_world@b.head+shift;end=rig.matrix_world@b.tail+shift
            tube(a,end,color,.023 if 'femur' in b.name else .018)
            ball(a,.03,color)
            if b.name=='head':ball(end,.085,'mid')
        x=shift.x+center.x
        tube(Vector((x-.7,0,shift.z)),Vector((x+.7,0,shift.z)),'floor',.012)
        label(f'{frame} / {(frame-1)/60:.2f}s',Vector((x,-.05,shift.z-.16)))
    # Camera includes two rows of true evaluated poses; proxy only visualizes joints.
    camera.location=(0,-22,9.1);camera.rotation_euler=(Vector((0,0,2.25))-camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(OUT/(tag+('-cycle-preview.png' if CYCLES else '-skeleton-preview.png')));bpy.ops.render.render(write_still=True)
    print('CMU149_PREVIEW',tag,flush=True)
if not CYCLES:
    (OUT/'fbx-readback.json').write_text(json.dumps({'status':'PASS','checks':checks,'sourceUnchanged':True},indent=2)+'\n')
