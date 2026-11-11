"""Prepare a low-poly, UV-mapped CC-BY hat accessory; not a complete unit."""
import bpy
import bmesh
import json
import hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Builds/AssetResearch145/JanissaryHat/Prepared'
SOURCE = ROOT / 'Builds/AssetResearch145/JanissaryHat/original/source/turenian börk2.fbx'
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(SOURCE))
obj = next(o for o in bpy.data.objects if o.type == 'MESH' and len(o.data.vertices))
for other in list(bpy.data.objects):
    if other != obj:
        bpy.data.objects.remove(other, do_unlink=True)
mesh = obj.data
mesh.calc_loop_triangles()
source_triangles = len(mesh.loop_triangles)
matrix = obj.matrix_world.copy()
points = [matrix @ v.co for v in mesh.vertices]

# The original is an untextured sculpt. Assign the protruding spoon ornament
# a separate surface; all felt, including its sculpted lower seam, stays cloth.
def spoon(p):
    z, x, y = p.z, abs(p.x), p.y
    contour = [(18.7,.55),(20,.45),(27,.5),(29,1.05),(31.5,1.18),(33.5,.82),(35.8,.10)]
    if not contour[0][0] <= z <= contour[-1][0]:
        return False
    for (a, u), (b, v) in zip(contour, contour[1:]):
        if a <= z <= b:
            width = u + (v-u)*(z-a)/(b-a)
            return x < width and y < -11.55 + (z-20)*.41
    return False

def material(name, color, metallic, roughness, fabric=False):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    n, links = mat.node_tree.nodes, mat.node_tree.links
    shader = n.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Metallic'].default_value = metallic
    shader.inputs['Roughness'].default_value = roughness
    if fabric:
        noise = n.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = 300
        noise.inputs['Detail'].default_value = 2
        ramp = n.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].color = (.58,.55,.47,1)
        ramp.color_ramp.elements[1].color = (.82,.79,.70,1)
        links.new(noise.outputs['Fac'], ramp.inputs['Fac'])
        links.new(ramp.outputs['Color'], shader.inputs['Base Color'])
        bump = n.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value = .18
        bump.inputs['Distance'].default_value = .00035
        links.new(noise.outputs['Fac'], bump.inputs['Height'])
        links.new(bump.outputs['Normal'], shader.inputs['Normal'])
        shader.inputs['Sheen Weight'].default_value = .25
    return mat

mesh.materials.clear()
mesh.materials.append(material('Ivory felt', (.78,.74,.64), 0, .88, True))
mesh.materials.append(material('Restrained brass ornament', (.42,.25,.07), .8, .38))
for face in mesh.polygons:
    center = sum((points[i] for i in face.vertices), Vector()) / len(face.vertices)
    face.material_index = 1 if spoon(center) else 0

# Approximate adult mounting scale; the final character fitting determines size.
# Origin is the front/side opening level, so the rear drape hangs below it.
for vertex, p in zip(mesh.vertices, points):
    vertex.co = (p - Vector((0,0,18))) * .015
obj.matrix_world.identity()
obj.name = 'JanissaryBork145'
bm = bmesh.new()
bm.from_mesh(mesh)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
bm.to_mesh(mesh)
bm.free()
mesh.update()
mesh.calc_loop_triangles()
source_bvh = BVHTree.FromPolygons([v.co.copy() for v in mesh.vertices], [tuple(t.vertices) for t in mesh.loop_triangles], all_triangles=True)
source_samples = [v.co.copy() for v in mesh.vertices]
bpy.context.view_layer.objects.active = obj
obj.select_set(True)
decimate = obj.modifiers.new('Silhouette preserving accessory LOD', 'DECIMATE')
decimate.ratio = .16
decimate.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier=decimate.name)
mesh = obj.data
mesh.calc_loop_triangles()
low_bvh = BVHTree.FromPolygons([v.co.copy() for v in mesh.vertices], [tuple(t.vertices) for t in mesh.loop_triangles], all_triangles=True)
distances = sorted(low_bvh.find_nearest(p)[3] for p in source_samples)
reverse = sorted(source_bvh.find_nearest(v.co)[3] for v in mesh.vertices)
for uv in list(mesh.uv_layers):
    mesh.uv_layers.remove(uv)
mesh.uv_layers.new(name='AccessoryUV')
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.015)
bpy.ops.object.mode_set(mode='OBJECT')
for poly in mesh.polygons:
    poly.use_smooth = True

scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 24
scene.render.threads_mode = 'FIXED'
scene.render.threads = 2
scene.render.image_settings.file_format = 'PNG'
scene.render.bake.margin = 8
scene.render.bake.use_pass_direct = False
scene.render.bake.use_pass_indirect = False
scene.render.bake.use_pass_color = True
maps = []
for label, bake_type, size, space in [('Albedo','DIFFUSE',1024,'sRGB'),('Normal','NORMAL',1024,'Non-Color'),('Roughness','ROUGHNESS',512,'Non-Color')]:
    img = bpy.data.images.new('Bork145'+label, width=size, height=size, alpha=False)
    img.colorspace_settings.name = space
    for mat in mesh.materials:
        node = mat.node_tree.nodes.new('ShaderNodeTexImage')
        node.image = img
        mat.node_tree.nodes.active = node
    bpy.ops.object.bake(type=bake_type)
    img.filepath_raw = str(OUT / ('Bork145'+label+'.png'))
    img.save()
    maps.append({'path': img.filepath_raw, 'size': size, 'colorSpace': space})

bpy.ops.export_scene.fbx(filepath=str(OUT/'JanissaryBork145.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
# Keep one editable derivative; original FBX and maps remain separately intact.
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'JanissaryBork145.blend'))

scene.world = bpy.data.worlds.new('Neutral review world')
scene.world.use_nodes = True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.15,.18,.22,1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.7
scene.view_settings.view_transform='AgX'
center = sum((obj.matrix_world @ Vector(v) for v in obj.bound_box), Vector())/8
for loc, power in [((1,-1.5,1.5),150),((-1,-.5,.5),90),((0,1,1.2),100)]:
    data=bpy.data.lights.new('Soft light','AREA'); data.energy=power; data.shape='DISK'; data.size=1.5
    light=bpy.data.objects.new('Soft light',data); scene.collection.objects.link(light)
    light.location=Vector(loc)+center; light.rotation_euler=(center-light.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('Accessory review'); data.type='ORTHO'; data.ortho_scale=.68
cam=bpy.data.objects.new('Accessory review',data); scene.collection.objects.link(cam); scene.camera=cam
scene.render.resolution_x=640; scene.render.resolution_y=640; scene.render.resolution_percentage=100
for label, loc in [('front',(0,-2,.24)),('side',(2,0,.24)),('back',(0,2,.24))]:
    cam.location=Vector(loc)+center; cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(OUT/(label+'.png')); bpy.ops.render.render(write_still=True)

mesh.calc_loop_triangles()
uv=mesh.uv_layers.active.data
uv_areas=[]
for tri in mesh.loop_triangles:
    a,b,c=[uv[i].uv for i in tri.loops]
    uv_areas.append(abs((b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x)))
report={'sourceSha256':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),'sourceTriangles':source_triangles,'preparedTriangles':len(mesh.loop_triangles),'vertices':len(mesh.vertices),'materials':[m.name for m in mesh.materials],'metalFaces':sum(p.material_index==1 for p in mesh.polygons),'heightMeters':max(v.co.z for v in mesh.vertices)-min(v.co.z for v in mesh.vertices),'sourceToLowMaxMeters':max(distances),'sourceToLow95Meters':distances[int(len(distances)*.95)],'lowToSourceMaxMeters':max(reverse),'degenerateUVTriangles':sum(a<1e-12 for a in uv_areas),'maps':maps,'installedInProduction':False,'scope':'Detached hat accessory with new authored materials; not a complete unit or animation acceptance.'}
(OUT/'prepared-review.json').write_text(json.dumps(report,indent=2)+'\n')
print('HAT145_PREPARED',json.dumps(report))
