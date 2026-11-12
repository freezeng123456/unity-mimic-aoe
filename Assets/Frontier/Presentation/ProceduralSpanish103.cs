using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static bool SpanishHeadwear103(Transform root,string unit,float rider,Color team)
        {
            Color iron=new Color(.34f,.37f,.38f),leather=new Color(.16f,.11f,.084f),brass=new Color(.67f,.52f,.28f);
            if(unit=="rodelero")
            {
                Section(root,"Rodelero morion skull",new Vector3(0,1.84f,-.025f),new Vector2(.49f,.44f),new Vector2(.35f,.32f),.29f,iron);
                foreach(int side in new[]{-1,1})
                    Beam(root,"Morion curved brim",new Vector3(0,1.79f,side*.37f),new Vector3(0,1.72f,side*.04f),.56f,.058f,iron);
                var comb=new[]{new Vector3(0,1.89f,-.19f),new Vector3(0,2.00f,.24f),new Vector3(0,2.16f,.07f),new Vector3(0,2.15f,-.08f)};
                MeshPart(root,"Morion raised steel crest",comb,new[]{0,1,2,0,2,3,0,2,1,0,3,2},iron);
                Part(root,"Morion team pin",PrimitiveType.Sphere,new Vector3(-.221f,1.83f,.085f),new Vector3(.06f,.14f,.14f),team);
                return true;
            }
            if(unit=="lancer")
            {
                Section(root,"Lancer swept felt brim",new Vector3(0,1.76f+rider,0),new Vector2(.70f,.61f),new Vector2(.68f,.60f),.075f,leather);
                Section(root,"Lancer tall felt crown",new Vector3(0,1.905f+rider,-.025f),new Vector2(.44f,.37f),new Vector2(.34f,.31f),.27f,leather);
                Section(root,"Lancer gold hat braid",new Vector3(0,1.81f+rider,-.025f),new Vector2(.46f,.40f),new Vector2(.46f,.40f),.052f,brass);
                Beam(root,"Lancer swept team plume",new Vector3(-.24f,1.83f+rider,.03f),new Vector3(-.43f,2.17f+rider,-.29f),.14f,.065f,team);
                return true;
            }
            return false;
        }

        private static void SpanishEquipment103(Transform root,string unit,UnitRig rig,Color team,float rider,Transform skinnedTorso=null)
        {
            var torso=skinnedTorso??root;
            Color steel=new Color(.58f,.60f,.57f),brass=new Color(.71f,.54f,.27f),oxblood=new Color(.50f,.20f,.15f);
            if(unit=="rodelero")
            {
                float depth=skinnedTorso!=null?.15f:.235f;
                var width=skinnedTorso!=null?new Vector2(.48f,.17f):new Vector2(.57f,.17f);
                Section(torso,"Rodelero breastplate",new Vector3(0,1.09f,depth),new Vector2(.34f,.13f),width,.46f,steel);
                Beam(torso,"Rodelero gilded breastplate seam",new Vector3(0,.895f,depth+.09f),new Vector3(0,1.32f,depth+.095f),.035f,.035f,brass);
                rig.Shield=Pivot(rig.LeftHand,"Rodelero round buckler",new Vector3(0,.055f,.075f));
                rig.SwordAndShield=true;
                Part(rig.Shield,"Rodelero shield face",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.83f,.055f,.83f),team).transform.localRotation=Quaternion.Euler(90,0,0);
                Tube(rig.Shield,"Rodelero bronze shield rim",Vector3.zero,.89f,.12f,.045f,brass).localRotation=Quaternion.Euler(90,0,0);
                Part(rig.Shield,"Rodelero convex steel boss",PrimitiveType.Sphere,new Vector3(0,0,.07f),new Vector3(.24f,.24f,.17f),steel);
                for(int i=0;i<6;i++)
                {
                    float angle=i*Mathf.PI/3;
                    Part(rig.Shield,"Shield rivet",PrimitiveType.Sphere,new Vector3(Mathf.Cos(angle)*.33f,Mathf.Sin(angle)*.33f,.064f),Vector3.one*.063f,brass);
                }
            }
            else if(unit=="lancer")
            {
                float rise=skinnedTorso!=null?rider-.10f:rider;
                float depth=skinnedTorso!=null?.16f:.23f;
                Beam(torso,"Lancer red shoulder sash",new Vector3(-.26f,1.32f+rise,depth),new Vector3(.21f,.84f+rise,depth+.03f),.12f,.063f,oxblood);
                Beam(torso,"Lancer sash gold edge",new Vector3(-.23f,1.34f+rise,depth+.038f),new Vector3(.24f,.86f+rise,depth+.065f),.032f,.027f,brass);
                foreach(int side in new[]{-1,1})
                {
                    Part(root,"Lancer scalloped saddle skirt",PrimitiveType.Cube,new Vector3(side*.42f,1.075f,-.18f),new Vector3(.11f,.45f,.82f),team);
                    Beam(root,"Lancer saddle edging",new Vector3(side*.479f,.86f,-.59f),new Vector3(side*.479f,.86f,.23f),.064f,.043f,brass);
                }
            }
        }

        private static void WarDog103(Transform root,UnitRig rig,Color team)
        {
            Color fur=new Color(.60f,.40f,.23f),snout=new Color(.24f,.145f,.087f),dark=new Color(.12f,.095f,.07f);
            Section(root,"War Dog tapered flanks",new Vector3(0,.61f,-.08f),new Vector2(.38f,.91f),new Vector2(.50f,1.00f),.40f,fur);
            Section(root,"War Dog powerful chest",new Vector3(0,.65f,.27f),new Vector2(.41f,.43f),new Vector2(.54f,.56f),.48f,fur);
            Beam(root,"War Dog rising neck",new Vector3(0,.67f,.27f),new Vector3(0,.93f,.50f),.34f,.33f,fur);
            Beam(root,"War Dog broad team collar",new Vector3(0,.76f,.42f),new Vector3(0,.88f,.49f),.40f,.37f,team);
            Part(root,"War Dog collar brass ring",PrimitiveType.Sphere,new Vector3(0,.70f,.58f),new Vector3(.095f,.10f,.055f),new Color(.76f,.60f,.27f));
            rig.HorseHead=Pivot(root,"War Dog head pivot",new Vector3(0,.93f,.52f));
            var head=rig.HorseHead;
            Section(head,"War Dog broad skull",new Vector3(0,.03f,.04f),new Vector2(.31f,.28f),new Vector2(.36f,.31f),.26f,fur);
            Section(head,"War Dog short dark muzzle",new Vector3(0,-.035f,.225f),new Vector2(.29f,.33f),new Vector2(.25f,.32f),.15f,snout);
            Part(head,"War Dog nose",PrimitiveType.Sphere,new Vector3(0,-.009f,.40f),new Vector3(.195f,.09f,.083f),dark);
            foreach(int side in new[]{-1,1})
            {
                var ear=Beam(head,"War Dog folded ear",new Vector3(side*.142f,.12f,-.035f),new Vector3(side*.205f,-.073f,-.08f),.137f,.12f,snout);
                ear.Rotate(0,side*24,0,Space.Self);
                Part(head,"War Dog eye",PrimitiveType.Sphere,new Vector3(side*.137f,.073f,.158f),new Vector3(.077f,.070f,.044f),dark);
            }
            rig.DogJaw=Pivot(head,"War Dog jaw hinge",new Vector3(0,-.089f,.095f));
            Section(rig.DogJaw,"War Dog jaw",new Vector3(0,-.035f,.15f),new Vector2(.245f,.31f),new Vector2(.263f,.31f),.073f,snout);
            foreach(int side in new[]{-1,1})
                Part(rig.DogJaw,"War Dog canine",PrimitiveType.Cube,new Vector3(side*.086f,.013f,.258f),new Vector3(.036f,.065f,.042f),new Color(.88f,.82f,.67f));
            rig.LeftHorseLeg=DogLeg(root,-1,.31f,false,fur,dark);
            rig.RightHorseLeg=DogLeg(root,1,.31f,false,fur,dark);
            rig.RearLeftHorseLeg=DogLeg(root,-1,-.40f,true,fur,dark);
            rig.RearRightHorseLeg=DogLeg(root,1,-.40f,true,fur,dark);
            rig.HorseTail=Pivot(root,"War Dog tail pivot",new Vector3(0,.68f,-.54f));
            Beam(rig.HorseTail,"War Dog tail",Vector3.zero,new Vector3(0,.06f,-.28f),.11f,.12f,fur);
            Beam(rig.HorseTail,"War Dog tail tip",new Vector3(0,.06f,-.26f),new Vector3(0,.19f,-.43f),.08f,.085f,snout);
        }

        private static Transform DogLeg(Transform root,int side,float z,bool rear,Color fur,Color paw)
        {
            var leg=Pivot(root,rear?"War Dog rear leg":"War Dog foreleg",new Vector3(side*.17f,.55f,z));
            Vector3 knee=new Vector3(side*.02f,-.26f,rear?.09f:0);
            Beam(leg,"War Dog upper leg",Vector3.zero,knee,.145f,.15f,fur);
            Beam(leg,"War Dog lower leg",knee,new Vector3(side*.015f,-.46f,rear?-.035f:0),.098f,.105f,fur);
            Section(leg,"War Dog paw",new Vector3(side*.02f,-.50f,.04f),new Vector2(.16f,.22f),new Vector2(.13f,.18f),.105f,paw);
            return leg;
        }
    }
}
