"""Transfer a licensed humanoid rig onto the separately authored French LOD.

The French geometry/UVs are retained. Original source files remain unchanged.
This creates a candidate skin; animation and visual acceptance are separate.
"""
import argparse
import hashlib
import json
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--source", type=Path, required=True)
parser.add_argument("--donor", type=Path, required=True)
parser.add_argument("--landmarks", type=Path, default=Path(__file__).with_name("FRENCH-BIND-LANDMARKS141.json"))
parser.add_argument("--output", type=Path, required=True)
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
source, donor, output = args.source.resolve(), args.donor.resolve(), args.output.resolve()
output.mkdir(parents=True, exist_ok=True)
hashes = {str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in (source, donor)}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.import_scene.fbx(filepath=str(donor), use_image_search=True)
rig = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
rig.data.pose_position = "REST"
donor_meshes = {o.name: o for o in bpy.context.scene.objects if o.type == "MESH"}

def surface(names):
    points, triangles, weights = [], [], []
    for name in names:
        obj = donor_meshes[name]
        obj.data.calc_loop_triangles()
        offset = len(points)
        points.extend(obj.matrix_world @ v.co for v in obj.data.vertices)
        groups = {g.index: g.name for g in obj.vertex_groups}
        weights.extend({groups[g.group]: g.weight for g in v.groups if g.weight > 0} for v in obj.data.vertices)
        triangles.extend(tuple(offset + i for i in t.vertices) for t in obj.data.loop_triangles)
    return BVHTree.FromPolygons(points, triangles, all_triangles=True), points, triangles, weights

sources = {
    "head": surface(["Head_1"]), "hands": surface(["Hands"]),
    "body": surface(["Jacket", "Trousers"]), "legs": surface(["Trousers"]),
    "boots": surface(["Trousers", "Shoes"]),
}
old_objects = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=str(source), use_image_search=True)
imported = [o for o in bpy.data.objects if o not in old_objects]
french = [o for o in imported if o.type == "MESH"]
landmarks = json.loads(args.landmarks.read_text())
ref = {country: {part["name"]: part for part in data["parts"]}
       for country, data in landmarks.items()}
f, b = ref["French"], ref["British"]
f_foot, b_foot = f["Shoes1_2"]["min"][2], b["Shoes"]["min"][2]
scale = (b["Head_1"]["max"][2] - b_foot) / (f["Head_1"]["max"][2] - f_foot)
f_center_x = (f["Hands_1"]["min"][0] + f["Hands_1"]["max"][0]) / 2
inverse_rig = rig.matrix_world.inverted()
pelvis_z = (rig.matrix_world @ rig.data.bones["pelvis"].head_local).z

def mapped(point):
    return Vector(((point.x - f_center_x) * scale, point.y * scale, (point.z - f_foot) * scale + b_foot))

def barycentric(p, a, b, c):
    ab, ac, ap = b - a, c - a, p - a
    aa, bb, cc, pa, pc = ab.dot(ab), ab.dot(ac), ac.dot(ac), ap.dot(ab), ap.dot(ac)
    den = aa * cc - bb * bb
    if abs(den) < 1e-16:
        return (1, 0, 0)
    v, w = (cc * pa - bb * pc) / den, (aa * pc - bb * pa) / den
    values = [max(0, 1 - v - w), max(0, v), max(0, w)]
    total = sum(values)
    return [x / total for x in values]

def sample(kind, point):
    tree, points, triangles, weights = sources[kind]
    hit, _, index, distance = tree.find_nearest(point)
    if hit is None:
        raise ValueError("No donor surface")
    indices = triangles[index]
    blend = barycentric(hit, *(points[i] for i in indices))
    values = {}
    for i, factor in zip(indices, blend):
        for name, weight in weights[i].items():
            values[name] = values.get(name, 0) + weight * factor
    return values, distance

reports = []
for obj in french:
    name = obj.name.rsplit(".", 1)[0]
    world = [mapped(obj.matrix_world @ v.co) for v in obj.data.vertices]
    original_uv = [[tuple(x.uv) for x in uv.data] for uv in obj.data.uv_layers]
    obj.parent = rig
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.matrix_basis = Matrix.Identity(4)
    for v, point in zip(obj.data.vertices, world):
        v.co = inverse_rig @ point
    obj.vertex_groups.clear()
    groups = {bone.name: obj.vertex_groups.new(name=bone.name) for bone in rig.data.bones}
    distances = []
    for vertex, point in zip(obj.data.vertices, world):
        rigid = ("head" if name in ("Cap", "Eyeball1_1") else
                 "spine_03" if name in ("Blanket_2", "Knapsack_05_04") else
                 "pelvis" if name == "Pouches_05_01" else None)
        if rigid:
            values, distance = {rigid: 1}, 0
        else:
            kind = ("head" if name == "Head_1" else "hands" if name == "Hands_1" else
                    "boots" if name == "Shoes1_2" else "legs" if name == "Trousers_1" else "body")
            values, distance = sample(kind, point)
            # Hanging belt pouches follow the waist rather than the nearest thigh.
            if name in ("Belt_2", "Cross_strap_bag_2") and point.z < pelvis_z + .06:
                values = {"pelvis": 1}
        influences = sorted(((k, v) for k, v in values.items() if v > 1e-8), key=lambda x: -x[1])[:4]
        total = sum(w for _, w in influences)
        if total <= 0:
            raise ValueError("Unweighted vertex in " + name)
        for bone, weight in influences:
            groups[bone].add([vertex.index], weight / total, "REPLACE")
        distances.append(distance)
    modifier = obj.modifiers.new("French transferred humanoid skin", "ARMATURE")
    modifier.object = rig
    assert original_uv == [[tuple(x.uv) for x in uv.data] for uv in obj.data.uv_layers]
    obj.name = name
    obj.data.calc_loop_triangles()
    reports.append({"name": name, "vertices": len(obj.data.vertices), "triangles": len(obj.data.loop_triangles),
                    "weightedVertices": sum(bool(v.groups) for v in obj.data.vertices),
                    "maxInfluences": max(len(v.groups) for v in obj.data.vertices),
                    "maxDonorDistanceM": max(distances), "meanDonorDistanceM": sum(distances) / len(distances),
                    "uvUnchanged": True})

for obj in donor_meshes.values():
    bpy.data.objects.remove(obj, do_unlink=True)
for obj in imported:
    if obj.type != "MESH":
        bpy.data.objects.remove(obj, do_unlink=True)
rig.data.pose_position = "POSE"
bpy.ops.object.select_all(action="DESELECT")
for obj in [rig, *french]:
    obj.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.wm.save_as_mainfile(filepath=str(output / "FrenchCandidate141.blend"))
bpy.ops.export_scene.fbx(filepath=str(output / "FrenchCandidate141.fbx"), use_selection=True,
                        object_types={"MESH", "ARMATURE"}, add_leaf_bones=False,
                        use_mesh_modifiers=True, bake_anim=False, axis_forward="-Z", axis_up="Y",
                        path_mode="COPY", embed_textures=True)
for path, expected in hashes.items():
    assert hashlib.sha256(Path(path).read_bytes()).hexdigest() == expected
report = {"status": "candidate-needs-motion-and-visual-acceptance", "sourceSha256": hashes[str(source)],
          "donorSha256": hashes[str(donor)], "uniformScale": scale, "frenchCenterX": f_center_x,
          "frenchFootZ": f_foot, "donorFootZ": b_foot, "boneCount": len(rig.data.bones), "parts": reports,
          "method": "Closest donor triangle barycentric weight transfer, top four normalized; headgear, eyes, pack and pouches use explicit rigid bones"}
(output / "binding-report.json").write_text(json.dumps(report, indent=2) + "\n")
print("FRENCH141_BOUND_CANDIDATE", sum(p["triangles"] for p in reports), "triangles", report["boneCount"], "bones")
