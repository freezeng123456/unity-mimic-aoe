"""Inspect/export the existing free Laguna gathering action without editing source."""
from pathlib import Path
import bpy, json, hashlib
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[4]
OUT = ROOT / 'Builds/AssetResearch149/Motion/LagunaGather'
SOURCE = ROOT / 'Builds/AssetResearch136/Laguna/originals/human_male.blend'
OUT.mkdir(parents=True, exist_ok=True)
source_hash = hashlib.sha256(SOURCE.read_bytes()).hexdigest()
bpy.ops.wm.open_mainfile(filepath=str(SOURCE), load_ui=False, use_scripts=False)
scene = bpy.context.scene
rig = bpy.data.objects['human_male']
action = bpy.data.actions['human_male_gathering']
rig.animation_data.action = action
if hasattr(action, 'slots') and len(action.slots):
    rig.animation_data.action_slot = action.slots[0]
for track in rig.animation_data.nla_tracks:
    track.mute = True
scene.frame_start, scene.frame_end = 1, 19
scene.render.fps, scene.render.fps_base = 24, 1
for ob in scene.objects:
    if ob.name in ('Mosquete', 'Catcher', 'cap'):
        ob.hide_render = True
scene.render.engine = 'BLENDER_WORKBENCH'
scene.render.threads_mode = 'FIXED'
scene.render.threads = 2
scene.render.resolution_x = scene.render.resolution_y = 480
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
shading = scene.display.shading
shading.light = 'STUDIO'
shading.color_type = 'MATERIAL'
shading.background_type = 'WORLD'
scene.world.color = (.13, .15, .18)
shading.show_shadows = True
scene.view_settings.view_transform = 'Standard'
camera = scene.camera
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 5.8
camera.location = (7, -11, 6.2)
camera.rotation_euler = (Vector((0, 0, 2.1))-camera.location).to_track_quat('-Z', 'Y').to_euler()
records = []
for frame in range(1, 20):
    scene.frame_set(frame)
    bpy.context.view_layer.update()
    records.append({'frame': frame, 'bones': {b.name: [list(row) for row in rig.matrix_world @ b.matrix] for b in rig.pose.bones}})
    if frame in (1, 5, 10, 15, 19):
        scene.render.filepath = str(OUT/f'gather-{frame:02d}.png')
        bpy.ops.render.render(write_still=True)
if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT')
rig.hide_set(False)
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
scene.frame_set(1)
fbx = OUT/'LagunaGather149.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, object_types={'ARMATURE'},
    global_scale=1, apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE',
    axis_forward='-Z', axis_up='Y', use_space_transform=True, bake_space_transform=False,
    use_armature_deform_only=False, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
    bake_anim_step=1, bake_anim_simplify_factor=0)
report = {'source': str(SOURCE.relative_to(ROOT)), 'sourceSha256': source_hash,
    'action': action.name, 'frames': [1, 19], 'fps': 24, 'durationSeconds': .75,
    'bones': len(rig.data.bones), 'fbx': str(fbx.relative_to(ROOT)),
    'fbxSha256': hashlib.sha256(fbx.read_bytes()).hexdigest(),
    'sourceUnchanged': hashlib.sha256(SOURCE.read_bytes()).hexdigest() == source_hash,
    'scope': 'Original gathering body action; no claim of a particular resource before visual review',
    'samples': records}
(OUT/'source-review.json').write_text(json.dumps(report, indent=2)+'\n')
assert report['sourceUnchanged']
print('LAGUNA_GATHER149_EXPORTED', len(records), len(rig.data.bones))
