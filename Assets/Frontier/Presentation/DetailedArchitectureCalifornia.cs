using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void CaliforniaStateCapitol()
            {
                var copper=BuildingMaterial(S.Metal,new Color(.26f,.42f,.39f));
                var limestone=BuildingMaterial(S.Stone,new Color(.78f,.70f,.54f));
                float front=-d*.86f;
                wall.Box(new Vector3(0,1.36f,.04f),new Vector3(w*1.81f,2.34f,d*1.64f),limestone);
                roof.Box(new Vector3(0,2.56f,.04f),new Vector3(w*1.91f,.21f,d*1.72f),trim);
                wall.Box(new Vector3(0,.40f,front-.23f),new Vector3(w*1.60f,.23f,.61f),stone);
                for(int level=0;level<3;level++)
                    ground.Box(new Vector3(0,.245f+level*.065f,front-.57f+level*.13f),
                        new Vector3(w*1.72f,.13f,.54f),stone);
                for(int i=-3;i<=3;i++)
                {
                    if(i==0)continue;
                    float x=i*w*.21f;
                    if(Mathf.Abs(i)>1)
                    {
                        Window(new Vector3(x,1.29f,front),.37f,.68f,0,true);
                        Window(new Vector3(x,1.97f,front),.33f,.44f,0,false);
                    }
                    float z=front-.37f;
                    detail.Cylinder(new Vector3(x,1.32f,z),.104f,1.70f,trim,14);
                    detail.Box(new Vector3(x,.486f,z),new Vector3(.28f,.15f,.28f),limestone);
                    detail.Box(new Vector3(x,2.19f,z),new Vector3(.28f,.15f,.28f),limestone);
                }
                wall.Box(new Vector3(0,1.12f,front-.03f),new Vector3(.68f,1.48f,.12f),dark);
                detail.Arch(new Vector3(0,.44f,front-.07f),.73f,1.04f,.28f,.075f,.07f,trim);
                roof.Box(new Vector3(0,2.29f,front-.37f),new Vector3(w*1.56f,.18f,.65f),trim);
                roof.Triangle(new Vector3(-w*.84f,2.37f,front-.70f),new Vector3(w*.84f,2.37f,front-.70f),
                    new Vector3(0,2.98f,front-.70f),limestone);

                var drum=new Vector3(0,2.86f,.26f);
                roof.Cylinder(drum,.74f,.51f,limestone,24);
                roof.Cylinder(drum+Vector3.up*.27f,.77f,.13f,trim,24);
                roof.Lathe(drum+Vector3.up*.34f,new[]
                {
                    new Vector2(.72f,0),new Vector2(.70f,.16f),new Vector2(.64f,.30f),
                    new Vector2(.53f,.45f),new Vector2(.37f,.57f),new Vector2(.17f,.66f),new Vector2(.08f,.69f)
                },copper,28);
                roof.Cylinder(drum+Vector3.up*1.09f,.09f,.19f,brass,12);
                highest=Mathf.Max(highest,4.1f);
            }
        }
    }
}
