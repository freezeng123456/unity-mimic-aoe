using System;
using System.Collections.Generic;
using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    // Original modular architecture, inspired by early-modern craft and the
    // readable tabletop proportions of classic historical strategy games.
    public static partial class DetailedArchitecture
    {
        public static string CivilizationFor(EntityState e,string requested)
        {
            if(e.def.id=="bank")return "river";if(e.def.id=="mosque")return "ottoman";
            if(e.def.id=="waystation")return "wayfarer";if(e.def.id=="workshop")return "highland";
            if(string.IsNullOrEmpty(requested))requested=string.IsNullOrEmpty(e.def.civilization)?"coast":e.def.civilization;
            return requested;
        }
        public static void Build(Transform root,EntityState entity,Color team,string civilization,int age,bool irrigated=false,bool masonry=false)
        {
            if(World.IsPalisade(entity.def.id)){BuildPalisade(root,entity,team,civilization,age,masonry);return;}
            new Builder(root,entity,team,CivilizationFor(entity,civilization),Mathf.Clamp(age,1,5),irrigated).Build();
        }
        sealed partial class Builder
        {
            readonly Transform root;readonly EntityState entity;readonly string civ;readonly int age;readonly float w,d;
            readonly bool irrigated;
            readonly ArchitecturalGeometry ground=new ArchitecturalGeometry(),wall=new ArchitecturalGeometry(),roof=new ArchitecturalGeometry(),detail=new ArchitecturalGeometry();
            readonly Material stone,facade,trim,wood,roofMat,iron,glass,dark,team,canvas,earth,brass,leaf,shutter;
            readonly bool dutch,french,ottoman,wayfarer,highland,portuguese,spanish,german,swedish;
            bool Japanese=>civ=="japanese";
            bool Chinese=>civ==World.Chinese;
            bool MaltaSettlementBuilding=>civ=="malta"&&entity.def.id is "town" or "house" or "malta_relief_hall";
            bool ItalianSettlementBuilding=>civ==World.Italian&&entity.def.id is "town" or "house" or World.ItalianLoggia;
            bool AztecSettlementBuilding=>civ==World.Aztec&&entity.def.id is "town" or "house" or World.AztecCausewayLodge or World.AztecSiegeHouse;
            bool HaudSettlementBuilding=>civ==World.Haudenosaunee&&entity.def.id is "town" or World.HaudLonghouse or World.HaudRelay or World.HaudLodge or World.HaudYard;
            bool DanishCoastalBuilding=>entity.def.id is World.DanishCustomsHouse or World.DanishRoundChurch;
            bool MexicanHaciendaBuilding=>entity.def.id==World.MexicanHacienda;
            bool AmericanArmoryBuilding=>entity.def.id==World.AmericanArmory;
            bool IncaSettlementBuilding=>civ==World.Inca&&(entity.def.id is "town" or World.IncaTambo or
                World.IncaHouse or World.IncaLodge or World.IncaYard or World.IncaPlaza||World.IsIncaMilitaryShelter(entity.def.id));
            readonly S roofSurface;readonly Color roofColor;
            readonly List<Transform> wallFeatures=new List<Transform>(),roofFeatures=new List<Transform>(),detailFeatures=new List<Transform>(),groundFeatures=new List<Transform>();
            float highest;
            public Builder(Transform root,EntityState e,Color teamColor,string civilization,int age,bool irrigated)
            {
                this.root=root;entity=e;civ=civilization;this.age=age;w=e.def.width*.46f;d=e.def.depth*.46f;
                this.irrigated=irrigated;
                dutch=civ=="river";french=civ=="france";ottoman=civ=="ottoman";wayfarer=civ=="wayfarer";highland=civ=="highland";portuguese=civ=="portuguese";spanish=civ=="spanish";german=civ=="german";swedish=civ=="swedish";
                Material M(S s,float r,float g,float b)=>BuildingMaterial(s,new Color(r,g,b));
                stone=M(S.Stone,highland?.43f:.57f,highland?.45f:.54f,highland?.42f:.46f);
                facade=dutch?M(S.Brick,.64f,.29f,.19f):french?M(S.Plaster,.83f,.78f,.65f):ottoman?M(S.Stone,.79f,.69f,.49f):wayfarer?M(S.Plaster,.69f,.52f,.33f):highland?M(S.Stone,.55f,.56f,.49f):portuguese?M(S.Plaster,.94f,.89f,.76f):spanish?M(S.Plaster,.91f,.77f,.53f):german?M(S.Plaster,.84f,.77f,.63f):swedish?M(S.Wood,.55f,.21f,.15f):M(S.Brick,.64f,.39f,.27f);
                if(Russian)facade=RussianLog120;
                if(Hausa)facade=HausaClay121;
                if(Ethiopian)facade=GondarMasonry122;
                if(PhasedFrenchConstruction)facade=M(S.Plaster,.90f,.85f,.73f);
                if(OttomanSettlementBuilding)
                {
                    facade=e.def.id=="house"?M(S.Plaster,.88f,.81f,.68f):M(S.Stone,.87f,.77f,.60f);
                    stone=M(S.Stone,.68f,.59f,.46f);
                }
                trim=M(S.Stone,french?.92f:.83f,french?.88f:.78f,french?.75f:.64f);wood=M(S.Wood,.30f,.20f,.12f);
                if(PhasedFrenchConstruction)
                {
                    trim=M(S.Stone,.86f,.82f,.71f);
                    wood=M(S.Wood,.39f,.29f,.20f);
                }
                if(OttomanSettlementBuilding)
                {
                    trim=M(S.Stone,.94f,.86f,.72f);
                    wood=M(S.Wood,.38f,.27f,.19f);
                }
                if(BritishSettlementBuilding)
                {
                    facade=e.def.id=="town"?M(S.Brick,.60f,.31f,.23f):M(S.Plaster,.90f,.84f,.71f);
                    trim=M(S.Stone,.85f,.78f,.65f);
                    wood=M(S.Wood,.31f,.23f,.16f);
                }
                if(DutchSettlementBuilding)
                {
                    facade=e.def.id=="town"?M(S.Stone,.78f,.71f,.59f):M(S.Brick,.56f,.30f,.23f);
                    trim=M(S.Stone,.89f,.80f,.67f);
                    wood=M(S.Wood,.32f,.25f,.19f);
                }
                if(MaltaSettlementBuilding)
                {
                    facade=M(S.Stone,.87f,.75f,.55f);
                    trim=M(S.Stone,.95f,.86f,.67f);
                    stone=M(S.Stone,.67f,.58f,.44f);
                }
                if(ItalianSettlementBuilding)
                {
                    facade=M(S.Plaster,.91f,.81f,.64f);
                    trim=M(S.Stone,.78f,.74f,.63f);
                    stone=M(S.Stone,.58f,.54f,.48f);
                }
                if(AztecSettlementBuilding)
                {
                    facade=M(S.Plaster,.76f,.66f,.51f);
                    trim=M(S.Stone,.68f,.58f,.44f);
                    stone=M(S.Stone,.48f,.43f,.34f);
                }
                if(DanishCoastalBuilding)
                {
                    bool church=e.def.id==World.DanishRoundChurch;
                    facade=church?M(S.Stone,.77f,.76f,.66f):M(S.Brick,.59f,.29f,.19f);
                    trim=M(S.Stone,.76f,.71f,.59f);
                    stone=M(S.Stone,.49f,.48f,.43f);
                }
                if(MexicanHaciendaBuilding || civ=="mexico" && e.def.id is "town" or "house" or "market")
                {
                    facade=M(S.Plaster,.87f,.77f,.57f);
                    trim=M(S.Stone,.76f,.67f,.54f);
                    stone=M(S.Stone,.53f,.47f,.38f);
                }
                if(AmericanArmoryBuilding)
                {
                    facade=M(S.Brick,.58f,.31f,.22f);
                    trim=M(S.Stone,.68f,.62f,.50f);
                    stone=M(S.Stone,.49f,.46f,.40f);
                }
                if(IncaSettlementBuilding)
                {
                    facade=M(S.Stone,.63f,.61f,.48f);
                    trim=M(S.Stone,.72f,.68f,.53f);
                    stone=M(S.Stone,.49f,.49f,.39f);
                }
                roofSurface=ottoman||dutch||wayfarer||portuguese||spanish||german?S.Tile:S.Slate;
                roofColor=dutch?new Color(.54f,.25f,.14f):french?new Color(.24f,.34f,.41f):ottoman?new Color(.52f,.32f,.19f):wayfarer?new Color(.64f,.52f,.35f):highland?new Color(.25f,.31f,.31f):portuguese?new Color(.71f,.35f,.20f):spanish?new Color(.64f,.29f,.19f):german?new Color(.47f,.25f,.22f):swedish?new Color(.28f,.32f,.35f):new Color(.31f,.34f,.33f);
                if(PhasedFrenchConstruction)roofColor=new Color(.30f,.39f,.47f);
                if(OttomanSettlementBuilding)roofColor=new Color(.60f,.34f,.22f);
                if(BritishSettlementBuilding)roofColor=new Color(.30f,.33f,.33f);
                if(DutchSettlementBuilding)
                {
                    bool civic=e.def.id is "town" or "bank";
                    roofSurface=civic?S.Slate:S.Tile;
                    roofColor=civic?new Color(.30f,.35f,.37f):new Color(.62f,.34f,.22f);
                }
                if(ItalianSettlementBuilding)
                {
                    roofSurface=S.Tile;
                    roofColor=new Color(.62f,.28f,.17f);
                }
                if(AztecSettlementBuilding)
                {
                    roofSurface=S.Wood;
                    roofColor=new Color(.55f,.41f,.26f);
                }
                if(IncaSettlementBuilding)
                {
                    roofSurface=S.Wood;
                    roofColor=new Color(.67f,.54f,.31f);
                }
                if(MexicanHaciendaBuilding || civ=="mexico" && e.def.id is "town" or "house" or "market")
                {
                    roofSurface=S.Tile;
                    roofColor=new Color(.58f,.27f,.16f);
                }
                if(DanishCoastalBuilding)roofColor=new Color(.27f,.32f,.35f);
                if(AmericanArmoryBuilding)roofColor=new Color(.27f,.30f,.33f);
                if(e.def.id=="house")
                    roofColor*=Lot(e) switch { 1=>new Color(.85f,.90f,.95f),2=>new Color(1.12f,1.06f,1.01f),_=>Color.white };
                roofMat=BuildingMaterial(roofSurface,roofColor);iron=M(S.Metal,.18f,.22f,.23f);brass=M(S.Metal,.67f,.50f,.22f);
                dark=M(S.Wood,.065f,.071f,.064f);glass=M(S.Glass,.19f,.30f,.33f);team=ArchitecturalMaterials.Get(S.Cloth,teamColor);
                shutter=PhasedFrenchConstruction?BuildingMaterial(S.Wood,teamColor):team;
                canvas=M(S.Cloth,.80f,.73f,.54f);earth=M(S.Earth,.40f,.32f,.20f);leaf=M(S.Cloth,.39f,.47f,.22f);
            }
            Material BuildingMaterial(S surface,Color tint)=>
                ArchitecturalMaterials.Building(surface,tint,PhasedConstruction);
            public void Build()
            {
                if(LakotaCamp)LakotaGround126();
                else if(Hausa)HausaFoundation121();
                else if(entity.def.id!="mountain_monastery"&&!ChinaFoundation113())
                {
                    ground.Box(new Vector3(0,.09f,0),new Vector3(w*2,.18f,d*2),stone);
                    ground.Box(new Vector3(0,.195f,0),new Vector3(w*1.95f,.07f,d*1.95f),FrenchProduction?stone:trim);
                }
                switch(entity.def.id)
                {
                    case "town": if(IncaSettlementBuilding)IncaTerraceCourt();else if(HaudSettlementBuilding)HaudBarkHall();else if(AztecSettlementBuilding)AztecMasonryCourt(2.16f,true);else if(MaltaSettlementBuilding)MalteseStoneCourt(true);else Town();break;
                    case "house": if(AztecSettlementBuilding)AztecMasonryCourt(1.50f,false);else if(MaltaSettlementBuilding)MalteseStoneCourt(false);else House();break;
                    case "torp": SwedishTorp106();break;
                    case "barracks": if(french)FrenchBarracks();else if(ottoman)OttomanBarracks();else if(Japanese)JapaneseBarracks107();else if(Indian)IndiaBarracks117();else Barracks();break;
                    case "shrine": JapaneseShrine107(false);break;case "toshogu_shrine": JapaneseShrine107(true);break;
                    case "golden_pavilion": JapanesePavilion107();break;case "torii_gates": JapaneseTorii107();break;case "shogunate": JapaneseCastle107();break;
                    case World.GreatBuddha: JapaneseBuddha108();break;
                    case World.Consulate: JapaneseConsulate109();break;
                    case World.Dojo: JapaneseDojo112();break;
                    case "japanese_castle": JapaneseFortress110();break;
                    case World.ChineseVillage: ChinaVillage113();break;
                    case World.WarAcademy: ChinaWarAcademy113();break;
                    case World.ChineseCastle: ChinaCastle113();break;
                    case World.SummerPalace: ChinaSummerPalace113();break;
                    case World.PorcelainTower: ChinaPorcelain113();break;
                    case World.ConfucianAcademy: ChinaConfucian113();break;
                    case World.TempleOfHeaven: ChinaTemple113();break;
                    case "sacred_field": IndiaSacredField117();break;
                    case "caravanserai": IndiaCaravanserai117();break;
                    case "agra_fort": IndiaAgra117();break;
                    case "karni_mata": IndiaKarni117();break;
                    case "charminar_gate": IndiaCharminar117();break;
                    case "tower_of_victory": IndiaTower117();break;
                    case "taj_mahal": TajMahal118();break;
                    case "stable": if(french)FrenchStable();else Stable();break;
                    case World.SpanishRecruitmentMission: SpanishRecruitmentMission279();break;
                    case "foundry": if(french)FrenchFoundry();else Foundry();break;
                    case "market": if(DutchSettlementBuilding)DutchMarket();else if(BritishSettlementBuilding)BritishMarket();else if(french)FrenchMarket();else if(Russian)RussianMarket120();else Market();break;
                    case "blockhouse": RussianBlockhouse120();break;
                    case "hausa_livestock_market": HausaLivestockMarket121();break;
                    case "hausa_university": HausaUniversity121();break;
                    case "hausa_palace": HausaPalace121();break;
                    case World.HausaMosque: HausaMosque121();break;
                    case World.HausaArsenal: Workshop();break;
                    case "mountain_monastery": MountainMonastery122();break;
                    case "ethiopian_palace": EthiopianPalace122();break;
                    case "lakota_teepee": LakotaTipi126(new Vector3(0,.025f,0),Mathf.Min(w,d)*.86f,2.03f,0);break;
                    case "lakota_war_hut": LakotaWarHut126();break;
                    case "lakota_corral": LakotaCorral126();break;
                    case "lakota_tribal_marketplace": LakotaTribalMarketplace127();break;
                    case "lakota_community_plaza": LakotaCommunityPlaza127();break;
                    case "tower": Tower();if(World.UsesInfluence(civ))AfricanWatchTowerDetails();break;case "fort": Fort102();break;case "farm": Farm();break;case "bank": DutchBank();break;
                    case "estate": Estate();break;case "trade_post": TradePost();break;
                    case "waystation": Waystation();break;case "workshop": Workshop();break;case "mosque": OttomanMosque();break;case "church": Church076();break;case "factory": Factory();break;
                    case World.BritishTavern: Tavern(false);break;
                    case World.Saloon: Tavern(true);break;
                    case World.AsianMonastery: RecruitmentMonastery();break;
                    case World.NativeEmbassy: EmbassyHall();break;
                    case "malta_relief_hall": MalteseReliefHall();break;
                    case World.ItalianLoggia: ItalianMerchantLoggia();break;
                    case World.AztecChinampa: AztecRaisedBeds();break;
                    case World.AztecCausewayLodge: AztecMasonryCourt(2.03f,true);break;
                    case World.AztecSiegeHouse: AztecMasonryCourt(2.34f,true);break;
                    case World.HaudLonghouse:
                    case World.HaudRelay:
                    case World.HaudLodge:
                    case World.HaudYard: HaudBarkHall();break;
                    case World.AmericanArmory: FederalArmory();break;
                    case World.CaliforniaCapitol: CaliforniaStateCapitol();break;
                    case World.DanishCustomsHouse: DanishCustomsHall();break;
                    case World.DanishRoundChurch: DanishFortifiedRoundChurch();break;
                    case World.MexicanHacienda: MexicanHacienda();break;
                    case World.Sheepfold: Sheepfold();break;
                    case World.PolishFolwark: PolishManor();break;
                    case World.PolishSejm: PolishAssemblyHall();break;
                    case World.PolishCharterBastion: PolishCharterBastion();break;
                    case World.IncaPlaza: IncaAssemblyCourt();break;
                    case World.IncaReserveHall: IncaReserveHall();break;
                    case World.IncaRidgeCitadel: IncaRidgeCitadel();break;
                    case World.IncaHouse:
                    case World.IncaTambo:
                    case World.IncaLodge:
                    case World.IncaYard: IncaTerraceCourt();break;
                    default: House();break;
                }
                RefineArchitecture085();
                DressDistrict();
                var model=root.gameObject.AddComponent<ArchitectureModel>();model.Civilization=civ;model.Age=age;
                ground.Create(root,"Foundation and ground dressing");model.Walls=wall.Create(root,"Masonry and structural joinery");
                model.Roofs=roof.Create(root,"Crafted roof silhouette");model.Details=detail.Create(root,"Doors windows ironwork and livelihood");
                foreach(var feature in groundFeatures)feature.SetParent(root.Find("Foundation and ground dressing"),false);
                foreach(var feature in wallFeatures)feature.SetParent(model.Walls,false);
                foreach(var feature in roofFeatures)feature.SetParent(model.Roofs,false);
                foreach(var feature in detailFeatures)feature.SetParent(model.Details,false);
                bool first=true;Bounds bounds=default;
                foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    foreach(var p in f.sharedMesh.vertices){var point=root.InverseTransformPoint(f.transform.TransformPoint(p));if(first){bounds=new Bounds(point,Vector3.zero);first=false;}else bounds.Encapsulate(point);}
                }
                model.LocalBounds=bounds;
                if(PhasedConstruction)CreateConstructionStages(model);
                else model.Scaffold=Scaffolding();
                model.SetConstruction(entity.construction);
            }
            void Town()
            {
                if(BritishSettlementBuilding){BritishTown();return;}
                if(DutchSettlementBuilding){DutchTown();return;}
                if(ottoman){OttomanTown();return;}
                if(wayfarer){Courtyard(false);return;}
                if(highland){HighlandTown();return;}
                if(portuguese){PortugueseTown098();return;}
                if(spanish){SpanishTown103();return;}
                if(german){GermanTown104();return;}
                if(swedish){SwedishTown106();return;}
                if(Japanese){JapaneseTown107();return;}
                if(Chinese){ChinaTown113();return;}
                if(Indian){IndiaTown117();return;}
                if(Russian){RussianTown120();return;}
                if(Hausa){HausaTown121();return;}
                if(Ethiopian){EthiopianTown122();return;}
                if(Lakota){LakotaTown126();return;}
                if(RegionalSeat){RegionalTown();return;}
                float mainHeight=2.62f+age*.06f;
                Hall(new Vector3(0,0,d*.12f),w*.68f,d*.69f,mainHeight,true);
                foreach(int s in new[]{-1,1})Hall(new Vector3(s*w*.78f,0,d*.22f),w*.16f,d*.52f,1.74f,false);
                CivicPortico085(new Vector3(0,.22f,-d*.75f),w*.51f,.43f,1.53f);
                if(age>=2)
                {
                    float mainRise=Mathf.Clamp(w*.68f*(dutch?.95f:french?.94f:.78f),.24f,1.55f);
                    var c=new Vector3(0,.23f+mainHeight+.045f+mainRise+.30f,d*.19f);float radius=.32f;
                    wall.Box(c,new Vector3(radius*2,.82f,radius*2),facade);
                    foreach(int s in new[]{-1,1})Window(c+new Vector3(0,.04f,s*(radius+.017f)),.34f,.36f,s==1?180:0,false);
                    var clock=new ArchitecturalGeometry();clock.Cylinder(c+new Vector3(0,.02f,-radius-.047f),.15f,.02f,trim,24,Quaternion.Euler(90,0,0));
                    clock.Beam(c+new Vector3(0,.02f,-radius-.065f),c+new Vector3(0,.135f,-radius-.065f),.018f,.018f,iron);
                    clock.Beam(c+new Vector3(0,.02f,-radius-.065f),c+new Vector3(.09f,-.035f,-radius-.065f),.016f,.016f,iron);Feature(clock,"Town clock dial",3);
                    Roof(c+Vector3.up*.44f,radius+.10f,radius+.10f,.57f,1);
                    Finial(c+Vector3.up*1.09f);
                }
                Flag(new Vector3(w*.75f,3.0f,-d*.30f));
            }
            void MalteseStoneCourt(bool town)
            {
                float halfWidth=w*.83f,halfDepth=d*.78f,height=town?2.34f:1.53f;
                Hall(Vector3.zero,halfWidth,halfDepth,height,town,false);
                if(town)
                {
                    var gallery=new ArchitecturalGeometry();
                    for(int bay=-1;bay<=1;bay++)
                        gallery.Arch(new Vector3(bay*halfWidth*.62f,.23f,-halfDepth-.26f),
                            halfWidth*.45f,.86f,.38f,.12f,.21f,trim);
                    gallery.Box(new Vector3(0,1.68f,-halfDepth-.24f),
                        new Vector3(halfWidth*1.88f,.16f,.75f),trim);
                    Feature(gallery,"Civic arcade",1);
                    Flag(new Vector3(halfWidth*.66f,2.86f,halfDepth*.55f));
                }
            }
            void ItalianMerchantLoggia()
            {
                float halfWidth=w*.87f,halfDepth=d*.75f;
                var offices=new Vector3(0,0,halfDepth*.44f);
                Hall(offices,halfWidth,halfDepth*.53f,2.16f);
                float front=-halfDepth;
                float colonnadeWidth=halfWidth*1.95f;
                var arcade=new ArchitecturalGeometry();
                for(int bay=-1;bay<=1;bay++)
                    arcade.Arch(new Vector3(bay*halfWidth*.65f,.23f,front),
                        halfWidth*.51f,1.02f,.32f,.12f,.22f,trim);
                arcade.Box(new Vector3(0,1.82f,front+.42f),new Vector3(colonnadeWidth,.20f,.98f),facade);
                for(int side=-1;side<=1;side+=2)
                    arcade.Box(new Vector3(side*halfWidth*.92f,.93f,front+.50f),new Vector3(.15f,1.40f,1.05f),stone);
                Feature(arcade,"Merchant loggia arcades",1);
                RoofFrustum(new Vector3(0,1.91f,front+.42f),halfWidth*1.06f,.62f,halfWidth*.99f,.23f,.26f,roofMat);
                ground.Box(new Vector3(0,.24f,front+.40f),new Vector3(colonnadeWidth,.10f,1.03f),trim);
                detail.Box(new Vector3(-halfWidth*.57f,.60f,front+.59f),new Vector3(.62f,.11f,.42f),wood);
                for(int i=0;i<3;i++)
                    detail.Cylinder(new Vector3(halfWidth*.58f,.48f,front+.25f+i*.20f),.145f,.48f,wood,10);
                Flag(new Vector3(halfWidth*.73f,2.70f,halfDepth*.55f));
            }
            void AztecMasonryCourt(float height,bool civic)
            {
                float width=w*.80f,depth=d*.62f;
                var hall=new Vector3(0,0,d*.16f);
                Hall(hall,width,depth,height,false,false);
                for(int step=0;step<3;step++)
                    ground.Box(new Vector3(0,.22f+step*.043f,-d*.77f+step*.13f),
                        new Vector3(width*(1.44f-step*.19f),.08f+step*.09f,.34f),stone);
                float front=hall.z-depth-.07f;
                var cornice=new ArchitecturalGeometry();
                cornice.Box(new Vector3(0,height+.10f,front),new Vector3(width*1.96f,.16f,.085f),stone);
                if(civic)
                {
                    for(int motif=-3;motif<=3;motif++)
                    {
                        float x=motif*width*.24f;
                        cornice.Box(new Vector3(x,height+.10f,front-.056f),new Vector3(.18f,.085f,.05f),team);
                    }
                    Flag(new Vector3(width*.66f,height+.48f,d*.41f));
                }
                Feature(cornice,"Painted masonry frieze",2);
            }

            void AztecRaisedBeds()
            {
                var channel=ArchitecturalMaterials.Get(S.Stone,irrigated?new Color(.25f,.41f,.38f):new Color(.34f,.27f,.19f));
                ground.Box(new Vector3(0,.239f,0),new Vector3(w*1.9f,.045f,d*1.85f),channel);
                var bedWalls=new ArchitecturalGeometry();
                for(int row=-1;row<=1;row++)
                {
                    float z=row*d*.58f;
                    bedWalls.Box(new Vector3(0,.36f,z),new Vector3(w*1.82f,.23f,d*.43f),earth);
                    foreach(int side in new[]{-1,1})
                        bedWalls.Beam(new Vector3(-w*.90f,.45f,z+side*d*.21f),new Vector3(w*.90f,.45f,z+side*d*.21f),.07f,.10f,wood);
                    for(int stalk=-6;stalk<=6;stalk++)
                    {
                        float x=stalk*w*.14f,height=.51f+.046f*((stalk*stalk+row*row)%4);
                        var start=new Vector3(x,.49f,z);
                        detail.Beam(start,start+new Vector3(.04f,height,0),.033f,.028f,leaf);
                        for(int side=-1;side<=1;side+=2)
                            detail.Beam(start+Vector3.up*(height*.44f),
                                start+new Vector3(side*.12f,height*.68f,side*.06f),.065f,.023f,leaf);
                    }
                }
                Feature(bedWalls,irrigated?"Irrigated raised beds":"Dry raised beds",1);
                for(int stake=-5;stake<=5;stake++)
                    detail.Beam(new Vector3(stake*w*.16f,.25f,-d*.91f),
                        new Vector3(stake*w*.16f,.56f,-d*.91f-.036f),.048f,.048f,wood);
            }

            void MalteseReliefHall()
            {
                float halfWidth=w*.89f,halfDepth=d*.79f;
                const float sill=.23f,wallHeight=2.00f;
                var ward=new Vector3(0,0,.32f);
                Hall(ward,halfWidth,halfDepth-.35f,wallHeight,false,false);

                float front=-halfDepth-.12f;
                var arcade=new ArchitecturalGeometry();
                for(int bay=-1;bay<=1;bay++)
                    arcade.Arch(new Vector3(bay*halfWidth*.63f,sill,front),halfWidth*.46f,1.02f,.32f,.13f,.23f,trim);
                arcade.Box(new Vector3(0,1.78f,front+.27f),new Vector3(halfWidth*2.04f,.20f,.86f),stone);
                Feature(arcade,"Relief hall three-bay limestone arcade",1);
                ground.Box(new Vector3(0,.25f,front+.12f),new Vector3(halfWidth*2,.10f,.85f),trim);
                for(int side=-1;side<=1;side+=2)
                {
                    detail.Box(new Vector3(side*halfWidth*.68f,.54f,front+.43f),new Vector3(.56f,.17f,.31f),wood);
                    detail.Box(new Vector3(side*halfWidth*.68f,.37f,front+.43f),new Vector3(.41f,.23f,.25f),wood);
                }
                Flag(new Vector3(halfWidth*.70f,2.62f,halfDepth*.56f));
            }
            void MalteseTerrace(Vector3 center,float halfWidth,float halfDepth)
            {
                roof.Box(center+Vector3.up*.07f,new Vector3(halfWidth*2.09f,.16f,halfDepth*2.10f),trim);
                foreach(int side in new[]{-1,1})
                {
                    roof.Box(center+new Vector3(side*halfWidth,.22f,0),new Vector3(.14f,.18f,halfDepth*2),stone);
                    roof.Box(center+new Vector3(0,.22f,side*halfDepth),new Vector3(halfWidth*2,.18f,.14f),stone);
                }
                for(int merlon=-2;merlon<=2;merlon++)
                    roof.Box(center+new Vector3(merlon*halfWidth*.40f,.39f,-halfDepth),
                        new Vector3(halfWidth*.23f,.28f,.22f),trim);
            }
            void PortugueseTown098()
            {
                float hallHeight=2.50f+age*.075f;
                Hall(new Vector3(0,0,d*.17f),w*.72f,d*.58f,hallHeight,true);
                Arcade(new Vector3(0,.22f,-d*.62f),w*1.43f,.80f,1.26f,3);
                var cobalt=ArchitecturalMaterials.Get(S.Tile,new Color(.19f,.38f,.56f));
                float galleryWidth=w*1.37f;
                detail.Box(new Vector3(0,1.535f,-d*.62f-.455f),new Vector3(galleryWidth,.11f,.045f),cobalt);
                for(int i=-5;i<=5;i++)
                    detail.Box(new Vector3(i*galleryWidth/12,1.535f,-d*.62f-.483f),new Vector3(.053f,.061f,.014f),trim);
                float span=w*.72f+.065f;
                float ridge=.275f+hallHeight+Mathf.Clamp(w*.72f*.78f,.24f,1.55f);
                var bellGable=new Vector3(0,ridge-.52f,-d*.41f-.09f);
                roof.Box(bellGable+new Vector3(0,.11f,0),new Vector3(.98f,.22f,.38f),trim);
                roof.Arch(bellGable+Vector3.up*.17f,.70f,.46f,.25f,.12f,.26f,facade,12);
                var bell=bellGable+new Vector3(0,.52f,-.135f);
                detail.Lathe(bell,new[]{new Vector2(.13f,0),new Vector2(.126f,.042f),new Vector2(.080f,.085f),new Vector2(.063f,.20f),new Vector2(.018f,.26f)},brass,12);
                Pediment(bellGable+new Vector3(0,.89f,-.035f),.49f,.28f,.29f);
                Finial(bellGable+new Vector3(0,1.17f,0));
                ReadableEaves085(new Vector3(0,hallHeight+.275f,d*.17f),span,d*.58f+.065f);
                Flag(new Vector3(w*.76f,3.02f,-d*.31f));
            }

            void PortugueseTileSkirting098(Vector3 p,float halfWidth,float halfDepth,float doorWidth)
            {
                var cobalt=ArchitecturalMaterials.Get(S.Tile,new Color(.19f,.38f,.56f));
                var ceramic=ArchitecturalMaterials.Get(S.Tile,new Color(.87f,.89f,.82f));
                float available=halfWidth-doorWidth*.5f-.16f;
                int count=Mathf.FloorToInt(available/.19f);
                if(count<1)return;
                float tile=available/count;
                foreach(int side in new[]{-1,1})
                {
                    float front=-halfDepth-.054f;
                    detail.Box(p+new Vector3(side*(doorWidth*.5f+.09f+available*.5f),.73f,front),new Vector3(available,.09f,.048f),cobalt);
                    for(int i=0;i<count;i++)
                    for(int row=0;row<2;row++)
                    {
                        float x=side*(doorWidth*.5f+.09f+(i+.5f)*tile);
                        detail.Box(p+new Vector3(x,.51f+row*.125f,front),new Vector3(tile-.012f,.112f,.047f),(i+row)%2==0?cobalt:ceramic);
                    }
                }
            }
            void House()
            {
                if(RegionalHome())return;
                if(BritishSettlementBuilding){BritishManor();return;}
                if(DutchSettlementBuilding){DutchHouse();return;}
                if(ottoman){OttomanHouse();return;}
                if(Indian){IndiaHouse117();return;}
                if(Russian){RussianHouse120();return;}
                if(Hausa){HausaHouse121();return;}
                if(Ethiopian){EthiopianHouse122();return;}
                if(highland){HighlandHouse();return;}
                float h=1.83f+(age>=3?.25f:0);
                Hall(new Vector3(0,0,d*.06f),w*.84f,d*.77f,h,age>=3);
                if(PhasedFrenchConstruction)
                    ReadableEaves085(new Vector3(0,h+.275f,d*.06f),w*.84f+.065f,d*.77f+.065f);
                Steps(new Vector3(0,.22f,-d*.81f),.71f,.34f);
                if(!ottoman&&!wayfarer)Chimney(new Vector3(-w*.55f,h+.46f,d*.34f),.27f,.78f);
                Barrel(new Vector3(w*.70f,.22f,-d*.80f),.15f,.41f);FlowerBox(new Vector3(-w*.65f,.35f,-d*.84f));
                Flag(new Vector3(w*.62f,h+.66f,d*.12f));
            }
            void HighlandTown()
            {
                // An asymmetric stone guildhall and freestanding corner belfry,
                // with a working timber platform instead of the British portico.
                Hall(new Vector3(w*.24f,0,d*.25f),w*.59f,d*.62f,1.88f+age*.035f,true);
                float towerHalf=w*.24f,towerDepth=d*.30f,towerHeight=2.75f+age*.13f;
                var tower=new Vector3(-w*.60f,.23f,-d*.20f);
                wall.Box(tower+Vector3.up*(towerHeight*.5f),new Vector3(towerHalf*2,towerHeight,towerDepth*2),stone);
                for(int course=0;course<4;course++)Cornice(tower+Vector3.up*(.12f+course*towerHeight*.29f),towerHalf+.015f,towerDepth+.015f,.09f,trim);
                Door(tower+new Vector3(0,0,-towerDepth-.015f),.49f,1.24f,0,false);
                for(int level=0;level<2;level++)Window(tower+new Vector3(0,1.60f+level*.68f,-towerDepth-.015f),.18f,.41f,0,false);
                float upper=tower.y+towerHeight;
                wall.Box(new Vector3(tower.x,upper+.06f,tower.z),new Vector3(towerHalf*2.20f,.16f,towerDepth*2.12f),wood);
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                    wall.Beam(new Vector3(tower.x+x*towerHalf*.79f,upper+.10f,tower.z+z*towerDepth*.79f),new Vector3(tower.x+x*towerHalf*.79f,upper+.77f,tower.z+z*towerDepth*.79f),.08f,.08f,wood);
                detail.Lathe(new Vector3(tower.x,upper+.20f,tower.z),new[]{new Vector2(.19f,0),new Vector2(.20f,.045f),new Vector2(.13f,.16f),new Vector2(.045f,.29f),new Vector2(0,.31f)},brass,20);
                detail.Beam(new Vector3(tower.x,upper+.48f,tower.z),new Vector3(tower.x,upper+.77f,tower.z),.032f,.032f,iron);
                Roof(new Vector3(tower.x,upper+.79f,tower.z),towerHalf+.10f,towerDepth+.08f,.57f,1);
                if(age>=4)Finial(new Vector3(tower.x,upper+1.43f,tower.z));
                ground.Box(new Vector3(w*.34f,.30f,-d*.69f),new Vector3(w*.87f,.15f,.70f),wood);
                Steps(new Vector3(w*.34f,.27f,-d*.86f),.82f,.25f);
                foreach(int side in new[]{-1,1})
                {
                    float x=w*.34f+side*w*.40f;
                    wall.Beam(new Vector3(x,.31f,-d*.67f),new Vector3(x,1.65f,-d*.67f),.085f,.085f,wood);
                    wall.Beam(new Vector3(x,.66f,-d*.66f),new Vector3(x,1.66f,-d*.35f),.055f,.065f,wood);
                }
                wall.Beam(new Vector3(-w*.06f,1.69f,-d*.67f),new Vector3(w*.74f,1.69f,-d*.67f),.11f,.13f,wood);
                Crate(new Vector3(w*.65f,.38f,-d*.68f),.38f,.31f,.30f);
                Barrel(new Vector3(-w*.08f,.38f,-d*.70f),.14f,.35f);
                Flag(new Vector3(tower.x,upper+.91f,tower.z));
            }
            void HighlandHouse()
            {
                float h=1.59f+age*.055f;
                Hall(new Vector3(-w*.18f,0,d*.10f),w*.66f,d*.76f,h,age>=3);
                Hall(new Vector3(w*.63f,0,d*.28f),w*.22f,d*.46f,1.07f+age*.025f,false);
                Chimney(new Vector3(-w*.49f,h+.37f,d*.27f),.36f,.86f);
                Steps(new Vector3(-w*.18f,.23f,-d*.78f),.67f,.31f);
                Barrel(new Vector3(w*.62f,.23f,-d*.62f),.16f,.38f);
                for(int i=0;i<4;i++)detail.Box(new Vector3(w*.59f,.27f+i*.085f,-d*.30f),new Vector3(.38f,.065f,.20f),wood);
                Flag(new Vector3(-w*.02f,h+.61f,d*.10f));
            }
            void Barracks()
            {
                Hall(new Vector3(0,0,d*.35f),w*.88f,d*.56f,1.99f,age>=3);
                ground.Box(new Vector3(0,.24f,-d*.56f),new Vector3(w*1.80f,.035f,d*.66f),earth);
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*w*.68f;
                    foreach(float z in new[]{-d*.54f,-d*.84f})detail.Box(new Vector3(x,.65f,z),new Vector3(.055f,.81f,.055f),wood);
                    detail.Box(new Vector3(x,1.02f,-d*.69f),new Vector3(.59f,.075f,.14f),wood);
                    for(int i=-2;i<=2;i++){float px=x+i*.095f;detail.Beam(new Vector3(px,.25f,-d*.80f),new Vector3(px,1.24f,-d*.60f),.026f,.028f,wood);detail.Beam(new Vector3(px,1.24f,-d*.60f),new Vector3(px,1.40f,-d*.57f),.032f,.04f,iron);}
                }
                detail.Beam(new Vector3(0,.25f,-d*.75f),new Vector3(0,1.15f,-d*.75f),.065f,.065f,wood);
                detail.Cylinder(new Vector3(0,1.06f,-d*.79f),.23f,.055f,canvas,20,Quaternion.Euler(90,0,0));
                detail.Cylinder(new Vector3(0,1.06f,-d*.827f),.12f,.015f,team,20,Quaternion.Euler(90,0,0));
                Flag(new Vector3(w*.77f,2.65f,d*.45f));
            }
            void Stable()
            {
                // Open bays are actual empty geometry, not dark paint on a cube.
                float h=1.95f,z=d*.23f;
                wall.Box(new Vector3(0,1.09f,z+d*.61f),new Vector3(w*1.8f,1.72f,.14f),facade);
                foreach(int s in new[]{-1,1})wall.Box(new Vector3(s*w*.88f,1.09f,z),new Vector3(.15f,1.72f,d*1.27f),facade);
                for(int i=-1;i<=1;i++)
                {
                    float x=i*w*.64f;Column(new Vector3(x,.22f,-d*.45f),h-.22f,.075f,wood);
                    detail.Box(new Vector3(x,.85f,d*.36f),new Vector3(.065f,1.2f,d*.66f),wood);
                    Barrel(new Vector3(x+.15f,.23f,d*.48f),.18f,.32f,canvas);
                }
                wall.Box(new Vector3(0,1.92f,-d*.45f),new Vector3(w*1.86f,.18f,.18f),wood);
                Roof(new Vector3(0,2.06f,z),w*.92f,d*.68f,.75f);
                Fence(-d*.84f,w*.88f);Trough(new Vector3(-w*.59f,.22f,-d*.74f),.70f,.24f);Flag(new Vector3(w*.69f,2.44f,d*.34f));
            }
            void Foundry()
            {
                Hall(new Vector3(0,0,d*.17f),w*.85f,d*.73f,1.9f,false);
                foreach(int s in new[]{-1,1})Chimney(new Vector3(s*w*.60f,2.04f,d*.37f),.37f,1.42f);
                var front=new Vector3(0,.22f,-d*.72f);Door(front,.86f,1.30f,0,true);
                detail.Box(front+new Vector3(0,.22f,-.055f),new Vector3(.57f,.26f,.028f),ArchitecturalMaterials.Get(S.Metal,new Color(.88f,.30f,.06f)));
                // A forged anvil has a modeled heel, waist and tapered horn.
                var p=new Vector3(w*.60f,.22f,-d*.74f);detail.Box(p+Vector3.up*.17f,new Vector3(.40f,.34f,.33f),wood);
                detail.Box(p+Vector3.up*.45f,new Vector3(.39f,.11f,.22f),iron);detail.Box(p+Vector3.up*.34f,new Vector3(.16f,.17f,.18f),iron);
                detail.Lathe(p+new Vector3(-.21f,.45f,0),new[]{new Vector2(.08f,0),new Vector2(.02f,.23f)},iron,12,Quaternion.Euler(0,0,90));
                Wheel(new Vector3(-w*.62f,.52f,-d*.80f),.28f);Barrel(new Vector3(-w*.72f,.22f,-d*.19f),.16f,.42f);
            }
            void Market()
            {
                if(TradingStreet())return;
                if (Chinese || Japanese)
                {
                    var hall=new Vector3(0,.23f,d*.43f);
                    if(Chinese) ChinaHall113(hall,w*.70f,d*.34f,1.63f,ChinaWhite113,ChinaJade113,ChinaRed113);
                    else
                    {
                        JapaneseHall107(hall,w*.70f,d*.34f,1.71f,WhitePlaster107,wood);
                        JapaneseRoof107(hall+Vector3.up*1.74f,w*.89f,d*.48f,.95f,IndigoTile107,wood);
                    }
                    for(int side=-1;side<=1;side+=2)
                    {
                        var post=new Vector3(side*w*.81f,.23f,-d*.79f);
                        wall.Cylinder(post+Vector3.up*.72f,.056f,1.44f,Chinese?ChinaOxide113:wood,8);
                        if(Chinese)ChinaLantern113(post+new Vector3(-side*.25f,1.10f,-.12f));
                    }
                    var counter=new Vector3(0,1.65f,-d*.42f);
                    if(Chinese)ChinaEaves113(counter,w*.96f,d*.50f,.49f,ChinaSlate113,ChinaJade113);
                    else JapaneseRoof107(counter,w*.92f,d*.51f,.62f,IndigoTile107,wood);
                    // Split shop curtains hang in front of the counter.
                    for(int i=0;i<6;i++)
                    {
                        var panel=counter+new Vector3((i-2.5f)*w*.18f,-.19f,-d*.47f);
                        detail.Box(panel,new Vector3(w*.172f,.39f,.034f),Chinese?ChinaRed113:team);
                        detail.Box(panel+Vector3.back*.022f,new Vector3(.055f,.17f,.016f),canvas);
                    }
                }
                else
                {
                    Hall(new Vector3(0,0,d*.50f),w*.75f,d*.40f,1.72f,false);
                    Awning(new Vector3(0,1.62f,-d*.29f),w*.89f,d*.59f);
                }
                detail.Box(new Vector3(0,.75f,-d*.64f),new Vector3(w*1.72f,.14f,.44f),wood);
                for(int i=-2;i<=2;i++)
                {
                    var p=new Vector3(i*w*.33f,.88f,-d*.63f);Crate(p,.37f,.20f,.33f);
                    for(int n=0;n<5;n++)detail.Cylinder(p+new Vector3((n%3-1)*.095f,.12f,n/3*.09f-.05f),.055f,.085f,i%2==0?canvas:leaf,8);
                }
                Barrel(new Vector3(-w*.81f,.23f,d*.15f),.17f,.46f);
            }
            void Tower()
            {
                float radius=w*.61f,h=3.35f+age*.12f;
                wall.Box(new Vector3(0,.22f+h*.5f,0),new Vector3(radius*2,h,d*1.10f),highland||ottoman?stone:facade);
                for(int n=0;n<4;n++)Cornice(new Vector3(0,.34f+n*h*.27f,0),radius+.015f,d*.565f,.055f,stone);
                Door(new Vector3(0,.22f,-d*.56f),.60f,1.34f,0,ottoman);
                foreach(int side in new[]{-1,1})for(int row=0;row<2;row++)Window(new Vector3(side*(radius+.02f),1.74f+row*.9f,0),.18f,.43f,side*90,ottoman);
                Cornice(new Vector3(0,h+.30f,0),w*.84f,d*.80f,.22f,wood);
                for(int i=-2;i<=2;i++)foreach(int s in new[]{-1,1})
                {
                    detail.Box(new Vector3(i*w*.34f,h+.69f,s*d*.78f),new Vector3(.085f,.63f,.085f),wood);
                    detail.Box(new Vector3(s*w*.82f,h+.69f,i*d*.31f),new Vector3(.085f,.63f,.085f),wood);
                }
                Roof(new Vector3(0,h+1.02f,0),w*.88f,d*.84f,.76f,ottoman||wayfarer?1:0);
                Flag(new Vector3(w*.69f,h+1.23f,d*.41f));
            }
            void Fort102()
            {
                float side=w*.79f,back=d*.76f,front=-back;
                const float rampart=1.48f;
                var masonry=ottoman?facade:stone;
                ground.Box(new Vector3(0,.234f,0),new Vector3(w*1.56f,.025f,d*1.50f),earth);
                ground.Box(new Vector3(0,.25f,-d*.22f),new Vector3(.95f,.027f,d*.98f),trim);
                foreach(int x in new[]{-1,1})
                {
                    wall.Box(new Vector3(x*side,.23f+rampart*.5f,0),new Vector3(.41f,rampart,back*2),masonry);
                    detail.Box(new Vector3(x*side,.25f+rampart,0),new Vector3(.49f,.10f,back*2),trim);
                    for(int step=-2;step<=2;step++)
                        detail.Box(new Vector3(x*(side+.10f),rampart+.42f,step*back*.30f),new Vector3(.22f,.34f,.38f),masonry);

                    float gateWall=side-.61f,center=.61f+gateWall*.5f;
                    wall.Box(new Vector3(x*center,.23f+rampart*.5f,front),new Vector3(gateWall,rampart,.43f),masonry);
                    detail.Box(new Vector3(x*center,.25f+rampart,front),new Vector3(gateWall,.10f,.51f),trim);
                    for(int step=0;step<3;step++)
                        detail.Box(new Vector3(x*(.78f+step*gateWall*.27f),rampart+.42f,front-.10f),new Vector3(.28f,.34f,.22f),masonry);

                    foreach(int z in new[]{-1,1})
                    {
                        var bastion=new Vector3(x*w*.69f,.23f,z*d*.69f);
                        var profile=new[]{new Vector2(.84f,0),new Vector2(.69f,1.63f),new Vector2(.77f,1.77f),new Vector2(.77f,1.89f),new Vector2(0,1.89f)};
                        wall.Lathe(bastion,profile,masonry,8,Quaternion.Euler(0,22.5f,0));
                        var cap=new[]{new Vector2(.772f,1.78f),new Vector2(.772f,1.87f)};
                        detail.Lathe(bastion,cap,trim,8,Quaternion.Euler(0,22.5f,0));
                        for(int n=0;n<8;n++)
                        {
                            float angle=n*Mathf.PI/4;
                            var merlon=bastion+new Vector3(Mathf.Sin(angle)*.60f,2.02f,Mathf.Cos(angle)*.60f);
                            detail.Box(merlon,new Vector3(.28f,.27f,.24f),masonry,Quaternion.Euler(0,n*45,0));
                        }
                        if(z>0)Flag(bastion+Vector3.up*2.05f);
                    }
                }
                wall.Box(new Vector3(0,.23f+rampart*.5f,back),new Vector3(side*2,rampart,.41f),masonry);
                detail.Box(new Vector3(0,.25f+rampart,back),new Vector3(side*2,.10f,.49f),trim);
                for(int n=-2;n<=2;n++)
                    detail.Box(new Vector3(n*side*.30f,rampart+.42f,back+.10f),new Vector3(.38f,.34f,.22f),masonry);

                var gate=new Vector3(0,.25f,front-.24f);
                wall.Box(gate+new Vector3(0,1.35f,.23f),new Vector3(1.42f,.73f,.62f),masonry);
                detail.Arch(gate,1.10f,.92f,.34f,.17f,.12f,trim);
                detail.Box(gate+new Vector3(0,.56f,.09f),new Vector3(1.07f,1.12f,.13f),wood);
                foreach(int sign in new[]{-1,1})
                    detail.Beam(gate+new Vector3(0,.10f,.01f),gate+new Vector3(sign*.46f,.90f,.01f),.055f,.036f,iron);
                Flag(gate+new Vector3(0,1.78f,.24f));

                Hall(new Vector3(0,0,d*.33f),w*.39f,d*.27f,1.30f,false);
                Crate(new Vector3(-w*.36f,.25f,-d*.32f),.39f,.38f,.40f);
                Barrel(new Vector3(w*.39f,.25f,-d*.26f),.15f,.34f);
            }
            void Sheepfold()
            {
                ground.Box(new Vector3(0,.13f,0),new Vector3(w*1.9f,.06f,d*1.87f),earth);
                Hall(new Vector3(-w*.46f,0,d*.38f),w*.43f,d*.45f,1.18f,false);
                Fence(d*.91f,w*.89f);
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*w*.92f;
                    for(int i=0;i<5;i++)
                        detail.Box(new Vector3(x,.48f,(i-2)*d*.43f),new Vector3(.13f,.84f,.13f),wood);
                    for(int level=0;level<2;level++)
                        detail.Beam(new Vector3(x,.36f+level*.30f,-d*.86f),new Vector3(x,.36f+level*.30f,d*.86f),.1f,.075f,wood);
                }
                Trough(new Vector3(w*.46f,.20f,d*.13f),.75f,.26f);
                Crate(new Vector3(-w*.38f,.21f,-d*.36f),.42f,.31f,.36f);
            }
            void Farm()
            {
                ground.Box(new Vector3(0,.23f,0),new Vector3(w*1.91f,.035f,d*1.90f),earth);
                for(int row=-4;row<=4;row++)
                {
                    float z=row*d*.19f;ground.Box(new Vector3(0,.265f,z),new Vector3(w*1.84f,.035f,.08f),wood);
                    for(int x=-6;x<=6;x++)
                    {
                        float px=x*w*.14f,height=.34f+(x*x+row*row)%4*.035f;
                        detail.Beam(new Vector3(px,.28f,z),new Vector3(px+.026f,height+.28f,z),.014f,.018f,canvas);
                        detail.Lathe(new Vector3(px+.026f,height+.19f,z),new[]{new Vector2(.025f,0),new Vector2(.041f,.12f),new Vector2(0,.21f)},canvas,5);
                    }
                }
                Fence(d*.95f,w*.93f);detail.Beam(new Vector3(-w*.89f,.24f,-d*.72f),new Vector3(-w*.84f,.91f,-d*.68f),.05f,.05f,wood);
                Barrel(new Vector3(w*.80f,.25f,-d*.82f),.15f,.31f,canvas);
            }
            void Estate()
            {
                Hall(new Vector3(0,0,d*.42f),w*.82f,d*.47f,2.15f,true);
                for(int r=0;r<3;r++)for(int i=-4;i<=4;i++)
                {
                    var p=new Vector3(i*w*.19f,.23f,-d*.37f-r*.23f);detail.Beam(p,p+new Vector3(0,.43f,0),.022f,.025f,wood);
                    detail.Lathe(p+Vector3.up*.12f,new[]{new Vector2(.07f,0),new Vector2(.11f,.18f),new Vector2(.01f,.33f)},leaf,7);
                }
                Fence(-d*.93f,w*.88f);Barrel(new Vector3(w*.83f,.23f,d*.09f),.15f,.38f);
            }
            void TradePost()
            {
                Hall(new Vector3(0,0,d*.39f),w*.85f,d*.48f,1.98f,false);
                ground.Box(new Vector3(0,.33f,-d*.49f),new Vector3(w*1.82f,.19f,d*.75f),wood);
                Awning(new Vector3(0,1.85f,-d*.39f),w*.86f,d*.46f);
                for(int i=-1;i<=1;i++)Crate(new Vector3(i*w*.52f,.42f,-d*.65f),.52f,.48f,.48f);
                Barrel(new Vector3(w*.72f,.42f,-d*.07f),.19f,.55f);Flag(new Vector3(-w*.75f,2.65f,d*.40f));
            }
            void Waystation(){Courtyard(true);}
            void Courtyard(bool caravan)
            {
                Hall(new Vector3(0,0,d*.63f),w*.89f,d*.25f,1.93f,false,false);
                foreach(int s in new[]{-1,1})Hall(new Vector3(s*w*.73f,0,d*.02f),w*.17f,d*.40f,1.62f,false,false);
                var court=new ArchitecturalGeometry();court.Box(new Vector3(0,.25f,-d*.22f),new Vector3(w*1.07f,.04f,d*1.35f),earth);Feature(court,"Open caravan courtyard",0);
                Arcade(new Vector3(0,.24f,-d*.68f),w*1.64f,.40f,1.20f,3);
                Awning(new Vector3(-w*.52f,1.59f,d*.0f),w*.29f,d*.47f);
                for(int i=0;i<3;i++){Crate(new Vector3(w*.53f,.24f,-d*.23f+i*.42f),.39f,.30f,.33f);Barrel(new Vector3(-w*.52f,.24f,d*.40f-i*.38f),.14f,.42f);}
                Flag(new Vector3(w*.71f,2.35f,d*.52f));
            }
            void Factory()
            {
                Hall(new Vector3(-w*.20f,0,d*.09f),w*.67f,d*.82f,2.45f,false,false);
                Hall(new Vector3(w*.63f,0,-d*.23f),w*.22f,d*.48f,1.62f,false);
                for(int i=0;i<3;i++)
                {
                    var p=new Vector3(-w*.20f,2.82f,-d*.57f+i*d*.55f);
                    roof.Box(p,new Vector3(w*1.43f,.10f,d*.43f),roofMat,Quaternion.Euler(-15,0,0));
                    detail.Box(p+new Vector3(0,-.15f,-d*.22f),new Vector3(w*1.30f,.30f,.065f),glass);
                }
                Chimney(new Vector3(w*.67f,.23f,d*.58f),.50f,4.65f);
                Chimney(new Vector3(w*.22f,2.59f,d*.65f),.27f,1.35f);
                var machinery=new ArchitecturalGeometry();var center=new Vector3(w*.67f,.77f,-d*.83f);
                machinery.Lathe(center,new[]{new Vector2(.42f,-.06f),new Vector2(.42f,.06f)},iron,20,Quaternion.Euler(90,0,0));
                for(int i=0;i<8;i++)
                {float angle=i*Mathf.PI/4;machinery.Beam(center,center+new Vector3(Mathf.Cos(angle)*.40f,Mathf.Sin(angle)*.40f,0),.045f,.055f,brass);}
                Feature(machinery,"Factory external flywheel and drive",3);
                for(int i=0;i<3;i++)Crate(new Vector3(-w*.52f+i*.46f,.25f,-d*.90f),.39f,.40f,.29f);
                Flag(new Vector3(-w*.71f,3.20f,d*.62f));
            }
            void Workshop()
            {
                Hall(new Vector3(-w*.24f,0,d*.24f),w*.64f,d*.65f,2.06f,false);
                Chimney(new Vector3(-w*.53f,2.05f,d*.51f),.37f,1.10f);
                var crane=new ArchitecturalGeometry();var p=new Vector3(w*.66f,.24f,-d*.12f);
                crane.Beam(p,p+Vector3.up*2.30f,.18f,.18f,wood);crane.Beam(p+Vector3.up*2.26f,p+new Vector3(-.74f,2.26f,0),.14f,.16f,wood);
                crane.Beam(p+Vector3.up*1.48f,p+new Vector3(-.68f,2.25f,0),.11f,.12f,wood);
                crane.Cylinder(p+new Vector3(-.67f,2.28f,0),.12f,.055f,iron,16,Quaternion.Euler(90,0,0));
                crane.Beam(p+new Vector3(-.68f,2.23f,0),p+new Vector3(-.68f,.86f,0),.022f,.022f,canvas);
                crane.Lathe(p+new Vector3(-.68f,.74f,0),new[]{new Vector2(.09f,0),new Vector2(.09f,.10f)},iron,12);Feature(crane,"Workshop loading crane",1);
                for(int n=0;n<4;n++)detail.Box(new Vector3(w*.56f,.28f+n*.13f,-d*.63f),new Vector3(.78f,.105f,.30f),wood);
                Wheel(new Vector3(-w*.58f,.60f,-d*.62f),.32f);Flag(new Vector3(-w*.74f,2.66f,d*.48f));
            }
            void AfricanWatchTowerDetails()
            {
                float front=-d*.59f;
                detail.Box(new Vector3(0,.13f,front),new Vector3(w*1.04f,.18f,d*.45f),wood);
                detail.Box(new Vector3(0,1.82f,front),new Vector3(w*1.08f,.086f,d*.49f),canvas);
                foreach(int side in new[]{-1,1})
                {
                    float x=side*w*.45f;
                    detail.Beam(new Vector3(x,.18f,front-d*.20f),new Vector3(x,1.82f,front-d*.20f),.09f,.09f,wood);
                    detail.Box(new Vector3(x,.14f,front+d*.18f),new Vector3(.25f,.28f,.29f),earth);
                }
            }
            void RecruitmentMonastery()
            {
                if(Chinese)
                {
                    ChinaHall113(new Vector3(0,0,d*.1f),w*.91f,d*.81f,2.02f,facade,roofMat,trim,.78f);
                    ChinaHall113(new Vector3(0,1.8f,d*.23f),w*.56f,d*.47f,1.18f,facade,roofMat,trim,.55f);
                }
                else
                {
                    Hall(new Vector3(0,0,d*.16f),w*.87f,d*.76f,2.25f,true);
                    if(Japanese)Hall(new Vector3(0,1.94f,d*.23f),w*.54f,d*.47f,1.04f,true);
                    else
                    {
                        for(int level=0;level<4;level++)
                            detail.Box(new Vector3(0,2.7f+level*.22f,d*.2f),
                                new Vector3(w*(1.15f-level*.20f),.19f,d*(.85f-level*.13f)),trim);
                        detail.Cylinder(new Vector3(0,3.51f,d*.2f),.10f,.39f,brass,12);
                    }
                }
                float approach=-d*.82f;
                detail.Box(new Vector3(0,.12f,approach),new Vector3(w*.92f,.18f,d*.49f),stone);
                for(int side=-1;side<=1;side+=2)
                {
                    detail.Cylinder(new Vector3(side*w*.50f,.56f,approach),.10f,.63f,stone,10);
                    detail.Box(new Vector3(side*w*.50f,.88f,approach),new Vector3(.34f,.18f,.34f),trim);
                }
            }
            void EmbassyHall()
            {
                Hall(new Vector3(0,0,d*.18f),w*.89f,d*.69f,1.91f,true);
                float porch=-d*.65f;
                detail.Box(new Vector3(0,.10f,porch),new Vector3(w*1.30f,.16f,d*.52f),wood);
                detail.Box(new Vector3(0,1.98f,porch),new Vector3(w*1.32f,.11f,d*.54f),canvas);
                foreach(int side in new[]{-1,1})
                {
                    float x=side*w*.59f;
                    detail.Beam(new Vector3(x,.18f,porch-d*.24f),new Vector3(x,1.95f,porch-d*.24f),.12f,.12f,wood);
                    detail.Box(new Vector3(side*w*.42f,.33f,porch),new Vector3(w*.30f,.12f,.30f),wood);
                }
                Flag(new Vector3(w*.77f,2.36f,porch));
            }
            void Tavern(bool saloon)
            {
                float front=-d*.54f;
                if(saloon)
                {
                    float porch=-d*.68f;
                    detail.Box(new Vector3(0,.12f,porch),new Vector3(w*1.22f,.19f,d*.52f),wood);
                    detail.Box(new Vector3(0,1.99f,porch),new Vector3(w*1.24f,.14f,d*.53f),roofMat);
                    for(int side=-1;side<=1;side+=2)
                    {
                        detail.Box(new Vector3(side*w*.52f,1.08f,porch-d*.22f),new Vector3(.11f,1.86f,.11f),wood);
                        detail.Box(new Vector3(side*w*.41f,.51f,porch-d*.24f),new Vector3(w*.23f,.11f,.10f),wood);
                    }
                }
                Hall(new Vector3(0,0,d*.19f),w*.83f,d*.73f,2.20f,true);
                Cornice(new Vector3(0,1.53f,d*.19f),w*.85f,d*.75f,.10f,wood);
                Chimney(new Vector3(-w*.51f,2.19f,d*.42f),.32f,1.03f);
                for(int i=-1;i<=1;i+=2)
                {
                    float x=i*w*.73f;
                    detail.Beam(new Vector3(x,1.55f,front-.028f),new Vector3(x*.63f,2.19f,front-.028f),.09f,.065f,wood);
                    detail.Box(new Vector3(x*.49f,.29f,front-.39f),new Vector3(.53f,.12f,.27f),wood);
                }
                var sign=new ArchitecturalGeometry();
                var hanger=new Vector3(w*.82f,2.11f,front-.05f);
                sign.Beam(hanger,hanger+new Vector3(.46f,0,0),.060f,.065f,iron);
                var board=hanger+new Vector3(.35f,-.36f,0);
                sign.Beam(hanger+new Vector3(.35f,0,0),board,.032f,.03f,iron);
                sign.Box(board,new Vector3(.45f,.33f,.07f),wood);
                sign.Box(board+new Vector3(0,0,-.049f),new Vector3(.35f,.24f,.03f),team);
                sign.Box(board+new Vector3(-.027f,0,-.072f),new Vector3(.11f,.14f,.022f),brass);
                sign.Box(board+new Vector3(.052f,.012f,-.07f),new Vector3(.055f,.07f,.022f),brass);
                Feature(sign,"Tavern hanging tankard sign",3);
            }
            void Church076()
            {
                if(spanish){SpanishChurch103();return;}
                // Original village church: a long nave, smaller rear apse and
                // a real entry bell tower rather than a renamed house facade.
                Hall(new Vector3(0,0,d*.18f),w*.65f,d*.69f,2.40f,true);
                Hall(new Vector3(0,0,d*.80f),w*.42f,d*.25f,1.82f,false);
                var tower=new Vector3(-w*.40f,.23f,-d*.60f);float hw=w*.25f,hd=d*.26f;
                wall.Box(tower+Vector3.up*1.65f,new Vector3(hw*2,3.30f,hd*2),facade);
                Cornice(tower+Vector3.up*2.55f,hw+.07f,hd+.07f,.13f,trim);
                Cornice(tower+Vector3.up*3.25f,hw+.09f,hd+.09f,.13f,trim);
                Door(tower+new Vector3(0,0,-hd-.015f),.62f,1.38f,0,true);
                foreach(int side in new[]{-1,1})
                {
                    Window(tower+new Vector3(0,2.57f,side*(hd+.015f)),.39f,.62f,side==1?180:0,true);
                    Window(tower+new Vector3(side*(hw+.015f),2.57f,0),.39f,.62f,side==1?-90:90,true);
                }
                var spire=new ArchitecturalGeometry();
                spire.Lathe(tower,new[]{new Vector2(Mathf.Max(hw,hd)*1.30f,3.32f),new Vector2(Mathf.Max(hw,hd)*.94f,3.55f),new Vector2(.035f,4.45f)},roofMat,8);
                Feature(spire,"Church octagonal bell spire",2);
                var cross=new ArchitecturalGeometry();
                cross.Box(tower+Vector3.up*4.66f,new Vector3(.055f,.47f,.055f),iron);
                cross.Box(tower+Vector3.up*4.73f,new Vector3(.29f,.055f,.055f),iron);
                Feature(cross,"Church spire cross",3);
                Flag(new Vector3(w*.56f,2.65f,-d*.45f));
            }
            Transform Feature(ArchitecturalGeometry geometry,string name,int phase)
            {
                var result=geometry.Create(root,name);
                (phase==0?groundFeatures:phase==1?wallFeatures:phase==2?roofFeatures:detailFeatures).Add(result);return result;
            }
            void Hall(Vector3 p,float halfWidth,float halfDepth,float height,bool grand=false,bool pitched=true)
            {
                float bottom=.23f,top=bottom+height;
                wall.Box(p+new Vector3(0,bottom+height*.5f,0),new Vector3(halfWidth*2,height,halfDepth*2),facade);
                Cornice(p+Vector3.up*(bottom+.12f),halfWidth+.025f,halfDepth+.025f,.18f,stone);
                Cornice(p+Vector3.up*top,halfWidth+.05f,halfDepth+.05f,.10f,trim);
                if(age>=2)Cornice(p+Vector3.up*(top-.23f),halfWidth+.023f,halfDepth+.023f,.065f,trim);
                if(age>=3)
                {
                    int count=Mathf.Max(3,Mathf.FloorToInt(height/.28f));
                    foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})for(int n=0;n<count;n++)
                        detail.Box(p+new Vector3(x*(halfWidth-.035f),bottom+.17f+n*(height-.2f)/count,z*(halfDepth-.035f)),new Vector3(n%2==0?.20f:.15f,.16f,n%2==0?.15f:.20f),trim);
                }
                bool tiny=halfWidth<.48f||halfDepth<.35f;
                if(!tiny)
                {
                    float doorHeight=Mathf.Min(1.35f,height*.72f),doorWidth=Mathf.Min(.61f,halfWidth*.63f);
                    if(french&&entity.def.id=="barracks")
                    {
                        doorWidth=Mathf.Min(1.04f,halfWidth*.83f);
                        doorHeight=height*.70f;
                    }
                    Door(p+new Vector3(0,bottom,-halfDepth-.012f),doorWidth,doorHeight,0,ottoman||wayfarer);
                    if(portuguese)PortugueseTileSkirting098(p,halfWidth,halfDepth,doorWidth);
                    if(spanish&&entity.def.id=="house")SpanishHouseGrille103(p,halfWidth,halfDepth,height);
                    if(german&&entity.def.id=="house")GermanTimber104(p,halfWidth,halfDepth,height);
                    float opening=Mathf.Min(.40f,halfWidth*.38f),windowHeight=Mathf.Min(.62f,height*.32f),windowY=bottom+height*.61f;
                    RefineHallOpenings085(halfWidth,height,ref opening,ref windowHeight);
                    foreach(int side in new[]{-1,1})foreach(int i in new[]{-1,1})
                        Window(p+new Vector3(i*halfWidth*.66f,windowY,side*(halfDepth+.013f)),opening,windowHeight,side==1?180:0,ottoman);
                    if(age>=2)foreach(int side in new[]{-1,1})
                        Window(p+new Vector3(side*(halfWidth+.012f),windowY,0),opening*.85f,windowHeight,side==1?-90:90,ottoman);
                    if(age>=4&&height>2)
                    {
                        foreach(int i in new[]{-1,1})Window(p+new Vector3(i*halfWidth*.65f,bottom+height*.86f,-halfDepth-.015f),opening*.73f,windowHeight*.49f,0,false);
                        detail.Box(p+new Vector3(0,bottom+height*.47f,-halfDepth-.036f),new Vector3(halfWidth*1.80f,.05f,.06f),trim);
                    }
                    if(age==5)
                    {
                        Pediment(p+new Vector3(0,bottom+doorHeight+.10f,-halfDepth-.09f),doorWidth*.72f,.27f,.08f);
                        foreach(int i in new[]{-1,1})detail.Cylinder(p+new Vector3(i*halfWidth*.84f,top+.08f,-halfDepth+.11f),.058f,.24f,brass,10);
                    }
                    if(highland||age==1)
                    {
                        foreach(int side in new[]{-1,1})wall.Box(p+new Vector3(side*(halfWidth-.04f),bottom+height*.5f,-halfDepth-.02f),new Vector3(.095f,height,.08f),wood);
                        if(highland)foreach(int side in new[]{-1,1})detail.Beam(p+new Vector3(side*halfWidth*.35f,bottom+.2f,-halfDepth-.056f),p+new Vector3(side*halfWidth*.82f,top-.15f,-halfDepth-.056f),.065f,.055f,wood);
                    }
                }
                float pitch=highland?.60f:ottoman?.45f:wayfarer?.12f:dutch?.95f:french?.94f:german?1.08f:.78f;
                if(french&&entity.def.id=="barracks")pitch=.55f;
                float rise=Mathf.Clamp(halfWidth*pitch,.24f,1.55f);
                if(PhasedConstruction)AddHallConstruction(p,halfWidth,halfDepth,height,pitched?rise:0);
                if(MaltaSettlementBuilding)
                {
                    MalteseTerrace(p+Vector3.up*top,halfWidth,halfDepth);
                    highest=Mathf.Max(highest,p.y+top+.53f);
                    return;
                }
                Roof(p+Vector3.up*(top+.045f),halfWidth+.065f,halfDepth+.065f,rise,!pitched?2:0);
                if(grand&&age>=3&&!wayfarer&&!ottoman&&!tiny)
                {
                    float dormerWidth=Mathf.Min(.27f,halfWidth*.23f),dormerY=top+rise*.55f;
                    foreach(int side in new[]{-1,1})
                    {
                        var point=p+new Vector3(side*halfWidth*.47f,dormerY,-halfDepth*.46f);
                        roof.Box(point+Vector3.up*.17f,new Vector3(dormerWidth*2,.36f,.39f),facade);
                        GableRoof(point+Vector3.up*.37f,dormerWidth+.045f,.25f,.24f,roofMat);
                        Window(point+new Vector3(0,.17f,-.21f),dormerWidth*1.18f,.23f,0,false);
                    }
                }
                if(age>=2&&!tiny&&!ottoman&&!wayfarer&&!AztecSettlementBuilding&&!MexicanHaciendaBuilding&&!DanishCoastalBuilding&&entity.def.id!="foundry"&&entity.def.id!="workshop")
                    Chimney(p+new Vector3(halfWidth*.56f,top+rise*.42f,halfDepth*.45f),.20f,age>=4?.88f:.58f);
                if(age>=4&&wayfarer)
                {
                    var beamY=top+.23f;
                    for(int i=-2;i<=2;i++)detail.Box(p+new Vector3(i*halfWidth*.39f,beamY,halfDepth*.80f),new Vector3(.065f,.065f,halfDepth*.25f),wood);
                }
                highest=Mathf.Max(highest,p.y+top+rise+.8f);
            }
            void Cornice(Vector3 p,float halfWidth,float halfDepth,float thickness,Material material)
            {
                wall.Box(p+new Vector3(0,0,-halfDepth),new Vector3(halfWidth*2,thickness,.075f),material);
                wall.Box(p+new Vector3(0,0,halfDepth),new Vector3(halfWidth*2,thickness,.075f),material);
                foreach(int side in new[]{-1,1})wall.Box(p+new Vector3(side*halfWidth,0,0),new Vector3(.075f,thickness,halfDepth*2),material);
            }
            void Roof(Vector3 p,float halfWidth,float halfDepth,float height,int mode=0)
            {
                highest=Mathf.Max(highest,p.y+height+.2f);
                roof.Box(p,new Vector3(halfWidth*2,.09f,halfDepth*2),wood);
                if(mode==2||wayfarer)
                {
                    roof.Box(p+Vector3.up*.065f,new Vector3(halfWidth*1.96f,.13f,halfDepth*1.96f),roofMat);
                    float parapet=.18f+age*.035f;
                    foreach(int side in new[]{-1,1})
                    {
                        roof.Box(p+new Vector3(side*(halfWidth-.05f),parapet*.5f+.12f,0),new Vector3(.10f,parapet,halfDepth*2),facade);
                        roof.Box(p+new Vector3(0,parapet*.5f+.12f,side*(halfDepth-.05f)),new Vector3(halfWidth*2,parapet,.10f),facade);
                    }
                    if(age>=3)for(int i=-1;i<=1;i++)roof.Box(p+new Vector3(i*halfWidth*.62f,parapet+.19f,halfDepth-.07f),new Vector3(.16f,.14f,.14f),trim);
                    return;
                }
                if(mode==1||ottoman)
                {HipRoof(p,halfWidth,halfDepth,height,.18f,roofMat);return;}
                if(french)
                {
                    RoofFrustum(p,halfWidth,halfDepth,halfWidth*.65f,halfDepth*.68f,height*.73f,roofMat);
                    HipRoof(p+Vector3.up*(height*.73f),halfWidth*.65f,halfDepth*.68f,height*.27f,.18f,roofMat);
                    foreach(int s in new[]{-1,1})roof.Box(p+new Vector3(s*halfWidth*.65f,height*.73f,0),new Vector3(.043f,.045f,halfDepth*1.36f),trim);
                }
                else
                {
                    GableRoof(p,halfWidth,halfDepth,height,roofMat);
                    if(dutch)
                    {
                        int steps=age>=4?6:5;float step=height/steps;
                        foreach(int side in new[]{-1,1})for(int n=0;n<steps;n++)
                        {
                            float width=halfWidth*2*(1-n/(float)steps);
                            var point=p+new Vector3(0,(n+.5f)*step,side*(halfDepth-.035f));
                            roof.Box(point,new Vector3(width,step+.025f,.10f),facade);
                            roof.Box(point+Vector3.up*(step*.5f),new Vector3(width+.035f,.045f,.15f),trim);
                        }
                    }
                    else if(highland)
                    {
                        foreach(int side in new[]{-1,1})roof.Box(p+new Vector3(side*(halfWidth-.035f),.07f,0),new Vector3(.11f,.14f,halfDepth*2),stone);
                        roof.Box(p+Vector3.up*(height+.035f),new Vector3(.11f,.10f,halfDepth*2.01f),stone);
                    }
                    else
                    {
                        // The British bargeboards stand proud of the roof edge.
                        foreach(int side in new[]{-1,1})foreach(int x in new[]{-1,1})
                            roof.Beam(p+new Vector3(x*halfWidth,0,side*(halfDepth-.015f)),p+new Vector3(0,height,side*(halfDepth-.015f)),.065f,.065f,trim);
                    }
                }
                if(age==5)Finial(p+Vector3.up*(height+.05f));
            }
            void GableRoof(Vector3 p,float hw,float hd,float h,Material material)
            {
                Vector3 P(float x,float y,float z)=>p+new Vector3(x,y,z);
                roof.Quad(P(-hw,0,-hd),P(-hw,0,hd),P(0,h,hd),P(0,h,-hd),material);
                roof.Quad(P(0,h,-hd),P(0,h,hd),P(hw,0,hd),P(hw,0,-hd),material);
                roof.Triangle(P(-hw,0,-hd),P(0,h,-hd),P(hw,0,-hd),facade);
                roof.Triangle(P(hw,0,hd),P(0,h,hd),P(-hw,0,hd),facade);
                roof.Box(p+Vector3.up*(h+.025f),new Vector3(.075f,.065f,hd*2),material);
            }
            void RoofFrustum(Vector3 p,float hw,float hd,float tw,float td,float h,Material material,ArchitecturalGeometry surfaces=null)
            {
                var geometry=surfaces??roof;
                Vector3 P(float x,float y,float z)=>p+new Vector3(x,y,z);
                Slope(P(-hw,0,-hd),P(-tw,h,-td),P(tw,h,-td),P(hw,0,-hd));
                Slope(P(hw,0,hd),P(tw,h,td),P(-tw,h,td),P(-hw,0,hd));
                Slope(P(-hw,0,hd),P(-tw,h,td),P(-tw,h,-td),P(-hw,0,-hd));
                Slope(P(hw,0,-hd),P(tw,h,-td),P(tw,h,td),P(hw,0,hd));
                geometry.Quad(P(-tw,h,-td),P(-tw,h,td),P(tw,h,td),P(tw,h,-td),material);

                void Slope(Vector3 a,Vector3 b,Vector3 c,Vector3 e)
                {
                    // Centre tile rows between the actual eave and ridge. A
                    // rectangular UV on a trapezoid stretches its upper tiles.
                    Vector3 along=(e-a).normalized;
                    Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
                    float run=Vector3.ProjectOnPlane((b+c-a-e)*.5f,along).magnitude;
                    geometry.AddSurface(new[]{a,b,c,e},new[]{normal,normal,normal,normal},
                        new[]{Vector2.zero,new Vector2(Vector3.Dot(b-a,along),run),
                            new Vector2(Vector3.Dot(c-a,along),run),new Vector2(Vector3.Distance(a,e),0)},
                        new[]{0,1,2,0,2,3},material);
                }
            }
            void HipRoof(Vector3 p,float hw,float hd,float h,float ridge,Material material)
            {RoofFrustum(p,hw,hd,Mathf.Min(hw*.34f,ridge),hd*.46f,h,material);roof.Box(p+Vector3.up*(h+.025f),new Vector3(Mathf.Min(hw*.68f,ridge*2)+.04f,.065f,hd*.94f),material);}
            void Window(Vector3 p,float width,float height,float yaw,bool arched)
            {
                if(arched && Mathf.Abs(yaw)<.01f)
                {
                    Fanlight(p,width,height);
                    return;
                }
                var rotation=Quaternion.Euler(0,yaw,0);Vector3 P(float x,float y,float z)=>p+rotation*new Vector3(x,y,z);
                void B(float x,float y,float z,float sx,float sy,float sz,Material mat)=>detail.Box(P(x,y,z),new Vector3(sx,sy,sz),mat,rotation);
                B(0,0,0,width+.09f,height+.10f,.075f,dark);B(0,0,-.048f,width,height,.025f,glass);
                foreach(int side in new[]{-1,1})B(side*(width*.5f+.025f),0,-.066f,.052f,height+.11f,.055f,trim);
                B(0,-height*.5f-.045f,-.087f,width+.17f,.07f,.13f,trim);B(0,height*.5f+.025f,-.068f,width+.14f,.065f,.06f,trim);
                B(0,0,-.082f,.025f,height,.023f,wood);B(0,0,-.085f,width,.025f,.023f,wood);
                if(age>=2&&!arched)
                {
                    foreach(int side in new[]{-1,1})
                    {
                        B(side*(width*.73f+.07f),0,-.037f,width*.32f,height,.045f,shutter);
                        for(int n=-1;n<=1;n++)B(side*(width*.73f+.07f),n*height*.23f,-.064f,width*.29f,.022f,.02f,wood);
                    }
                }
            }
            void Door(Vector3 p,float width,float height,float yaw,bool arch)
            {
                var rotation=Quaternion.Euler(0,yaw,0);Vector3 P(float x,float y,float z)=>p+rotation*new Vector3(x,y,z);
                void B(float x,float y,float z,float sx,float sy,float sz,Material mat)=>detail.Box(P(x,y,z),new Vector3(sx,sy,sz),mat,rotation);
                B(0,height*.5f,0,width+.12f,height+.07f,.10f,dark);B(0,height*.5f,-.055f,width,height,.065f,wood);
                int boards=5;for(int i=1;i<boards;i++)B(-width*.5f+i*width/boards,height*.5f,-.095f,.014f,height,.015f,dark);
                foreach(int side in new[]{-1,1})B(side*(width*.5f+.07f),height*.5f,-.025f,.11f,height+.08f,.14f,trim);
                B(0,height+.04f,-.035f,width+.25f,.13f,.16f,trim);B(0,.02f,-.11f,width+.20f,.055f,.26f,stone);
                foreach(float y in new[]{height*.25f,height*.72f})B(0,y,-.105f,width*.83f,.045f,.018f,iron);
                B(width*.27f,height*.48f,-.126f,.038f,.085f,.025f,brass);
                if(arch&&Mathf.Abs(yaw)<.01f)detail.Arch(p+new Vector3(0,height-.08f,-.018f),width+.10f,0,width*.30f,.105f,.18f,trim,12);
                if(age>=4)B(0,height+.18f,-.03f,width*.53f,.10f,.05f,team);
            }
            void Chimney(Vector3 p,float width,float height)
            {
                roof.Box(p+Vector3.up*(height*.5f),new Vector3(width,height,width),facade);
                roof.Box(p+Vector3.up*(height-.02f),new Vector3(width+.09f,.09f,width+.09f),trim);
                roof.Box(p+Vector3.up*(height+.036f),new Vector3(width*.68f,.026f,width*.68f),dark);
                if(age>=4)
                {roof.Cylinder(p+new Vector3(-width*.20f,height+.11f,0),width*.13f,.16f,iron,12);roof.Cylinder(p+new Vector3(width*.20f,height+.11f,0),width*.13f,.16f,iron,12);}
                highest=Mathf.Max(highest,p.y+height+.20f);
            }
            void Steps(Vector3 p,float width,float depth)
            {
                for(int n=0;n<3;n++)ground.Box(p+new Vector3(0,-.13f+n*.042f,-depth*(1-n/3f)*.43f),new Vector3(width*(1-n*.08f),.06f,depth*(1-n/3f)),stone);
            }
            void Column(Vector3 p,float height,float radius,Material material)
            {
                wall.Cylinder(p+Vector3.up*(height*.5f),radius,height,material,12);
                wall.Box(p+Vector3.up*.045f,new Vector3(radius*2.9f,.09f,radius*2.9f),trim);
                wall.Box(p+Vector3.up*(height-.04f),new Vector3(radius*2.7f,.09f,radius*2.7f),trim);
            }
            void Porch(Vector3 p,float halfWidth,float depth,float height)
            {
                ground.Box(p+new Vector3(0,.012f,-depth*.18f),new Vector3(halfWidth*2,.07f,depth),stone);
                foreach(int side in new[]{-1,1})Column(p+new Vector3(side*halfWidth*.78f,.035f,-depth*.28f),height,.07f,trim);
                roof.Box(p+new Vector3(0,height+.10f,-depth*.13f),new Vector3(halfWidth*2.04f,.14f,depth*1.12f),trim);
                if(french||age>=3)Pediment(p+new Vector3(0,height+.16f,-depth*.70f),halfWidth,.38f,.09f);
                else GableRoof(p+new Vector3(0,height+.18f,-depth*.13f),halfWidth*1.03f,depth*.56f,.33f,roofMat);
            }
            void Arcade(Vector3 p,float width,float depth,float height,int bays)
            {
                float span=width/bays;ground.Box(p+new Vector3(0,.013f,0),new Vector3(width+.08f,.06f,depth),stone);
                for(int n=0;n<bays;n++)
                {
                    float x=-width*.5f+span*(n+.5f);
                    wall.Arch(p+new Vector3(x,0,-depth*.40f),span-.11f,height*.60f,height*.32f,.065f,.15f,trim,12);
                }
                roof.Box(p+new Vector3(0,height+.055f,0),new Vector3(width+.15f,.15f,depth*1.09f),facade);
                roof.Box(p+new Vector3(0,height+.15f,0),new Vector3(width+.17f,.055f,depth*1.11f),trim);
                if(age>=4)for(int n=0;n<=bays;n++)roof.Box(p+new Vector3(-width*.5f+n*span,height+.28f,-depth*.37f),new Vector3(.13f,.21f,.13f),trim);
            }
            void Dome(Vector3 p,float radius,float height,string name,Material material)
            {
                var dome=new ArchitecturalGeometry();var profile=new List<Vector2>{new Vector2(radius*.92f,-.10f),new Vector2(radius,-.055f),new Vector2(radius,0)};
                const int rings=10;
                for(int i=1;i<=rings;i++){float angle=i*Mathf.PI*.5f/rings;profile.Add(new Vector2(i==rings?0:Mathf.Cos(angle)*radius,Mathf.Sin(angle)*height));}
                dome.Lathe(p,profile.ToArray(),material,32);Feature(dome,name,2);
                roof.Lathe(p,new[]{new Vector2(radius*.99f,-.13f),new Vector2(radius*1.03f,-.10f),new Vector2(radius*1.03f,-.035f),new Vector2(radius*.99f,0)},trim,32);
                highest=Mathf.Max(highest,p.y+height+.3f);
            }
            void Finial(Vector3 p)
            {
                roof.Lathe(p,new[]{new Vector2(.075f,0),new Vector2(.067f,.075f),new Vector2(.025f,.13f),new Vector2(.052f,.21f),new Vector2(0,.32f)},brass,12);
                highest=Mathf.Max(highest,p.y+.32f);
            }
            void Pediment(Vector3 p,float halfWidth,float height,float depth)
            {
                roof.Triangle(p+new Vector3(-halfWidth,0,-depth*.5f),p+new Vector3(0,height,-depth*.5f),p+new Vector3(halfWidth,0,-depth*.5f),trim);
                roof.Triangle(p+new Vector3(halfWidth,0,depth*.5f),p+new Vector3(0,height,depth*.5f),p+new Vector3(-halfWidth,0,depth*.5f),trim);
                foreach(int side in new[]{-1,1})roof.Beam(p+new Vector3(side*halfWidth,0,0),p+Vector3.up*height,.065f,depth+.04f,trim);
                roof.Box(p,new Vector3(halfWidth*2.10f,.07f,depth+.055f),trim);
            }
            void Flag(Vector3 p)
            {
                float scale=age>=4?1.34f:age==3?1.17f:1;
                float width=Mathf.Min(.45f*scale,entity.def.width*.18f),height=.30f*scale;
                // Place the cloth toward the center when a flag is near the edge.
                float direction=p.x>0?-1:1;detail.Cylinder(p+Vector3.up*.36f,.022f,.86f,wood,10);
                Vector3 a=p+new Vector3(0,.71f,0),b=p+new Vector3(direction*width*.53f,.67f,.055f),c=p+new Vector3(direction*width,.70f,.005f);
                detail.Quad(a,a-Vector3.up*height,b-Vector3.up*height,b,team);detail.Quad(b,b-Vector3.up*height,c-Vector3.up*height,c,team);
                detail.Quad(b,b-Vector3.up*height,a-Vector3.up*height,a,team);detail.Quad(c,c-Vector3.up*height,b-Vector3.up*height,b,team);
                detail.Cylinder(p+Vector3.up*.81f,.047f,.055f,brass,10);highest=Mathf.Max(highest,p.y+.86f);
            }
            void Barrel(Vector3 p,float radius,float height,Material material=null)
            {
                var body=material??wood;
                detail.Lathe(p,new[]{new Vector2(0,0),new Vector2(radius*.87f,0),new Vector2(radius,height*.24f),new Vector2(radius,height*.70f),new Vector2(radius*.85f,height),new Vector2(0,height)},body,16);
                foreach(float y in new[]{height*.16f,height*.78f})detail.Lathe(p,new[]{new Vector2(radius*.985f,y),new Vector2(radius*1.04f,y+.013f),new Vector2(radius*1.04f,y+.045f),new Vector2(radius*.985f,y+.056f)},iron,16);
                detail.Cylinder(p+new Vector3(0,height+.012f,0),radius*.12f,.018f,wood,10);
            }
            void Crate(Vector3 p,float width,float height,float depth)
            {
                detail.Box(p+Vector3.up*(height*.5f),new Vector3(width,height,depth),wood);
                foreach(int side in new[]{-1,1})foreach(float y in new[]{.025f,height-.025f})detail.Box(p+new Vector3(0,y,side*(depth*.5f+.009f)),new Vector3(width,.055f,.025f),trim);
                foreach(int side in new[]{-1,1})detail.Beam(p+new Vector3(-width*.40f,.04f,side*(depth*.5f+.015f)),p+new Vector3(width*.40f,height-.04f,side*(depth*.5f+.015f)),.045f,.025f,wood);
            }
            void FlowerBox(Vector3 p)
            {
                detail.Box(p,new Vector3(.37f,.13f,.19f),wood);detail.Box(p+Vector3.up*.073f,new Vector3(.32f,.022f,.14f),earth);
                for(int i=-1;i<=1;i++){var q=p+new Vector3(i*.10f,.10f,0);detail.Lathe(q,new[]{new Vector2(.025f,0),new Vector2(.055f,.065f),new Vector2(0,.16f)},leaf,6);}
            }
            void Fence(float z,float halfWidth)
            {
                const int posts=6;
                for(int i=0;i<posts;i++)detail.Box(new Vector3(Mathf.Lerp(-halfWidth,halfWidth,i/(float)(posts-1)),.57f,z),new Vector3(.06f,.66f,.06f),wood);
                foreach(float y in new[]{.47f,.74f})detail.Box(new Vector3(0,y,z),new Vector3(halfWidth*2,.055f,.035f),wood);
            }
            void Trough(Vector3 p,float width,float depth)
            {
                detail.Box(p+Vector3.up*.075f,new Vector3(width,.15f,depth),wood);detail.Box(p+Vector3.up*.159f,new Vector3(width-.09f,.022f,depth-.07f),glass);
                foreach(int side in new[]{-1,1})detail.Box(p+new Vector3(0,.20f,side*(depth*.5f-.02f)),new Vector3(width,.10f,.04f),wood);
            }
            void Wheel(Vector3 p,float radius)
            {
                var q=Quaternion.Euler(90,0,0);
                detail.Lathe(p,new[]{new Vector2(radius*.84f,-.045f),new Vector2(radius,-.045f),new Vector2(radius,.045f),new Vector2(radius*.84f,.045f),new Vector2(radius*.84f,-.045f)},iron,24,q);
                detail.Cylinder(p,.06f,.14f,wood,12,q);
                for(int i=0;i<8;i++){float angle=i*Mathf.PI*.25f;detail.Beam(p,p+new Vector3(Mathf.Cos(angle)*radius*.88f,Mathf.Sin(angle)*radius*.88f,0),.035f,.045f,wood);}
            }
            void Awning(Vector3 p,float halfWidth,float halfDepth)
            {
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                {
                    var foot=new Vector3(p.x+x*halfWidth*.92f,.23f,p.z+z*halfDepth*.85f);
                    wall.Beam(foot,new Vector3(foot.x,p.y+(z==1?.09f:-.09f),foot.z),.055f,.055f,wood);
                }
                const int strips=8;
                var dyed=ottoman?BuildingMaterial(S.Cloth,new Color(.085f,.39f,.35f)):team;
                for(int i=0;i<strips;i++)
                {
                    float a=Mathf.Lerp(-halfWidth,halfWidth,i/(float)strips),b=Mathf.Lerp(-halfWidth,halfWidth,(i+1)/(float)strips);
                    Vector3 aa=p+new Vector3(a,-.09f,-halfDepth),bb=p+new Vector3(a,.09f,halfDepth),cc=p+new Vector3(b,.09f,halfDepth),dd=p+new Vector3(b,-.09f,-halfDepth);
                    var cloth=i%3==0?dyed:canvas;
                    var middle=Vector3.up*(.15f*Mathf.Sin((i+.5f)*Mathf.PI/strips));
                    var left=(aa+bb)*.5f-middle;var right=(cc+dd)*.5f-middle;
                    roof.Quad(aa,left,right,dd,cloth);roof.Quad(left,bb,cc,right,cloth);
                    roof.Quad(dd,right,left,aa,cloth);roof.Quad(right,cc,bb,left,cloth);
                    roof.Box(p+new Vector3((a+b)*.5f,-.16f,-halfDepth),new Vector3(b-a,.15f,.025f),cloth);
                    if(ottoman)roof.Triangle(aa-Vector3.up*.14f,dd-Vector3.up*.14f,(aa+dd)*.5f-Vector3.up*.33f,cloth);
                }
                wall.Beam(p+new Vector3(-halfWidth,-.07f,-halfDepth),p+new Vector3(halfWidth,-.07f,-halfDepth),.045f,.045f,wood);
            }
            Transform Scaffolding()
            {
                var scaffold=new ArchitecturalGeometry();float h=Mathf.Max(1,highest*.64f),sx=w*.94f,sz=d*.94f;
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})scaffold.Beam(new Vector3(x*sx,.22f,z*sz),new Vector3(x*sx,h,z*sz),.065f,.065f,wood);
                foreach(int side in new[]{-1,1})
                {
                    foreach(float y in new[]{h*.45f,h*.78f})
                    {scaffold.Beam(new Vector3(-sx,y,side*sz),new Vector3(sx,y,side*sz),.07f,.08f,wood);scaffold.Beam(new Vector3(side*sx,y,-sz),new Vector3(side*sx,y,sz),.07f,.08f,wood);}
                    scaffold.Beam(new Vector3(-sx,.28f,side*sz),new Vector3(sx,h*.78f,side*sz),.045f,.055f,wood);
                }
                // A narrow real ladder, kept inside the foundation envelope.
                float lx=sx*.65f,lz=-sz*.94f;
                foreach(int side in new[]{-1,1})scaffold.Beam(new Vector3(lx+side*.13f,.22f,lz),new Vector3(lx+side*.13f,h*.80f,lz+.16f),.04f,.04f,wood);
                for(int i=0;i<8;i++){float t=i/7f;scaffold.Beam(new Vector3(lx-.13f,Mathf.Lerp(.30f,h*.76f,t),lz+t*.16f),new Vector3(lx+.13f,Mathf.Lerp(.30f,h*.76f,t),lz+t*.16f),.035f,.04f,wood);}
                return scaffold.Create(root,"Construction scaffold and access ladder");
            }
        }
    }
}
