"""Inspect a completed original GLB without changing it or saving a duplicate blend.

Blender -b -t 2 --disable-autoexec --python-exit-code 1 --python
  inspect_ottoman144.py -- --input /absolute/original.glb
  --output /absolute/Builds/AssetResearch144/Barbarossa/Audit --render

Topology components describe indexed mesh connectivity, not semantic anatomy.
One component cannot by itself prove a hand is fused to the waist: a normal arm
also connects to the body through its shoulder. Original textured renders must
be reviewed before any binding or destructive LOD work is approved.
"""
import argparse
import hashlib
import json
import math
import struct
import sys
from collections import Counter
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector


def digest(path):
    h = hashlib.sha256()
    with Path(path).open('rb') as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b''):
            h.update(block)
    return h.hexdigest()


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2, allow_nan=False) + '\n')


def world_vertices(obj):
    raw = np.empty(len(obj.data.vertices) * 3, dtype=np.float64)
    obj.data.vertices.foreach_get('co', raw)
    local = raw.reshape((-1, 3))
    matrix = np.asarray(obj.matrix_world, dtype=np.float64)
    return local @ matrix[:3, :3].T + matrix[:3, 3]


def components(mesh, world):
    parents = list(range(len(mesh.vertices)))

    def find(i):
        while parents[i] != i:
            parents[i] = parents[parents[i]]
            i = parents[i]
        return i

    for edge in mesh.edges:
        a, b = (find(int(v)) for v in edge.vertices)
        if a != b:
            parents[a] = b
    labels = np.fromiter((find(i) for i in range(len(parents))), dtype=np.int64)
    counts = Counter(labels.tolist())
    records = []
    for root, count in counts.most_common(24):
        verts = world[labels == root]
        records.append({'rootVertex': int(root), 'vertices': count,
                        'boundsMin': verts.min(axis=0).tolist(),
                        'boundsMax': verts.max(axis=0).tolist()})
    return {'componentCount': len(counts), 'largestComponents': records,
            'omittedSmallComponents': max(0, len(counts) - len(records)),
            'method': 'Connected by source mesh edges; no welding or merging is applied.'}


def position_topology(mesh, world):
    # Read-only virtual joining removes UV seam duplication from the diagnosis.
    # It never changes the imported mesh or its UVs.
    epsilon = 1e-6
    rounded = np.rint(world / epsilon).astype(np.int64)
    unique, first, inverse = np.unique(rounded, axis=0, return_index=True, return_inverse=True)
    points = world[first]
    raw_edges = np.empty(len(mesh.edges) * 2, dtype=np.int32)
    mesh.edges.foreach_get('vertices', raw_edges)
    edges = inverse[raw_edges.reshape((-1, 2))]

    def label_edges(selected):
        parents = list(range(len(points)))
        def find(i):
            while parents[i] != i:
                parents[i] = parents[parents[i]]
                i = parents[i]
            return i
        for a, b in selected:
            a, b = find(int(a)), find(int(b))
            if a != b:
                parents[a] = b
        return np.fromiter((find(i) for i in range(len(points))), dtype=np.int64)

    labels = label_edges(edges)
    counts = Counter(labels.tolist())
    result = {'method': 'Virtual coordinate grid union only; original mesh untouched.',
              'coordinateToleranceWorld': epsilon, 'uniquePositions': len(unique),
              'componentCount': len(counts), 'largestComponentVertexCounts': [v for _, v in counts.most_common(8)]}
    # Barbarossa-specific source-coordinate probe. Removing all vertices above
    # z=.38 excludes both shoulders, so a forearm-to-body connection here must
    # use lower contacts. Seed positions and snap distances are explicit for QA.
    mask = (points[:, 2] >= -.08) & (points[:, 2] <= .38)
    valid_edges = edges[mask[edges].all(axis=1)]
    local_labels = label_edges(valid_edges)
    indices = np.flatnonzero(mask)
    probes = {}
    for name, requested in [('leftForearm', (.28, -.13, .30)),
                            ('torso', (0, -.14, .22)),
                            ('rightForearm', (-.38, -.04, .05)),
                            ('swordHilt', (.15, -.13, .10))]:
        query = np.asarray(requested)
        distance = np.linalg.norm(points[indices] - query, axis=1)
        offset = int(distance.argmin())
        at = int(indices[offset])
        probes[name] = {'requested': list(requested), 'snapped': points[at].tolist(),
                        'snapDistance': float(distance[offset]),
                        'componentRoot': int(local_labels[at])}
    result['barbarossaBelowShoulderProbe'] = {
        'sourceWorldZMin': -.08, 'sourceWorldZMax': .38, 'probes': probes,
        'leftForearmConnectedToTorso': probes['leftForearm']['componentRoot'] == probes['torso']['componentRoot'],
        'rightForearmConnectedToTorso': probes['rightForearm']['componentRoot'] == probes['torso']['componentRoot'],
        'swordHiltConnectedToTorso': probes['swordHilt']['componentRoot'] == probes['torso']['componentRoot'],
        'scope': 'Fixed coordinates for this Barbarossa source, verified against renders; describes a lower-contact connection, not an automatic anatomical segmentation.'}
    # Repeat lower than the armpit to distinguish true hand/waist contact from
    # the normal lower edge of an arm's attachment to the chest.
    cuts = []
    for ceiling in [.32, .28, .24, .18]:
        kept = (points[:, 2] >= -.08) & (points[:, 2] <= ceiling)
        ids = np.flatnonzero(kept)
        cut_labels = label_edges(edges[kept[edges].all(axis=1)])
        samples = {}
        for name, requested in [('leftHand', (.10, -.15, .235)),
                                ('torso', (0, -.14, .12)),
                                ('rightForearm', (-.38, -.04, .05)),
                                ('swordHilt', (.15, -.13, .10))]:
            if requested[2] > ceiling:
                continue
            distances = np.linalg.norm(points[ids] - np.asarray(requested), axis=1)
            offset = int(distances.argmin()); at = int(ids[offset])
            samples[name] = {'requested': list(requested), 'snapped': points[at].tolist(),
                             'snapDistance': float(distances[offset]),
                             'componentRoot': int(cut_labels[at])}
        torso_root = samples['torso']['componentRoot']
        cuts.append({'zMax': ceiling, 'probes': samples,
                     'connectedToTorso': {k: v['componentRoot'] == torso_root
                                         for k, v in samples.items() if k != 'torso'}})
    result['lowerContactCrossChecks'] = cuts
    return result


def mesh_audit(obj):
    mesh = obj.data
    mesh.calc_loop_triangles()
    ntri = len(mesh.loop_triangles)
    loops = np.empty(ntri * 3, dtype=np.int32)
    mesh.loop_triangles.foreach_get('loops', loops)
    loops = loops.reshape((-1, 3))
    world = world_vertices(obj)
    layers = []
    for layer in mesh.uv_layers:
        raw = np.empty(len(layer.data) * 2, dtype=np.float64)
        layer.data.foreach_get('uv', raw)
        uv = raw.reshape((-1, 2))
        valid = np.isfinite(uv).all(axis=1)
        tri_uv = uv[loops]
        ab = tri_uv[:, 1] - tri_uv[:, 0]
        ac = tri_uv[:, 2] - tri_uv[:, 0]
        area2 = np.abs(ab[:, 0] * ac[:, 1] - ab[:, 1] * ac[:, 0])
        finite = np.isfinite(area2)
        bad = int((finite & (area2 <= 1e-12)).sum())
        layers.append({'name': layer.name, 'active': layer == mesh.uv_layers.active,
                       'uvCount': len(uv), 'finiteUvCount': int(valid.sum()),
                       'uvMin': uv[valid].min(axis=0).tolist() if valid.any() else None,
                       'uvMax': uv[valid].max(axis=0).tolist() if valid.any() else None,
                       'nonfiniteTriangles': int((~finite).sum()),
                       'degenerateTriangles': bad, 'degenerateFraction': bad / max(1, ntri),
                       'degenerateArea2Threshold': 1e-12})
    usage = Counter(int(t.material_index) for t in mesh.loop_triangles)
    group_names = {g.index: g.name for g in obj.vertex_groups}
    weighted = 0
    sums = []
    for v in mesh.vertices:
        weight = sum(g.weight for g in v.groups if g.weight > 0)
        if weight > 0:
            weighted += 1
            sums.append(weight)
    return {'name': obj.name, 'vertices': len(mesh.vertices), 'triangles': ntri,
            'worldBoundsMin': world.min(axis=0).tolist(),
            'worldBoundsMax': world.max(axis=0).tolist(),
            'finiteGeometry': bool(np.isfinite(world).all()), 'uvLayers': layers,
            'materials': [{'slot': i, 'name': m.name if m else None,
                           'triangles': usage.get(i, 0)} for i, m in enumerate(mesh.materials)],
            'vertexGroups': list(group_names.values()), 'weightedVertices': weighted,
            'weightSumMin': min(sums) if sums else None,
            'weightSumMax': max(sums) if sums else None,
            'armatureModifiers': [m.object.name if m.object else None for m in obj.modifiers
                                   if m.type == 'ARMATURE'],
            'topology': components(mesh, world),
            'positionTopology': position_topology(mesh, world)}


def image_audit(image):
    error = None
    samples = []
    try:
        # Force lazy decoding; inspect a sparse image grid without copying all pixels.
        _ = image.pixels[0] if len(image.pixels) else None
        width, height = image.size
        channels = image.channels
        if width and height and channels:
            for y in np.linspace(0, height - 1, 8, dtype=int):
                for x in np.linspace(0, width - 1, 8, dtype=int):
                    at = (int(y) * width + int(x)) * channels
                    samples.extend(image.pixels[at:at + channels])
    except Exception as exc:
        error = str(exc)
    finite_samples = [float(v) for v in samples if math.isfinite(v)]
    packed = image.packed_file
    return {'name': image.name, 'dimensions': list(image.size), 'channels': image.channels,
            'loaded': bool(image.has_data), 'packed': bool(packed),
            'packedBytes': packed.size if packed else None,
            'packedSha256': hashlib.sha256(bytes(packed.data)).hexdigest() if packed else None,
            'sourcePath': image.filepath, 'colorspace': image.colorspace_settings.name,
            'pixelSamples': len(samples), 'finitePixelSamples': len(finite_samples),
            'sampleMin': min(finite_samples) if finite_samples else None,
            'sampleMax': max(finite_samples) if finite_samples else None, 'decodeError': error}


def material_audit(mat):
    nodes = mat.node_tree.nodes if mat.node_tree else []
    return {'name': mat.name, 'useNodes': mat.use_nodes, 'diffuseColor': list(mat.diffuse_color),
            'images': [{'node': n.name, 'image': n.image.name if n.image else None,
                        'connectedOutputs': [o.name for o in n.outputs if o.is_linked]}
                       for n in nodes if n.type == 'TEX_IMAGE'],
            'principled': [{'name': n.name,
                           'baseColorLinked': n.inputs['Base Color'].is_linked,
                           'alphaLinked': n.inputs['Alpha'].is_linked,
                           'normalLinked': n.inputs['Normal'].is_linked}
                          for n in nodes if n.type == 'BSDF_PRINCIPLED']}


def render_source(objects, output, front):
    points = [o.matrix_world @ Vector(c) for o in objects for c in o.bound_box]
    low = Vector([min(p[i] for p in points) for i in range(3)])
    high = Vector([max(p[i] for p in points) for i in range(3)])
    center = (low + high) * .5
    height = high.z - low.z
    assert height > 0
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.render.threads_mode = 'FIXED'
    scene.render.threads = 2
    scene.render.resolution_x = scene.render.resolution_y = 768
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.view_settings.view_transform = 'AgX'
    scene.world = bpy.data.worlds.new('Original asset neutral review')
    scene.world.use_nodes = True
    background = scene.world.node_tree.nodes['Background']
    background.inputs['Color'].default_value = (.24, .27, .30, 1)
    background.inputs['Strength'].default_value = .6
    directions = {'-y': Vector((0, -1, 0)), '+y': Vector((0, 1, 0)),
                  '-x': Vector((-1, 0, 0)), '+x': Vector((1, 0, 0))}
    facing = directions[front]
    right = Vector((facing.y, -facing.x, 0))
    for label, horizontal, depth, vertical, power in (
            ('Key', -1.2, 1.8, 2, 1000), ('Fill', 1.5, .8, 1, 650),
            ('Rim', .5, -1.5, 1.8, 850)):
        data = bpy.data.lights.new(label, 'AREA')
        data.energy = power * (height / 1.8) ** 2
        data.shape = 'DISK'
        data.size = height * 1.1
        light = bpy.data.objects.new(label, data)
        scene.collection.objects.link(light)
        light.location = center + (right * horizontal + facing * depth + Vector((0, 0, vertical))) * height
        light.rotation_euler = (center - light.location).to_track_quat('-Z', 'Y').to_euler()
    data = bpy.data.cameras.new('Original source review camera')
    camera = bpy.data.objects.new(data.name, data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    data.type = 'ORTHO'
    data.ortho_scale = max(height, high.x - low.x, high.y - low.y) * 1.17
    data.lens = 50
    cameras = []
    for name, direction in [('front', facing), ('side', right), ('back', -facing)]:
        camera.location = center + direction * height * 3 + Vector((0, 0, height * .03))
        camera.rotation_euler = (center - camera.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = str(output / (name + '.png'))
        bpy.ops.render.render(write_still=True)
        cameras.append({'view': name, 'position': list(camera.location), 'target': list(center),
                        'orthographicScale': data.ortho_scale, 'frontConvention': front})
    return cameras


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--input', required=True, type=Path)
    parser.add_argument('--output', required=True, type=Path)
    parser.add_argument('--render', action='store_true')
    parser.add_argument('--front', choices=['-y', '+y', '-x', '+x'], default='-y')
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
    source, output = args.input.resolve(strict=True), args.output.resolve()
    assert source.suffix.lower() == '.glb', 'Use the completed original .glb, never .crdownload'
    assert source != output and source.parent != output, 'Keep inspection outputs separate from the original'
    before_stat = source.stat()
    with source.open('rb') as stream:
        header = stream.read(12)
    magic, version, declared_size = struct.unpack('<4sII', header)
    assert magic == b'glTF' and version == 2 and declared_size == before_stat.st_size, 'Incomplete or invalid GLB'
    source_sha = digest(source)
    output.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.import_scene.gltf(filepath=str(source))
    meshes = sorted((o for o in bpy.context.scene.objects if o.type == 'MESH'), key=lambda o: o.name)
    assert meshes, 'No mesh objects imported'
    report = {'sourcePath': str(source), 'sourceBytes': before_stat.st_size,
              'sourceSha256': source_sha, 'blenderVersion': bpy.app.version_string,
              'meshes': [mesh_audit(o) for o in meshes],
              'materials': [material_audit(m) for m in bpy.data.materials],
              'images': [image_audit(i) for i in bpy.data.images if i.type == 'IMAGE'],
              'armatures': [{'name': o.name, 'bones': len(o.data.bones)}
                            for o in bpy.context.scene.objects if o.type == 'ARMATURE'],
              'actions': [{'name': a.name, 'frameRange': list(a.frame_range)} for a in bpy.data.actions],
              'bindingDecision': 'Await original textured front/side/back review; no automatic binding or LOD.',
              'connectivityScope': 'Indexed components can establish separate pieces. A shared component alone does not establish abnormal hand-waist fusion; inspect contact surfaces in renders before deciding.',
              'sourceMaterialsModified': False, 'savedBlend': False}
    report['triangles'] = sum(m['triangles'] for m in report['meshes'])
    previous = output / 'source-audit.json'
    if not args.render and previous.exists():
        old = json.loads(previous.read_text())
        if old.get('sourceSha256') == source_sha and 'cameras' in old:
            report['cameras'] = old['cameras']
            report['renderReuse'] = 'Existing original-material renders of the same source SHA; topology audit rerun only.'
    write_json(output / 'source-audit.json', report)
    if args.render:
        report['cameras'] = render_source(meshes, output, args.front)
    assert source.stat().st_size == before_stat.st_size and source.stat().st_mtime_ns == before_stat.st_mtime_ns
    assert digest(source) == source_sha, 'Original file changed during inspection'
    report['sourceUnchanged'] = True
    report['outputBytes'] = sum(p.stat().st_size for p in output.rglob('*') if p.is_file())
    assert report['outputBytes'] < 100 * 1024 * 1024
    write_json(output / 'source-audit.json', report)
    print('OTTOMAN144_SOURCE_AUDIT_COMPLETE', report['triangles'], 'triangles', len(report['armatures']), 'armatures', source_sha)


if __name__ == '__main__':
    main()
