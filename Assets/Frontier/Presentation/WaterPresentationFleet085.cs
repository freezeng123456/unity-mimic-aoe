using System;
using UnityEngine;
using Surface=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    // River silhouettes stay under their existing pennants and bridge limits.
    // All fixed fittings join the original batches; motion and gun pivots remain owned by their existing rigs.
    public static partial class WaterPresentation
    {
        static Material WorkingCanvas085=>ArchitecturalMaterials.Get(Surface.Cloth,new Color(.72f,.66f,.49f));

        static void BuildFishingCanopy085(ArchitecturalGeometry cargo)
        {
            // One low tent fold replaces the old flat sheet; the four original
            // posts, open working deck, animated basket and sculling oar remain unchanged.
            var leftA=new Vector3(-.52f,1.43f,-.90f);var leftB=new Vector3(-.52f,1.43f,.29f);
            var rightA=new Vector3(.52f,1.49f,-.90f);var rightB=new Vector3(.52f,1.49f,.29f);
            var ridgeA=new Vector3(-.04f,1.61f,-.90f);var ridgeB=new Vector3(-.04f,1.61f,.29f);
            ClothPanel(cargo,leftA,leftB,ridgeB,ridgeA,Canvas);
            AddBreakablePanel(cargo,ridgeA,ridgeB,rightB,rightA,Canvas);
            cargo.Beam(ridgeA,ridgeB,.045f,.045f,DarkWood);
            cargo.Beam(leftA,leftB,.045f,.055f,PaleWood);
            cargo.Beam(rightA,rightB,.045f,.055f,PaleWood);
        }

        static void BuildTransportCanopy085(ArchitecturalGeometry deck,Material cloth)
        {
            const float rear=-1.38f, front=.19f;
            Vector3 Roof(float side,float z)
            {
                float between=Mathf.InverseLerp(rear,front,z);
                float sag=.048f*Mathf.Sin(between*Mathf.PI);
                return new Vector3(side*.70f,1.76f-.28f*side*side-sag,z);
            }
            const int panels=8;
            for(int panel=0;panel<panels;panel++)
            {
                float left=-1+2f*panel/panels,right=left+2f/panels;
                for(int length=0;length<4;length++)
                {
                    float a=Mathf.Lerp(rear,front,length*.25f),b=Mathf.Lerp(rear,front,(length+1)*.25f);
                    if(panel>=4&&panel<7&&length>=1&&length<3)continue;
                    ClothPanel(deck,Roof(left,a),Roof(left,b),Roof(right,b),Roof(right,a),
                        panel==0||panel==panels-1?WorkingCanvas085:Canvas);
                }
                foreach(float z in new[]{rear,front})
                    deck.Beam(Roof(left,z),Roof(right,z),.040f,.04f,DarkWood);
            }
            deck.AddDamageAlternative(
                ()=>
                {
                    for(int side=0;side<3;side++)for(int length=1;length<3;length++)
                    {
                        float a=Mathf.Lerp(rear,front,length*.25f),b=Mathf.Lerp(rear,front,(length+1)*.25f);
                        ClothPanel(deck,Roof(side*.25f,a),Roof(side*.25f,b),Roof((side+1)*.25f,b),Roof((side+1)*.25f,a),Canvas);
                    }
                },
                ()=>CutPanelOpening(deck,(u,v)=>Roof(v*.75f,Mathf.Lerp(rear,front,.25f+u*.5f)),Canvas));
            foreach(float side in new[]{-1f,1f})
            {
                foreach(float z in new[]{-1.25f,.05f})
                    deck.Beam(new Vector3(side*.56f,.37f,z),Roof(side,z),.072f,.072f,DarkWood);
                var aft=Roof(side,rear);
                var fore=Roof(side,front);
                var mid=Roof(side,(rear+front)*.5f);
                var drop=Vector3.down*.12f;
                ClothPanel(deck,aft,aft+drop,mid+drop,mid,cloth);
                ClothPanel(deck,mid,mid+drop,fore+drop,fore,cloth);
            }
        }

        static void BuildFrigateRig(ArchitecturalGeometry deck,Material cloth)
        {
            const float main=-.43f,fore=.95f,mizzen=-1.65f;
            Mast(main,2.26f,.91f);
            Mast(fore,2.01f,.76f);
            SquareSail(main,1.05f,1.69f,.87f,.32f);
            SquareSail(main,1.72f,2.14f,.52f,.21f);
            SquareSail(fore,1.08f,1.90f,.67f,.29f);
            var mizzenTop=new Vector3(0,1.93f,mizzen);
            var tack=new Vector3(-.08f,1.00f,mizzen+.30f);
            var clew=new Vector3(.35f,1.08f,mizzen-.50f);
            var belly=Vector3.Lerp(tack,clew,.55f)+new Vector3(.095f,.10f,0);
            deck.Beam(new Vector3(0,.51f,mizzen),mizzenTop,.064f,.064f,DarkWood);
            deck.Beam(mizzenTop,clew+Vector3.down*.035f,.046f,.046f,DarkWood);
            deck.Triangle(mizzenTop,tack,belly,Canvas);
            deck.Triangle(mizzenTop,belly,tack,Canvas);
            deck.Triangle(mizzenTop,belly,clew,Canvas);
            deck.Triangle(mizzenTop,clew,belly,Canvas);
            var sprit=new Vector3(0,.80f,2.48f);
            deck.Beam(new Vector3(0,.46f,1.69f),sprit,.082f,.082f,DarkWood);
            deck.Beam(sprit,new Vector3(0,1.94f,fore),.021f,.022f,Rope);
            deck.Beam(new Vector3(0,2.24f,main),new Vector3(0,1.21f,fore-.13f),.020f,.021f,Rope);
            var flag=new Vector3(0,2.23f,main);
            ClothPanel(deck,flag,flag-Vector3.up*.14f,flag+new Vector3(.43f,-.13f,-.10f),
                flag+new Vector3(.44f,-.025f,-.075f),cloth);

            void Mast(float z,float top,float chainplate)
            {
                deck.Beam(new Vector3(0,.35f,z),new Vector3(0,top,z-.055f),.085f,.083f,DarkWood);
                foreach(float side in new[]{-1f,1f})
                {
                    var a=new Vector3(side*chainplate,.51f,z-.30f);
                    var b=a-Vector3.forward*.33f;
                    deck.Beam(a,new Vector3(0,top-.25f,z-.045f),.024f,.024f,Rope);
                    deck.Beam(b,new Vector3(0,top-.27f,z-.045f),.021f,.021f,Rope);
                }
            }

            void SquareSail(float z,float foot,float head,float width,float fullness)
            {
                Vector3 Panel(float side,float height)
                {
                    float curve=Mathf.Sin(height*Mathf.PI*.88f)*fullness*(1-.41f*side*side);
                    float x=side*width*(1-.18f*height);
                    return new Vector3(x,Mathf.Lerp(head,foot,height)+height*(1-side*side)*.09f,
                        z+curve+x*.22f);
                }
                const int columns=8, rows=4;
                bool vulnerable=z==fore||z==main&&head<1.70f;
                void PanelCell(int column,int row)
                {
                    float a=column*2f/columns-1,b=(column+1)*2f/columns-1;
                    float t=row/(float)rows,u=(row+1)/(float)rows;
                    ClothPanel(deck,Panel(a,t),Panel(a,u),Panel(b,u),Panel(b,t),
                        z==main&&head<1.70f&&row==rows-1?cloth:Canvas);
                }
                for(int column=0;column<columns;column++)
                for(int row=0;row<rows;row++)
                {
                    if(!vulnerable||column<2||column>=6||row==0||row>=3)PanelCell(column,row);
                }
                if(vulnerable)
                    deck.AddDamageAlternative(
                        ()=>{for(int column=2;column<6;column++)for(int row=1;row<3;row++)PanelCell(column,row);},
                        ()=>CutPanelOpening(deck,(u,v)=>Panel(u-.5f,.25f+.5f*v),Canvas));
                deck.Beam(Panel(-1.09f,0)+Vector3.up*.028f,Panel(1.09f,0)+Vector3.up*.028f,.049f,.049f,DarkWood);
                foreach(float side in new[]{-1f,1f})
                {
                    var clew=Panel(side,1);
                    var anchor=new Vector3(side*width*.84f,.50f,z-.38f);
                    if(vulnerable&&side>0)BreakBoatBeam(deck,clew,anchor,.021f,.021f,Rope,Vector3.down*.13f);
                    else deck.Beam(clew,anchor,.021f,.021f,Rope);
                }
            }
        }

        static void ClothPanel(ArchitecturalGeometry geometry,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Material material)
        {
            geometry.Quad(a,b,c,d,material);
            geometry.Quad(a,d,c,b,material);
        }

        static void AddBreakablePanel(ArchitecturalGeometry geometry,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Material material)
        {
            geometry.AddDamageAlternative(()=>ClothPanel(geometry,a,b,c,d,material),
                ()=>CutPanelOpening(geometry,(u,v)=>Vector3.Lerp(Vector3.Lerp(a,b,u),Vector3.Lerp(d,c,u),v),material));
        }

        // A ring of cloth surrounds a genuine opening. The surface sampler keeps
        // each torn panel on the bend and profile of its parent sail or canopy.
        static void CutPanelOpening(ArchitecturalGeometry geometry,Func<float,float,Vector3> point,Material material)
        {
            var edge=new[]{new Vector2(0,0),new Vector2(.5f,0),new Vector2(1,0),new Vector2(1,.5f),
                new Vector2(1,1),new Vector2(.5f,1),new Vector2(0,1),new Vector2(0,.5f)};
            var opening=new[]{new Vector2(.22f,.20f),new Vector2(.52f,.29f),new Vector2(.75f,.17f),new Vector2(.78f,.50f),
                new Vector2(.72f,.78f),new Vector2(.46f,.67f),new Vector2(.20f,.83f),new Vector2(.29f,.52f)};
            Vector3 Sample(Vector2 uv)=>point(uv.x,uv.y);
            for(int i=0;i<edge.Length;i++)
            {
                int next=(i+1)%edge.Length;
                ClothPanel(geometry,Sample(edge[i]),Sample(edge[next]),Sample(opening[next]),Sample(opening[i]),material);
            }
        }

        static void BreakBoatBeam(ArchitecturalGeometry geometry,Vector3 a,Vector3 b,float width,float depth,Material material,Vector3 bend)
        {
            geometry.AddDamageAlternative(()=>geometry.Beam(a,b,width,depth,material),()=>
            {
                geometry.Beam(a,Vector3.Lerp(a,b,.35f)+bend,width,depth,material);
                geometry.Beam(Vector3.Lerp(a,b,.71f)+bend*.4f,b,width,depth,material);
            });
        }

        static void BuildMonitorCasemate(ArchitecturalGeometry deck)
        {
            var armor=ArchitecturalMaterials.Get(Surface.Metal,new Color(.33f,.37f,.35f));
            var outline=new[]
            {
                new Vector2(.42f,.73f),new Vector2(.72f,.41f),new Vector2(.72f,-.57f),new Vector2(.46f,-.83f),
                new Vector2(-.46f,-.83f),new Vector2(-.72f,-.57f),new Vector2(-.72f,.41f),new Vector2(-.42f,.73f)
            };
            Vector3 Plate(int index,float height,float scale)
            {
                Vector2 point=outline[index]*scale;
                return new Vector3(point.x,height,point.y-.62f);
            }
            for(int i=0;i<outline.Length;i++)
            {
                int j=(i+1)%outline.Length;
                deck.Quad(Plate(j,.36f,1),Plate(j,.91f,.76f),Plate(i,.91f,.76f),Plate(i,.36f,1),i%2==0?Iron:armor);
                deck.Beam(Plate(i,.39f,.99f),Plate(j,.39f,.99f),.043f,.044f,DarkWood);
                deck.Beam(Plate(i,.92f,.77f),Plate(j,.92f,.77f),.054f,.052f,armor);
                deck.Triangle(new Vector3(0,.92f,-.62f),Plate(i,.92f,.77f),Plate(j,.92f,.77f),Iron);
            }
            var hatch=new Vector3(-.25f,.995f,-.75f);
            deck.AddDamageAlternative(()=>
            {
                deck.Cylinder(hatch,.19f,.15f,armor,12);
                deck.Cylinder(hatch+Vector3.up*.09f,.145f,.043f,DarkWood,12);
            },()=>
            {
                deck.Cylinder(hatch+Vector3.down*.032f,.19f,.086f,armor,12);
                deck.Box(hatch+new Vector3(.08f,.127f,.15f),new Vector3(.36f,.09f,.38f),armor,Quaternion.Euler(51,-24,4));
            });
            deck.Box(new Vector3(0,.49f,.70f),new Vector3(1.17f,.16f,.97f),armor);
            foreach(float side in new[]{-1f,1f})
                BreakBoatBeam(deck,new Vector3(side*.58f,.57f,.20f),new Vector3(side*.47f,.55f,1.21f),.066f,.064f,DarkWood,Vector3.down*.08f);
        }

        static void RefineFleetRole085(ArchitecturalGeometry deck,string role,Material cloth)
        {
            if(role=="frigate")
            {
                // Six genuine gaps surround the six existing cannon tubes; no
                // opaque black panel is drawn across a gun muzzle or recoil pivot.
                foreach(float side in new[]{-1f,1f})
                {
                    float x=side*.92f;
                    deck.Box(new Vector3(x,.36f,.29f),new Vector3(.10f,.07f,2.16f),DarkWood);
                    BreakBoatBeam(deck,new Vector3(x,.86f,-.79f),new Vector3(x,.86f,1.37f),.10f,.11f,PaleWood,Vector3.down*.09f);
                    foreach(float z in new[]{-.69f,-.035f,.615f,1.27f})
                        deck.Box(new Vector3(x,.64f,z),new Vector3(.10f,.38f,.20f),DarkWood);
                    deck.Box(new Vector3(side*.975f,.49f,.29f),new Vector3(.035f,.09f,2.16f),cloth);
                }
                // One clear quarterdeck rim, kept inside the existing aft house.
                foreach(float side in new[]{-1f,1f})deck.Box(new Vector3(side*.57f,.735f,-.94f),new Vector3(.065f,.10f,1.0f),PaleWood);
                deck.Box(new Vector3(0,.735f,-1.40f),new Vector3(1.18f,.10f,.065f),PaleWood);
            }
            else if(role=="transport_ship")
            {
                // A single low triangular rig ahead of the open cargo canopy,
                // all below the existing 2.02m pennant and within the original bow.
                deck.Cylinder(new Vector3(0,1.11f,1.0f),.045f,1.40f,DarkWood,10);
                var a=new Vector3(0,1.75f,1.0f);var b=new Vector3(.07f,.99f,1.0f);var c=new Vector3(.07f,1.40f,1.62f);
                var aft=new Vector3(-.07f,0,0);
                deck.Triangle(a,b,c,WorkingCanvas085);deck.Triangle(c+aft,b+aft,a+aft,WorkingCanvas085);
                deck.Beam(a,c,.045f,.045f,PaleWood);deck.Beam(b,c,.035f,.035f,DarkWood);
                // The existing hatch remains visible between the canopy and rig.
                foreach(float x in new[]{-.39f,.39f})deck.Box(new Vector3(x,.50f,.55f),new Vector3(.065f,.16f,1.0f),PaleWood);
                foreach(float z in new[]{.10f,1.0f})deck.Box(new Vector3(0,.50f,z),new Vector3(.82f,.16f,.065f),DarkWood);
            }
        }
    }
}
