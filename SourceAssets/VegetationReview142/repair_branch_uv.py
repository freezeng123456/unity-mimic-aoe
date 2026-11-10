"""Repair the selected 142 asset's UV0; no geometry, image or material replacement."""
import bpy,json,sys,hashlib,struct
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from wood_uv import promote_branch_uv
root=Path(sys.argv[sys.argv.index('--')+1]).resolve();out=root/'B_Complementary'
collection=bpy.data.collections['tree_small_02_142_B_Complementary']
scene=next(s for s in bpy.data.scenes if collection.name in s.collection.children)
bpy.context.window.scene=scene
objects=list(collection.all_objects)

def geometry_hash(obj):
 h=hashlib.sha256();m=obj.data
 for v in m.vertices:h.update(struct.pack('<3f',*v.co))
 for p in m.polygons:h.update(struct.pack('<I',len(p.vertices)));h.update(struct.pack('<'+'I'*len(p.vertices),*p.vertices))
 for n in m.corner_normals:h.update(struct.pack('<3f',*n.vector))
 return h.hexdigest()

before={o.name:geometry_hash(o) for o in objects};branch=next(o for o in objects if 'Branches' in o.name)
report=promote_branch_uv(branch.data)
assert before=={o.name:geometry_hash(o) for o in objects}
report.update({'branch_object':branch.name,'geometry_and_corner_normals_unchanged':True,'mesh_geometry_sha256':before,
 'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in objects),'source_images_changed':False,
 'cause':'Author branch material reads Attribute UV_map_01; the first UVMap layer was zero for branch faces in the original multi-material LOD mesh.'})
bpy.data.libraries.write(str(out/'TreeSmall02_142.blend'),{scene},path_remap='ABSOLUTE',compress=True)
bpy.ops.object.select_all(action='DESELECT')
for o in objects:o.select_set(True)
bpy.context.view_layer.objects.active=branch
bpy.ops.export_scene.fbx(filepath=str(out/'TreeSmall02_142.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
 apply_unit_scale=True,bake_anim=False,use_mesh_modifiers=True,mesh_smooth_type='FACE',use_tspace=True,path_mode='STRIP',add_leaf_bones=False)
(root/'branch-uv-repair.json').write_text(json.dumps(report,indent=2));print('BRANCH_UV_REPAIR_PASS',json.dumps(report),flush=True)
