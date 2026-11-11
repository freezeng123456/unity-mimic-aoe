"""Independent Blender FBX reimport, geometry/UV/material/path and original-source checks."""
import bpy,json,hashlib,math,bmesh
from pathlib import Path
ROOT=Path(__file__).resolve().parents[4];P=ROOT/'Builds/AssetResearch148/Hat'
auth=json.loads((P/'authoring-audit.json').read_text())
def inspect(o):
 m=o.data; m.calc_loop_triangles(); cs=[o.matrix_world@v.co for v in m.vertices]; bounds=[[min(v[k] for v in cs) for k in range(3)],[max(v[k] for v in cs) for k in range(3)]]
 u=m.uv_layers.active; coords=[v.uv[:] for v in u.data] if u else []
 b=bmesh.new();b.from_mesh(m);bad=sum(not e.is_manifold for e in b.edges);b.free()
 tx=[]
 for mat in m.materials:
  for n in mat.node_tree.nodes:
   if n.type=='TEX_IMAGE' and n.image:
    im=n.image; f=Path(bpy.path.abspath(im.filepath));tx.append({'image':im.name,'path':str(f),'exists':f.exists(),'size':list(im.size),'colorSpace':im.colorspace_settings.name})
 return {'object':o.name,'vertices':len(m.vertices),'triangles':len(m.loop_triangles),'bounds':bounds,'uvLayers':[x.name for x in m.uv_layers],'uvBounds':[[min(v[k] for v in coords) for k in range(2)],[max(v[k] for v in coords) for k in range(2)]],'uvFinite':all(math.isfinite(x) for v in coords for x in v),'uvWithinUnitTile':all(-1e-6<=x<=1.000001 for v in coords for x in v),'nonManifoldEdges':bad,'zeroAreaTriangles':sum(t.area<1e-12 for t in m.loop_triangles),'materials':[mat.name for mat in m.materials],'textures':tx}
bpy.ops.wm.open_mainfile(filepath=str(P/'FrenchTricorn148.blend'))
blend_objects=[o for o in bpy.data.objects if o.type=='MESH'];ba=inspect(blend_objects[0]);scene_meshes=[o.name for s in bpy.data.scenes for o in s.objects if o.type=='MESH']
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(P/'FrenchTricorn148.fbx'),use_custom_normals=True)
objs=[o for o in bpy.data.objects if o.type=='MESH'];fa=inspect(objs[0]);delta=max(abs(fa['bounds'][i][j]-ba['bounds'][i][j]) for i in range(2) for j in range(3))
source=ROOT/auth['sourceBase'];source_unchanged=hashlib.sha256(source.read_bytes()).hexdigest()==auth['sourceSha256Before']
checks={'singleAssetMeshInBlend':len(blend_objects)==1,'assetLinkedToScene':scene_meshes==['FrenchTricorn148'],'singleMeshInFBX':len(objs)==1,'triangleBudget2000to4000':2000<=fa['triangles']<=4000,'triangleCountPreserved':fa['triangles']==ba['triangles'],'worldBoundsPreserved1e_5m':delta<1e-5,'uvNamePreserved':fa['uvLayers']==['HatUV148'],'uvWithinUnitTile':fa['uvWithinUnitTile'],'uvFinite':fa['uvFinite'],'closedShell':fa['nonManifoldEdges']==0,'noZeroAreaTriangles':fa['zeroAreaTriangles']==0,'oneMaterialSlot':len(fa['materials'])==1,'referencedTexturesExist':all(t['exists'] for t in fa['textures']),'originalBaseUnchanged':source_unchanged}
report={'status':'PASS' if all(checks.values()) else 'FAIL','checks':checks,'blend':ba,'fbxReimport':fa,'worldBoundsMaxErrorMetres':delta,'materialInterface':'FBX retains BaseColor and Normal image bindings and a 0.93 roughness fallback. Packed MetallicSmoothness is supplied externally; reconstruct R metallic and 1-A roughness using README, or append the fully connected Blender material.','originalBaseSha256':auth['sourceSha256Before'],'files':[]}
for p in sorted(P.rglob('*')):
 if p.is_file() and p.suffix in ['.blend','.fbx','.png'] and not p.name.endswith('.blend1') and not p.name.startswith('material-review'):
  report['files'].append({'path':str(p.relative_to(P)),'bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
(P/'verification.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2));assert all(checks.values()),checks
