"""Research export only: preserve the authored body/weapon animation, no pose edits."""
import bpy, json, sys, hashlib
from pathlib import Path

out = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
out.mkdir(parents=True, exist_ok=True)
scene = bpy.context.scene
rig = bpy.data.objects['human_male']
gun = bpy.data.objects['Mosquete']
assert rig.animation_data.action.name == 'human_male_idle_combat_two_handed_melee'
assert gun.animation_data.action.name == 'MosqueteAction.001'
scene.frame_start = 0
scene.frame_end = 22
scene.render.fps = 24
scene.render.fps_base = 1

def matrix(m):
    return [list(row) for row in m]

records = []
for frame in range(23):
    scene.frame_set(frame)
    bpy.context.view_layer.update()
    world = gun.matrix_world.copy()
    hands = {name: rig.matrix_world @ rig.pose.bones[name].matrix
             for name in ['arm_lower_R', 'palm_R', 'palm_L']}
    records.append({
        'frame': frame, 'seconds': frame / 24,
        'weapon_world': matrix(world),
        'weapon_in_armature': matrix(rig.matrix_world.inverted() @ world),
        'weapon_in_bone': {name: matrix(value.inverted() @ world) for name, value in hands.items()},
        'bones_world': {b.name: matrix(rig.matrix_world @ b.matrix) for b in rig.pose.bones},
    })

mapping = {
    'Hips': 'pelvis', 'Spine': 'torso', 'Head': 'head',
    'LeftShoulder': 'shoulder_L', 'LeftUpperArm': 'arm_upper_L',
    'LeftLowerArm': 'arm_lower_L', 'LeftHand': 'palm_L',
    'RightShoulder': 'shoulder_R', 'RightUpperArm': 'arm_upper_R',
    'RightLowerArm': 'arm_lower_R', 'RightHand': 'palm_R',
    'LeftUpperLeg': 'leg_upper_L', 'LeftLowerLeg': 'leg_lower_L',
    'LeftFoot': 'foot_L', 'LeftToes': 'toes_L',
    'RightUpperLeg': 'leg_upper_R', 'RightLowerLeg': 'leg_lower_R',
    'RightFoot': 'foot_R', 'RightToes': 'toes_R',
}
trajectory = {
    'body_action': rig.animation_data.action.name,
    'weapon_action': gun.animation_data.action.name,
    'source_frame_range': [0, 22], 'fps': 24, 'duration_seconds': 22 / 24,
    'coordinate_system': 'Original Blender Z-up coordinates; original scene units and scale. Row-major 4x4 matrices multiply column vectors. Bone local basis is Blender pose-bone matrix at bone head; +Y runs along bone. No Unity conversion or retarget scaling applied.',
    'relative_matrix_definition': 'weapon_in_bone[b] = inverse(armature.matrix_world @ pose.bones[b].matrix) @ weapon.matrix_world',
    'weapon_binding': 'Child Of constraint to human_male / arm_lower_R, plus independent MosqueteAction.001 object rotation. The two actions are evaluated together.',
    'armature_world': matrix(rig.matrix_world),
    'unit_settings': {'system': scene.unit_settings.system, 'scale_length': scene.unit_settings.scale_length},
    'bones': [{ 'name': b.name, 'parent': b.parent.name if b.parent else None,
                'rest_matrix_armature': matrix(b.matrix_local),
                'head_armature': list(b.head_local), 'tail_armature': list(b.tail_local)}
              for b in rig.data.bones],
    'suggested_humanoid_mapping': mapping,
    'mapping_notes': 'Source has one torso bone, no separate Chest/UpperChest/Neck. Leave those optional Humanoid slots empty; fingers have only two segments and are not included in this required-body mapping. Keep wep_pos_L/R and heels as auxiliary bones.',
    'frames': records,
}
(out / 'reload-source-trajectory.json').write_text(json.dumps(trajectory, indent=2) + '\n')
(out / 'humanoid-mapping.json').write_text(json.dumps({'mapping': mapping, 'notes': trajectory['mapping_notes']}, indent=2) + '\n')

names = ['human_male', 'human_male_body_default', 'human_male_feet_default',
         'human_male_hands_default', 'human_male_head_default', 'cap', 'Mosquete']
if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT')
for name in names:
    ob = bpy.data.objects[name]
    ob.hide_set(False)
    ob.select_set(True)
bpy.context.view_layer.objects.active = rig
scene.frame_set(0)
fbx = out / 'LagunaMusketReload-original-rig.fbx'
bpy.ops.export_scene.fbx(
    filepath=str(fbx), use_selection=True, object_types={'ARMATURE', 'MESH'},
    global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE',
    axis_forward='-Z', axis_up='Y', use_space_transform=True, bake_space_transform=False,
    use_mesh_modifiers=True, use_armature_deform_only=False, add_leaf_bones=False,
    primary_bone_axis='Y', secondary_bone_axis='X',
    bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
    bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
    path_mode='COPY', embed_textures=True, mesh_smooth_type='FACE',
)
manifest = {'fbx': fbx.name, 'bytes': fbx.stat().st_size,
            'sha256': hashlib.sha256(fbx.read_bytes()).hexdigest(),
            'selected_objects': names, 'bone_count': len(rig.data.bones),
            'frame_range': [0,22], 'fps':24,
            'notes': 'One simultaneous scene take. FBX exporter bakes evaluated body and independent constrained weapon transform each frame; no source bones, mesh vertices, action keyframes or rest poses edited. Original .blend not saved.'}
(out / 'EXPORT-MANIFEST.json').write_text(json.dumps(manifest, indent=2) + '\n')
print(json.dumps(manifest), flush=True)
