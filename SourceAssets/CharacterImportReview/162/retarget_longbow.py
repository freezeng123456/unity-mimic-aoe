"""Retarget three CC0 bow clips onto the fitted game skeleton and export motion-only FBX."""
import argparse
import math
from pathlib import Path
import sys

import bpy


parser = argparse.ArgumentParser()
parser.add_argument("--body", type=Path, required=True)
parser.add_argument("--motions", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
args.output.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(args.body.resolve()))
scene = bpy.context.scene
scene.render.fps = 30
target = next(obj for obj in scene.objects if obj.type == "ARMATURE")
aliases = {"head": "Head"}
stages = (
    ("Draw", "bow_notch", .16, .50),
    ("Release", "bow_shoot", 0, .62),
    ("Nock", "bow_notch", 0, .42),
)

for name, file, begin, end in stages:
    existing = set(scene.objects)
    bpy.ops.import_scene.gltf(filepath=str((args.motions / (file + ".glb")).resolve()))
    source = next(obj for obj in scene.objects if obj.type == "ARMATURE" and obj not in existing)
    source_action = source.animation_data.action
    first, last = source_action.frame_range
    source_rest = {bone.name: source.matrix_world @ bone.matrix_local for bone in source.data.bones}
    target_rest = {bone.name: target.matrix_world @ bone.matrix_local for bone in target.data.bones}

    def source_name(bone):
        return aliases.get(bone.name, bone.name)

    # Resolve the anatomical child before computing the rest-pose correction.
    # The base game rig rests in an A pose while the motion donor uses a T pose.
    corrections = {}
    for bone in target.data.bones:
        donor = source_name(bone)
        if donor not in source_rest:
            continue
        rest_rotation = target_rest[bone.name].to_quaternion()
        child = next((c for c in bone.children if source_name(c) in source_rest), None)
        if child:
            target_axis = target_rest[child.name].translation - target_rest[bone.name].translation
            source_axis = source_rest[source_name(child)].translation - source_rest[donor].translation
            if target_axis.length > .001 and source_axis.length > .001:
                rest_rotation = target_axis.rotation_difference(source_axis) @ rest_rotation
        corrections[bone.name] = source_rest[donor].to_quaternion().inverted() @ rest_rotation
    assert len(corrections) >= 48, list(corrections)

    target.animation_data_clear()
    for bone in target.pose.bones:
        bone.rotation_mode = "QUATERNION"
        bone.matrix_basis.identity()
    count = 24
    samples = []
    for i in range(count + 1):
        phase = i / count
        frame = first + (last - first) * (begin + (end - begin) * phase)
        scene.frame_set(math.floor(frame), subframe=frame % 1)
        samples.append({b: (source.matrix_world @ source.pose.bones[source_name(target.data.bones[b])].matrix).to_quaternion()
                        for b in corrections})

    previous = {}
    for i, rotations in enumerate(samples):
        solved = {}
        for bone in target.pose.bones:
            baseline = target_rest[bone.name].to_quaternion()
            if bone.parent:
                baseline = solved[bone.parent.name] @ target_rest[bone.parent.name].to_quaternion().inverted() @ baseline
            desired = rotations[bone.name] @ corrections[bone.name] if bone.name in corrections else baseline
            local = baseline.inverted() @ desired
            if bone.name in previous and local.dot(previous[bone.name]) < 0:
                local.negate()
            bone.rotation_quaternion = local
            bone.keyframe_insert(data_path="rotation_quaternion", frame=1 + i, group=bone.name)
            previous[bone.name] = local
            solved[bone.name] = desired

    target.animation_data.action.name = "Longbow162_" + name
    scene.frame_start, scene.frame_end = 1, 1 + count
    scene.frame_set(1)
    bpy.ops.object.select_all(action="DESELECT")
    target.select_set(True)
    bpy.context.view_layer.objects.active = target
    bpy.ops.export_scene.fbx(filepath=str((args.output / (name + ".fbx")).resolve()),
        use_selection=True, object_types={"ARMATURE"}, add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0, axis_forward="-Z", axis_up="Y")
    for obj in set(scene.objects) - existing:
        bpy.data.objects.remove(obj, do_unlink=True)
