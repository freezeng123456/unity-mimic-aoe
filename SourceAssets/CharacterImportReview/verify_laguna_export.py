import bpy,json,sys,math
from pathlib import Path
from mathutils import Matrix,Vector
out=Path(sys.argv[sys.argv.index('--')+1]).resolve()
source=json.loads((out/'reload-source-trajectory.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'LagunaMusketReload-original-rig.fbx'),automatic_bone_orientation=False,ignore_leaf_bones=False)
scene=bpy.context.scene
rig=bpy.data.objects['human_male'];gun=bpy.data.objects['Mosquete']
action=rig.animation_data.action
start,end=action.frame_range
offset=float(start)-source['source_frame_range'][0]
results=[]
for ref in source['frames']:
    frame=ref['frame']+offset
    scene.frame_set(math.floor(frame),subframe=frame%1)
    bpy.context.view_layer.update()
    head_errors={name:((rig.matrix_world@rig.pose.bones[name].matrix).translation-Matrix(mat).translation).length
                 for name,mat in ref['bones_world'].items()}
    gun_matrix=gun.matrix_world
    expected=Matrix(ref['weapon_world'])
    results.append({'source_frame':ref['frame'],'imported_frame':frame,
      'max_bone_head_error_source_units':max(head_errors.values()),
      'weapon_translation_error_source_units':(gun_matrix.translation-expected.translation).length,
      'weapon_matrix_max_element_error':max(abs(gun_matrix[i][j]-expected[i][j]) for i in range(4) for j in range(4))})
report={'bone_count':len(rig.data.bones),'missing_source_bones':sorted(set(source['bones'][i]['name'] for i in range(len(source['bones'])))-set(rig.data.bones.keys())),
 'imported_action':action.name,'imported_frame_range':list(action.frame_range),'frame_offset':offset,
 'imported_weapon_action':gun.animation_data.action.name if gun.animation_data and gun.animation_data.action else None,
 'max_bone_head_error_source_units':max(x['max_bone_head_error_source_units'] for x in results),
 'max_weapon_translation_error_source_units':max(x['weapon_translation_error_source_units'] for x in results),
 'max_weapon_matrix_element_error':max(x['weapon_matrix_max_element_error'] for x in results),
 'frames':results}
(out/'ROUNDTRIP-VERIFICATION.json').write_text(json.dumps(report,indent=2)+'\n')
print(json.dumps({k:v for k,v in report.items() if k!='frames'}),flush=True)
