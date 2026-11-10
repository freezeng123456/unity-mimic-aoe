"""Offline derived tree: baked leaf cards at unchanged author GN instance transforms."""
import bpy
import bmesh
import json
import sys
from pathlib import Path
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index('--') + 1:]
root = Path(args[0]).resolve()
out = root/'Derived'; out.mkdir(exist_ok=True)
atlas = root/'Baked/leaf-clusters-atlas.png'
frames = json.loads((root/'Baked/leaf-clusters-atlas.json').read_text())['frames']
instances = json.loads((root/'leaf-instance-transforms.json').read_text())
by_mesh = {}
for frame in frames: by_mesh.setdefault(frame['source_mesh'], []).append(frame)

scene = bpy.data.scenes.new('Tree 141 leaf card asset')
bpy.context.window.scene = scene
collection = bpy.data.collections.new('tree_small_02_cards141')
scene.collection.children.link(collection)
source = bpy.data.objects['tree_small_02_LOD1']
gn_source = bpy.data.objects['tree_small_02_geometry_nodes']
alignment = source.matrix_world @ gn_source.matrix_world.inverted()

vertices, faces, uvs = [], [], []
for instance in instances:
    transform = alignment @ Matrix(instance['matrix_world'])
    for frame in by_mesh[instance['mesh']]:
        center, u, v = Vector(frame['center']), Vector(frame['u']), Vector(frame['v'])
        radius = frame['extent']*.5
        points = [center-u*radius-v*radius, center+u*radius-v*radius,
                  center+u*radius+v*radius, center-u*radius+v*radius]
        first = len(vertices)
        vertices.extend(tuple(transform @ p) for p in points)
        faces.append(tuple(range(first, first+4)))
        lo, hi = frame['uv_min'], frame['uv_max']
        uvs.extend([(lo[0],lo[1]),(hi[0],lo[1]),(hi[0],hi[1]),(lo[0],hi[1])])
mesh = bpy.data.meshes.new('Original GN leaf placement with baked cards')
mesh.from_pydata(vertices, [], faces)
layer = mesh.uv_layers.new(name='UVMap')
for i, uv in enumerate(uvs): layer.data[i].uv = uv
leaves = bpy.data.objects.new('Tree141_BakedLeaves', mesh)
collection.objects.link(leaves)
material = bpy.data.materials.new('Tree141 baked original leaf clusters')
material.use_nodes = True
nodes, links = material.node_tree.nodes, material.node_tree.links
shader = nodes.get('Principled BSDF')
shader.inputs['Roughness'].default_value = .85
shader.inputs['Specular IOR Level'].default_value = .12
image_node = nodes.new('ShaderNodeTexImage')
image_node.image = bpy.data.images.load(str(atlas), check_existing=True)
links.new(image_node.outputs['Color'], shader.inputs['Base Color'])
cutout = nodes.new('ShaderNodeMath'); cutout.operation = 'GREATER_THAN'
cutout.inputs[1].default_value = .35
links.new(image_node.outputs['Alpha'], cutout.inputs[0])
links.new(cutout.outputs[0], shader.inputs['Alpha'])
mesh.materials.append(material)

records = [{'name': leaves.name, 'triangles': len(faces)*2, 'vertices': len(vertices)}]
for suffix, target in [('branches', 2100), ('trunk', 1400)]:
    wanted = next(i for i, slot in enumerate(source.material_slots) if slot.material.name.endswith(suffix))
    mat = source.material_slots[wanted].material
    data = source.data.copy()
    bm = bmesh.new(); bm.from_mesh(data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != wanted], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    for face in bm.faces: face.material_index = 0
    bm.to_mesh(data); bm.free()
    data.materials.clear(); data.materials.append(mat)
    obj = bpy.data.objects.new('Tree141_'+suffix.title(), data)
    collection.objects.link(obj); obj.matrix_world = source.matrix_world.copy()
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True); bpy.context.view_layer.objects.active = obj
    original_triangles = sum(len(p.vertices)-2 for p in data.polygons)
    decimate = obj.modifiers.new('Wood silhouette LOD', 'DECIMATE')
    decimate.ratio = target/original_triangles
    decimate.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=decimate.name)
    records.append({'name': obj.name, 'source_triangles': original_triangles,
                    'triangles': sum(len(p.vertices)-2 for p in obj.data.polygons),
                    'vertices': len(obj.data.vertices)})

total = sum(r['triangles'] for r in records)
if not 10000 <= total <= 20000: raise RuntimeError('Tree triangle budget: '+str(total))
bpy.data.libraries.write(str(out/'TreeSmall02Cards141.blend'), {scene}, path_remap='ABSOLUTE', compress=True)
bpy.ops.object.select_all(action='DESELECT')
for obj in collection.objects: obj.select_set(True)
bpy.context.view_layer.objects.active = leaves
bpy.ops.export_scene.fbx(filepath=str(out/'TreeSmall02Cards141.fbx'), use_selection=True,
    object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
    bake_anim=False, use_mesh_modifiers=True, mesh_smooth_type='FACE', path_mode='STRIP', add_leaf_bones=False)
report = {'source': bpy.data.filepath, 'author_lod1_triangles': 495533,
          'original_gn_instances': len(instances), 'cards_per_instance': 2,
          'meshes': records, 'total_triangles': total, 'atlas': str(atlas),
          'atlas_resolution': [1024,512], 'original_images_edited': False,
          'derived_images': 'Blender orthographic render of original geometry and original texture alpha',
          'leaf_alpha_cutoff': .35, 'runtime_imported': False}
(out/'derived-tree-report.json').write_text(json.dumps(report, indent=2))
print('TREE141_CARD_TREE_PASS', json.dumps(report), flush=True)
