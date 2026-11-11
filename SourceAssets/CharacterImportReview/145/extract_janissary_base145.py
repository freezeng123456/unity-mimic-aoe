"""Extract licensed head/hands/eyes and the unchanged rig for new Ottoman clothes.

Run from any cwd: Blender -b -t 2 --python /absolute/path/to/this_script.py
Produces an incomplete clothing-authoring base, not a finished character.
"""
import hashlib
import json
import os
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / "Builds/AssetResearch141/French/Bound/FrenchCandidate141.blend"
EXPECTED_SOURCE_SHA = "49a97cb948675adbadf978a8ee2745c1bd3567d2dd369b691d473eea6bf2fb26"
OUT = ROOT / "Builds/AssetResearch145/JanissaryBase"
DEST = OUT / "JanissaryBase145.blend"
PARTS = ("Head_1", "Hands_1", "Eyeball1_1")


def sha_file(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def digest(value):
    return hashlib.sha256(json.dumps(value, separators=(",", ":"),
                                     allow_nan=False).encode()).hexdigest()


def matrix(value):
    return [list(row) for row in value]


def mesh_state(obj):
    mesh = obj.data
    mesh.calc_loop_triangles()
    groups = {g.index: g.name for g in obj.vertex_groups}
    weights = [[(groups[g.group], g.weight) for g in v.groups] for v in mesh.vertices]
    return {
        "name": obj.name, "vertices": len(mesh.vertices),
        "triangles": len(mesh.loop_triangles),
        "geometrySha256": digest({
            "vertices": [list(v.co) for v in mesh.vertices],
            "faces": [(list(p.vertices), p.material_index, p.use_smooth) for p in mesh.polygons],
            "edges": [(list(e.vertices), e.use_seam) for e in mesh.edges]}),
        "uvSha256": digest([(u.name, [list(v.uv) for v in u.data]) for u in mesh.uv_layers]),
        "normalsSha256": digest([list(n.vector) for n in mesh.corner_normals]),
        "hasCustomNormals": mesh.has_custom_normals,
        "weightsSha256": digest(weights),
        "weightedVertices": sum(bool(w) for w in weights),
        "maxInfluences": max(len(w) for w in weights),
        "materials": [m.name for m in mesh.materials],
        "parent": obj.parent.name if obj.parent else None,
        "matrixWorld": matrix(obj.matrix_world),
        "armatureModifiers": [(m.name, m.object.name if m.object else None)
                              for m in obj.modifiers if m.type == "ARMATURE"],
    }


def rig_state(rig):
    return {
        "name": rig.name, "boneCount": len(rig.data.bones),
        "posePosition": rig.data.pose_position,
        "matrixWorld": matrix(rig.matrix_world),
        "restSha256": digest([(b.name, b.parent.name if b.parent else None,
                               matrix(b.matrix_local), b.length, b.use_deform)
                              for b in rig.data.bones]),
        "poseSha256": digest([(b.name, matrix(b.matrix_basis)) for b in rig.pose.bones]),
    }


def referenced_images(materials):
    result, seen = set(), set()

    def visit(tree):
        if tree is None or tree in seen:
            return
        seen.add(tree)
        for node in tree.nodes:
            if node.type == "TEX_IMAGE" and node.image:
                result.add(node.image)
            if node.type == "GROUP":
                visit(node.node_tree)

    for material in materials:
        visit(material.node_tree)
    return sorted(result, key=lambda image: image.name)


assert sha_file(SOURCE) == EXPECTED_SOURCE_SHA, "Unexpected source; review before extracting"
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
bpy.context.preferences.filepaths.save_version = 0
objects, source_object_names = [], {}
for name in PARTS:
    matches = [obj for obj in bpy.data.objects if obj.type == "MESH" and obj.data.name == name]
    assert len(matches) == 1, (name, [obj.name for obj in matches])
    obj = matches[0]
    source_object_names[name] = obj.name
    obj.name = name  # Source head has the harmless donor-import suffix .001.
    objects.append(obj)
rigs = [obj for obj in bpy.data.objects if obj.type == "ARMATURE"]
assert len(rigs) == 1 and len(rigs[0].data.bones) == 67
rig = rigs[0]
before = {obj.name: mesh_state(obj) for obj in objects}
rig_before = rig_state(rig)
materials = {m for obj in objects for m in obj.data.materials if m}
images = referenced_images(materials)

# Require exact existing image bytes, including for embedded source images.
# Original JPEG files are preferred; no new image files are written.
original_textures = ROOT / "Builds/AssetResearch141/French/original/textures"
candidate_images = [p for p in original_textures.iterdir() if p.is_file()]
texture_hashes = {sha_file(p): p for p in candidate_images}
texture_report = []
for image in images:
    assert image.source == "FILE", (image.name, image.source)
    packed_sha = (hashlib.sha256(image.packed_file.data).hexdigest()
                  if image.packed_file else None)
    original_path = Path(bpy.path.abspath(image.filepath))
    expected_sha = packed_sha or sha_file(original_path)
    target = texture_hashes.get(expected_sha)
    if target is None:
        assert original_path.is_file() and sha_file(original_path) == expected_sha
        target = original_path
    assert target.is_relative_to(ROOT), "Texture must remain in this research workspace"
    colorspace = image.colorspace_settings.name
    if image.packed_file:
        image.unpack(method="REMOVE")
    image.filepath = str(target)
    image.reload()
    image.colorspace_settings.name = colorspace
    assert tuple(image.size) != (0, 0), image.name
    texture_report.append({"image": image.name, "path": str(target.relative_to(ROOT)),
                           "sha256": expected_sha, "size": list(image.size),
                           "colorSpace": colorspace})

keep = set(objects + [rig])
removed_objects = [obj.name for obj in bpy.data.objects if obj not in keep]
for obj in list(bpy.data.objects):
    if obj not in keep:
        bpy.data.objects.remove(obj, do_unlink=True)
for obj in keep:
    obj.animation_data_clear()
for action in list(bpy.data.actions):
    bpy.data.actions.remove(action)
for image in list(bpy.data.images):
    if image not in images:
        bpy.data.images.remove(image)
bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
assert {obj.name: mesh_state(obj) for obj in objects} == before
assert rig_state(rig) == rig_before
assert all(obj.parent == rig for obj in objects)
assert all(m.object == rig for obj in objects for m in obj.modifiers if m.type == "ARMATURE")

for image, record in zip(images, texture_report):
    image.filepath = "//" + os.path.relpath(ROOT / record["path"], OUT)
    record["blendRelativePath"] = image.filepath
bpy.context.scene["authoring_scope"] = "Head, hands, eyes and rig only; new Ottoman clothes required"
bpy.context.scene["geometry_credit"] = "Andy Woodhead; French Infantry and Infantry rigged for UE4/5; CC BY 4.0"
bpy.ops.wm.save_as_mainfile(filepath=str(DEST), relative_remap=False, compress=True)

# Reopen the actual saved file and verify its complete object set and references.
bpy.ops.wm.open_mainfile(filepath=str(DEST))
assert set(bpy.data.objects.keys()) == set(PARTS) | {rig_before["name"]}
assert {name: mesh_state(bpy.data.objects[name]) for name in PARTS} == before
assert rig_state(bpy.data.objects[rig_before["name"]]) == rig_before
assert len(bpy.data.actions) == 0
assert len(bpy.data.meshes) == 3 and len(bpy.data.armatures) == 1
assert len(bpy.data.materials) == len(materials)
for record in texture_report:
    image = bpy.data.images[record["image"]]
    assert image.filepath.startswith("//") and not image.packed_file
    path = Path(bpy.path.abspath(image.filepath))
    assert path.resolve() == (ROOT / record["path"]).resolve()
    assert sha_file(path) == record["sha256"]
    assert image.colorspace_settings.name == record["colorSpace"]
assert sha_file(SOURCE) == EXPECTED_SOURCE_SHA
report = {
    "status": "PASS", "scope": "Incomplete clothing-authoring base, not a finished unit",
    "source": str(SOURCE.relative_to(ROOT)), "sourceSha256": EXPECTED_SOURCE_SHA,
    "output": str(DEST.relative_to(ROOT)), "outputSha256": sha_file(DEST),
    "outputBytes": DEST.stat().st_size, "sourceObjectNames": source_object_names,
    "parts": list(before.values()),
    "rig": rig_before, "textures": texture_report, "packedImages": 0,
    "removedObjects": removed_objects, "animations": 0,
    "readback": "Mesh geometry, UV, corner normals, weights, material slots, transforms and rig rest/pose hashes identical",
    "danglingObjects": [],
    "visibleGaps": "Head/neck and both complete hands are intentionally disconnected: no torso, limbs, clothes, weapon or hat is included",
}
(OUT / "extraction-audit.json").write_text(json.dumps(report, indent=2) + "\n")
print("JANISSARY_BASE145_PASS", report["outputBytes"], "bytes", len(bpy.data.objects), "objects")
