"""Bake original 3D leaf clusters into an alpha atlas; original images stay unchanged."""
import bpy
import json
import sys
from pathlib import Path
import numpy as np
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index('--') + 1:]
out = Path(args[0]); out.mkdir(parents=True, exist_ok=True)
letters = 'a' if len(args) > 1 and args[1] == 'a' else 'abcd'
columns, rows = (2, 1) if letters == 'a' else (4, 2)
scene = bpy.data.scenes.new('Original geometry leaf atlas bake')
bpy.context.window.scene = scene
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 24
scene.cycles.transparent_max_bounces = 48
scene.render.film_transparent = True
scene.render.resolution_x = columns * 256
scene.render.resolution_y = rows * 256
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.render.image_settings.color_depth = '8'
scene.view_settings.view_transform = 'Standard'
scene.view_settings.look = 'None'
scene.view_settings.exposure = 0
scene.view_settings.gamma = 1

source_mat = bpy.data.materials['tree_small_02_leaves']
images = [n.image for n in source_mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image]
diffuse = next(i for i in images if '_diff' in i.name)
alpha = next(i for i in images if '_alpha' in i.name)
for image in (diffuse, alpha):
    if not Path(bpy.path.abspath(image.filepath)).is_file():
        raise RuntimeError('Missing source image: ' + image.filepath)
mat = bpy.data.materials.new('Original leaf albedo and alpha bake')
mat.use_nodes = True
nodes, links = mat.node_tree.nodes, mat.node_tree.links
nodes.clear()
diff_node = nodes.new('ShaderNodeTexImage'); diff_node.image = diffuse
alpha_node = nodes.new('ShaderNodeTexImage'); alpha_node.image = alpha
emission = nodes.new('ShaderNodeEmission')
transparent = nodes.new('ShaderNodeBsdfTransparent')
mix = nodes.new('ShaderNodeMixShader')
output = nodes.new('ShaderNodeOutputMaterial')
links.new(diff_node.outputs['Color'], emission.inputs['Color'])
links.new(alpha_node.outputs['Color'], mix.inputs[0])
links.new(transparent.outputs[0], mix.inputs[1])
links.new(emission.outputs[0], mix.inputs[2])
links.new(mix.outputs[0], output.inputs['Surface'])

frames = []
for letter in letters:
    source = bpy.data.objects['tree_small_02_leaves_' + letter + '_LOD1']
    xyz = np.array([tuple(v.co) for v in source.data.vertices])
    _, axes = np.linalg.eigh(np.cov(xyz.T))
    u = axes[:, 1]; v = axes[:, 2]; n = np.cross(u, v)
    for view in range(2):
        uu = u if view == 0 else n
        nn = np.cross(uu, v)
        basis = np.array([uu, v, nn])
        local = xyz @ basis.T
        lo, hi = local.min(axis=0), local.max(axis=0)
        center = basis.T @ ((lo + hi) * .5)
        extent = float(max(hi[0] - lo[0], hi[1] - lo[1]) * 1.08)
        index = len(frames); column, row = index % columns, index // columns
        transform = Matrix.Identity(4)
        for a in range(3):
            for b in range(3): transform[a][b] = float(basis[a, b] / extent)
        offset = np.array([column + .5, row + .5, 0]) - basis @ center / extent
        for a in range(3): transform[a][3] = float(offset[a])
        obj = source.copy(); obj.data = source.data.copy()
        obj.data.materials.clear(); obj.data.materials.append(mat)
        for poly in obj.data.polygons: poly.material_index = 0
        obj.matrix_world = transform; obj.hide_render = False; obj.hide_viewport = False
        scene.collection.objects.link(obj)
        frames.append({'letter': letter, 'view': view, 'source_object': source.name,
                       'source_mesh': source.data.name, 'center': center.tolist(),
                       'u': uu.tolist(), 'v': v.tolist(), 'normal': nn.tolist(), 'extent': extent,
                       'uv_min': [column/columns, row/rows],
                       'uv_max': [(column+1)/columns, (row+1)/rows]})

camera_data = bpy.data.cameras.new('Atlas orthographic camera')
camera = bpy.data.objects.new('Atlas orthographic camera', camera_data)
scene.collection.objects.link(camera)
camera.location = (columns*.5, rows*.5, 10)
camera.rotation_euler = (0, 0, 0)
camera_data.type = 'ORTHO'; camera_data.sensor_fit = 'HORIZONTAL'; camera_data.ortho_scale = columns
scene.camera = camera
name = 'leaf-a-atlas' if letters == 'a' else 'leaf-clusters-atlas'
scene.render.filepath = str(out/(name+'.png'))
bpy.ops.render.render(write_still=True, scene=scene.name)
(out/(name+'.json')).write_text(json.dumps({'source': bpy.data.filepath, 'frames': frames,
    'resolution': [columns*256, rows*256], 'source_images_unchanged': True,
    'bake': 'Original mesh/UV alpha coverage, emission albedo, orthographic Cycles render'}, indent=2))
print('TREE141_LEAF_BAKE_PASS', name, len(frames), flush=True)
