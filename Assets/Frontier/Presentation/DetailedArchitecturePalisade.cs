using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        private static void BuildPalisade(Transform root,EntityState entity,Color team,string civilization,int age,bool masonry)
        {
            var axis=new GameObject("Palisade axis").transform;
            axis.SetParent(root,false);
            if(entity.def.width<entity.def.depth)axis.localRotation=Quaternion.Euler(0,90,0);

            var model=root.gameObject.AddComponent<ArchitectureModel>();
            model.Civilization=CivilizationFor(entity,civilization);
            model.Age=Mathf.Clamp(age,1,5);
            bool gate=World.IsPalisadeGate(entity.def.id);
            var size=new Vector3(entity.def.width,gate?3.1f:masonry?2.9f:2.55f,entity.def.depth);
            model.LocalBounds=new Bounds(Vector3.up*size.y*.5f,size);

            var bark=ArchitecturalMaterials.Get(S.Wood,new Color(.39f,.27f,.16f));
            var weathered=ArchitecturalMaterials.Get(S.Wood,new Color(.5f,.36f,.22f));
            var bracing=ArchitecturalMaterials.Get(S.Wood,new Color(.28f,.2f,.12f));
            var iron=ArchitecturalMaterials.Get(S.Metal,new Color(.29f,.3f,.31f));
            var banner=ArchitecturalMaterials.Get(S.Cloth,Color.Lerp(team,new Color(.37f,.32f,.24f),.23f));
            var structure=new ArchitecturalGeometry();
            if(masonry)
            {
                var stone=ArchitecturalMaterials.Get(S.Stone,new Color(.56f,.52f,.46f));
                var edge=ArchitecturalMaterials.Get(S.Stone,new Color(.63f,.60f,.55f));
                if(gate)
                {
                    foreach(int side in new[]{-1,1})
                    {
                        float x=side*1.77f;
                        AddStoneCourses(structure,x,.43f,2.76f,stone,edge);
                        structure.Box(new Vector3(x,2.64f,0),new Vector3(.48f,.23f,.81f),edge);
                        structure.Box(new Vector3(x,2.08f,-.387f),new Vector3(.19f,.39f,.04f),banner);
                    }
                    structure.Box(new Vector3(0,2.67f,0),new Vector3(3.62f,.34f,.56f),edge);
                }
                else
                {
                    AddStoneCourses(structure,0,3.98f,2.48f,stone,edge);
                    structure.Box(new Vector3(0,2.47f,0),new Vector3(3.99f,.18f,.84f),edge);
                    for(int i=0;i<5;i++)structure.Box(new Vector3(-1.63f+i*.81f,2.70f,0),new Vector3(.43f,.35f,.61f),stone);
                }
            }
            else if(gate)
            {
                foreach(int side in new[]{-1,1})
                {
                    float x=side*1.77f;
                    structure.Lathe(new Vector3(x,0,0),new[]{new Vector2(.2f,0),new Vector2(.19f,2.78f),new Vector2(0,3.04f)},bark,10);
                    structure.Box(new Vector3(x,.24f,0),new Vector3(.43f,.45f,.53f),iron);
                    structure.Box(new Vector3(x,2.3f,-.205f),new Vector3(.19f,.44f,.045f),banner);
                }
                structure.Beam(new Vector3(-1.96f,2.76f,0),new Vector3(1.96f,2.76f,0),.24f,.31f,bracing);
            }
            else
            {
                for(int stake=0;stake<12;stake++)
                {
                    float x=-1.82f+stake*.331f;
                    float top=2.02f+((stake*7)%5)*.065f;
                    structure.Lathe(new Vector3(x,0,stake%2==0?.032f:-.032f),
                        new[]{new Vector2(.169f,0),new Vector2(.174f,top-.28f),new Vector2(0,top)},stake%3==0?weathered:bark,8);
                }
                foreach(float height in new[]{.59f,1.32f})
                    structure.Beam(new Vector3(-2,height,.19f),new Vector3(2,height,.19f),.18f,.13f,bracing);
                structure.Beam(new Vector3(-1.64f,.22f,.24f),new Vector3(-.96f,1.32f,.23f),.15f,.12f,bracing);
                structure.Beam(new Vector3(1.64f,.22f,.24f),new Vector3(.96f,1.32f,.23f),.15f,.12f,bracing);
            }

            model.Walls=structure.Create(axis,masonry?"Cut stone courses":gate?"Gate posts and lintel":"Timber palisade stakes");
            if(gate)
            {
                model.PalisadeLeft=BuildPalisadeLeaf(model.Walls,"Left gate leaf",-1.64f,1,bark,bracing,iron);
                model.PalisadeRight=BuildPalisadeLeaf(model.Walls,"Right gate leaf",1.64f,-1,weathered,bracing,iron);
                model.SetPalisadeGate(entity.palisadeGateOpen);
            }

            var scaffold=new ArchitecturalGeometry();
            foreach(float x in new[]{-1.65f,0,1.65f})
                scaffold.Beam(new Vector3(x,0,.32f),new Vector3(x,.8f,.32f),.1f,.1f,weathered);
            scaffold.Beam(new Vector3(-1.82f,.38f,.33f),new Vector3(1.82f,.38f,.33f),.1f,.1f,bracing);
            model.Scaffold=scaffold.Create(axis,"Palisade setting-out stakes");
            model.SetConstruction(entity.construction);
        }

        private static void AddStoneCourses(ArchitecturalGeometry structure,float center,float width,float height,Material stone,Material edge)
        {
            structure.Box(new Vector3(center,height*.5f,0),new Vector3(width-.03f,height,.63f),stone);
            const int courses=6;
            int blocks=width>1?7:1;
            for(int row=0;row<courses;row++)
            {
                int count=blocks+((row%2==1&&blocks>1)?1:0);
                float block=width/count;
                for(int col=0;col<count;col++)
                {
                    var position=new Vector3(center-width*.5f+(col+.5f)*block,(row+.5f)*height/courses,0);
                    var size=new Vector3(block-.035f,height/courses-.032f,.704f+(row+col)%3*.02f);
                    structure.Box(position,size,(row*5+col)%4==0?edge:stone);
                }
            }
        }

        private static Transform BuildPalisadeLeaf(Transform parent,string name,float hinge,int direction,Material boards,Material bracing,Material iron)
        {
            var pivot=new GameObject(name).transform;
            pivot.SetParent(parent,false);
            pivot.localPosition=new Vector3(hinge,0,0);
            var leaf=new ArchitecturalGeometry();
            for(int i=0;i<6;i++)
                leaf.Box(new Vector3(direction*(.135f+i*.269f),1.13f,0),new Vector3(.259f,2.04f+(i%2)*.04f,.17f),boards);
            foreach(float height in new[]{.55f,1.69f})
            {
                leaf.Beam(new Vector3(0,height,.113f),new Vector3(direction*1.62f,height,.113f),.13f,.11f,bracing);
                leaf.Box(new Vector3(direction*.18f,height,.174f),new Vector3(.35f,.12f,.04f),iron);
            }
            leaf.Beam(new Vector3(direction*.08f,.57f,.102f),new Vector3(direction*1.52f,1.69f,.102f),.12f,.1f,bracing);
            leaf.Create(pivot,"Braced gate boards");
            return pivot;
        }
    }
}
