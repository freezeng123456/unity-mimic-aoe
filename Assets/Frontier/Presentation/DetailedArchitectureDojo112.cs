using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            private void JapaneseDojo112()
            {
                var tile=ArchitecturalMaterials.Get(S.Tile,new Color(.25f,.34f,.38f));
                var lacquer=ArchitecturalMaterials.Get(S.Wood,new Color(.36f,.19f,.12f));
                var straw=ArchitecturalMaterials.Get(S.Cloth,new Color(.72f,.58f,.33f));
                var hall=new Vector3(0,.23f,d*.28f);
                JapaneseHall107(hall,w*.84f,d*.41f,1.75f,WhitePlaster107,lacquer);
                JapaneseRoof107(hall+Vector3.up*1.8f,w*.98f,d*.54f,.92f,tile,lacquer);

                var veranda=new Vector3(0,.23f,-d*.26f);
                ground.Box(veranda+Vector3.up*.08f,new Vector3(w*1.62f,.16f,d*.38f),wood);
                for(int side=-1;side<=1;side+=2)
                {
                    var column=veranda+new Vector3(side*w*.69f,.81f,-d*.10f);
                    wall.Box(column,new Vector3(.16f,1.50f,.16f),lacquer);
                    detail.Box(column-Vector3.up*.73f,new Vector3(.26f,.15f,.26f),stone);
                    var target=new Vector3(side*w*.51f,.86f,-d*.70f);
                    detail.Beam(target-Vector3.up*.60f,target+Vector3.up*.46f,.083f,.092f,lacquer);
                    detail.Cylinder(target,.26f,.18f,straw,12,Quaternion.Euler(90,0,0));
                    detail.Cylinder(target-Vector3.forward*.103f,.10f,.028f,RedLacquer107,10,Quaternion.Euler(90,0,0));
                }
                JapaneseRoof107(veranda+Vector3.up*1.61f,w*.80f,d*.21f,.36f,tile,lacquer);
                for(int step=0;step<3;step++)
                    ground.Box(new Vector3(0,.08f+step*.05f,-d*.52f+step*.12f),new Vector3(w*.53f,.12f,.21f),trim);
                Flag(new Vector3(-w*.91f,1.82f,-d*.61f));
            }
        }
    }
}
