import bpy,json,math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'Builds/AssetResearch144/Pine'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(ROOT/'Assets/Frontier/Resources/Environment144/FirSapling144.fbx'))
meshes=[o for o in bpy.data.objects if o.type=='MESH'];assert len(meshes)==2
r=[];points=[]
for o in meshes:
 m=o.data;m.calc_loop_triangles();m.calc_tangents();ps=[o.matrix_world@v.co for v in m.vertices];points+=ps
 areas=[((ps[t.vertices[1]]-ps[t.vertices[0]]).cross(ps[t.vertices[2]]-ps[t.vertices[0]])).length_squared for t in m.loop_triangles]
 uv=m.uv_layers.active;assert uv is not None
 assert all(math.isfinite(x) for l in uv.data for x in l.uv)
 assert all(math.isfinite(x) for l in m.loops for x in l.tangent)
 assert min(areas)>1e-17,(o.name,min(areas))
 r.append({'object':o.name,'mesh':m.name,'vertices':len(m.vertices),'triangles':len(m.loop_triangles),'normals':len(m.corner_normals),'tangents':len(m.loops),'uvMin':[min(l.uv[a] for l in uv.data) for a in range(2)],'uvMax':[max(l.uv[a] for l in uv.data) for a in range(2)],'minCrossSquared':min(areas)})
report={'meshes':r,'triangles':sum(x['triangles'] for x in r),'vertices':sum(x['vertices'] for x in r),'boundsBlender':{'min':[min(p[a] for p in points) for a in range(3)],'max':[max(p[a] for p in points) for a in range(3)]},'radius':max(math.hypot(p.x,p.y) for p in points),'axis':'Blender Z up readback / exported FBX Y up -Z forward'}
report['scaledRadiusAtMaxHeight']=report['radius']*5.1*1.05/(report['boundsBlender']['max'][2]-report['boundsBlender']['min'][2])
(OUT/'fbx-readback.json').write_text(json.dumps(report,indent=2));print('CONIFER144_FBX_PASS',json.dumps(report))
