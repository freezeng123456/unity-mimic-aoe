using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        private static readonly Color ElephantIvory118=new Color(.92f,.85f,.69f);
        private static readonly Color ElephantGold118=new Color(.70f,.48f,.18f);
        private static readonly Color ElephantWood118=new Color(.32f,.195f,.107f);
        private static readonly Color ElephantIron118=new Color(.25f,.29f,.29f);

        internal static bool IsIndianElephant118(string id)=>id is "brahmin" or "mahout_lancer" or "howdah" or "flail_elephant" or "siege_elephant";

        private static bool TryIndianElephant118(Transform root,UnitRig rig,EntityState entity,Color team,SkinnedTroopBodies.Entry body)
        {
            string id=entity.def.id;
            if(!IsIndianElephant118(id))return false;
            bool monk=id=="brahmin",flail=id=="flail_elephant",bow=id=="howdah",siege=id=="siege_elephant";
            float scale=monk?.78f:flail?.88f:1f;
            Color hide=monk?new Color(.50f,.45f,.41f):new Color(.40f,.405f,.40f);
            Color shade=monk?new Color(.39f,.31f,.29f):new Color(.32f,.295f,.287f);
            var animal=Pivot(root,"Indian elephant",Vector3.zero);
            animal.localScale=Vector3.one*scale;
            rig.ElephantMount=true;
            rig.PickBody=true;
            rig.RiderSeatHeight=2.27f*scale;
            ElephantBody118(animal,rig,hide,shade,team,monk);

            Color tunic=id switch
            {
                "brahmin"=>new Color(.77f,.44f,.18f),
                "flail_elephant"=>new Color(.44f,.32f,.22f),
                "howdah"=>new Color(.43f,.24f,.26f),
                "siege_elephant"=>new Color(.30f,.37f,.38f),
                _=>new Color(.53f,.25f,.17f)
            };
            var rider=siege?Pivot(root,"Cannon elephant mahout station",new Vector3(-.26f,0,.17f)):root;
            if(body==null)ElephantRider118(rider,rig,tunic,team,monk);
            else AddHumanoidJoints(rider,rig,true,rig.RiderSeatHeight,null);
            if(siege)
            {
                rig.LeftShoulder.localRotation=Quaternion.Euler(-42,0,-6);
                rig.RightShoulder.localRotation=Quaternion.Euler(-48,0,7);
                ElephantGun118(root,rig,team);
            }
            else if(bow)
            {
                ElephantPlatform118(root,rig.RiderSeatHeight+.51f,team,false);
                if(body==null)
                {
                    var crew=Pivot(root,"Second howdah archer",new Vector3(.29f,rig.RiderSeatHeight+.18f,-.51f));
                    crew.localScale=Vector3.one*.78f;
                    crew.localRotation=Quaternion.Euler(0,-19,0);
                    ChinaShape113(crew,"Archer's folded jacket",tunic,
                        Ring113(.63f,.25f,.17f),Ring113(.83f,.24f,.17f),Ring113(1.23f,.28f,.15f),Ring113(1.35f,.11f,.10f));
                    IndiaHead117(crew,ElephantIvory118,team,false,false);
                }
                Equip(entity,rig,true);
            }
            else if(monk)
            {
                rig.Unarmed=true;
                rig.HealerBook=Pivot(rig.LeftHand,"Bound scripture",new Vector3(0,.04f,.03f));
                Section(rig.HealerBook,"Scripture leather covers",Vector3.zero,new Vector2(.31f,.22f),new Vector2(.31f,.22f),.071f,ElephantWood118);
                Section(rig.HealerBook,"Ivory page block",Vector3.up*.036f,new Vector2(.287f,.21f),new Vector2(.287f,.21f),.022f,ElephantIvory118);
            }
            else
                ElephantMelee118(rig,team,flail);
            return true;
        }

        private static void AddSkinnedHowdahCrew(Transform root,UnitRig mount,EntityState entity,Color team,SkinnedTroopBodies.Entry body)
        {
            var station=Pivot(root,"Second howdah archer",new Vector3(.30f,mount.RiderSeatHeight+.12f,-.61f));
            station.localScale=Vector3.one*.82f;
            station.localRotation=Quaternion.Euler(0,-23,0);
            var crew=station.gameObject.AddComponent<UnitRig>();
            crew.RiderSeatHeight=0;
            AddHumanoidJoints(station,crew,true,0,null);
            Equip(entity,crew,true);
            FinishSkinnedTroop(station,crew,entity,team,body,true);
            mount.RidingCrew=crew;
            UnitAnimation.Apply(crew,new AnimationPose{state=UnitPoseState.Idle,bow=true});
        }

        private static void ElephantBody118(Transform animal,UnitRig rig,Color hide,Color shade,Color team,bool monk)
        {
            var body=Pivot(animal,"Elephant barrel and shoulder axis",new Vector3(0,1.89f,0));
            body.localRotation=Quaternion.Euler(90,0,0);
            ChinaShape113(body,"Continuous elephant flank",hide,
                Ring113(-1.59f,.16f,.25f),Ring113(-1.43f,.51f,.50f,-.04f),Ring113(-1.12f,.74f,.68f,-.055f),
                Ring113(-.70f,.86f,.76f,-.025f),Ring113(-.12f,.91f,.84f,-.025f),
                Ring113(.43f,.86f,.77f,-.075f),Ring113(.91f,.74f,.69f,-.10f),
                Ring113(1.24f,.57f,.56f,-.20f),Ring113(1.49f,.31f,.38f,-.29f));
            Color cloth=Color.Lerp(team,monk?new Color(.74f,.48f,.29f):new Color(.30f,.24f,.16f),monk?.43f:.28f);
            ChinaShape113(body,"Dyed elephant saddle cloth",cloth,
                Ring113(-.77f,.89f,.80f,-.025f),Ring113(-.62f,.914f,.84f,-.028f),
                Ring113(-.11f,.95f,.88f,-.031f),Ring113(.41f,.908f,.821f,-.078f),Ring113(.53f,.883f,.80f,-.089f));
            ChinaShape113(body,"Woven gold saddlecloth edge",ElephantGold118,
                Ring113(-.82f,.879f,.794f,-.025f),Ring113(-.77f,.901f,.813f,-.024f),Ring113(-.72f,.912f,.822f,-.024f));
            ChinaShape113(body,"Forward saddlecloth braid",ElephantGold118,
                Ring113(.47f,.91f,.825f,-.083f),Ring113(.54f,.895f,.812f,-.088f),Ring113(.59f,.87f,.787f,-.095f));

            rig.HorseHead=Pivot(animal,"Elephant head joint",new Vector3(0,2.43f,1.17f));
            var head=rig.HorseHead;
            ChinaShape113(head,"Elephant crown, temples and jaw",hide,
                Ring113(-.58f,.20f,.23f,.24f),Ring113(-.43f,.337f,.34f,.19f),
                Ring113(-.22f,.47f,.448f,.13f),Ring113(.045f,.478f,.456f,.095f),
                Ring113(.31f,.394f,.35f,.095f),Ring113(.44f,.218f,.223f,.09f),Ring113(.47f,.069f,.08f,.08f));
            ElephantSweep118(head,"Elephant flexible trunk",hide,10,1.08f,
                new Vector4(0,-.22f,.45f,.238f),new Vector4(0,-.45f,.66f,.192f),new Vector4(0,-.76f,.76f,.151f),
                new Vector4(0,-1.07f,.78f,.119f),new Vector4(0,-1.33f,.86f,.093f),new Vector4(0,-1.49f,1.05f,.072f),
                new Vector4(0,-1.51f,1.24f,.061f),new Vector4(0,-1.39f,1.35f,.053f));
            for(int side=-1;side<=1;side+=2)
            {
                ElephantEar118(head,side,Color.Lerp(hide,shade,.48f));
                var eye=Pivot(head,"Eye under the temple ridge",new Vector3(side*.423f,.047f,.364f));
                ChinaShape113(eye,"Dark eye",new Color(.10f,.083f,.072f),
                    Ring113(-.034f,.028f,.041f),Ring113(-.002f,.036f,.046f),Ring113(.029f,.020f,.030f));
                float length=monk?.59f:1f;
                ElephantSweep118(head,"Swept ivory tusk",ElephantIvory118,8,1,
                    new Vector4(side*.264f,-.45f,.39f,.099f),new Vector4(side*.31f,-.52f,.53f,.078f),
                    new Vector4(side*.35f,-.59f,.52f+.32f*length,.051f),new Vector4(side*.37f,-.56f,.52f+.62f*length,.030f),
                    new Vector4(side*.39f,-.40f,.52f+.85f*length,.006f));
                var fore=Pivot(animal,"Elephant foreleg joint",new Vector3(side*.54f,1.51f,.85f));
                var rear=Pivot(animal,"Elephant hindleg joint",new Vector3(side*.54f,1.47f,-.99f));
                ElephantLeg118(fore,hide,shade,1.51f,false);
                ElephantLeg118(rear,hide,shade,1.47f,true);
                if(side<0){rig.LeftHorseLeg=fore;rig.RearLeftHorseLeg=rear;}
                else{rig.RightHorseLeg=fore;rig.RearRightHorseLeg=rear;}
            }
            rig.HorseTail=Pivot(animal,"Elephant tail joint",new Vector3(0,1.92f,-1.47f));
            ElephantSweep118(rig.HorseTail,"Tapered elephant tail",shade,7,1,
                new Vector4(0,0,0,.078f),new Vector4(0,-.28f,-.18f,.058f),new Vector4(0,-.62f,-.26f,.041f),
                new Vector4(.08f,-.91f,-.32f,.066f),new Vector4(.08f,-1.05f,-.35f,.024f));
        }

        private static void ElephantLeg118(Transform joint,Color hide,Color shade,float height,bool rear)
        {
            float bend=rear?-.115f:.04f;
            ChinaShape113(joint,"Heavy rounded elephant leg",hide,
                Ring113(-height+.065f,.228f,.268f,.054f),Ring113(-height+.15f,.228f,.248f,.025f),
                Ring113(-height*.70f,.191f,.22f,bend*.35f),Ring113(-height*.43f,.226f,.262f,bend),
                Ring113(-height*.18f,.292f,.31f,bend*.47f),Ring113(.19f,.351f,.37f),Ring113(.34f,.22f,.26f));
            ChinaShape113(joint,"Broad elephant sole",shade,
                Ring113(-height,.225f,.268f,.059f),Ring113(-height+.029f,.253f,.293f,.057f),
                Ring113(-height+.105f,.227f,.269f,.054f));
        }

        private static void ElephantEar118(Transform head,int side,Color color)
        {
            var outline=new[]{new Vector3(.24f,.24f,-.03f),new Vector3(.46f,.36f,-.055f),
                new Vector3(.73f,.31f,-.095f),new Vector3(.86f,.16f,-.13f),new Vector3(.82f,-.07f,-.14f),
                new Vector3(.68f,-.28f,-.09f),new Vector3(.49f,-.33f,-.04f),new Vector3(.34f,-.25f,.055f),
                new Vector3(.25f,-.10f,.085f)};
            var vertices=new Vector3[outline.Length+2];
            vertices[0]=new Vector3(side*.48f,.028f,.147f);
            vertices[1]=new Vector3(side*.50f,.01f,-.156f);
            var triangles=new int[outline.Length*6];
            for(int i=0;i<outline.Length;i++)
            {
                vertices[i+2]=new Vector3(side*outline[i].x,outline[i].y,outline[i].z);
                int a=i+2,b=(i+1)%outline.Length+2,j=i*6;
                triangles[j]=0;triangles[j+1]=side>0?b:a;triangles[j+2]=side>0?a:b;
                triangles[j+3]=1;triangles[j+4]=side>0?a:b;triangles[j+5]=side>0?b:a;
            }
            MeshPart(head,"Shaped elephant ear",vertices,triangles,color);
        }

        // Authored sections carry a center in xyz and the local radius in w.
        private static void ElephantSweep118(Transform parent,string name,Color color,int sides,float flatten,params Vector4[] profile)
        {
            int rings=profile.Length;
            var vertices=new Vector3[rings*sides+2];
            var triangles=new int[rings*sides*6];
            int startCap=vertices.Length-2,endCap=vertices.Length-1,index=0;
            vertices[startCap]=profile[0];vertices[endCap]=profile[rings-1];
            for(int row=0;row<rings;row++)
            {
                var center=(Vector3)profile[row];
                var axis=((Vector3)profile[Mathf.Min(rings-1,row+1)]-(Vector3)profile[Mathf.Max(0,row-1)]).normalized;
                var right=Vector3.ProjectOnPlane(Vector3.right,axis).normalized;
                var forward=Vector3.Cross(axis,right);
                float radius=profile[row].w;
                for(int side=0;side<sides;side++)
                {
                    float angle=Mathf.PI*2*side/sides;
                    int a=row*sides+side,b=row*sides+(side+1)%sides;
                    vertices[a]=center+(right*Mathf.Cos(angle)+forward*(Mathf.Sin(angle)*flatten))*radius;
                    if(row==0){triangles[index++]=startCap;triangles[index++]=b;triangles[index++]=a;}
                    if(row<rings-1)
                    {
                        triangles[index++]=a;triangles[index++]=b;triangles[index++]=b+sides;
                        triangles[index++]=a;triangles[index++]=b+sides;triangles[index++]=a+sides;
                    }
                    else{triangles[index++]=endCap;triangles[index++]=a;triangles[index++]=b;}
                }
            }
            MeshPart(parent,name,vertices,triangles,color);
        }

        private static void ElephantRider118(Transform root,UnitRig rig,Color tunic,Color team,bool monk)
        {
            float seat=rig.RiderSeatHeight;
            var rider=Pivot(root,monk?"Seated Brahmin":"Mounted elephant rider",Vector3.up*seat);
            if(monk)rig.HealerBody=rider;
            ChinaShape113(rider,"Folded rider tunic",tunic,
                Ring113(.49f,.285f,.201f),Ring113(.62f,.302f,.211f),
                Ring113(.86f,.244f,.184f),Ring113(1.08f,.269f,.197f),
                Ring113(1.28f,.302f,.176f),Ring113(1.38f,.106f,.103f));
            ChinaRibbon113(rider,"Diagonal dyed rider sash",team,.088f,new Vector3(-.211f,1.30f,.15f),
                new Vector3(-.125f,1.23f,.208f),new Vector3(.045f,1.03f,.215f),new Vector3(.167f,.87f,.16f));
            IndiaHead117(rider,monk?new Color(.83f,.64f,.32f):ElephantIvory118,team,false,false);
            for(int side=-1;side<=1;side+=2)IndiaFigureLimbs117(root,rig,side,seat,tunic,monk);
        }

        private static void ElephantPlatform118(Transform root,float y,Color team,bool siege)
        {
            Section(root,"Hardwood riding platform",new Vector3(0,y,-.25f),new Vector2(1.17f,1.25f),
                new Vector2(1.35f,1.35f),.155f,ElephantWood118);
            for(int side=-1;side<=1;side+=2)
            {
                var rail=new Vector3(side*.59f,y+.28f,-.28f);
                if(!siege)
                    Section(root,"Padded howdah shield panel",rail,new Vector2(.11f,1.12f),
                        new Vector2(.13f,1.16f),.40f,Color.Lerp(team,ElephantWood118,.20f));
                foreach(int end in new[]{-1,1})
                    Beam(root,"Turned howdah railing post",rail+new Vector3(0,-.19f,end*.52f),
                        rail+new Vector3(0,.29f,end*.52f),.083f,.083f,ElephantGold118);
                Beam(root,"Howdah gold top rail",rail+new Vector3(0,.20f,-.55f),
                    rail+new Vector3(0,.20f,.55f),.059f,.083f,ElephantGold118);
            }
        }

        private static void ElephantMelee118(UnitRig rig,Color team,bool flail)
        {
            rig.WeaponPivot=Pivot(rig.RightHand,"Elephant rider weapon grip",Vector3.zero);
            var weapon=rig.Weapon=Pivot(rig.WeaponPivot,flail?"Elephant iron flail":"Mahout lance",Vector3.zero);
            float end=flail?.84f:2.09f;
            Beam(weapon,flail?"Flail hardwood handle":"Lance ashwood shaft",Vector3.down*.34f,
                Vector3.up*end,.068f,.068f,ElephantWood118);
            if(flail)
            {
                for(int i=0;i<3;i++)
                {
                    var link=Tube(weapon,"Iron chain link",new Vector3(.05f+i*.068f,.91f+i*.10f,-.03f),.142f,.044f,.024f,ElephantIron118);
                    link.localRotation=Quaternion.Euler(i%2==0?90:36,0,-25);
                }
                var weight=Pivot(weapon,"Hinged iron flail weight",new Vector3(.33f,1.18f,-.05f));
                weight.localRotation=Quaternion.Euler(0,0,-44);
                ChinaShape113(weight,"Forged flail head",ElephantIron118,
                    Ring113(-.205f,.09f,.092f),Ring113(-.14f,.17f,.16f),Ring113(.11f,.176f,.161f),Ring113(.22f,.075f,.072f));
                for(int side=-1;side<=1;side+=2)
                    Beam(weight,"Flail iron ribs",new Vector3(side*.148f,-.14f,0),new Vector3(side*.164f,.15f,0),.057f,.059f,IndiaSteel117);
            }
            else
            {
                Section(weapon,"Forged lance point",Vector3.up*2.23f,new Vector2(.16f,.09f),
                    new Vector2(.012f,.016f),.39f,IndiaSteel117);
                var flag=new[]{new Vector3(0,2.13f,0),new Vector3(0,1.76f,0),
                    new Vector3(.36f,1.85f,-.06f),new Vector3(.58f,2.03f,-.10f),new Vector3(.31f,2.095f,-.075f)};
                MeshPart(weapon,"Mahout team lance pennant",flag,new[]{0,1,2,0,2,4,2,3,4,0,2,1,0,4,2,2,4,3},team);
            }
        }

        private static void ElephantGun118(Transform root,UnitRig rig,Color team)
        {
            float mount=rig.RiderSeatHeight+.55f;
            var platform=rig.Carriage=Pivot(root,"Elephant cannon mounting",new Vector3(0,0,-.43f));
            ElephantPlatform118(platform,mount,team,true);
            Section(platform,"Elephant cannon swivel",new Vector3(.46f,mount+.20f,-.06f),
                new Vector2(.39f,.56f),new Vector2(.36f,.45f),.32f,ElephantWood118);
            var barrel=rig.Barrel=Pivot(platform,"Elephant cannon recoil joint",new Vector3(.48f,mount+.55f,-.04f));
            barrel.localRotation=Quaternion.Euler(87,0,0);
            rig.ArtilleryTravelTilt=0;
            rig.ArtilleryRecoil=.26f;
            var bronze=new Color(.52f,.38f,.23f);
            ChinaShape113(barrel,"Bronze breech and tapered cannon tube",bronze,
                Ring113(-.60f,.105f,.105f),Ring113(-.49f,.221f,.216f),Ring113(-.38f,.247f,.247f),
                Ring113(-.19f,.230f,.226f),Ring113(.02f,.208f,.207f),Ring113(.38f,.163f,.162f),
                Ring113(.65f,.141f,.140f),Ring113(1.02f,.149f,.147f));
            Tube(barrel,"Bored bronze cannon muzzle",Vector3.up*1.12f,.35f,.30f,.052f,bronze);
            foreach(float y in new[]{-.27f,.02f,.66f,1.06f})
                Tube(barrel,"Bronze barrel reinforcement",Vector3.up*y,y<0?.53f:y<.10f?.455f:.35f,.072f,.026f,ElephantGold118);
        }
    }
}
