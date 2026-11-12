using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static bool GermanHeadwear104(Transform root,string unit,float rider,Color team)
        {
            Color leather=new Color(.13f,.105f,.084f),bronze=new Color(.69f,.50f,.22f);
            if(unit=="uhlan")
            {
                Section(root,"Uhlan tall leather cap",new Vector3(0,1.91f+rider,-.02f),new Vector2(.35f,.36f),new Vector2(.46f,.42f),.32f,leather);
                Section(root,"Uhlan square czapka crown",new Vector3(0,2.08f+rider,-.02f),new Vector2(.52f,.50f),new Vector2(.53f,.51f),.067f,team);
                Part(root,"Uhlan front cap visor",PrimitiveType.Cube,new Vector3(0,1.77f+rider,.19f),new Vector3(.40f,.048f,.23f),leather);
                Beam(root,"Uhlan cap braid",new Vector3(-.13f,1.80f+rider,.207f),new Vector3(.13f,2.025f+rider,.209f),.040f,.032f,bronze);
                Part(root,"Uhlan cap rosette",PrimitiveType.Sphere,new Vector3(-.17f,1.98f+rider,.15f),new Vector3(.10f,.10f,.061f),bronze);
                return true;
            }
            if(unit=="doppelsoldner")
            {
                Section(root,"Doppelsoldner slashed felt cap",new Vector3(0,1.82f,-.008f),new Vector2(.69f,.59f),new Vector2(.59f,.54f),.17f,leather);
                Section(root,"Doppelsoldner cap band",new Vector3(0,1.85f,.008f),new Vector2(.63f,.58f),new Vector2(.61f,.56f),.051f,team);
                Beam(root,"Doppelsoldner curved ivory plume",new Vector3(-.22f,1.87f,-.07f),new Vector3(-.37f,2.14f,-.25f),.20f,.053f,new Color(.85f,.76f,.57f));
                Beam(root,"Doppelsoldner short team plume",new Vector3(-.23f,1.87f,-.09f),new Vector3(-.33f,2.03f,-.37f),.135f,.050f,team);
                return true;
            }
            return false;
        }

        private static void GermanUniform104(Transform root,string unit,float rider,Color team,Transform skinnedTorso=null)
        {
            var torso=skinnedTorso??root;
            Color linen=new Color(.78f,.73f,.58f),steel=new Color(.46f,.49f,.46f),leather=new Color(.25f,.14f,.083f);
            if(unit=="uhlan")
            {
                float rise=skinnedTorso!=null?rider-.10f:rider;
                float depth=skinnedTorso!=null?.15f:.21f;
                Beam(torso,"Uhlan crossed saddle belt",new Vector3(-.27f,1.33f+rise,depth),new Vector3(.20f,.87f+rise,depth+.05f),.105f,.047f,linen);
                Beam(torso,"Uhlan opposite cavalry belt",new Vector3(.27f,1.30f+rise,depth+.02f),new Vector3(-.14f,.90f+rise,depth+.06f),.081f,.044f,linen);
                foreach(int side in new[]{-1,1})
                {
                    Part(root,"Uhlan cavalry saddle pouch",PrimitiveType.Cube,new Vector3(side*.47f,1.15f,-.38f),new Vector3(.22f,.34f,.43f),leather);
                    Part(root,"Uhlan saddle cloth strip",PrimitiveType.Cube,new Vector3(side*.454f,1.255f,-.26f),new Vector3(.08f,.16f,.66f),team);
                }
            }
            else if(unit=="doppelsoldner")
            {
                float depth=skinnedTorso!=null?.15f:.235f;
                Section(torso,"Doppelsoldner articulated cuirass",new Vector3(0,1.105f,depth),new Vector2(.39f,.16f),new Vector2(.51f,.17f),.39f,steel);
                for(int n=0;n<3;n++)
                    Part(torso,"Doppelsoldner overlapping waist plate",PrimitiveType.Cube,new Vector3(0,.91f+n*.092f,depth+.093f-n*.008f),new Vector3(.36f+n*.048f,.085f,.045f),steel*(.91f+n*.055f));
                if(skinnedTorso!=null)return;
                foreach(int side in new[]{-1,1})
                {
                    Section(root,"Doppelsoldner divided shoulder puff",new Vector3(side*.34f,1.29f,.043f),new Vector2(.24f,.27f),new Vector2(.26f,.28f),.22f,team);
                    Beam(root,"Doppelsoldner shoulder slash",new Vector3(side*.31f,1.36f,.175f),new Vector3(side*.39f,1.22f,.174f),.053f,.041f,linen);
                }
            }
        }

        private static void GermanWeapon104(EntityState entity,UnitRig rig)
        {
            Color oak=new Color(.34f,.213f,.103f),steel=new Color(.67f,.69f,.67f),iron=new Color(.20f,.215f,.22f);
            bool mounted=entity.def.id=="uhlan";
            rig.Weapon=Pivot(rig.WeaponPivot,mounted?"Uhlan cavalry lance":"Doppelsoldner two-handed sword",Vector3.zero);
            var weapon=rig.Weapon;
            if(mounted)
            {
                Beam(weapon,"Uhlan light lance shaft",new Vector3(0,-.48f,0),new Vector3(0,2.02f,0),.051f,.054f,oak);
                Section(weapon,"Uhlan hollow steel lance point",new Vector3(0,2.16f,0),new Vector2(.105f,.087f),new Vector2(.013f,.013f),.31f,steel);
                Vector3 a=new Vector3(0,1.91f,.015f),b=new Vector3(0,1.77f,.015f),c=new Vector3(.49f,1.74f,-.048f),d=new Vector3(.33f,1.78f,-.035f);
                MeshPart(weapon,"Uhlan upper team pennon",new[]{a,b,c,d},new[]{0,1,3,0,3,2,0,3,1,0,2,3},OwnerColor(entity.owner));
                Vector3 e=new Vector3(0,1.65f,.015f),f=new Vector3(.49f,1.57f,-.04f);
                MeshPart(weapon,"Uhlan lower ivory pennon",new[]{b,e,f,d},new[]{0,1,3,1,2,3,0,3,1,1,3,2},new Color(.89f,.81f,.63f));
                return;
            }
            rig.TwoHandedBlade=true;
            Beam(weapon,"Double sword long leather grip",new Vector3(0,-.36f,0),new Vector3(0,.33f,0),.099f,.088f,oak*.65f);
            Part(weapon,"Double sword counterweight",PrimitiveType.Sphere,new Vector3(0,-.36f,0),new Vector3(.15f,.13f,.12f),iron);
            foreach(int side in new[]{-1,1})
            {
                Beam(weapon,"Double sword swept quillon",new Vector3(0,.27f,0),new Vector3(side*.30f,.21f,.014f),.084f,.071f,iron);
                Beam(weapon,"Double sword hooked parrying lug",new Vector3(0,.65f,0),new Vector3(side*.14f,.73f,0),.043f,.047f,steel);
            }
            Section(weapon,"Double sword broad steel edge",new Vector3(0,.88f,0),new Vector2(.145f,.058f),new Vector2(.111f,.048f),1.15f,steel);
            Section(weapon,"Double sword narrow steel point",new Vector3(0,1.57f,0),new Vector2(.111f,.048f),new Vector2(.010f,.012f),.25f,steel);
        }

        private static void GermanWagon104(Transform root,UnitRig rig,Color team,bool armored,bool skinned)
        {
            rig.PickBody=true;
            Color oak=new Color(.36f,.232f,.128f),iron=new Color(.185f,.204f,.205f);
            var horse=Pivot(root,"Wagon draft horse",new Vector3(0,0,1.27f));
            horse.localScale=Vector3.one*.72f;
            Horse(horse,rig,team,armored?new Color(.28f,.22f,.18f):new Color(.52f,.36f,.24f),draft:true);
            foreach(int side in new[]{-1,1})
                Beam(root,"Wagon ash drawbar",new Vector3(side*.53f,.63f,.33f),new Vector3(side*.19f,.68f,1.46f),.072f,.078f,oak);
            rig.Carriage=Part(root,armored?"War wagon sprung chassis":"Settler wagon sprung chassis",PrimitiveType.Cube,
                new Vector3(0,.56f,-.52f),new Vector3(1.31f,.19f,1.92f),oak).transform;
            var wheels=new List<Transform>();
            foreach(int side in new[]{-1,1})foreach(float z in new[]{-1.09f,.056f})
            {
                float diameter=z<0?.83f:.70f;
                var wheel=Pivot(root,"Iron-shod wagon wheel",new Vector3(side*.746f,diameter*.5f,z));
                wheel.localRotation=Quaternion.Euler(0,0,90);
                Tube(wheel,"Wagon iron tire",Vector3.zero,diameter,.14f,.060f,iron);
                Section(wheel,"Wagon turned hub",Vector3.zero,new Vector2(.17f,.17f),new Vector2(.18f,.18f),.20f,oak*.66f);
                for(int n=0;n<5;n++)
                    Part(wheel,"Wagon oak spoke",PrimitiveType.Cube,Vector3.zero,new Vector3(diameter*.89f,.075f,.064f),oak).transform.localRotation=Quaternion.Euler(0,n*36,0);
                wheels.Add(wheel);
            }
            rig.CartWheels=wheels.ToArray();
            if(armored)GermanWarWagon104(root,rig,team,oak,iron,skinned);
            else GermanSettlerWagon104(root,rig,team,oak,iron,skinned);
        }

        private static void GermanWarWagon104(Transform root,UnitRig rig,Color team,Color oak,Color iron,bool skinned)
        {
            Color armor=new Color(.32f,.35f,.31f),bronze=new Color(.64f,.47f,.23f);
            foreach(int side in new[]{-1,1})
            {
                var slopedSide=Part(root,"War wagon sloped iron-clad shield",PrimitiveType.Cube,
                    new Vector3(side*.54f,.99f,-.60f),new Vector3(.13f,.74f,1.65f),armor);
                slopedSide.transform.localRotation=Quaternion.Euler(0,0,side*12);
                Part(root,"War wagon black armor band",PrimitiveType.Cube,new Vector3(side*.605f,.90f,-.62f),new Vector3(.052f,.12f,1.66f),iron);
                for(int row=0;row<3;row++)
                {
                    float z=-1.20f+row*.54f;
                    Beam(root,"War wagon iron strap",new Vector3(side*.63f,.66f,z),new Vector3(side*.49f,1.35f,z),.061f,.064f,iron);
                    Part(root,"War wagon brass strap rivet",PrimitiveType.Sphere,new Vector3(side*.612f,.91f,z),Vector3.one*.072f,bronze);
                }
                Part(root,"War wagon team paint shield",PrimitiveType.Cube,new Vector3(side*.624f,.91f,-.63f),new Vector3(.060f,.27f,.47f),team);
            }
            Part(root,"War wagon armored rear",PrimitiveType.Cube,new Vector3(0,.91f,-1.46f),new Vector3(1.16f,.60f,.13f),armor);
            Part(root,"War wagon forward gun rest",PrimitiveType.Cube,new Vector3(0,1.08f,.29f),new Vector3(1.08f,.47f,.17f),iron);
            if(skinned)
            {
                WagonCrewJoints(root,rig,.31f,-.54f);
                rig.LeftShoulder.localRotation=Quaternion.Euler(-43,0,9);
                rig.RightShoulder.localRotation=Quaternion.Euler(-49,0,-9);
                rig.LeftElbow.localRotation=Quaternion.Euler(-35,0,0);
                rig.RightElbow.localRotation=Quaternion.Euler(-37,0,0);
            }
            else
            {
                Section(root,"War wagon gunner body",new Vector3(0,1.19f,-.48f),new Vector2(.31f,.24f),new Vector2(.49f,.34f),.62f,team*.64f);
                Section(root,"War wagon gunner head",new Vector3(0,1.64f,-.42f),new Vector2(.26f,.28f),new Vector2(.29f,.30f),.29f,new Color(.76f,.57f,.38f));
                Section(root,"War wagon gunner iron cap",new Vector3(0,1.80f,-.42f),new Vector2(.39f,.37f),new Vector2(.24f,.26f),.19f,iron);
            }
            rig.Barrel=Pivot(root,"War wagon swivel gun",new Vector3(0,1.33f,.38f));
            rig.Barrel.localRotation=Quaternion.Euler(90,0,0);
            rig.ArtilleryTravelTilt=0;rig.ArtilleryRecoil=.13f;
            Tube(rig.Barrel,"War wagon octagonal barrel",Vector3.up*.16f,.20f,.91f,.041f,iron);
            Tube(rig.Barrel,"War wagon bright muzzle",Vector3.up*.61f,.253f,.119f,.049f,bronze);
            Part(rig.Barrel,"War wagon gunstock",PrimitiveType.Cube,new Vector3(0,-.43f,.02f),new Vector3(.17f,.46f,.18f),oak);
        }

        private static void GermanSettlerWagon104(Transform root,UnitRig rig,Color team,Color oak,Color iron,bool skinned)
        {
            Color canvas=new Color(.88f,.795f,.595f),coat=new Color(.52f,.43f,.29f),skin=new Color(.75f,.57f,.40f);
            foreach(int side in new[]{-1,1})
            {
                Part(root,"Settler wagon oak bed side",PrimitiveType.Cube,new Vector3(side*.615f,.75f,-.62f),new Vector3(.093f,.32f,1.68f),oak);
                Part(root,"Settler wagon painted sill",PrimitiveType.Cube,new Vector3(side*.672f,.76f,-.70f),new Vector3(.045f,.139f,1.25f),team);
            }
            // A short arched cover protects the baggage and leaves the teamster visible.
            const int panels=8;
            var canvasVertices=new Vector3[(panels+1)*2];
            var canvasFaces=new List<int>();
            for(int panel=0;panel<=panels;panel++)
            {
                float angle=panel*Mathf.PI/panels;
                float x=-Mathf.Cos(angle)*.58f,y=.90f+Mathf.Sin(angle)*.47f;
                int index=panel*2;
                canvasVertices[index]=new Vector3(x,y,-1.44f);
                canvasVertices[index+1]=new Vector3(x,y,-.58f);
                if(panel>0)canvasFaces.AddRange(new[]{index-2,index-1,index,index,index-1,index+1});
            }
            MeshPart(root,"Settler wagon arched linen cover",canvasVertices,canvasFaces.ToArray(),canvas);
            for(int panel=1;panel<=panels;panel++)foreach(int end in new[]{0,1})
            {
                var start=canvasVertices[(panel-1)*2+end];var finish=canvasVertices[panel*2+end];
                Beam(root,"Settler wagon cover binding",start,finish,.059f,.056f,oak);
            }
            foreach(int side in new[]{-1,1})
            {
                Part(root,"Settler wagon strapped supply sack",PrimitiveType.Sphere,new Vector3(side*.24f,.87f,-1.09f),new Vector3(.42f,.49f,.64f),canvas*.81f);
                Beam(root,"Settler wagon bow frame",new Vector3(side*.56f,.72f,-1.44f),new Vector3(side*.56f,.96f,-1.44f),.075f,.075f,oak);
            }
            Part(root,"Settler wagon driver bench",PrimitiveType.Cube,new Vector3(0,.87f,-.12f),new Vector3(1.07f,.15f,.38f),oak);
            if(skinned)WagonCrewJoints(root,rig,.36f,-.13f);
            else
            {
                rig.RiderSeatHeight=.24f;
                Section(root,"Settler wagon driver coat",new Vector3(0,1.25f,-.12f),new Vector2(.36f,.26f),new Vector2(.57f,.37f),.47f,coat);
                Section(root,"Settler wagon driver head",new Vector3(0,1.63f,-.095f),new Vector2(.28f,.29f),new Vector2(.33f,.33f),.30f,skin);
                Section(root,"Settler wagon driver broad felt hat",new Vector3(0,1.78f,-.104f),new Vector2(.60f,.55f),new Vector2(.50f,.51f),.093f,oak*.59f);
                Section(root,"Settler wagon driver cap",new Vector3(0,1.865f,-.113f),new Vector2(.37f,.37f),new Vector2(.32f,.32f),.14f,oak*.65f);
                foreach(int side in new[]{-1,1})
                {
                    var shoulder=Pivot(root,"Wagon driver shoulder",new Vector3(side*.27f,1.42f,-.095f));
                    var elbow=Pivot(shoulder,"Wagon driver elbow",Vector3.down*.36f);
                    var hand=Pivot(elbow,"Wagon driver hand",Vector3.down*.34f);
                    Section(shoulder,"Wagon driver sleeve",Vector3.down*.18f,new Vector2(.14f,.18f),new Vector2(.19f,.20f),.36f,coat);
                    Section(elbow,"Wagon driver cuff",Vector3.down*.16f,new Vector2(.14f,.15f),new Vector2(.15f,.17f),.34f,coat);
                    Section(hand,"Wagon driver fingers",Vector3.zero,new Vector2(.13f,.15f),new Vector2(.15f,.16f),.15f,skin);
                    if(side<0){rig.LeftShoulder=shoulder;rig.LeftElbow=elbow;rig.LeftHand=hand;}
                    else {rig.RightShoulder=shoulder;rig.RightElbow=elbow;rig.RightHand=hand;}
                }
            }
            rig.WeaponPivot=Pivot(rig.RightHand,"Wagon driver tool grip",Vector3.zero);
            rig.Weapon=Pivot(rig.WeaponPivot,"Settler wagon defensive carbine",Vector3.zero);
            Part(rig.Weapon,"Wagon carbine stock",PrimitiveType.Cube,new Vector3(0,0,-.11f),new Vector3(.11f,.15f,.46f),oak);
            Tube(rig.Weapon,"Wagon carbine barrel",new Vector3(0,.057f,.32f),.09f,.71f,.022f,iron).localRotation=Quaternion.Euler(90,0,0);
            rig.WorkerFirearm=rig.Weapon;
            rig.WorkerEquipment=rig.gameObject.AddComponent<WorkerEquipment>();
            rig.WorkerEquipment.Initialize(rig);
        }

        private static void WagonCrewJoints(Transform root,UnitRig rig,float seat,float z)
        {
            rig.RiderSeatHeight=seat;
            AddHumanoidJoints(root,rig,true,seat,null);
            foreach(var leg in new[]{rig.LeftLeg,rig.RightLeg})
            {
                leg.localPosition=new Vector3(Mathf.Sign(leg.localPosition.x)*.19f,.65f+seat,z-.02f);
                leg.localRotation=Quaternion.Euler(-72,0,0);
            }
            rig.LeftKnee.localRotation=rig.RightKnee.localRotation=Quaternion.Euler(71,0,0);
            rig.LeftShoulder.localPosition+=Vector3.forward*z;
            rig.RightShoulder.localPosition+=Vector3.forward*z;
        }
    }
}
