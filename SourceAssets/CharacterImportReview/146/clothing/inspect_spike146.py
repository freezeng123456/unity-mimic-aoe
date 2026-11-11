import bpy,json,importlib.util
from pathlib import Path
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view
P=Path('/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project');O=P/'Builds/AssetResearch146/Clothing'
bpy.ops.wm.open_mainfile(filepath=str(O/'JanissaryClothed146.blend'))
spec=importlib.util.spec_from_file_location('poses',P/'SourceAssets/CharacterImportReview/146/apply_unity_pose146.py');mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod);poses=mod.MeasuredPoses(bpy.data.objects['root']);poses.apply('PreparingAttack','Ranged',1)
scene=bpy.context.scene;scene.render.resolution_x=760;scene.render.resolution_y=980;scene.render.resolution_percentage=100
bpy.ops.object.camera_add(location=(2.5,-5,1.45));cam=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=2.24;cam.rotation_euler=(Vector((0,0,.98))-cam.location).to_track_quat('-Z','Y').to_euler();bpy.context.view_layer.update()
o=bpy.data.objects['Janissary146_LongCoat'];ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();vs=[o.matrix_world@v.co for v in me.vertices];adj=[set() for x in vs]
for edge in me.edges:
 a,b=edge.vertices;adj[a].add(b);adj[b].add(a)
found=[]
for i,p in enumerate(vs):
 uv=world_to_camera_view(scene,cam,p);px=uv.x*760;py=(1-uv.y)*980
 if 390<px<510 and 350<py<480:
  mean=sum((vs[j] for j in adj[i]),Vector())/max(1,len(adj[i]));delta=(p-mean).length
  found.append({'id':i,'screen':[px,py],'rest':list(o.data.vertices[i].co),'posed':list(p),'laplacian':delta,'neighbors':list(adj[i]),'weights':{o.vertex_groups[g.group].name:g.weight for g in o.data.vertices[i].groups}})
found.sort(key=lambda x:-x['laplacian']);(O/'spike-inspection.json').write_text(json.dumps(found,indent=2));print(json.dumps(found[:25],indent=2))
