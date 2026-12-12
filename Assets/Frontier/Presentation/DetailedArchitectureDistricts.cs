using UnityEngine;
using S = Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        // Keep the three repeated residential lots stable when a hidden building
        // reappears. The variant belongs to the visual pool key, never the save.
        internal static int Lot(EntityState e) =>
            e.def.id is "house" or "village" or "shrine" or "torp" ? e.id % 3 : 0;

        sealed partial class Builder
        {
            void DressDistrict()
            {
                string kind = entity.def.id;
                bool town = kind == "town";
                bool residence = kind is "house" or "shrine" or "village" or "torp" or World.IncaHouse or World.HaudLonghouse;
                bool trade = kind is "market" or "trade_post" or "bank" or "caravanserai";
                bool civic = kind == World.DevelopmentFor(civ)?.building;
                if ((!town && !residence && !trade && !civic) || w < 1 || d < 1) return;
                int lot = Lot(entity);
                int hand = lot == 1 ? -1 : 1;
                float planting = Mathf.Min(.47f, w * .27f, d * .27f);
                // Irregular corners break the hard join between plinth and lawn.
                // Keep the doorway and the player's approach clear.
                void Garden(float x, float z, float size, float height, int seed, bool flower = false)
                {
                    var foot = new Vector3(x * w, .224f, z * d);
                    SettlementPlanting.Spray(detail, foot, planting * size, height, seed, 15, flower);
                }
                Garden(-.80f * hand, -.77f, 1, .67f, 6 + lot);
                if (age >= 2)
                {
                    Garden(.78f * hand, -.79f, .91f, .47f, 13 + lot);
                    Garden(-.62f * hand, -.84f, .78f, .48f, 8 + lot, Japanese && lot != 1);
                }
                if (age < 3) return;
                if (town)
                {
                    if (Chinese) ChinaFestivalCourt();
                    else if (Japanese) JapaneseFestivalCourt();
                    else if (french) FrenchCornerPavilions();
                    else if (ottoman) OttomanRoofCourt();
                    else if (!RegionalSeat) DressRegionalCourt();
                }
                else if (kind == World.IncaHouse) WovenGable(false);
                else if (kind == World.HaudLonghouse) WoodlandLodge(false);
                else if (kind == "house" && civ is "italian" or "mexico") return;
                else if (residence && Chinese)
                {
                    // Pale plaster, twin red lamp standards, dark courtyard roofs.
                    float top = lot == 2 ? 1.73f : 1.49f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var post = new Vector3(w * .69f * side, .23f, -d * .82f);
                        detail.Cylinder(post+Vector3.up*top*.5f,.044f,top,ChinaOxide113,6);
                        detail.Beam(post+Vector3.up*top,post+new Vector3(-side*.34f,top+.07f,0),.054f,.055f,wood);
                        ChinaLantern113(post+new Vector3(-side*.25f,top-.18f,0));
                    }
                    if (lot != 1 && age >= 4)
                        ChinaEaves113(new Vector3(0,2.10f,d*.41f),w*.72f,d*.34f,.48f,ChinaJade113,ChinaSlate113);
                }
                else if (residence && Japanese)
                {
                    float side = .70f * hand;
                    var origin = new Vector3(w * side, .23f, d * .24f);
                    detail.Beam(origin,origin+new Vector3(-.06f,1.29f,.16f),.086f,.084f,wood);
                    for (int branch=0; branch<3; branch++)
                    {
                        var root = origin + new Vector3(-.09f, .89f + branch*.31f, (branch - 1) * .30f);
                        SettlementPlanting.Spray(detail,root,planting*1.15f,.85f,branch+lot,20,lot!=1);
                    }
                    if (age >= 4)
                        JapaneseRoof107(new Vector3(0,2.02f,d*.18f),w*.63f,d*.53f,.59f,IndigoTile107,RedLacquer107);
                }
                else if ((residence && (french || ottoman || TradeCanopy) && lot != 2) || (trade && kind!="market"))
                    DistrictAwning(residence ? hand * .14f * w : 0, w * (lot == 1 ? .50f : .39f), residence ? 1.17f : 1.47f, ottoman);
                else if (residence || trade || civic)
                    Garden(.57f * hand, -.84f, .8f, .72f, 7);
            }

            bool TradeCanopy => civ is "indian" or "mexico" or "spanish" or "portuguese" or
                "italian" or "malta" or "ethiopia" or "hausa" or "wayfarer";

            // A shallow catenary cut across the cloth, with alternating panels
            // and a scalloped valance. Both sit within the existing doorstep.
            void DistrictAwning(float x, float half, float height, bool warm)
            {
                float z = -d * .98f;
                Material dyed = warm ? BuildingMaterial(S.Cloth,new Color(.63f,.21f,.12f)) : team;
                for (int side=-1;side<=1;side+=2)
                {
                    var foot=new Vector3(x+side*half*.96f,.23f,z);
                    detail.Cylinder(foot+Vector3.up*(height-.19f)*.5f,.032f,height-.19f,wood,6);
                }
                Vector3 Cloth(float u,float v) => new Vector3(x+half*u,
                    height+(1-v)*.47f - .095f*(1-u*u) - .075f*Mathf.Sin(v*Mathf.PI),z + d*.42f*(1-v));
                for (int strip=0;strip<5;strip++)
                {
                    float left=strip*.4f-1,right=left+.4f;
                    var pigment=strip%2==0?dyed:canvas;
                    for(int row=0;row<3;row++)
                    {
                        float v=row/3f,next=(row+1)/3f;
                        detail.Quad(Cloth(left,v),Cloth(right,v),Cloth(right,next),Cloth(left,next),pigment);
                    }
                    var a=Cloth(left,1); var b=Cloth(right,1);
                    detail.Quad(a-Vector3.up*.09f,a,b,b-Vector3.up*.09f,pigment);
                    detail.Triangle(a-Vector3.up*.09f,b-Vector3.up*.09f,(a+b)*.5f-Vector3.up*.18f,pigment);
                }
            }

            void ChinaFestivalCourt()
            {
                // Two small roofs flank the gateway in III. A raised
                // drum hall caps the orange central tier from IV onwards.
                for (int side=-1;side<=1;side+=2)
                {
                    var p = new Vector3(side*w*.73f,1.93f,d*.24f);
                    ChinaEaves113(p, w*.27f,d*.49f,.52f,ChinaJade113,brass);
                    var foot = new Vector3(side*w*.76f,.23f,-d*.82f);
                    detail.Cylinder(foot+Vector3.up*1.08f,.055f,2.16f,ChinaOxide113,8);
                    detail.Beam(foot+Vector3.up*2.10f,foot+new Vector3(-side*.51f,2.17f,0),.058f,.066f,brass);
                    for(int lamp=0;lamp<3;lamp++)
                        ChinaLantern113(foot+new Vector3(-side*.35f,1.92f-lamp*.39f,0));
                }
                if (age < 4) return;
                var upper=new Vector3(0,3.52f,d*.215f);
                wall.Box(upper+Vector3.up*.25f,new Vector3(w*.64f,.57f,d*.41f),ChinaRed113);
                for(int bay=-2;bay<=2;bay++)
                {
                    var sill=upper+new Vector3(bay*w*.124f,.27f,-d*.209f);
                    detail.Box(sill,new Vector3(w*.087f,.30f,.035f),dark);
                    detail.Box(sill,new Vector3(.026f,.34f,.052f),brass);
                }
                ChinaEaves113(upper+Vector3.up*.55f,w*.49f,d*.35f,.71f,ChinaOchre113,ChinaJade113);
                if(age>=5)Finial(upper+Vector3.up*1.26f);
            }

            void JapaneseFestivalCourt()
            {
                // Red portal and a white upper keep, with dark overhanging eaves.
                JapaneseGate107(new Vector3(0,.22f,-d*.925f),w*.60f,1.89f);
                for(int side=-1;side<=1;side+=2)
                {
                    var p = new Vector3(side*w*.79f,.26f,-d*.48f);
                    detail.Cylinder(p+Vector3.up*.76f,.062f,1.52f,wood,6);
                    detail.Lathe(p+Vector3.up*1.57f,new[]{new Vector2(.09f,-.24f),new Vector2(.186f,-.14f),
                        new Vector2(.186f,.14f),new Vector2(.09f,.24f)},WhitePlaster107,10);
                    detail.Cylinder(p+Vector3.up*1.82f,.143f,.063f,RedLacquer107,8);
                }
                if(age<4)return;
                var keep=new Vector3(0,4.35f,d*.23f);
                JapaneseHall107(keep,w*.24f,d*.18f,.70f,WhitePlaster107,wood);
                JapaneseRoof107(keep+Vector3.up*.73f,w*.365f,d*.29f,.66f,IndigoTile107,GoldLeaf107);
                if(age>=5)Finial(keep+Vector3.up*1.39f);
            }

            void FrenchCornerPavilions()
            {
                // Round stair turrets with steep slate caps and slit windows.
                float h=age>=4?3.58f:2.67f;
                for(int side=-1;side<=1;side+=2)
                {
                    var p=new Vector3(side*w*.762f,.23f,-d*.45f);
                    float radius=w*.188f;
                    wall.Cylinder(p+Vector3.up*h*.5f,radius,h,facade,12);
                    for(int i=0;i<2;i++)
                    {
                        var sill=p+Vector3.up*(h*(.36f+i*.42f))+Vector3.back*radius;
                        detail.Box(sill,new Vector3(.206f,.49f,.036f),glass);
                        detail.Box(sill,new Vector3(.03f,.51f,.047f),trim);
                        detail.Box(sill+Vector3.up*.056f,new Vector3(.222f,.037f,.05f),trim);
                    }
                    var rim=p+Vector3.up*h;
                    wall.Cylinder(rim,radius*1.08f,.17f,trim,12);
                    float point=age>=4?1.54f:1.02f;
                    roof.Lathe(rim,new[]{new Vector2(radius*1.21f,.054f),new Vector2(radius*1.2f,.145f),
                        new Vector2(radius*.9f,.29f),new Vector2(.062f,point),new Vector2(0,point+.04f)},roofMat,12);
                    detail.Cylinder(rim+Vector3.up*point,.036f,.35f,brass,6);
                    if(age>=5)Flag(rim+Vector3.up*point);
                }
            }

            void OttomanRoofCourt()
            {
                for(int side=-1;side<=1;side+=2)
                {
                    // The smaller drums rise clear of the tiled wings at the strategy zoom.
                    var p = new Vector3(side*w*.737f, 1.80f, d*.33f);
                    float r = w*.248f, drum = age >= 4 ? 1.35f : .94f;
                    wall.Cylinder(p+Vector3.up*(drum*.5f), r*.86f, drum, facade, 14);
                    var rim = p+Vector3.up*drum;
                    wall.Cylinder(rim-Vector3.up*.06f, r, .115f, trim, 14);
                    roof.Lathe(rim,new[]{new Vector2(r,0),new Vector2(r,.09f),
                        new Vector2(r*.91f,.31f),new Vector2(r*.60f,.50f),new Vector2(0,.62f)},OttomanLead(),14);
                    Finial(rim+Vector3.up*.62f);
                }
                DistrictAwning(0,w*.50f,1.39f,true);
            }
        }
    }
}
