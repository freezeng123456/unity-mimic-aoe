"""Reduce the licensed British source skin without replacing its anatomy or rig.

Run with Blender, for example:
  Blender --background --python-exit-code 1 --python SourceAssets/CharacterImportReview/build_british_lods.py -- \
    --source 'Builds/AssetResearch134/AndyWoodheadBritish/source/A Inf fig.fbx' \
    --output Builds/AssetResearch135/BritishLOD --skip-render
Repeat with --render-only to render the saved source/LOD scenes at identical cameras.
All derived meshes, extracted original textures, renders and receipts stay in --output.
"""
import argparse
import hashlib
import html
import json
import math
import shutil
import statistics
import sys
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree


BUDGETS = {
    "LOD0_18k": {"Hands": 1600, "Head_1": 2800, "Shako": 2200, "Jacket": 3000,
                  "Trousers": 1600, "Shoes": 700, "Musket": 2000, "Bags_1": 1500,
                  "Pack": 1700, "Sling": 650, "Buttons": 250},
    "LOD1_8k": {"Hands": 700, "Head_1": 1250, "Shako": 1000, "Jacket": 1250,
                 "Trousers": 700, "Shoes": 320, "Musket": 730, "Bags_1": 650,
                 "Pack": 850, "Sling": 420, "Buttons": 130},
    "LOD2_3k": {"Hands": 200, "Head_1": 400, "Shako": 450, "Jacket": 400,
                 "Trousers": 200, "Shoes": 200, "Musket": 300, "Bags_1": 240,
                 "Pack": 340, "Sling": 300, "Buttons": 60},
}
VARIANTS = ["Source134k", *BUDGETS]


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def write_json(path, data):
    Path(path).write_text(json.dumps(data, indent=2) + "\n")


def meshes():
    return sorted((o for o in bpy.context.scene.objects if o.type == "MESH"), key=lambda o: o.name)


def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def import_source(source):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.import_scene.fbx(filepath=str(source), use_image_search=True)
    for armature in (o for o in bpy.data.objects if o.type == "ARMATURE"):
        armature.data.pose_position = "REST"


def skeleton():
    result = []
    for obj in sorted((o for o in bpy.data.objects if o.type == "ARMATURE"), key=lambda o: o.name):
        result.append({"name": obj.name, "bones": [
            {"name": b.name, "parent": b.parent.name if b.parent else None,
             "head_world": list(obj.matrix_world @ b.head_local),
             "tail_world": list(obj.matrix_world @ b.tail_local)} for b in obj.data.bones]})
    return result


def repair_materials(source, output):
    texture_root = output / "textures"
    texture_root.mkdir(parents=True, exist_ok=True)
    receipt = []
    for image in list(bpy.data.images):
        if not image.filepath:
            continue
        name = Path(image.filepath.replace("\\", "/")).name
        path = texture_root / name
        if image.packed_file:
            raw = bytes(image.packed_file.data)
            if not path.exists() or path.read_bytes() != raw:
                path.write_bytes(raw)
            image.unpack(method="REMOVE")
        elif Path(image.filepath).is_file():
            if Path(image.filepath).resolve() != path.resolve():
                shutil.copy2(image.filepath, path)
        else:
            raise RuntimeError("Missing original texture: " + image.filepath)
        image.filepath = str(path)
        image.reload()
        receipt.append({"path": str(path.relative_to(output)), "sha256": sha(path),
                        "origin": "Unmodified source FBX embedded texture bytes"})
    for mat in bpy.data.materials:
        if not mat.use_nodes:
            continue
        bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None:
            continue
        mat.diffuse_color = (*mat.diffuse_color[:3], 1)
        for link in list(bsdf.inputs["Alpha"].links):
            mat.node_tree.links.remove(link)
        bsdf.inputs["Alpha"].default_value = 1
        bsdf.inputs["Metallic"].default_value = .75 if mat.name == "Buttons" else 0
        bsdf.inputs["Roughness"].default_value = .68
        stem = "Bags" if mat.name == "Bags_1" else mat.name
        for suffix, socket in ((" MET.jpg", "Metallic"), (" ROUGH.jpg", "Roughness")):
            supplied = source.parent / (stem + suffix)
            if supplied.is_file():
                dest = texture_root / supplied.name
                shutil.copy2(supplied, dest)
                node = mat.node_tree.nodes.new("ShaderNodeTexImage")
                node.image = bpy.data.images.load(str(dest), check_existing=True)
                node.image.colorspace_settings.name = "Non-Color"
                mat.node_tree.links.new(node.outputs["Color"], bsdf.inputs[socket])
                receipt.append({"path": str(dest.relative_to(output)), "sha256": sha(dest),
                                "origin": str(supplied)})
    return sorted({item["path"]: item for item in receipt}.values(), key=lambda item: item["path"])


def part_report(obj):
    groups = {g.index: g.name for g in obj.vertex_groups}
    armatures = [m.object for m in obj.modifiers if m.type == "ARMATURE" and m.object]
    bone_names = {b.name for armature in armatures for b in armature.data.bones}
    sums, counts, invalid_groups = [], [], set()
    for v in obj.data.vertices:
        influences = [(groups[g.group], g.weight) for g in v.groups if g.weight > 1e-8]
        sums.append(sum(weight for _, weight in influences))
        counts.append(len(influences))
        invalid_groups.update(name for name, _ in influences if name not in bone_names)
    uv = obj.data.uv_layers.active
    uv_finite = uv is not None and all(math.isfinite(c) for loop in uv.data for c in loop.uv)
    return {"name": obj.name, "vertices": len(obj.data.vertices), "triangles": triangles(obj),
            "uv_layers": [layer.name for layer in obj.data.uv_layers], "uv_finite": uv_finite,
            "weighted_vertices": sum(value > 1e-8 for value in sums),
            "unweighted_vertices": sum(value <= 1e-8 for value in sums),
            "weight_sum_min": min(sums), "weight_sum_max": max(sums),
            "max_influences": max(counts), "mean_influences": statistics.mean(counts),
            "unknown_weight_groups": sorted(invalid_groups),
            "armature_modifiers": [a.name for a in armatures],
            "materials": [m.name if m else None for m in obj.data.materials]}


def audit():
    parts = [part_report(o) for o in meshes()]
    for part in parts:
        if part["unweighted_vertices"] or part["unknown_weight_groups"] or not part["uv_finite"]:
            raise RuntimeError("Skin/UV validation failed: " + json.dumps(part))
    return {"triangles": sum(p["triangles"] for p in parts),
            "vertices": sum(p["vertices"] for p in parts), "parts": parts,
            "skeleton": skeleton(), "animation_count": len(bpy.data.actions)}


def normalize_weights(obj):
    for vertex in obj.data.vertices:
        weights = [(entry.group, entry.weight) for entry in vertex.groups if entry.weight > 0]
        total = sum(weight for _, weight in weights)
        if total <= 0:
            raise RuntimeError("Decimation created an unweighted vertex in " + obj.name)
        for index, weight in weights:
            obj.vertex_groups[index].add([vertex.index], weight / total, "REPLACE")


def world_bvh(obj):
    obj.data.calc_loop_triangles()
    points = [obj.matrix_world @ v.co for v in obj.data.vertices]
    return BVHTree.FromPolygons(points, [tuple(t.vertices) for t in obj.data.loop_triangles], all_triangles=True), points


def collapse_protection(obj):
    # Low collapse weights reserve UV island borders and thin open surfaces. Without
    # this, a numerically valid low LOD can smear the hat badge or tear narrow straps.
    uv = obj.data.uv_layers.active.data
    sides = {}
    for polygon in obj.data.polygons:
        loops = list(polygon.loop_indices)
        for offset, loop_index in enumerate(loops):
            loop = obj.data.loops[loop_index]
            next_loop = obj.data.loops[loops[(offset+1) % len(loops)]]
            mapping = {loop.vertex_index: Vector(uv[loop_index].uv),
                       next_loop.vertex_index: Vector(uv[loops[(offset+1) % len(loops)]].uv)}
            sides.setdefault(loop.edge_index, []).append((polygon.normal.copy(), mapping))
    weights = {}
    for edge in obj.data.edges:
        faces = sides.get(edge.index, [])
        weight = 1.0
        if len(faces) != 2:
            weight = .04
        elif any((faces[0][1][v]-faces[1][1][v]).length > 1e-6 for v in edge.vertices):
            weight = .02
        elif faces[0][0].dot(faces[1][0]) < .5:
            weight = .12
        if weight < 1:
            for vertex in edge.vertices:
                weights[vertex] = min(weights.get(vertex, 1), weight)
    group = obj.vertex_groups.new(name="__temporary_LOD_collapse_priority")
    group.add(list(range(len(obj.data.vertices))), 1, "REPLACE")
    for weight in (.02,.04,.12):
        indices = [index for index, value in weights.items() if value == weight]
        if indices:
            group.add(indices, weight, "REPLACE")
    return group, len(weights)


def collapse_component(obj, target, protect=True):
    before = triangles(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    modifier = obj.modifiers.new("Per-part LOD collapse", "DECIMATE")
    modifier.decimate_type = "COLLAPSE"
    modifier.ratio = min(1.0, target / before)
    modifier.use_collapse_triangulate = True
    protected_count = 0
    if protect:
        priority, protected_count = collapse_protection(obj)
        priority_name = priority.name
        modifier.vertex_group = priority_name
        modifier.vertex_group_factor = 1
    while obj.modifiers.find(modifier.name) > 0:
        bpy.ops.object.modifier_move_up(modifier=modifier.name)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    if protect:
        obj.vertex_groups.remove(obj.vertex_groups[priority_name])
    obj.data.validate(clean_customdata=False)
    # Keep the modifier's corner UV interpolation. Nearest-surface reprojection can
    # jump between neighboring atlas islands (especially a face or folded straps).
    normalize_weights(obj)
    return protected_count


def reduce_parts(budget, reserve_components=False):
    reports = []
    for obj in meshes():
        target = budget[obj.name]
        before = triangles(obj)
        source_bvh, source_points = world_bvh(obj)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        original_name = obj.name
        if reserve_components:
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.mesh.separate(type="LOOSE")
            bpy.ops.object.mode_set(mode="OBJECT")
            components = list(bpy.context.selected_objects)
        else:
            components = [obj]
        areas = [sum(poly.area for poly in piece.data.polygons) for piece in components]
        minimum = [min(6, triangles(piece)) for piece in components]
        remainder = max(0, target-sum(minimum))
        protected_count = 0
        for piece, area, floor in zip(components, areas, minimum):
            count = target if len(components) == 1 else floor+round(remainder*area/sum(areas))
            protected_count += collapse_component(piece, count, protect=not reserve_components)
        if len(components) > 1:
            bpy.ops.object.select_all(action="DESELECT")
            for piece in components:
                piece.select_set(True)
            bpy.context.view_layer.objects.active = obj
            bpy.ops.object.join()
        obj.name = original_name
        reduced_bvh, reduced_points = world_bvh(obj)
        deviations = []
        for points, tree in ((source_points, reduced_bvh), (reduced_points, source_bvh)):
            stride = max(1, len(points) // 3000)
            deviations.extend(tree.find_nearest(p)[3] for p in points[::stride])
        deviations.sort()
        reports.append({"part": obj.name, "source_triangles": before,
                        "budget_triangles": target, "actual_triangles": triangles(obj),
                        "source_boundary_or_uv_vertices_protected": protected_count,
                        "independent_components_with_reserved_budget": len(components),
                        "sampled_surface_error_m_mean": statistics.mean(deviations),
                        "sampled_surface_error_m_p95": deviations[int((len(deviations)-1)*.95)],
                        "sampled_surface_error_m_max": max(deviations)})
    return reports


def export_fbx(path):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in bpy.context.scene.objects:
        if obj.type in {"MESH", "ARMATURE"}:
            obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"MESH", "ARMATURE"},
                             use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             use_armature_deform_only=False, bake_anim=False, path_mode="COPY",
                             embed_textures=True, axis_forward="-Z", axis_up="Y")


def check_roundtrip(path, expected):
    import_source(path)
    actual = audit()
    a = {bone["name"]: bone for arm in expected["skeleton"] for bone in arm["bones"]}
    b = {bone["name"]: bone for arm in actual["skeleton"] for bone in arm["bones"]}
    if set(a) != set(b) or any(a[name]["parent"] != b[name]["parent"] for name in a):
        raise RuntimeError("Export changed bone names or parenting: " + str(path))
    head_error = max((Vector(a[n]["head_world"]) - Vector(b[n]["head_world"])).length for n in a)
    if head_error > .0002:
        raise RuntimeError("Export changed bind-pose bone positions: " + str(head_error))
    if actual["triangles"] != expected["triangles"]:
        raise RuntimeError("Export changed triangle count")
    actual["max_bone_head_roundtrip_error_m"] = head_error
    actual["fbx_sha256"] = sha(path)
    return actual


def prepare_stage():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "AgX"
    scene.world = bpy.data.worlds.new("Neutral LOD studio")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.16,.19,.23,1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = .65
    center = Vector((0,0,1.05))
    for name, offset, energy, size in (("Key",(2,-4,4),500,4),("Fill",(-3,-1,2),240,3),("Rim",(1,3,4),400,3)):
        bpy.ops.object.light_add(type="AREA", location=center+Vector(offset))
        light = bpy.context.object
        light.name = name
        light.data.energy = energy
        light.data.shape = "DISK"
        light.data.size = size
        light.rotation_euler = (center-light.location).to_track_quat("-Z","Y").to_euler()
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    return scene


def render_scenes(output):
    cameras = {
        "close": {"target": (0,-.04,1.10), "offset": (3,-5,1.4), "scale": 2.35, "size": (960,1080)},
        "rts": {"target": (0,0,1), "offset": (5,-8,9), "scale": 4.8, "size": (768,768)},
        "rts_far": {"target": (0,0,1), "offset": (5,-8,9), "scale": 8, "size": (384,384)},
        "face_hands": {"target": (0,-.06,1.46), "offset": (2,-5,1), "scale": 1.5, "size": (1200,900)},
    }
    for variant in VARIANTS:
        bpy.ops.wm.open_mainfile(filepath=str(output / ("British_A_"+variant+".blend")))
        scene = prepare_stage()
        for view, settings in cameras.items():
            target = Vector(settings["target"])
            scene.camera.location = target + Vector(settings["offset"])
            scene.camera.rotation_euler = (target-scene.camera.location).to_track_quat("-Z","Y").to_euler()
            scene.camera.data.ortho_scale = settings["scale"]
            scene.render.resolution_x, scene.render.resolution_y = settings["size"]
            scene.render.filepath = str(output / "renders" / (variant+"_"+view+".png"))
            bpy.ops.render.render(write_still=True)
            print("RENDER_READY", scene.render.filepath, flush=True)
    write_json(output / "render-cameras.json", cameras)
    write_comparison(output, cameras)


def write_comparison(output, cameras):
    report = json.loads((output / "lod-audit.json").read_text())
    labels = {"Source134k": "Original geometry", "LOD0_18k": "LOD0: close inspection",
              "LOD1_8k": "LOD1: normal RTS distance", "LOD2_3k": "LOD2: far RTS distance"}
    rows = []
    for view in cameras:
        cards = []
        for variant in VARIANTS:
            receipt = report["variants"][variant]
            title = f'{labels[variant]} · {receipt["triangles"]:,} triangles'
            cards.append(f'<figure><figcaption>{html.escape(title)}</figcaption>'
                         f'<a href="renders/{variant}_{view}.png"><img '
                         f'src="renders/{variant}_{view}.png" alt="{html.escape(title)}"></a>'
                         f'<a href="British_A_{variant}.fbx">FBX</a></figure>')
        rows.append(f'<h2>{html.escape(view)}</h2><div class="grid">'+''.join(cards)+'</div>')
    (output / "comparison.html").write_text(
        '<!doctype html><html lang="en"><meta charset="utf-8"><title>British infantry LOD comparison</title>'
        '<style>body{background:#20252a;color:#eee;font:16px system-ui;margin:24px}'
        '.grid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:12px}'
        'figure{margin:0}img{display:block;width:100%;height:auto}figcaption{min-height:48px}'
        'a{color:#9ed0ff}h2{margin-top:36px}</style>'
        '<h1>British infantry: original geometry and three LOD studies</h1>'
        '<p>Same camera, lighting and original texture bytes for every column. '
        'Click an image for its native resolution. Far RTS frames are 384 × 384 pixels. '
        'All images show the original bind pose; animation is reviewed separately in Unity.</p>'
        '<p><a href="lod-audit.json">Geometry / skin / FBX round-trip audit</a> · '
        '<a href="SHA256.json">FBX and texture SHA-256</a> · <a href="ATTRIBUTION.md">Attribution</a></p>'
        +''.join(rows)+'</html>')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--skip-render", action="store_true")
    parser.add_argument("--render-only", action="store_true")
    args = parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    source, output = args.source.resolve(), args.output.resolve()
    if output == source.parent or source.parent in output.parents:
        raise RuntimeError("Derived output must be outside the original source folder")
    output.mkdir(parents=True, exist_ok=True)
    (output / "renders").mkdir(exist_ok=True)
    if args.render_only:
        render_scenes(output)
        return
    before_hash = sha(source)
    report = {"source": str(source), "source_sha256": before_hash, "blender": bpy.app.version_string,
              "script_sha256": sha(__file__), "pose": "Original bind pose; no animation or combat acceptance",
              "method": "Per-part native collapse with original corner UV interpolation and normalized skin weights; all bones retained. LOD0/1 soft-protect UV/open/sharp boundaries. LOD2 reserves a minimum budget for every original loose component.",
              "weight_policy": "Keep all source/interpolated influences, do not limit to four; configure importer accordingly",
              "variants": {}}
    for variant in VARIANTS:
        import_source(source)
        textures = repair_materials(source, output)
        reductions = reduce_parts(BUDGETS[variant], reserve_components=variant=="LOD2_3k") if variant in BUDGETS else []
        receipt = audit()
        receipt["reduction"] = reductions
        receipt["textures"] = textures
        path = output / ("British_A_"+variant+".fbx")
        bpy.ops.wm.save_as_mainfile(filepath=str(path.with_suffix(".blend")))
        export_fbx(path)
        receipt["roundtrip"] = check_roundtrip(path, receipt)
        report["variants"][variant] = receipt
        write_json(output / "lod-audit.json", report)
        print("FBX_READY", path, "triangles", receipt["triangles"], "bones", sum(len(a["bones"]) for a in receipt["skeleton"]), flush=True)
    if sha(source) != before_hash:
        raise RuntimeError("Original source changed")
    report["source_unchanged"] = True
    write_json(output / "lod-audit.json", report)
    (output / "ATTRIBUTION.md").write_text(
        '# British infantry LOD study\n\n'
        '["Infantry - rigged for UE4/5 - free download"](https://sketchfab.com/3d-models/infantry-rigged-for-ue45-free-download-771050587ce248498178aee2c2f88f36) '
        'by [Andy Woodhead](https://sketchfab.com/Andywoodhead), '
        '[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).\n\n'
        'Derived changes: per-part polygon reduction (LOD2 additionally reserves each original loose component), '
        'interpolated original corner UVs and normalized skin weights, '
        'opaque alpha correction, cloth/skin metallic correction, reconnection of supplied metal/roughness maps. '
        'Original texture image bytes, UV layout, bind-pose skeleton and all 67 bones are retained. '
        'The Source134k export has material corrections only. Original downloaded files remain unchanged.\n\n'
        'These are bind-pose LOD studies. No combat animation has been added or accepted.\n')
    hashes = {str(p.relative_to(output)): sha(p) for p in sorted(output.rglob("*")) if p.is_file() and p.suffix in {".fbx", ".jpg", ".jpeg"}}
    write_json(output / "SHA256.json", hashes)
    if not args.skip_render:
        render_scenes(output)


if __name__ == "__main__":
    main()
