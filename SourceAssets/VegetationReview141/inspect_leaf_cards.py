import bpy
import json
import sys
from pathlib import Path
import numpy as np

output = Path(sys.argv[sys.argv.index('--') + 1])
records = []
for obj in bpy.data.collections['tree_small_02_leaves_LOD1'].objects:
    mesh = obj.data
    uv = np.array([tuple(mesh.uv_layers.active.data[l.index].uv) for l in mesh.loops])
    xyz = np.array([tuple(mesh.vertices[l.vertex_index].co) for l in mesh.loops])
    design = np.column_stack((uv, np.ones(len(uv))))
    fit, _, _, _ = np.linalg.lstsq(design, xyz, rcond=None)
    errors = np.linalg.norm(design @ fit - xyz, axis=1)
    records.append({'object': obj.name, 'triangles': sum(len(p.vertices)-2 for p in mesh.polygons),
                    'dimensions': list(obj.dimensions), 'uv_min': uv.min(axis=0).tolist(),
                    'uv_max': uv.max(axis=0).tolist(), 'fit_uv_to_xyz': fit.tolist(),
                    'rms_error_m': float(np.sqrt(np.mean(errors**2))),
                    'max_error_m': float(errors.max()),
                    'max_error_over_max_dimension': float(errors.max()/max(obj.dimensions)),
                    'materials': [s.material.name for s in obj.material_slots]})

obj = bpy.data.objects['tree_small_02_geometry_nodes']
modifier = next(m for m in obj.modifiers if m.type == 'NODES')
group = modifier.node_group
interface = []
for item in group.interface.items_tree:
    if item.item_type == 'SOCKET':
        try:
            value = modifier[item.identifier]
        except (KeyError, TypeError):
            value = None
        interface.append({'name': item.name, 'identifier': item.identifier, 'in_out': item.in_out,
                          'default': str(getattr(item, 'default_value', None)),
                          'modifier_value': str(value)})
nodes = []
for node in group.nodes:
    vals = {}
    for socket in node.inputs:
        if hasattr(socket, 'default_value') and not socket.is_linked:
            vals[socket.name] = str(socket.default_value)
    nodes.append({'name': node.name, 'type': node.bl_idname, 'values': vals,
                  'group': node.node_tree.name if node.type == 'GROUP' else None})
links = [(l.from_node.name, l.from_socket.name, l.to_node.name, l.to_socket.name) for l in group.links]
material_triangles = {}
static = bpy.data.objects['tree_small_02_LOD1']
for poly in static.data.polygons:
    name = static.material_slots[poly.material_index].material.name
    material_triangles[name] = material_triangles.get(name, 0) + len(poly.vertices)-2
report = {'leaf_uv_fits': records, 'geometry_nodes': {'object': obj.name, 'group': group.name,
          'interface': interface, 'nodes': nodes, 'links': links},
          'author_lod1_material_triangles': material_triangles}
output.write_text(json.dumps(report, indent=2))
print(json.dumps(report, indent=2), flush=True)
