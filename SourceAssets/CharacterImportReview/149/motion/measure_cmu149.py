"""Measure original captured joints to help choose genuine work cycles."""
from pathlib import Path
import bpy, json

ROOT=Path(__file__).resolve().parents[4]
OUT=ROOT/'Builds/AssetResearch149/Motion'
report=json.loads((OUT/'cmu-import.json').read_text())
bpy.ops.wm.open_mainfile(filepath=str(OUT/'CMU80-source149.blend'),load_ui=False,use_scripts=False)
scene=bpy.context.scene;rig=bpy.data.objects['CMU80']
names=['root','head','lowerback','thorax','lhumerus','lradius','lhand','rhumerus','rradius','rhand','lfemur','ltibia','lfoot','rfemur','rtibia','rfoot']
all_rows={}
for trial in report['trials']:
    tag=trial['trial'];action=bpy.data.actions[tag+' '+trial['description']]
    rig.animation_data.action=action
    if hasattr(action,'slots') and len(action.slots):rig.animation_data.action_slot=action.slots[0]
    rows=[]
    for f in range(1,trial['frames']+1):
        scene.frame_set(f);bpy.context.view_layer.update()
        rows.append([list(rig.matrix_world@rig.pose.bones[n].head) for n in names])
    all_rows[tag]=rows
(OUT/'joint-trajectories.json').write_text(json.dumps({'fps':60,'names':names,'trials':all_rows},separators=(',',':'))+'\n')
print('CMU149_TRAJECTORIES',sum(len(x) for x in all_rows.values()))
