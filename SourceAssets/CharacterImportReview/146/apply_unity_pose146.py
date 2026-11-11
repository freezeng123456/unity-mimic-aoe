"""Apply private, measured Unity pose deltas to the same Blender skeleton."""
import bpy
import json
from pathlib import Path
from mathutils import Matrix

ROOT=Path(__file__).resolve().parents[3]
# Measured from the shared rig's head, pelvis and both hands, not guessed from
# FBX export settings: Unity (x,y,z) -> Blender (-x,-z,y).
UNITY_TO_BLENDER=Matrix(((-1,0,0,0),(0,0,-1,0),(0,1,0,0),(0,0,0,1)))

def matrix(values):
    return Matrix([values[i:i+4] for i in range(0,16,4)])

class MeasuredPoses:
    def __init__(self,rig,path=None):
        self.rig=rig
        path=path or ROOT/'Builds/AssetResearch146/british-motion-poses.json'
        self.data=json.loads(Path(path).read_text())
        self.rest={b['name']:matrix(b['world']) for b in self.data['rest']}
        self.blender_rest={b.name:rig.matrix_world@b.matrix for b in rig.pose.bones}
        self.original={b.name:b.matrix_basis.copy() for b in rig.pose.bones}
        self.order=sorted(rig.pose.bones,key=lambda b:len(b.parent_recursive))
        errors=[(self.blender_rest[n].translation-(UNITY_TO_BLENDER@m).translation).length for n,m in self.rest.items()]
        self.rest_error=max(errors)
        assert self.rest_error<.0001,('Rest skeleton mismatch',self.rest_error)

    def apply(self,state,variant,phase):
        frame=next(f for f in self.data['frames'] if f['state']==state and f['variant']==variant and abs(f['phase']-phase)<1e-6)
        current={b['name']:matrix(b['world']) for b in frame['bones']}
        c=UNITY_TO_BLENDER;ci=c.inverted();ri=self.rig.matrix_world.inverted()
        targets={n:(c@m@self.rest[n].inverted()@ci)@self.blender_rest[n] for n,m in current.items()}
        for bone in self.order:
            if bone.name in targets:
                bone.matrix=ri@targets[bone.name]
                bpy.context.view_layer.update()
        measured={b.name:self.rig.matrix_world@b.matrix for b in self.rig.pose.bones}
        error=max((measured[n].translation-(c@m).translation).length for n,m in current.items())
        assert error<.0001,('Pose joint position mismatch',error)
        return {'state':state,'variant':variant,'phase':phase,'maxJointPositionErrorMeters':error}

    def restore(self):
        for name,value in self.original.items():self.rig.pose.bones[name].matrix_basis=value
        bpy.context.view_layer.update()

if __name__=='__main__':
    import sys
    bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend'))
    rig=bpy.data.objects['root'];poses=MeasuredPoses(rig)
    results=[poses.apply(f['state'],f['variant'],f['phase']) for f in poses.data['frames']]
    poses.restore()
    path=ROOT/'Builds/AssetResearch146/pose-conversion.json'
    path.write_text(json.dumps({'restPositionErrorMeters':poses.rest_error,'frames':results},indent=2)+'\n')
    print('POSE146_CONVERSION_PASS',len(results),max(x['maxJointPositionErrorMeters'] for x in results))
