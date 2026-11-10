import bpy
import json
import sys
from collections import Counter, defaultdict
from pathlib import Path
import numpy as np

output = Path(sys.argv[sys.argv.index('--') + 1])
island_reports = []
for obj in bpy.data.collections['tree_small_02_leaves_LOD1'].objects:
    mesh = obj.data
    uv_data = mesh.uv_layers.active.data
    edge_faces = defaultdict(list)
    for face in mesh.polygons:
        corners = [(mesh.loops[i].vertex_index, tuple(round(x, 5) for x in uv_data[i].uv)) for i in face.loop_indices]
        for a, b in zip(corners, corners[1:] + corners[:1]):
            edge_faces[tuple(sorted((a, b)))].append(face.index)
    neighbors = defaultdict(set)
    for faces in edge_faces.values():
        for a in faces:
            neighbors[a].update(faces)
    unseen = set(range(len(mesh.polygons)))
    islands = []
    while unseen:
        stack = [unseen.pop()]
        faces = []
        while stack:
            f = stack.pop()
            faces.append(f)
            for n in neighbors[f]:
                if n in unseen:
                    unseen.remove(n)
                    stack.append(n)
        loops = [i for f in faces for i in mesh.polygons[f].loop_indices]
        uv = np.array([tuple(uv_data[i].uv) for i in loops])
        xyz = np.array([tuple(mesh.vertices[mesh.loops[i].vertex_index].co) for i in loops])
        design = np.column_stack((uv, np.ones(len(uv))))
        fit, _, rank, _ = np.linalg.lstsq(design, xyz, rcond=None)
        err = np.linalg.norm(design @ fit - xyz, axis=1)
        islands.append({'triangles': sum(len(mesh.polygons[f].vertices)-2 for f in faces),
                        'fit_rank': int(rank), 'max_error_m': float(err.max()),
                        'uv_min': uv.min(axis=0).tolist(), 'uv_max': uv.max(axis=0).tolist()})
    island_reports.append({'object': obj.name, 'mesh': mesh.name, 'islands': islands, 'island_count': len(islands),
                           'two_triangle_cards_budget': 2 * len(islands)})

scene = bpy.data.scenes.new('Leaf instance audit')
bpy.context.window.scene = scene
source = bpy.data.objects['tree_small_02_geometry_nodes']
probe = source.copy()
scene.collection.objects.link(probe)
probe.hide_viewport = False
probe.hide_render = False
mod = next(m for m in probe.modifiers if m.type == 'NODES')
mod.show_viewport = True
mod.show_render = True
group = mod.node_group.copy()
mod.node_group = group
info = group.nodes['Collection Info']
for link in list(info.inputs['Collection'].links):
    group.links.remove(link)
info.inputs['Collection'].default_value = bpy.data.collections['tree_small_02_leaves_LOD1']
sink = group.nodes['Group Output'].inputs['Geometry']
for link in list(sink.links):
    group.links.remove(link)
group.links.new(group.nodes['Rotate Instances'].outputs['Instances'], sink)
bpy.context.view_layer.update()
graph = bpy.context.evaluated_depsgraph_get()
instances = []
for instance in graph.object_instances:
    if instance.is_instance:
        instances.append({'object': instance.object.name,
                          'original': instance.object.original.name,
                          'mesh': instance.object.data.name if instance.object.data else None,
                          'instance_object': instance.instance_object.name if instance.instance_object else None,
                          'matrix_world': [list(row) for row in instance.matrix_world]})
counts = Counter(i['mesh'] for i in instances)
by_mesh = {r['mesh']: r for r in island_reports}
budget = sum(n * by_mesh[name]['two_triangle_cards_budget'] for name, n in counts.items())
report = {'islands': island_reports, 'instance_counts': dict(counts), 'total_instances': len(instances),
          'uv_island_card_triangle_budget': budget}
output.write_text(json.dumps(report, indent=2))
output.with_name('leaf-instance-transforms.json').write_text(json.dumps(instances))
print('TREE141_ISLAND_AUDIT', [(r['object'], r['island_count']) for r in island_reports], dict(counts), len(instances), flush=True)
