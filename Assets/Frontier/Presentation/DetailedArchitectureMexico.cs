using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void MexicanHacienda()
            {
                float wingWidth=w*.26f;
                float wingDepth=d*.67f;
                Hall(new Vector3(-w*.65f,0,d*.12f),wingWidth,wingDepth,1.42f);
                Hall(new Vector3(w*.65f,0,d*.12f),wingWidth,wingDepth,1.42f);
                var rear=new Vector3(0,0,d*.61f);
                Hall(rear,w*.38f,d*.25f,1.62f);

                // A roofed arcade fronts an open trade and loading yard.
                var arcade=new ArchitecturalGeometry();
                float front=-d*.46f,spacing=w*.35f;
                const float baseHeight=.23f,spring=1.00f,archRise=.35f;
                for(int i=0;i<4;i++)
                {
                    float x=(i-1.5f)*spacing;
                    arcade.Box(new Vector3(x,(spring+baseHeight)*.5f,front),
                        new Vector3(.15f,spring-baseHeight,.23f),trim);
                    arcade.Box(new Vector3(x,baseHeight+.06f,front),
                        new Vector3(.23f,.12f,.29f),stone);
                }
                for(int bay=-1;bay<=1;bay++)
                {
                    var center=new Vector3(bay*spacing,spring,front);
                    const int steps=10;
                    for(int side=0;side<steps;side++)
                    {
                        float a=Mathf.PI*side/steps,b=Mathf.PI*(side+1)/steps;
                        var from=center+new Vector3(Mathf.Cos(a)*spacing*.5f,Mathf.Sin(a)*archRise,0);
                        var to=center+new Vector3(Mathf.Cos(b)*spacing*.5f,Mathf.Sin(b)*archRise,0);
                        arcade.Beam(from,to,.125f,.21f,trim);
                    }
                }
                arcade.Box(new Vector3(0,1.39f,front),new Vector3(spacing*3.18f,.12f,.27f),facade);
                Feature(arcade,"Cantera courtyard arcade",1);
                GableRoof(new Vector3(0,1.45f,front),spacing*1.65f,.25f,.32f,roofMat);
                var basin=new Vector3(0,.28f,0);
                ground.Cylinder(basin,.39f,.10f,stone,10);
                ground.Cylinder(basin+Vector3.up*.07f,.29f,.045f,BuildingMaterial(S.Glass,new Color(.27f,.48f,.47f)),10);
                Barrel(new Vector3(w*.49f,.26f,-d*.72f),.19f,.48f);
                Crate(new Vector3(-w*.46f,.24f,-d*.73f),.47f,.31f,.37f);
            }
        }
    }
}
