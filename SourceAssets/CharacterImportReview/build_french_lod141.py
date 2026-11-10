"""Create the unrigged French author's per-part LOD; preserve materials and UVs.

Blender -b -t 2 --python-exit-code 1 --python build_french_lod141.py -- \
  --source '.../French soldier 78.fbx' --output '.../French/LOD' --skip-render
Then use --render-only for identical front/three-quarter source/LOD cameras.
No skin/weight functions are used: the acquired source has no armature.
"""
import argparse
import hashlib
import html
import json
import math
import statistics
import sys
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

BUDGET = {'Head_1': 3400, 'Hands_1': 2600, 'Cap': 1900, 'Eyeball1_1': 300,
          'Jacket': 4100, 'Trousers_1': 2100, 'Shoes1_2': 1400, 'Epps_04': 1000,
          'Belt_2': 750, 'Blanket_2': 850, 'Knapsack_05_04': 900,
          'Pouches_05_01': 650, 'Cross_strap_bag_2': 1100}
VARIANTS = ('French_Source612k', 'French_LOD0_21k')


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def write_json(path, obj):
    Path(path).write_text(json.dumps(obj, indent=2, ensure_ascii=False) + '\n')


def meshes():
    return sorted((o for o in bpy.context.scene.objects if o.type == 'MESH'), key=lambda o: o.name)


def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def bounds():
    pts = [o.matrix_world @ Vector(c) for o in meshes() for c in o.bound_box]
    return ([min(p[i] for p in pts) for i in range(3)],
            [max(p[i] for p in pts) for i in range(3)])


def components(obj):
    parents = list(range(len(obj.data.vertices)))
    def find(i):
        while parents[i] != i:
            parents[i] = parents[parents[i]]
            i = parents[i]
        return i
    for edge in obj.data.edges:
        a, b = map(find, edge.vertices)
        if a != b:
            parents[a] = b
    return len({find(i) for i in range(len(parents))})


def audit_part(obj):
    uv = obj.data.uv_layers.active
    finite = bool(uv) and all(math.isfinite(c) for loop in uv.data for c in loop.uv)
    obj.data.calc_loop_triangles()
    materials = {m.name if m else '<empty>': 0 for m in obj.data.materials}
    for poly in obj.data.polygons:
        name = obj.data.materials[poly.material_index].name if obj.data.materials else '<empty>'
        materials[name] = materials.get(name, 0) + len(poly.vertices) - 2
    uvs = [c for loop in uv.data for c in loop.uv] if uv else []
    zero_uv = 0
    if uv:
        for tri in obj.data.loop_triangles:
            a, b, c = [uv.data[i].uv for i in tri.loops]
            if abs((b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x)) < 1e-12:
                zero_uv += 1
    return {'name': obj.name, 'vertices': len(obj.data.vertices), 'triangles': triangles(obj),
            'components': components(obj), 'uv_layers': [u.name for u in obj.data.uv_layers],
            'uv_finite': finite, 'uv_min': min(uvs) if uvs else None,
            'uv_max': max(uvs) if uvs else None, 'degenerate_uv_triangles': zero_uv,
            'materials': [m.name if m else None for m in obj.data.materials],
            'material_triangles': materials, 'vertex_groups': [g.name for g in obj.vertex_groups]}


def audit():
    parts = [audit_part(o) for o in meshes()]
    if any(not p['uv_finite'] for p in parts):
        raise RuntimeError('Missing or invalid UVs')
    if any(o.type == 'ARMATURE' for o in bpy.data.objects):
        raise RuntimeError('Unexpected armature in unrigged source/LOD')
    return {'triangles': sum(p['triangles'] for p in parts),
            'vertices': sum(p['vertices'] for p in parts), 'parts': parts,
            'bounds_min': bounds()[0], 'bounds_max': bounds()[1], 'armatures': 0,
            'images': [{'name': i.name, 'size': list(i.size), 'loaded': i.has_data,
                        'filepath': i.filepath} for i in bpy.data.images if i.type == 'IMAGE']}


def import_source(source):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.import_scene.fbx(filepath=str(source), use_image_search=True)
    bpy.context.scene.render.threads_mode = 'FIXED'
    bpy.context.scene.render.threads = 2


def extract_textures(source, output):
    folder = output / 'textures'
    folder.mkdir(parents=True, exist_ok=True)
    records = {}
    external_sources = []
    source_dir = source.parent.parent / 'textures'
    # Downloaded JPEG variants already exist in original/textures. Record them in
    # place; the LOD needs only the different, original embedded JPG bytes.
    for original in sorted(source_dir.iterdir()):
        if original.is_file():
            external_sources.append({'path': str(original), 'sha256': digest(original),
                'bytes': original.stat().st_size, 'retention': 'Existing original file; no duplicate copy'})
    for image in list(bpy.data.images):
        if image.type != 'IMAGE' or not image.filepath:
            continue
        name = Path(image.filepath.replace('\\', '/')).name
        raw = bytes(image.packed_file.data) if image.packed_file else Path(bpy.path.abspath(image.filepath)).read_bytes()
        h = hashlib.sha256(raw).hexdigest()
        dest = folder / name
        if dest.exists() and digest(dest) != h:
            dest = folder / (dest.stem + '_embedded_' + h[:8] + dest.suffix)
        dest.write_bytes(raw)
        assert digest(dest) == h
        item = records.setdefault(dest.name, {'path': str(dest.relative_to(output)), 'sha256': h,
            'bytes': len(raw), 'origin': 'Unmodified embedded source FBX bytes', 'embedded_image_names': []})
        item['embedded_image_names'].append(image.name)
        if image.packed_file:
            image.unpack(method='REMOVE')
        image.filepath = str(dest)
        image.reload()
        # Image reload is lazy in Blender: requesting pixels loads the source bytes.
        _ = image.pixels[0] if image.size[0] else None
        if not image.has_data:
            raise RuntimeError('Failed original texture reload: ' + dest.name)
    return sorted(records.values(), key=lambda r:r['path']), external_sources


def bvh_points(obj):
    obj.data.calc_loop_triangles()
    points = [obj.matrix_world @ v.co for v in obj.data.vertices]
    faces = [tuple(t.vertices) for t in obj.data.loop_triangles]
    return BVHTree.FromPolygons(points, faces, all_triangles=True), points


def protect_boundaries(obj):
    uv = obj.data.uv_layers.active.data
    sides = {}
    for poly in obj.data.polygons:
        loops = list(poly.loop_indices)
        for k, li in enumerate(loops):
            lj = loops[(k + 1) % len(loops)]
            a, b = obj.data.loops[li], obj.data.loops[lj]
            mapping = {a.vertex_index: Vector(uv[li].uv), b.vertex_index: Vector(uv[lj].uv)}
            sides.setdefault(a.edge_index, []).append((poly.normal.copy(), mapping, poly.material_index))
    weights = {}
    for edge in obj.data.edges:
        sides_here = sides.get(edge.index, [])
        weight = 1.0
        if len(sides_here) != 2:
            weight = .03
        elif sides_here[0][2] != sides_here[1][2]:
            weight = .02
        elif any((sides_here[0][1][v]-sides_here[1][1][v]).length > 1e-6 for v in edge.vertices):
            weight = .02
        elif sides_here[0][0].dot(sides_here[1][0]) < .5:
            weight = .12
        if weight < 1:
            for v in edge.vertices:
                weights[v] = min(weights.get(v, 1), weight)
    group = obj.vertex_groups.new(name='__temporary_LOD_boundary_priority')
    group.add(list(range(len(obj.data.vertices))), 1, 'REPLACE')
    for weight in (.02, .03, .12):
        ids = [i for i,w in weights.items() if w == weight]
        if ids:
            group.add(ids, weight, 'REPLACE')
    return group, len(weights)


def collapse(obj, target):
    before = triangles(obj)
    if target >= before:
        return 0
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    group, count = protect_boundaries(obj)
    mod = obj.modifiers.new('Per-component original-surface LOD', 'DECIMATE')
    mod.decimate_type = 'COLLAPSE'
    mod.ratio = max(4, target) / before
    mod.use_collapse_triangulate = True
    group_name = group.name
    mod.vertex_group = group_name
    mod.vertex_group_factor = 1
    bpy.ops.object.modifier_apply(modifier=mod.name)
    if group_name in obj.vertex_groups:
        obj.vertex_groups.remove(obj.vertex_groups[group_name])
    obj.data.validate(clean_customdata=False)
    return count


def reduce_part(obj, target):
    original_name = obj.name
    original = audit_part(obj)
    source_bvh, source_points = bvh_points(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    if original['components'] > 1:
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.mesh.separate(type='LOOSE')
        bpy.ops.object.mode_set(mode='OBJECT')
    pieces = list(bpy.context.selected_objects)
    counts = [triangles(p) for p in pieces]
    areas = [sum(face.area for face in p.data.polygons) for p in pieces]
    # Reserve independent button/epaulette/fringe shells before area-proportional collapse.
    floor = max(4, min(20, target // max(1, 3 * len(pieces))))
    allocations = [min(n, floor) for n in counts]
    remaining = target - sum(allocations)
    while remaining > 0:
        active = [i for i,n in enumerate(counts) if allocations[i] < n]
        if not active:
            break
        mass = sum(areas[i] for i in active)
        additions = [0] * len(pieces)
        for i in active:
            additions[i] = min(counts[i]-allocations[i], max(1, int(remaining*areas[i]/mass)))
        if sum(additions) > remaining:
            for i in reversed(active):
                extra = min(additions[i], sum(additions)-remaining)
                additions[i] -= extra
                if sum(additions) <= remaining:
                    break
        for i in active:
            allocations[i] += additions[i]
        remaining -= sum(additions)
    protected = 0
    for piece, count in zip(pieces, allocations):
        protected += collapse(piece, count)
    if len(pieces) > 1:
        bpy.ops.object.select_all(action='DESELECT')
        for p in pieces:
            p.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.join()
    obj.name = original_name
    reduced_bvh, reduced_points = bvh_points(obj)
    directional = {}
    for label, pts, tree in [('source_to_lod', source_points, reduced_bvh),
                             ('lod_to_source', reduced_points, source_bvh)]:
        stride = max(1, math.ceil(len(pts)/6000))
        values = sorted(tree.find_nearest(p)[3] for p in pts[::stride])
        directional[label] = {'sample_count': len(values), 'mean_m': statistics.mean(values),
            'p95_m': values[int((len(values)-1)*.95)], 'max_m': max(values)}
    result = audit_part(obj)
    if result['components'] != original['components']:
        raise RuntimeError('Loose part disappeared: '+original_name)
    if result['materials'] != original['materials']:
        raise RuntimeError('Material slots changed: '+original_name)
    return {'part': original_name, 'source': original, 'budget_triangles': target, 'lod': result,
            'protected_boundary_vertices': protected, 'component_triangle_budgets': allocations,
            'surface_error': directional}


def export_fbx(path):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in meshes():
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={'MESH'},
        use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False,
        bake_anim=False, path_mode='COPY', embed_textures=True, axis_forward='-Z', axis_up='Y')


def configure_stage(output, reference):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.render.threads_mode = 'FIXED'
    scene.render.threads = 2
    scene.render.resolution_x, scene.render.resolution_y = 720, 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.view_settings.view_transform = 'AgX'
    scene.world = bpy.data.worlds.new('Identical French source/LOD studio')
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value = (.19,.22,.25,1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value = .65
    lo, hi = Vector(reference['bounds_min']), Vector(reference['bounds_max'])
    center, height = (lo+hi)*.5, hi.z-lo.z
    for name, offset, energy, size in [('Key',(2,-3,4),800,2),('Fill',(-3,-1,2),450,2.5),('Rim',(1,3,3),650,2)]:
        light = bpy.data.lights.new(name,'AREA')
        light.energy = energy*(height/1.8)**2
        light.shape = 'DISK'
        light.size = size*height/1.8
        obj = bpy.data.objects.new(name,light)
        scene.collection.objects.link(obj)
        obj.location = center+Vector(offset)*height
        obj.rotation_euler = (center-obj.location).to_track_quat('-Z','Y').to_euler()
    camera = bpy.data.objects.new('Fixed source/LOD camera',bpy.data.cameras.new('Fixed source/LOD camera'))
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = height*1.23
    return scene, camera, center, height


def render_comparison(output):
    report = json.loads((output/'lod-audit.json').read_text())
    cameras = {}
    (output/'renders').mkdir(exist_ok=True)
    for variant in VARIANTS:
        bpy.ops.wm.open_mainfile(filepath=str(output/(variant+'.blend')))
        scene, camera, center, height = configure_stage(output,report['source'])
        for view,direction in [('front',(0,-3,.1)),('threequarter',(1.8,-3,.4))]:
            camera.location = center+Vector(direction)*height
            camera.rotation_euler = (center-camera.location).to_track_quat('-Z','Y').to_euler()
            cameras[view] = {'position':list(camera.location),'target':list(center),
                'ortho_scale':camera.data.ortho_scale,'resolution':[720,900],'samples':24,'threads':2,'device':'CPU'}
            scene.render.filepath = str(output/'renders'/(variant+'_'+view+'.png'))
            bpy.ops.render.render(write_still=True)
            print('FRENCH141_RENDER_READY',scene.render.filepath,flush=True)
    write_json(output/'render-cameras.json',cameras)
    cards = []
    for view in cameras:
        cards.append('<h2>'+html.escape(view)+'</h2><div class="pair">'+''.join(
            '<figure><figcaption>'+html.escape(v)+'</figcaption><img src="renders/'+v+'_'+view+'.png"></figure>' for v in VARIANTS)+'</div>')
    (output/'comparison.html').write_text('<!doctype html><meta charset="utf-8"><title>French 141 source / LOD</title><style>body{font:16px system-ui;margin:24px;background:#192026;color:#e6edf3}.pair{display:flex;gap:16px}figure{margin:0;width:45%}img{max-width:100%}</style><h1>French original 612,138 triangles / LOD '+str(report['lod']['triangles'])+'</h1><p>Same source textures, material assignments, lights and cameras. Unrigged geometry; no skin or animation added.</p>'+''.join(cards))


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',type=Path,required=True)
    parser.add_argument('--output',type=Path,required=True)
    parser.add_argument('--skip-render',action='store_true')
    parser.add_argument('--render-only',action='store_true')
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    source,output=args.source.resolve(),args.output.resolve()
    output.mkdir(parents=True,exist_ok=True)
    if args.render_only:
        render_comparison(output)
        return
    source_hash=digest(source)
    import_source(source)
    if set(BUDGET)!=set(o.name for o in meshes()):
        raise RuntimeError('Unexpected source parts')
    textures,external_sources=extract_textures(source,output)
    report={'source_path':str(source),'source_sha256':source_hash,'method':'Per-part budget; per-loose-component floor; soft UV/material/open/sharp boundary protection; original corner UV interpolation and original material node graphs; no bones/skin added',
        'triangle_budgets':BUDGET,'textures':textures,'external_texture_sources':external_sources,'source':audit(),'parts':[]}
    bpy.ops.wm.save_as_mainfile(filepath=str(output/(VARIANTS[0]+'.blend')))
    for obj in meshes():
        print('FRENCH141_PART_BEGIN',obj.name,triangles(obj),'budget',BUDGET[obj.name],flush=True)
        report['parts'].append(reduce_part(obj,BUDGET[obj.name]))
        print('FRENCH141_PART_READY',obj.name,triangles(obj),flush=True)
    report['lod']=audit()
    if not 18000<=report['lod']['triangles']<=22000:
        raise RuntimeError('LOD exceeds target triangle band: '+str(report['lod']['triangles']))
    blend=output/(VARIANTS[1]+'.blend')
    fbx=output/(VARIANTS[1]+'.fbx')
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    export_fbx(fbx)
    report['artifacts']={'blend':{'name':blend.name,'sha256':digest(blend),'bytes':blend.stat().st_size},
        'fbx':{'name':fbx.name,'sha256':digest(fbx),'bytes':fbx.stat().st_size}}
    write_json(output/'lod-audit.json',report)
    print('FRENCH141_FBX_READY',fbx,'triangles',report['lod']['triangles'],flush=True)
    # Independent FBX readback checks unrigged geometry, materials and embedded original image bytes.
    import_source(fbx)
    report['roundtrip']=audit()
    if report['roundtrip']['triangles']!=report['lod']['triangles']:
        raise RuntimeError('FBX triangle mismatch')
    expected_parts={p['name']:p for p in report['lod']['parts']}
    for p in report['roundtrip']['parts']:
        ref=expected_parts[p['name']]
        if p['triangles']!=ref['triangles'] or p['materials']!=ref['materials'] or p['uv_layers']!=ref['uv_layers']:
            raise RuntimeError('FBX part mismatch: '+p['name'])
    texture_hashes={t['sha256'] for t in textures}
    hashes=[]
    for image in bpy.data.images:
        if image.type=='IMAGE' and image.packed_file:
            h=hashlib.sha256(bytes(image.packed_file.data)).hexdigest()
            if h not in texture_hashes:
                raise RuntimeError('FBX changed embedded original texture: '+image.name)
            hashes.append(h)
    report['roundtrip_original_embedded_texture_hashes']=hashes
    report['source_unchanged']=digest(source)==source_hash
    if not report['source_unchanged']:
        raise RuntimeError('Source changed')
    report['roundtrip_passed']=True
    write_json(output/'lod-audit.json',report)
    print('FRENCH141_ROUNDTRIP_PASS',len(hashes),'embedded textures',flush=True)
    if not args.skip_render:
        render_comparison(output)

if __name__=='__main__':
    main()
