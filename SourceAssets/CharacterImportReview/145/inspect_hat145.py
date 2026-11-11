"""Inspect the author's unmodified FBX; no production asset installation."""
import bpy
import hashlib
import json
import sys
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Builds/AssetResearch145/JanissaryHat'
SOURCE = OUT / 'original/source/turenian börk2.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(SOURCE))
objects = []
for obj in bpy.context.scene.objects:
    if obj.type != 'MESH':
        continue
    mesh = obj.data
    if not mesh.vertices:
        objects.append({'object': obj.name, 'vertices': 0, 'triangles': 0})
        continue
    mesh.calc_loop_triangles()
    points = [obj.matrix_world @ v.co for v in mesh.vertices]
    neighbours = [[] for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        neighbours[a].append(b)
        neighbours[b].append(a)
    seen, components, component_ids = set(), [], {}
    for seed in range(len(mesh.vertices)):
        if seed in seen:
            continue
        stack, group = [seed], []
        seen.add(seed)
        while stack:
            i = stack.pop()
            group.append(i)
            for j in neighbours[i]:
                if j not in seen:
                    seen.add(j)
                    stack.append(j)
        subset = [points[i] for i in group]
        for i in group:
            component_ids[i] = len(components)
        components.append({'vertices': len(group), 'min': [min(p[a] for p in subset) for a in range(3)], 'max': [max(p[a] for p in subset) for a in range(3)]})
    objects.append({'object': obj.name, 'vertices': len(mesh.vertices), 'triangles': len(mesh.loop_triangles), 'uvLayers': [u.name for u in mesh.uv_layers], 'materials': [m.name if m else None for m in mesh.materials], 'min': [min(p[a] for p in points) for a in range(3)], 'max': [max(p[a] for p in points) for a in range(3)], 'components': sorted(components, key=lambda c: c['vertices'], reverse=True)})
    if '--components' in sys.argv:
        palette = [(.8,.12,.08,1),(.05,.5,.8,1),(.7,.5,.08,1),(.15,.7,.1,1),(.6,.08,.7,1),(.03,.6,.6,1)]
        mesh.materials.clear()
        for i, component in enumerate(components):
            mat = bpy.data.materials.new('Component '+str(i))
            mat.diffuse_color = palette[i % len(palette)]
            mat.use_nodes = True
            mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value = mat.diffuse_color
            mesh.materials.append(mat)
        for face in mesh.polygons:
            face.material_index = component_ids[face.vertices[0]]
report = {'sourceSha256': hashlib.sha256(SOURCE.read_bytes()).hexdigest(), 'objects': objects, 'images': [{'name': i.name, 'size': list(i.size)} for i in bpy.data.images], 'armatures': len([o for o in bpy.data.objects if o.type == 'ARMATURE'])}
(OUT / 'source-inspection.json').write_text(json.dumps(report, indent=2)+'\n')
print('HAT145_INSPECT', json.dumps(report))

meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH' and len(o.data.vertices)]
world_points = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
low = Vector(tuple(min(p[a] for p in world_points) for a in range(3)))
high = Vector(tuple(max(p[a] for p in world_points) for a in range(3)))
center = (low + high) / 2
height = high.z - low.z
for obj in meshes:
    for vertex in obj.data.vertices:
        vertex.co = (obj.matrix_world @ vertex.co - center) / height
    obj.matrix_world.identity()
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 24
scene.render.threads_mode = 'FIXED'
scene.render.threads = 2
scene.render.resolution_x = 640
scene.render.resolution_y = 640
scene.render.resolution_percentage = 100
scene.world = bpy.data.worlds.new('Inspection world')
scene.world.use_nodes = True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value = (.15, .18, .22, 1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value = .7
scene.view_settings.view_transform = 'AgX'
for loc, power, size in [((2, -3, 3), 350, 3), ((-3, -1, 1), 220, 3), ((0, 2, 2), 300, 2)]:
    light = bpy.data.lights.new('Soft inspection light', 'AREA')
    light.energy = power
    light.shape = 'DISK'
    light.size = size
    obj = bpy.data.objects.new(light.name, light)
    scene.collection.objects.link(obj)
    obj.location = loc
    obj.rotation_euler = (-obj.location).to_track_quat('-Z', 'Y').to_euler()
camera = bpy.data.cameras.new('Inspection camera')
camera.type = 'ORTHO'
camera.ortho_scale = 1.25
cam = bpy.data.objects.new('Inspection camera', camera)
scene.collection.objects.link(cam)
scene.camera = cam
for name, loc in [('front', (0, -3, .35)), ('back', (0, 3, .35)), ('side', (3, 0, .35))]:
    cam.location = loc
    cam.rotation_euler = (-cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = str(OUT / (name + ('-components' if '--components' in sys.argv else '') + '.png'))
    bpy.ops.render.render(write_still=True)
