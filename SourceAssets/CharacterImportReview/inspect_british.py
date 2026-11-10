"""Read the downloaded FBX files without changing their meshes or source files."""
import bpy
import json
import argparse
import sys
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--source-root", type=Path, required=True,
                    help="Research folder containing source/A Inf fig.fbx and source/B inf fig.fbx")
parser.add_argument("--output", type=Path, required=True)
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
base = args.source_root.resolve()
reports = []
for source in sorted(base.glob("source/*.fbx")):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source), use_image_search=True)
    # Legacy FBX files contain the creator's old absolute/relative disk paths.
    # Resolve the original bytes by basename; never overwrite the FBX or texture.
    for image in bpy.data.images:
        filename = Path(image.filepath.replace("\\", "/")).name
        matches = list(base.glob("original/textures/" + filename))
        if len(matches) == 1:
            image.filepath = str(matches[0])
            image.reload()
    meshes = []
    for obj in bpy.data.objects:
        if obj.type == "MESH":
            obj.data.calc_loop_triangles()
            meshes.append({
                "name": obj.name, "vertices": len(obj.data.vertices),
                "triangles": len(obj.data.loop_triangles),
                "materials": [m.name if m else None for m in obj.data.materials],
                "vertex_groups": len(obj.vertex_groups),
                "weighted_vertices": sum(bool(v.groups) for v in obj.data.vertices),
                "armatures": [m.object.name for m in obj.modifiers if m.type == "ARMATURE" and m.object],
                "dimensions": list(obj.dimensions),
            })
    reports.append({
        "source": str(source.relative_to(base)),
        "meshes": meshes,
        "armatures": [{"name": o.name, "bone_count": len(o.data.bones), "bones": [{"name": b.name, "parent": b.parent.name if b.parent else None} for b in o.data.bones]} for o in bpy.data.objects if o.type == "ARMATURE"],
        "materials": [{"name": m.name, "diffuse_color": list(m.diffuse_color), "nodes": [{"type": n.type, "image": n.image.filepath if n.type == "TEX_IMAGE" and n.image else None} for n in m.node_tree.nodes] if m.node_tree else []} for m in bpy.data.materials],
        "images": [{"name": i.name, "filepath": i.filepath, "size": list(i.size), "has_data": i.has_data} for i in bpy.data.images],
        "actions": [{"name": a.name, "frame_range": list(a.frame_range)} for a in bpy.data.actions],
        "fps": bpy.context.scene.render.fps,
    })
target = args.output.resolve()
target.parent.mkdir(parents=True, exist_ok=True)
target.write_text(json.dumps(reports, indent=2) + "\n")
for report in reports:
    print("AUDIT", report["source"], "meshes", len(report["meshes"]), "armatures", [(a["name"], a["bone_count"]) for a in report["armatures"]], "actions", report["actions"])
