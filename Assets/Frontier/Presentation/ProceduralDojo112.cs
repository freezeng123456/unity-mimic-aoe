using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static void JapaneseDojoRickshaw112(Transform root,UnitRig rig,Color team)
        {
            Color wood=new Color(.48f,.29f,.15f),iron=new Color(.18f,.21f,.21f);
            Color straw=new Color(.72f,.61f,.38f),indigo=new Color(.16f,.23f,.34f),cord=new Color(.29f,.23f,.17f);
            rig.Carriage=Part(root,"Rickshaw timber bed",PrimitiveType.Cube,new Vector3(0,.54f,-.13f),new Vector3(.96f,.15f,1.29f),wood).transform;
            foreach(int side in new[]{-1,1})
            {
                float x=side*.52f;
                var wheel=Pivot(root,"Rickshaw wood and iron wheel",new Vector3(x,.33f,-.16f));
                wheel.localRotation=Quaternion.Euler(0,0,90);
                Tube(wheel,"Iron rim",Vector3.zero,.65f,.103f,.042f,iron);
                for(int spoke=0;spoke<4;spoke++)
                    Part(wheel,"Wheel spoke",PrimitiveType.Cube,Vector3.zero,new Vector3(.56f,.07f,.035f),wood).transform.localRotation=Quaternion.Euler(0,spoke*45,0);
                if(side<0)rig.LeftWheel=wheel;else rig.RightWheel=wheel;
                Beam(root,"Rickshaw carrying shaft",new Vector3(side*.39f,.55f,.20f),new Vector3(side*.44f,.68f,1.13f),.075f,.08f,wood);
                for(int layer=0;layer<3;layer++)
                {
                    var mat=new Vector3(side*.20f,.65f+layer*.12f,-.20f);
                    Part(root,"Rolled tatami",PrimitiveType.Cylinder,mat,new Vector3(.22f,.39f,.22f),straw).transform.localRotation=Quaternion.Euler(90,0,0);
                    Part(root,"Tatami binding",PrimitiveType.Cylinder,mat+Vector3.forward*.22f,new Vector3(.234f,.022f,.234f),cord).transform.localRotation=Quaternion.Euler(90,0,0);
                }
            }
            Beam(root,"Dojo banner mast",new Vector3(.40f,.57f,-.68f),new Vector3(.40f,1.62f,-.68f),.047f,.047f,wood);
            Beam(root,"Dojo banner crossbar",new Vector3(-.07f,1.58f,-.68f),new Vector3(.44f,1.58f,-.68f),.041f,.04f,wood);
            Part(root,"Indigo dojo banner",PrimitiveType.Cube,new Vector3(.15f,1.32f,-.68f),new Vector3(.43f,.50f,.045f),indigo);
            Part(root,"Team banner stripe",PrimitiveType.Cube,new Vector3(.15f,1.27f,-.706f),new Vector3(.34f,.105f,.016f),team);
        }
    }
}
