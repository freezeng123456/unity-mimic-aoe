using UnityEngine;

namespace Frontier
{
    public static partial class ProceduralArt
    {
        internal static bool UsesBow(string id)=>id is World.CavalryArcher or World.PolishFrontierArcher or World.PassHorseArcher or World.DesertBowman or World.CompanyManchu or World.CompanyIronTroop||id=="longbow"||id=="azap"||id=="native_scout"||id=="yumi"||id=="yabusame"||id=="keshik"||id=="howdah"||id=="fulani_archer"||id=="lakota_bow_rider"||id=="lakota_cetan_bow"||
            id is World.AztecLakeGuide or World.AztecLakeBowman or World.HaudArcher or World.HaudGuide or World.IncaBowman;
        internal static bool FiresArrow(string id)=>UsesBow(id)||id is "consulate_besteiro" or "chu_ko_nu" or World.SpanishCrossbowman or World.PortugueseCrossbowman or World.IncaRaft or World.IncaRidgeCitadel;
        private static bool JapaneseFighter107(string id)=>id=="ashigaru"||id=="yumi"||id=="samurai"||id=="naginata"||
            id=="yabusame"||id==World.Daimyo;
        private static Color JapaneseCloth107(string id)=>id switch
        {
            "ashigaru"=>new Color(.23f,.28f,.35f),
            "yumi"=>new Color(.57f,.49f,.32f),
            "yabusame"=>new Color(.26f,.42f,.35f),
            "samurai"=>new Color(.25f,.17f,.19f),
            World.Daimyo=>new Color(.49f,.19f,.13f),
            _=>new Color(.38f,.27f,.19f),
        };
        private static readonly Color JapanLacquer107=new Color(.16f,.18f,.20f);
        private static readonly Color JapanBrass107=new Color(.78f,.54f,.20f);
        private static readonly Color JapanSteel107=new Color(.64f,.72f,.72f);

        private static void JapaneseHeadwear107(Transform root,string id,float seat,Color team)
        {
            var p=new Vector3(0,1.67f+seat,.015f);
            if(id=="yabusame")
            {
                Section(root,"Yabusame swept riding cap",p+new Vector3(0,.19f,-.08f),new Vector2(.36f,.46f),new Vector2(.21f,.22f),.37f,JapanLacquer107)
                    .localRotation=Quaternion.Euler(-22,0,0);
                Section(root,"Yabusame ivory headband",p,new Vector2(.39f,.43f),new Vector2(.36f,.40f),.07f,new Color(.85f,.76f,.57f));
            }
            else if(id=="samurai"||id=="naginata"||id==World.Daimyo)
            {
                Section(root,"Kabuto helmet shell",p+Vector3.up*.10f,new Vector2(.42f,.41f),new Vector2(.27f,.29f),.25f,JapanLacquer107);
                Section(root,"Kabuto neck guard",p+new Vector3(0,-.06f,-.09f),new Vector2(.62f,.41f),new Vector2(.41f,.31f),.16f,team);
                Part(root,"Helmet gilt badge",PrimitiveType.Cube,p+new Vector3(0,.13f,.19f),new Vector3(.12f,.15f,.043f),JapanBrass107);
                bool daimyo=id==World.Daimyo;
                foreach(int side in new[]{-1,1})
                    Beam(root,"Kabuto crest",p+new Vector3(0,.14f,.20f),p+new Vector3(side*(daimyo?.35f:.20f),daimyo?.54f:.36f,.20f),
                        daimyo?.10f:.07f,.062f,JapanBrass107);
                if(daimyo)Part(root,"Daimyo sun crest",PrimitiveType.Cylinder,p+new Vector3(0,.28f,.24f),
                    new Vector3(.24f,.025f,.24f),JapanBrass107).transform.localRotation=Quaternion.Euler(90,0,0);
            }
            else
            {
                var straw=id=="yumi"?new Color(.67f,.51f,.28f):JapanLacquer107;
                Section(root,"Jingasa flared field hat",p+Vector3.up*.13f,new Vector2(.66f,.61f),new Vector2(.16f,.18f),.22f,straw);
                Section(root,"Jingasa team band",p+Vector3.up*.025f,new Vector2(.64f,.60f),new Vector2(.60f,.56f),.048f,team);
            }
        }

        private static void JapaneseArmor107(Transform root,UnitRig rig,string id,float seat,Color team)
        {
            bool daimyo=id==World.Daimyo;
            bool heavy=id=="samurai"||id=="naginata"||daimyo;
            var body=new Vector3(0,seat,0);
            for(int plate=0;plate<(heavy?5:3);plate++)
            {
                var center=body+new Vector3(0,.91f+plate*.073f,.216f);
                Section(root,"Laced lamellar cuirass",center,new Vector2(.54f,.06f),new Vector2(.56f,.065f),.08f,JapanLacquer107);
                Part(root,"Cuirass silk lacing",PrimitiveType.Cube,center+new Vector3(0,.019f,.037f),new Vector3(.49f,.022f,.014f),team);
            }
            if(heavy)
            {
                foreach(var shoulder in new[]{rig.LeftShoulder,rig.RightShoulder})
                    for(int plate=0;plate<3;plate++)
                        Section(shoulder,"Sode shoulder plates",new Vector3(0,-.055f-plate*.089f,.046f),new Vector2(.30f,.31f),new Vector2(.29f,.28f),.075f,plate==1?team:JapanLacquer107);
            }
            if(id=="yumi"||id=="yabusame")
            {
                var quiver=Section(root,"Archer's lacquer quiver",body+new Vector3(.24f,1.12f,-.28f),new Vector2(.17f,.17f),new Vector2(.20f,.20f),.68f,JapanLacquer107);
                quiver.localRotation=Quaternion.Euler(13,0,19);
                for(int i=0;i<4;i++)
                    Beam(quiver,"White arrow fletching",new Vector3((i-1.5f)*.046f,.31f,0),new Vector3((i-1.5f)*.046f,.57f+i*.028f,0),.032f,.048f,new Color(.91f,.81f,.66f));
            }
            else if(daimyo)
            {
                var gold=new Color(.96f,.71f,.32f);
                var fabric=Color.Lerp(team,new Color(.16f,.19f,.23f),.25f);
                var heel=body+new Vector3(-.24f,.66f,-.39f);
                var tip=body+new Vector3(-.24f,3.22f,-.51f);
                Beam(root,"Daimyo command standard mast",heel,tip,.063f,.060f,JapanLacquer107);
                Beam(root,"Daimyo command standard crossbar",tip+new Vector3(-.06f,-.06f,0),tip+new Vector3(.82f,-.06f,0),.052f,.047f,gold);
                Vector3 P(float x,float y,float z=0)=>tip+new Vector3(x,y,z);
                MeshPart(root,"Daimyo long command standard",new[]{
                    P(.02f,-.07f),P(.02f,-1.14f),P(.70f,-1.04f,.09f),P(.81f,-.07f,.04f)
                },new[]{0,2,1,0,3,2,0,1,2,0,2,3},fabric);
                Part(root,"Daimyo gilt command mon",PrimitiveType.Cylinder,P(.39f,-.46f,.023f),
                    new Vector3(.34f,.024f,.34f),gold).transform.localRotation=Quaternion.Euler(90,0,0);
                foreach(int side in new[]{-1,1})
                {
                    var saddle=new Vector3(.49f*side,.97f,-.15f);
                    Part(root,"Daimyo saddle blanket",PrimitiveType.Cube,saddle,new Vector3(.08f,.52f,.95f),fabric);
                    Beam(root,"Daimyo saddle gold piping",saddle+new Vector3(side*.046f,-.235f,-.48f),
                        saddle+new Vector3(side*.046f,-.235f,.48f),.055f,.057f,gold);
                }
            }
            else
            {
                var heel=body+new Vector3(-.16f,.80f,-.26f);
                var tip=body+new Vector3(-.16f,2.38f,-.32f);
                Beam(root,"Sashimono banner pole",heel,tip,.047f,.042f,JapanLacquer107);
                Part(root,"Sashimono team standard",PrimitiveType.Cube,tip+new Vector3(.21f,-.32f,0),new Vector3(.42f,.62f,.025f),team);
                Part(root,"Sashimono ivory crest",PrimitiveType.Cylinder,tip+new Vector3(.21f,-.28f,-.023f),new Vector3(.18f,.01f,.18f),new Color(.91f,.82f,.67f))
                    .transform.localRotation=Quaternion.Euler(90,0,0);
            }
        }

        private static void JapaneseMelee107(UnitRig rig,bool naginata)
        {
            rig.Weapon=Pivot(rig.WeaponPivot,naginata?"Naginata polearm":"Samurai katana",Vector3.zero);
            if(naginata)
            {
                Beam(rig.Weapon,"Naginata lacquer shaft",new Vector3(0,-.80f,0),new Vector3(0,1.62f,0),.055f,.055f,JapanLacquer107);
                var blade=Pivot(rig.Weapon,"Naginata curved blade",Vector3.up*1.56f);
                JapaneseBlade107(blade,.74f);
            }
            else JapaneseBlade107(rig.Weapon,1.19f);
        }

        private static void JapaneseBlade107(Transform root,float length)
        {
            Section(root,"Blade brass tsuba",new Vector3(0,.07f,0),new Vector2(.23f,.15f),new Vector2(.23f,.15f),.049f,JapanBrass107);
            Beam(root,"Wrapped hilt",new Vector3(0,-.21f,0),new Vector3(0,.056f,0),.08f,.07f,JapanLacquer107);
            Beam(root,"Forged steel blade",new Vector3(0,.09f,0),new Vector3(.055f,length*.71f,0),.11f,.046f,JapanSteel107);
            Beam(root,"Swept cutting tip",new Vector3(.055f,length*.69f,0),new Vector3(.15f,length,0),.064f,.035f,JapanSteel107);
        }

        private static void CherryOrchard107(Transform root)
        {
            var bark=new Color(.31f,.20f,.13f);
            var blossoms=new[]{new Color(.68f,.38f,.43f),new Color(.83f,.53f,.57f),new Color(.89f,.65f,.67f)};
            var leaf=new Color(.43f,.50f,.29f);
            var crown=new ArchitecturalGeometry();
            Vector2[] profile={new Vector2(0,-.34f),new Vector2(.35f,-.24f),new Vector2(.54f,0),new Vector2(.43f,.25f),new Vector2(.20f,.39f),new Vector2(0,.41f)};
            for(int tree=0;tree<3;tree++)
            {
                var point=new Vector3((tree-1)*.72f,0,tree==1?.55f:-.36f);
                Beam(root,"Cherry trunk",point,point+new Vector3(.05f,1.46f,0),.19f,.18f,bark);
                for(int limb=0;limb<3;limb++)
                {
                    float angle=limb*2.094f+tree*.43f;
                    var reach=point+new Vector3(Mathf.Sin(angle)*.48f,1.52f+(limb%2)*.22f,Mathf.Cos(angle)*.42f);
                    Beam(root,"Cherry bough",point+Vector3.up*.90f,reach,.115f,.10f,bark);
                    crown.Lathe(reach+Vector3.up*.15f,profile,Mat(blossoms[(tree+limb)%3]),8,Quaternion.Euler(6+limb*6,angle*52,12-limb*8));
                    crown.Lathe(reach+new Vector3(.19f,-.12f,.14f),
                        new[]{new Vector2(0,-.12f),new Vector2(.18f,0),new Vector2(.10f,.13f),new Vector2(0,.16f)},Mat(leaf),7);
                }
            }
            crown.Create(root,"Cherry blossom crown");
        }
    }
}
