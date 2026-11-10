"""Audit an acquired FBX/GLB and render its actual geometry and materials.

Blender -b -t 2 --python-exit-code 1 --python inspect_character141.py --
  --input model.fbx --output isolated-review-directory --render
The input remains unchanged. Previews are source inspections, not game captures.
"""
import argparse
import hashlib
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--input", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
parser.add_argument("--render", action="store_true")
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
source, output = args.input.resolve(), args.output.resolve()
output.mkdir(parents=True, exist_ok=True)
before = hashlib.sha256(source.read_bytes()).hexdigest()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
if source.suffix.lower() == ".fbx":
    bpy.ops.import_scene.fbx(filepath=str(source), use_image_search=True)
elif source.suffix.lower() in (".glb", ".gltf"):
    bpy.ops.import_scene.gltf(filepath=str(source))
else:
    raise ValueError("Expected FBX, GLB or glTF")

meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
if not meshes:
    raise ValueError("The imported file has no meshes")
points = [obj.matrix_world @ Vector(corner) for obj in meshes for corner in obj.bound_box]
lo = Vector(tuple(min(p[i] for p in points) for i in range(3)))
hi = Vector(tuple(max(p[i] for p in points) for i in range(3)))
parts = []
for obj in meshes:
    obj.data.calc_loop_triangles()
    parts.append({"name": obj.name, "vertices": len(obj.data.vertices),
                  "triangles": len(obj.data.loop_triangles),
                  "materials": [m.name if m else None for m in obj.data.materials],
                  "uvLayers": [uv.name for uv in obj.data.uv_layers],
                  "vertexGroups": [g.name for g in obj.vertex_groups],
                  "weightedVertices": sum(any(g.weight > 0 for g in v.groups) for v in obj.data.vertices),
                  "armatureModifiers": [m.object.name for m in obj.modifiers if m.type == "ARMATURE" and m.object],
                  "dimensions": list(obj.dimensions)})
report = {"inputName": source.name, "inputBytes": source.stat().st_size,
          "inputSha256": before, "boundsMin": list(lo), "boundsMax": list(hi),
          "triangles": sum(p["triangles"] for p in parts), "meshes": parts,
          "armatures": [{"name": obj.name, "bones": [
              {"name": b.name, "parent": b.parent.name if b.parent else None,
               "headWorld": list(obj.matrix_world @ b.head_local),
               "tailWorld": list(obj.matrix_world @ b.tail_local)} for b in obj.data.bones]}
              for obj in bpy.data.objects if obj.type == "ARMATURE"],
          "actions": [{"name": a.name, "frameRange": list(a.frame_range)} for a in bpy.data.actions],
          "images": [{"name": i.name, "dimensions": list(i.size),
                      "loaded": i.has_data, "packed": bool(i.packed_file)} for i in bpy.data.images],
          "materials": [{"name": m.name, "baseColor": list(m.diffuse_color),
                         "imageNodes": [{"node": n.name, "image": n.image.name if n.image else None}
                                        for n in m.node_tree.nodes if n.type == "TEX_IMAGE"] if m.node_tree else []}
                        for m in bpy.data.materials]}
(output / "source-audit.json").write_text(json.dumps(report, indent=2) + "\n")

if args.render:
    # Legacy FBX often imports opaque clothing with zero alpha. Repair only
    # the preview material, retaining the source geometry and original maps.
    for mat in bpy.data.materials:
        if not mat.use_nodes:
            continue
        for node in mat.node_tree.nodes:
            if node.type == "BSDF_PRINCIPLED":
                for link in list(node.inputs["Alpha"].links):
                    mat.node_tree.links.remove(link)
                node.inputs["Alpha"].default_value = 1
                node.inputs["Metallic"].default_value = 0
                node.inputs["Roughness"].default_value = .68
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 720
    scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new("Neutral source review")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.19, .22, .25, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = .65
    center = (lo + hi) * .5
    height = hi.z - lo.z
    if height <= 0:
        raise ValueError("Empty vertical bounds")
    for name, offset, power, size in (
        ("Key", (2, -3, 4), 800, 2), ("Fill", (-3, -1, 2), 450, 2.5),
        ("Rim", (1, 3, 3), 650, 2)):
        light = bpy.data.lights.new(name, "AREA")
        light.energy = power * (height / 1.8) ** 2
        light.shape = "DISK"
        light.size = size * height / 1.8
        obj = bpy.data.objects.new(name, light)
        scene.collection.objects.link(obj)
        obj.location = center + Vector(offset) * height
        obj.rotation_euler = (center - obj.location).to_track_quat("-Z", "Y").to_euler()
    data = bpy.data.cameras.new("Source review camera")
    camera = bpy.data.objects.new("Source review camera", data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    data.type = "ORTHO"
    data.ortho_scale = height * 1.23
    for label, direction in (("front", (0, -3, .1)), ("three-quarter", (1.8, -3, .4)), ("back", (0, 3, .1))):
        camera.location = center + Vector(direction) * height
        camera.rotation_euler = (center - camera.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = str(output / (label + ".png"))
        bpy.ops.render.render(write_still=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(output / "source-review.blend"))

assert hashlib.sha256(source.read_bytes()).hexdigest() == before
print("CHARACTER141_SOURCE_AUDIT_PASS", report["triangles"], "triangles", len(report["armatures"]), "armatures")
