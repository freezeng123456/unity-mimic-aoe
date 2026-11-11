"""Reopen the saved tools and round-trip the exported FBX without writing either asset."""
import bpy, json, hashlib, math
from pathlib import Path
from mathutils.kdtree import KDTree

ROOT=Path(__file__).resolve().parents[4]
OUT=ROOT/'Builds/AssetResearch149/Tools'
sources=[OUT/'WorkerTools149.blend',OUT/'WorkerTools149.fbx']
before={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in sources}
bpy.ops.wm.open_mainfile(filepath=str(sources[0]))
expected={}
for o in bpy.data.objects:
    if o.type!='MESH':continue
    o.data.calc_loop_triangles()
    assert len(o.data.materials)==1 and o.data.materials[0].name=='WorkerTools149_Atlas'
    assert o.data.uv_layers.active is not None
    assert all(math.isfinite(c) for v in o.data.vertices for c in v.co)
    expected[o.name]={'points':[tuple(o.matrix_world@v.co) for v in o.data.vertices], 'triangles':len(o.data.loop_triangles)}
assert len(expected)==4
for name in ['Axe','Pick','Hammer','Basket']:
    root=bpy.data.objects['Tool'+name+'149']
    assert root.location.length<1e-7
    for label, location in [('Grip0',(0,0,0)),('HandleUp',(0,0,.1)),('BladeOut',(.1,0,0))]:
        markers=[c for c in root.children if c.type=='EMPTY' and c.name.startswith(label)]
        assert len(markers)==1
        assert max(abs(markers[0].location[i]-location[i]) for i in range(3))<1e-7
for image in bpy.data.images:
    if image.source=='FILE':assert Path(bpy.path.abspath(image.filepath)).is_file(),image.filepath
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(sources[1]),use_anim=False)
results=[]
for o in bpy.data.objects:
    if o.type!='MESH':continue
    source=expected.pop(o.name);tree=KDTree(len(source['points']))
    for i,p in enumerate(source['points']):tree.insert(p,i)
    tree.balance();error=max(tree.find(o.matrix_world@v.co)[2] for v in o.data.vertices)
    o.data.calc_loop_triangles()
    assert error<1e-5,(o.name,error)
    assert len(o.data.loop_triangles)==source['triangles']
    assert o.data.uv_layers.active is not None
    results.append({'mesh':o.name,'triangles':len(o.data.loop_triangles),'maxVertexRoundTripError':error})
assert not expected
assert before=={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in sources}
result={'status':'PASS','sourcesUnchanged':True,'hashes':before,'meshes':results,'scope':'Saved-source and FBX geometry/UV/units check; grip placement in animated hands is checked during character integration.'}
(OUT/'readback.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result))
