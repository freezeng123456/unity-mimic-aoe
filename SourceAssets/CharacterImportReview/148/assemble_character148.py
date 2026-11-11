"""Attach the independently authored tricorn without changing its fitted shape."""
import bpy
import hashlib
import json
from pathlib import Path
from mathutils import Matrix

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Builds/AssetResearch148/Assembled'
BODY = ROOT / 'Builds/AssetResearch148/Clothing/FrenchEarlyClothed148.blend'
HAT = ROOT / 'Builds/AssetResearch148/Hat/FrenchTricorn148.blend'
OUT.mkdir(parents=True, exist_ok=True)
sources = {str(p.relative_to(ROOT)): hashlib.sha256(p.read_bytes()).hexdigest() for p in (BODY, HAT)}
bpy.ops.wm.open_mainfile(filepath=str(BODY))
bpy.context.preferences.filepaths.save_version = 0
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
head = bpy.data.objects['Head_1']
head_before = [tuple(v.co) for v in head.data.vertices]
existing_objects, existing_images = set(bpy.data.objects), set(bpy.data.images)
with bpy.data.libraries.load(str(HAT), link=False) as (available, selected):
    assert 'FrenchTricorn148' in available.objects
    selected.objects = ['FrenchTricorn148']
hat = selected.objects[0]
bpy.context.scene.collection.objects.link(hat)
world_points = [hat.matrix_world @ v.co for v in hat.data.vertices]
inverse = rig.matrix_world.inverted()
hat.parent = rig
hat.matrix_parent_inverse = Matrix.Identity(4)
hat.matrix_basis = Matrix.Identity(4)
for vertex, point in zip(hat.data.vertices, world_points):
    vertex.co = inverse @ point
hat.vertex_groups.clear()
group = hat.vertex_groups.new(name='head')
group.add(list(range(len(hat.data.vertices))), 1, 'REPLACE')
for modifier in list(hat.modifiers):
    if modifier.type == 'ARMATURE': hat.modifiers.remove(modifier)
hat.modifiers.new('Tricorn follows original head', 'ARMATURE').object = rig
for image in set(bpy.data.images) - existing_images:
    if image.source == 'FILE' and image.filepath.startswith('//'):
        image.filepath = str((HAT.parent / image.filepath[2:]).resolve())
for obj in set(bpy.data.objects) - existing_objects - {hat}:
    bpy.data.objects.remove(obj, do_unlink=True)
for image in bpy.data.images:
    if image.source == 'FILE' and image.filepath:
        image.filepath = bpy.path.abspath(image.filepath)
assert head_before == [tuple(v.co) for v in head.data.vertices]
assert len(rig.data.bones) == 67
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT / 'FrenchEarlyAssembled148.blend'), relative_remap=True)
for path, sha in sources.items():
    assert hashlib.sha256((ROOT / path).read_bytes()).hexdigest() == sha
report = {'status': 'ASSEMBLED', 'sources': sources, 'headGeometryUnchanged': True,
          'bones': 67, 'hat': hat.name, 'hatBone': 'head',
          'hatVertices': len(hat.data.vertices), 'fit': 'Original authored world-space fit; no shape edits'}
(OUT / 'assembly.json').write_text(json.dumps(report, indent=2) + '\n')
print('FRENCH_EARLY148_ASSEMBLED', json.dumps(report))
