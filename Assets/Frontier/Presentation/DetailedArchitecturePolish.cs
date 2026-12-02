using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            void PolishManor()
            {
                var yard=new Vector3(0,.236f,-d*.17f);
                ground.Box(yard,new Vector3(w*1.86f,.035f,d*1.56f),earth);
                Hall(new Vector3(0,0,d*.51f),w*.83f,d*.37f,1.69f);
                for(int row=0;row<4;row++)
                {
                    float z=-d*(.28f+row*.19f);
                    ground.Box(new Vector3(w*.14f,.28f,z),new Vector3(w*1.27f,.06f,.16f),wood);
                    for(int crop=0;crop<8;crop++)
                    {
                        var point=new Vector3(w*(-.48f+crop*.17f),.32f,z);
                        detail.Beam(point,point+new Vector3(.044f,.25f+(crop%3)*.045f,.027f),.025f,.022f,canvas);
                    }
                }
                Fence(-d*.94f,w*.92f);
                Barrel(new Vector3(-w*.69f,.23f,-d*.16f),.17f,.39f);
                Crate(new Vector3(-w*.70f,.24f,-d*.47f),.44f,.36f,.44f);
            }

            void PolishCharterBastion()
            {
                var lower=new Vector3(0,.58f,0);
                wall.Box(lower,new Vector3(w*1.82f,.72f,d*1.78f),stone);
                var keep=new Vector3(0,0,d*.16f);
                Hall(keep,w*.64f,d*.63f,2.22f,true);
                var tile=BuildingMaterial(S.Tile,new Color(.32f,.215f,.15f));
                foreach(int side in new[]{-1,1})
                {
                    var buttress=new Vector3(side*w*.70f,0,-d*.53f);
                    wall.Box(buttress+Vector3.up*.79f,new Vector3(.65f,1.12f,.64f),stone);
                    roof.Box(buttress+Vector3.up*1.36f,new Vector3(.79f,.15f,.77f),trim);
                    GableRoof(buttress+Vector3.up*1.43f,.38f,.40f,.24f,tile);
                    detail.Box(buttress+new Vector3(0,1.78f,-.26f),new Vector3(.22f,.51f,.055f),team);
                }
                var entry=new Vector3(0,.24f,-d*.89f);
                ground.Box(entry,new Vector3(w*.78f,.12f,.57f),trim);
                ground.Box(entry+new Vector3(0,-.055f,-.31f),new Vector3(w*.87f,.08f,.37f),stone);
            }

            void PolishAssemblyHall()
            {
                Hall(new Vector3(0,0,d*.14f),w*.91f,d*.70f,2.21f,true);
                var landing=new Vector3(0,.25f,-d*.77f);
                ground.Box(landing,new Vector3(w*1.44f,.16f,d*.36f),stone);
                ground.Box(landing+new Vector3(0,-.072f,-.19f),new Vector3(w*1.58f,.12f,d*.31f),trim);
                var canopy=BuildingMaterial(S.Tile,new Color(.33f,.23f,.19f));
                GableRoof(new Vector3(0,1.94f,-d*.63f),w*.50f,d*.34f,.43f,canopy);
                foreach(int side in new[]{-1,1})
                {
                    var front=new Vector3(side*w*.42f,.34f,-d*.90f);
                    wall.Beam(front,front+Vector3.up*1.60f,.15f,.15f,wood);
                    detail.Box(front+new Vector3(0,1.19f,-.10f),new Vector3(.27f,.74f,.048f),team);
                }
            }
        }
    }
}
