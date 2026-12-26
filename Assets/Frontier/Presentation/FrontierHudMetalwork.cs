using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        static Metalwork Mount(RectTransform target,Metalwork.Style style)
        {
            var go=new GameObject("Metalwork",typeof(RectTransform));
            var mount=(RectTransform)go.transform;
            mount.SetParent(target,false);
            mount.anchorMin=Vector2.zero;mount.anchorMax=Vector2.one;
            mount.offsetMin=mount.offsetMax=Vector2.zero;
            var trim=go.AddComponent<Metalwork>();
            trim.raycastTarget=false;trim.finish=style;
            return trim;
        }

        static void Gilt(RectTransform rect,bool fine=false)
        {
            Mount(rect,fine?Metalwork.Style.Hairline:Metalwork.Style.Case);
        }

        RawImage Engraving(Transform parent,string texture,Rect bounds)
        {
            var image=Rect(parent,texture,bounds).gameObject.AddComponent<RawImage>();
            image.texture=Resources.Load<Texture2D>("Interface332/"+texture);
            image.raycastTarget=false;
            return image;
        }

        void Chronicle(Transform parent,Rect bounds,int index)
        {
            var art=Engraving(parent,"Chapters",bounds);
            // Sample inside each painted quadrant, including when minified.
            art.uvRect=new Rect(.015f+(index%2)*.5f,.515f-(index/2)*.5f,.47f,.47f);
            Gilt(art.rectTransform,true);
        }

        static Sprite cover;
        void BindCover(RectTransform box,bool field=false)
        {
            if(cover==null)
            {
                var texture=Resources.Load<Texture2D>("Interface332/Binding");
                cover=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,
                    100,0,SpriteMeshType.FullRect,new Vector4(144,144,144,144));
                cover.hideFlags=HideFlags.DontSave;
            }
            var bounds=field?new Rect(0,0,box.rect.width,box.rect.height):
                new Rect(-8,-8,box.rect.width+16,box.rect.height+16);
            var leather=Panel(box,"Binding",bounds,new Color(.91f,.93f,.98f)).GetComponent<Image>();
            leather.raycastTarget=false;leather.sprite=cover;leather.type=Image.Type.Sliced;
            leather.pixelsPerUnitMultiplier=field?5.1f:box.rect.width>1000?2.75f:3.65f;
            if(field)Fill(leather.rectTransform);
            leather.transform.SetAsFirstSibling();
            var shadow=leather.gameObject.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(3,-6);
            shadow.effectColor=new Color(0,0,0,.6f);
        }

        void TitleRule(Transform parent,float x,float y,float width)
        {
            var rule=Rect(parent,"Rule",new Rect(x,y-1,width,2));
            Mount(rule,Metalwork.Style.Rule);
        }

        void DressCommand(Button button,Rect bounds,bool primary=false)
        {
            var panel=(RectTransform)button.transform;
            var label=panel.GetComponentInChildren<FrontierInterfaceText>();
            var image=button.GetComponent<Image>();
            button.targetGraphic=image;
            image.color=primary?new Color(.56f,.133f,.072f,.98f):new Color(.148f,.24f,.33f,.44f);
            var trim=Mount(panel,primary?Metalwork.Style.Standard:Metalwork.Style.Band);
            trim.transform.SetAsFirstSibling();
            var tint=button.colors;
            tint.highlightedColor=new Color(1.7f,1.55f,1.24f,1);
            tint.selectedColor=new Color(1.38f,1.3f,1.12f,1);
            tint.pressedColor=new Color(.82f,.78f,.74f);
            tint.disabledColor=new Color(.42f,.5f,.61f,.52f);
            tint.fadeDuration=.13f;
            button.colors=tint;
            label.color=button.interactable?ink:new Color(.66f,.69f,.72f);
            if(bounds.height>=36)
            {
                label.alignment=TextAnchor.MiddleLeft;
                Position(label.rectTransform,13,3,bounds.width-26,bounds.height-6);
            }
            if(primary)
            {
                label.color=MenuText;
                label.alignment=TextAnchor.MiddleCenter;
                label.fontStyle=FontStyle.Bold;
            }
        }
    }

    // All edges, grooves and corner pins on a fitting share a single mesh.
    // No hit areas, no per-frame rebuilds and no dependence on texture scaling.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class Metalwork : MaskableGraphic
    {
        internal enum Style { Hairline, Case, Band, Standard, Rule, Ribbon }
        internal Style finish;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box=rectTransform.rect;
            float w=box.width,h=box.height;
            if(w<1||h<1)return;
            Color bright=new Color(1f,.83f,.51f,.94f), metal=new Color(.82f,.6f,.29f,.86f);
            Color groove=new Color(.02f,.012f,.01f,.86f),transparent=new Color(.94f,.66f,.26f,0);
            void Quad(float x,float y,float width,float height,Color left,Color right)
            {
                int i=mesh.currentVertCount;
                float x0=x+box.xMin,x1=x0+width,y0=y+box.yMin,y1=y0+height;
                mesh.AddVert(new Vector3(x0,y0),left,Vector2.zero);
                mesh.AddVert(new Vector3(x0,y1),left,Vector2.up);
                mesh.AddVert(new Vector3(x1,y1),right,Vector2.one);
                mesh.AddVert(new Vector3(x1,y0),right,Vector2.right);
                mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
            }
            void Bar(float x,float y,float width,float height,Color c)=>Quad(x,y,width,height,c,c);
            void Burnish(float y,float thickness,Color mid)
            {
                Quad(0,y,w*.5f,thickness,transparent,mid);
                Quad(w*.5f,y,w*.5f,thickness,mid,transparent);
            }
            if(finish==Style.Rule){Burnish(.5f,1.15f,metal);return;}
            if(finish==Style.Ribbon)
            {
                var red=new Color(.55f,.08f,.035f,.86f);
                var edge=new Color(.41f,.06f,.02f,0);
                Quad(0,0,.49f*w,h,edge,red);Quad(.49f*w,0,.51f*w,h,red,edge);
                Burnish(h-1,1,bright);Burnish(0,1,metal);
                return;
            }
            if(finish==Style.Band)
            {
                Quad(0,0,w,1,new Color(.86f,.69f,.42f,.47f),transparent);
                Quad(0,h-1,w,1,new Color(.9f,.94f,1,.14f),Color.clear);
                return;
            }
            Bar(0,h-1,w,1,bright);Bar(0,0,w,1,metal);
            Bar(0,0,1,h,metal);Bar(w-1,0,1,h,metal);
            if(finish==Style.Hairline||h<15||w<15)return;
            Bar(1,h-3,w-2,2,groove);Bar(1,1,w-2,1,groove);
            Bar(1,2,1,h-4,groove);Bar(w-2,2,1,h-4,groove);
            Burnish(h-4,1,metal);Burnish(2,1,metal);
            float reach=Mathf.Min(24,Mathf.Min(w,h)*.23f);
            for(int corner=0;corner<4;corner++)
            {
                bool left=corner%2==0,bottom=corner<2;
                float x=left?3:w-3,y=bottom?3:h-3;
                float dx=left?1:-1,dy=bottom?1:-1;
                Bar(x,y,reach*dx,dy,metal);Bar(x,y,dx,reach*dy,metal);
                Bar(x,y,dx*3,dy*3,bright);
                Bar(x+dx*5,y+dy*5,dx*1.5f,dy*1.5f,metal);
                if(reach<20)continue;
                for(int tick=1;tick<=3;tick++)
                {
                    float along=reach+tick*5;
                    Bar(x+dx*along,y,dx,dy*(tick==2?5:2),metal);
                    Bar(x,y+dy*along,dx*(tick==2?5:2),dy,metal);
                }
            }
        }
    }
}
