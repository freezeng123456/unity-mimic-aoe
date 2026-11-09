using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void JapaneseConsulate109()
            {
                var copper=ArchitecturalMaterials.Get(S.Tile,new Color(.30f,.47f,.45f));
                var brick=ArchitecturalMaterials.Get(S.Brick,new Color(.52f,.30f,.22f));
                var paleLinen=ArchitecturalMaterials.Get(S.Cloth,new Color(.86f,.81f,.66f));
                var rustLinen=ArchitecturalMaterials.Get(S.Cloth,new Color(.67f,.26f,.20f));
                var hall=new Vector3(0,.24f,d*.14f);
                ground.Box(hall+Vector3.up*.16f,new Vector3(w*1.57f,.32f,d*1.13f),brick);
                JapaneseHall107(hall+Vector3.up*.33f,w*.72f,d*.52f,1.83f,WhitePlaster107,wood);
                JapaneseRoof107(hall+Vector3.up*2.18f,w*.87f,d*.64f,.96f,copper,brass);

                var canopy=new Vector3(0,.24f,-d*.55f);
                JapanesePorch107(canopy,w*.63f,d*.26f,1.36f,wood);
                for(int panel=0;panel<8;panel++)
                {
                    float width=w*1.38f/8,x=(panel-3.5f)*width;
                    Material cloth=panel%2==0?paleLinen:rustLinen;
                    roof.Box(canopy+new Vector3(x,1.47f,0),new Vector3(width,.09f,d*.59f),cloth,Quaternion.Euler(-9,0,0));
                    roof.Box(canopy+new Vector3(x,1.33f,-d*.29f),new Vector3(width,.22f,.07f),cloth);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    var lantern=canopy+new Vector3(side*w*.56f,1.06f,-d*.24f);
                    detail.Cylinder(lantern,.13f,.24f,paleLinen,8);
                    detail.Cylinder(lantern+Vector3.up*.14f,.15f,.055f,wood,8);
                    detail.Cylinder(lantern-Vector3.up*.14f,.15f,.055f,wood,8);
                    var chest=canopy+new Vector3(side*w*.54f,.18f,d*.11f);
                    detail.Box(chest,new Vector3(.44f,.35f,.41f),wood);
                    detail.Box(chest+new Vector3(0,.01f,-.215f),new Vector3(.10f,.13f,.023f),brass);
                }
                Flag(new Vector3(-w*.80f,1.72f,-d*.58f));
            }
        }
    }
}
