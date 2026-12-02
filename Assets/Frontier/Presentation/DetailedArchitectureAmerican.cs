using UnityEngine;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void FederalArmory()
            {
                float halfWidth=w*.91f,halfDepth=d*.72f;
                const float floor=.23f,wallHeight=1.94f,rise=.86f;
                var workshop=new Vector3(0,0,d*.12f);
                wall.Box(workshop+Vector3.up*(floor+wallHeight*.5f),
                    new Vector3(halfWidth*2,wallHeight,halfDepth*2),facade);
                Cornice(workshop+Vector3.up*(floor+.19f),halfWidth+.03f,halfDepth+.03f,.31f,stone);
                Cornice(workshop+Vector3.up*(floor+wallHeight),halfWidth+.09f,halfDepth+.07f,.11f,trim);
                GableRoof(workshop+Vector3.up*(floor+wallHeight+.01f),halfWidth+.11f,halfDepth+.17f,rise,roofMat);
                AddHallConstruction(workshop,halfWidth,halfDepth,wallHeight,rise);
                highest=Mathf.Max(highest,floor+wallHeight+rise+.14f);
                float front=workshop.z-halfDepth-.027f;
                for(int bay=-1;bay<=1;bay++)
                {
                    float x=bay*halfWidth*.60f;
                    bool doorway=bay==0;
                    float height=doorway?1.25f:.72f,width=doorway?.43f:.21f;
                    float sill=doorway?floor:floor+.50f;
                    var arch=new ArchitecturalGeometry();
                    arch.Box(new Vector3(x,sill+height*.38f,front),new Vector3(width*2,height*.76f,.032f),dark);
                    var crown=new Vector3(x,sill+height*.76f,front-.018f);
                    for(int side=0;side<12;side++)
                    {
                        float a=side*Mathf.PI/12,b=(side+1)*Mathf.PI/12;
                        var innerA=crown+new Vector3(Mathf.Cos(a)*width,Mathf.Sin(a)*height*.24f,0);
                        var innerB=crown+new Vector3(Mathf.Cos(b)*width,Mathf.Sin(b)*height*.24f,0);
                        arch.Triangle(crown,innerA,innerB,dark);
                        var outerA=innerA+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*.09f;
                        var outerB=innerB+new Vector3(Mathf.Cos(b),Mathf.Sin(b),0)*.09f;
                        arch.Quad(innerB,outerB,outerA,innerA,trim);
                    }
                    Feature(arch,"Masonry arch "+bay,1);
                }
                Crate(new Vector3(-w*.65f,.24f,-d*.69f),.55f,.37f,.41f);
                Barrel(new Vector3(w*.71f,.24f,-d*.64f),.19f,.59f);
                var hoist=new Vector3(w*.50f,.23f,-d*.62f);
                detail.Beam(hoist,hoist+Vector3.up*1.41f,.09f,.09f,wood);
                detail.Box(hoist+new Vector3(.12f,1.22f,-.023f),new Vector3(.32f,.24f,.041f),team);
            }
        }
    }
}
