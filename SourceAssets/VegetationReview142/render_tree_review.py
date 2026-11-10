"""Render original or derived geometry with shared comparison framing and lighting."""
import bpy
import json
import sys
from pathlib import Path
from mathutils import Vector

args = sys.argv[sys.argv.index('--') + 1:]
collection_name, output_dir = args[0], Path(args[1])
prefix = args[2] if len(args) > 2 else 'tree-small-02-author-lod1'
output_dir.mkdir(parents=True, exist_ok=True)
collection = bpy.data.collections.get(collection_name)
if collection is None:
    raise RuntimeError('Missing author collection: ' + collection_name)
sources = [o for o in collection.all_objects if o.type == 'MESH']
if not sources:
    raise RuntimeError('No source meshes')
for obj in sources:
    for slot in obj.material_slots:
        for node in slot.material.node_tree.nodes:
            if node.type == 'TEX_IMAGE' and node.image:
                if not Path(bpy.path.abspath(node.image.filepath)).is_file():
                    raise RuntimeError('Texture not downloaded: ' + node.image.filepath)

scene = bpy.data.scenes.new('Tree 142 comparison review')
bpy.context.window.scene = scene
points = []
for source in sources:
    obj = source.copy()
    obj.data = source.data
    obj.hide_render = False
    obj.hide_viewport = False
    scene.collection.objects.link(obj)
    points.extend(obj.matrix_world @ Vector(p) for p in obj.bound_box)
low = Vector(tuple(min(p[a] for p in points) for a in range(3)))
high = Vector(tuple(max(p[a] for p in points) for a in range(3)))
actual_bounds = {'min': list(low), 'max': list(high)}
if len(args) > 3:
    reference = json.loads(Path(args[3]).read_text())['bounds_blender']
    low, high = Vector(reference['min']), Vector(reference['max'])
center = (low + high) * .5
height = high.z - low.z

world = bpy.data.worlds.new('Neutral daylight')
world.use_nodes = True
world.node_tree.nodes['Background'].inputs['Color'].default_value = (.55, .62, .72, 1)
world.node_tree.nodes['Background'].inputs['Strength'].default_value = .45
scene.world = world

def area(name, offset, power, size):
    data = bpy.data.lights.new(name, 'AREA')
    data.energy = power
    data.shape = 'DISK'
    data.size = size
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = center + Vector(offset)
    obj.rotation_euler = (center - obj.location).to_track_quat('-Z', 'Y').to_euler()

area('Daylight key', (4, -6, 8), 1800, 5)
area('Soft canopy fill', (-5, 3, 5), 1000, 6)
mesh = bpy.data.meshes.new('Review ground')
mesh.from_pydata([(-30, -30, low.z - .02), (30, -30, low.z - .02),
                  (30, 30, low.z - .02), (-30, 30, low.z - .02)], [], [(0, 1, 2, 3)])
ground = bpy.data.objects.new('Review ground', mesh)
scene.collection.objects.link(ground)
mat = bpy.data.materials.new('Neutral gray ground')
mat.diffuse_color = (.18, .20, .19, 1)
ground.data.materials.append(mat)

camera_data = bpy.data.cameras.new('Review camera')
camera = bpy.data.objects.new('Review camera', camera_data)
scene.collection.objects.link(camera)
camera_data.type = 'ORTHO'
camera_data.ortho_scale = max(height, high.x - low.x, high.y - low.y) * 1.30
scene.camera = camera
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 32
scene.cycles.use_denoising = True
scene.cycles.transparent_max_bounces = 256
scene.render.resolution_x = 768
scene.render.resolution_y = 768
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.view_settings.view_transform = 'AgX'
scene.render.film_transparent = False
views = {'front': (0, -12, .3), 'rts': (9, -12, 13)}
if len(args) > 4: views = {args[4]: views[args[4]]}
for name, offset in views.items():
    camera.location = center + Vector(offset)
    camera.rotation_euler = (center - camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = str(output_dir / (prefix + '-' + name + '.png'))
    bpy.ops.render.render(write_still=True, scene=scene.name)

report = {
    'source': bpy.data.filepath,
    'collection': collection_name,
    'geometry_changed_by_render': False,
    'triangles': sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in sources),
    'bounds_blender': actual_bounds,
    'camera_bounds_blender': {'min': list(low), 'max': list(high)},
    'materials': sorted({s.material.name for o in sources for s in o.material_slots}),
    'render': {'engine': 'Cycles CPU', 'transparent_max_bounces': 256, 'samples': 32, 'resolution': [768, 768], 'views': views},
}
(output_dir / (prefix + '-review.json')).write_text(json.dumps(report, indent=2))
print('TREE142_REVIEW_RENDER_PASS', report['triangles'], flush=True)
