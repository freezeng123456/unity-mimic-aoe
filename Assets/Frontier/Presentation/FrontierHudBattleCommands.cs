using System;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private const float CommandSize=45,CommandPitch=50;
        private RectTransform commandFrame;
        private Text commandOverflow;

        private Button AddCompactCommand(int index,string title,Action click,string description,bool available,EntityDef portraitEntity=null)
        {
            string caption=DynamicBindingLabel(title);
            var button=Button(actionPanel,caption,new Rect(index%ActionColumns*CommandPitch,index/ActionColumns*CommandPitch,CommandSize,CommandSize),click,
                caption+(string.IsNullOrEmpty(description)?"":"\n"+description),available);
            button.GetComponent<Image>().color=new Color(.19f,.16f,.105f);
            var edge=button.gameObject.AddComponent<Outline>();edge.effectDistance=new Vector2(1,-1);
            edge.effectColor=available?new Color(.55f,.45f,.26f,.75f):new Color(.28f,.26f,.22f,.6f);
            // Retain the accessible action name for UI inspection; only the icon is drawn.
            button.GetComponentInChildren<Text>().enabled=false;
            var glyph=Rect(button.transform,"Command icon",new Rect(8,5,29,29)).gameObject.AddComponent<BattleCommandIcon>();
            glyph.raycastTarget=false;glyph.Symbol=CommandSymbol(caption);glyph.color=available?new Color(.88f,.79f,.57f):new Color(.41f,.40f,.34f);
            portraitEntity=portraitEntity??ProductionPortrait(caption);
            if(portraitEntity!=null)
                BindEntityPortrait(AddEntityPortrait(button.transform,new Rect(2,2,41,41),glyph),portraitEntity,game.ObserverPlayer,available);
            int left=caption.IndexOf('['),right=caption.IndexOf(']');
            string key=left>=0&&right>left?caption.Substring(left+1,right-left-1):"";
            if(key.Length>0&&key.Length<=5&&key!="ON"&&key!="OFF")
            {
                var keyLabel=Label(button.transform,key,new Rect(4,30,37,13),10,available?ink:muted);
                keyLabel.alignment=TextAnchor.LowerRight;
            }
            if(caption.Contains("\n"))
            {
                string name=caption.Split('\n')[0];
                string initials="";
                foreach(string word in name.Split(' '))if(word.Length>0&&char.IsLetter(word[0])&&initials.Length<2)initials+=char.ToUpperInvariant(word[0]);
                var item=Label(button.transform,initials,new Rect(4,30,27,13),10,available?ink:muted);item.alignment=TextAnchor.LowerLeft;
            }
            ResizeActionContent(index+1);
            return button;
        }

        private BattleCommandIcon.Glyph CommandSymbol(string caption)
        {
            if(caption.EndsWith("\nRESEARCH",StringComparison.Ordinal))
            {
                string name=caption.Split('\n')[0];
                foreach(var technology in game.Rules.techs)
                    if(technology.name==name)return ResearchSymbol(technology);
            }
            string text=caption.ToUpperInvariant();
            if(text.StartsWith("BACK")||text.StartsWith("PREVIOUS"))return BattleCommandIcon.Glyph.Back;
            if(text.StartsWith("NEXT"))return BattleCommandIcon.Glyph.Next;
            if(text.StartsWith("ATTACK MOVE"))return BattleCommandIcon.Glyph.Attack;
            if(text.StartsWith("PATROL"))return BattleCommandIcon.Glyph.Patrol;
            if(text.StartsWith("STOP"))return BattleCommandIcon.Glyph.Stop;
            if(text.StartsWith("FORMATION:"))
                return game.Controls.Formation switch
                {
                    MovementFormation.Line=>BattleCommandIcon.Glyph.LineFormation,
                    MovementFormation.Loose=>BattleCommandIcon.Glyph.LooseFormation,
                    MovementFormation.Column=>BattleCommandIcon.Glyph.ColumnFormation,
                    MovementFormation.Flank=>BattleCommandIcon.Glyph.FlankFormation,
                    MovementFormation.Square=>BattleCommandIcon.Glyph.SquareFormation,
                    MovementFormation.Ring=>BattleCommandIcon.Glyph.RingFormation,
                    _=>BattleCommandIcon.Glyph.Group
                };
            if(text.StartsWith("HOLD")||text.Contains("SHIELD"))return BattleCommandIcon.Glyph.Shield;
            if(text.StartsWith("FOCUS")||text.Contains("SCOUT")||text.Contains("SPYGLASS"))return BattleCommandIcon.Glyph.Focus;
            if(text.StartsWith("BUILD")||text.StartsWith("DEPLOY")||text.StartsWith("REPAIR"))return BattleCommandIcon.Glyph.Hammer;
            if(text.Contains("DISBAND")||text.Contains("RETIRE")||text.Contains("CANCEL"))return BattleCommandIcon.Glyph.Cancel;
            if(text.Contains("GARRISON")||text.Contains("SETTLEMENT"))return BattleCommandIcon.Glyph.Fort;
            if(text=="RAM")return BattleCommandIcon.Glyph.Attack;
            if(text=="ROUNDEL"||text=="COASTAL BOMBARDMENT"||text=="BROADSIDE")return BattleCommandIcon.Glyph.Cannon;
            if(text=="FULL STEAM")return BattleCommandIcon.Glyph.Ship;
            if(text.Contains("SHIP")||text.Contains("BOARD")||text.Contains("UNLOAD")||text.Contains("PASSENGER"))return BattleCommandIcon.Glyph.Ship;
            if(text.Contains("GROUP")||text.Contains("BATCH"))return BattleCommandIcon.Glyph.Group;
            if(text.StartsWith("PALISADE")||text.EndsWith(" GATE",StringComparison.Ordinal))return BattleCommandIcon.Glyph.Fort;
            if(text.StartsWith("SUPPLY CONTRACTS"))return BattleCommandIcon.Glyph.Book;
            if(text.StartsWith("DETAILS"))return BattleCommandIcon.Glyph.Info;
            if(text.Contains("MELEE")||text.StartsWith("SÜRAT ASSAULT"))return BattleCommandIcon.Glyph.Sword;
            if(text.Contains("RANGED")||text.StartsWith("FUSILIER STANCE"))return BattleCommandIcon.Glyph.Rifle;
            if(text.Contains("HEAL"))return BattleCommandIcon.Glyph.Heal;
            if(text.Contains("AGE")||text.Contains("REVOLUTION"))return BattleCommandIcon.Glyph.Age;
            if(text.Contains("TECH")||text.Contains("RESEARCH"))return BattleCommandIcon.Glyph.Book;
            foreach(var unit in game.Rules.entities)
            {
                if(!caption.StartsWith(unit.name,StringComparison.OrdinalIgnoreCase))continue;
                if(unit.kind==EntityKind.Building)return BattleCommandIcon.Glyph.Fort;
                if((unit.tags&Tags.Naval)!=0)return BattleCommandIcon.Glyph.Ship;
                string identity=unit.id.ToLowerInvariant();
                if(identity.Contains("caval")||identity.Contains("cuirass")||identity.Contains("hussar")||identity.Contains("ruyter")||identity.Contains("rider"))return BattleCommandIcon.Glyph.Horse;
                if(identity.Contains("cannon")||identity.Contains("artillery")||identity.Contains("falconet")||identity.Contains("mortar"))return BattleCommandIcon.Glyph.Cannon;
                return BattleCommandIcon.Glyph.Person;
            }
            return BattleCommandIcon.Glyph.Book;
        }

        private static BattleCommandIcon.Glyph ResearchSymbol(TechDef technology)
        {
            if(technology.id==World.ReservoirGardens)return BattleCommandIcon.Glyph.Hammer;
            if(technology.id==World.RelayCouriers)return BattleCommandIcon.Glyph.Group;
            if(technology.id==World.RoadStations)return BattleCommandIcon.Glyph.Patrol;
            if(technology.id==World.SovnyaDrill)return BattleCommandIcon.Glyph.Sword;
            if(technology.id==World.ServiceRetinues)return BattleCommandIcon.Glyph.Horse;
            if(technology.attack>0)return BattleCommandIcon.Glyph.Sword;
            if(technology.health>0)return BattleCommandIcon.Glyph.Shield;
            if(technology.gather>0||technology.bankIncome>0||technology.factoryIncome>0)return BattleCommandIcon.Glyph.Hammer;
            if(technology.speed>0||technology.trainSpeed>0)return BattleCommandIcon.Glyph.Next;
            if(technology.healing>0||technology.healerTrainSpeed>0)return BattleCommandIcon.Glyph.Heal;
            if(technology.bankLimit>0||technology.buildSpeed>0)return BattleCommandIcon.Glyph.Fort;
            return BattleCommandIcon.Glyph.Book;
        }
    }

    // Original vector pictograms keep the small command tiles sharp at every HUD scale.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BattleCommandIcon : MaskableGraphic
    {
        public enum Glyph { Attack,Stop,Shield,Focus,Hammer,Cancel,Fort,Ship,Group,Info,Sword,Rifle,Heal,Age,Book,Person,Horse,Cannon,Back,Next,LineFormation,LooseFormation,ColumnFormation,Patrol,FlankFormation,SquareFormation,RingFormation }
        public Glyph Symbol;
        private VertexHelper mesh;
        private Color? drawingTint;
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            mesh=helper;mesh.Clear();
            switch(Symbol)
            {
                case Glyph.Back: Line(5,16,28,16,3);Line(5,16,15,26,3);Line(5,16,15,6,3);break;
                case Glyph.Next: Line(4,16,27,16,3);Line(27,16,17,26,3);Line(27,16,17,6,3);break;
                case Glyph.Attack: Line(4,5,27,27,3);Line(16,27,27,27,3);Line(27,16,27,27,3);Ring(10,12,7,1.8f);break;
                case Glyph.Patrol:
                    Line(6,11,6,23,2.5f);Line(6,23,23,23,2.5f);Line(23,23,18,28,2.5f);Line(23,23,18,18,2.5f);
                    Line(26,21,26,9,2.5f);Line(26,9,9,9,2.5f);Line(9,9,14,14,2.5f);Line(9,9,14,4,2.5f);break;
                case Glyph.Stop: Quad(7,7,18,18);break;
                case Glyph.Shield: Poly(6,26,16,29,26,26,24,13,16,4,8,13);Line(16,24,16,11,2,new Color(.20f,.16f,.09f));break;
                case Glyph.Focus: Ring(16,16,8,2);Line(16,3,16,10,2);Line(16,22,16,29,2);Line(3,16,10,16,2);Line(22,16,29,16,2);break;
                case Glyph.Hammer: Line(9,5,23,25,5);Poly(10,25,15,30,28,21,24,16);break;
                case Glyph.Cancel: Line(7,7,25,25,3);Line(7,25,25,7,3);break;
                case Glyph.Fort: Quad(5,5,22,17);Quad(5,22,5,6);Quad(14,22,5,6);Quad(23,22,4,6);Quad(13,5,6,10,new Color(.20f,.16f,.09f));break;
                case Glyph.Ship: Poly(3,10,29,10,23,4,9,4);Line(16,12,16,29,2);Poly(18,28,28,14,18,14);Poly(13,25,6,14,13,14);break;
                case Glyph.Group: Person(9,15,.6f);Person(23,15,.6f);Person(16,9,.8f);break;
                case Glyph.LineFormation:
                    for(int i=0;i<4;i++){Quad(3+i*7,18,5,5);Quad(3+i*7,9,5,5);}
                    break;
                case Glyph.LooseFormation:
                    Quad(3,22,5,5);Quad(23,22,5,5);Quad(13,14,5,5);Quad(3,5,5,5);Quad(23,5,5,5);
                    break;
                case Glyph.ColumnFormation:
                    for(int i=0;i<4;i++)Quad(13,3+i*7,6,5);
                    break;
                case Glyph.FlankFormation:
                    for(int i=0;i<3;i++){Quad(4+2*i,5+8*i,4,5);Quad(24-2*i,5+8*i,4,5);}
                    break;
                case Glyph.SquareFormation:
                    for(int i=0;i<2;i++)for(int j=0;j<2;j++)Quad(6+14*i,6+14*j,5,5);
                    Quad(14,14,4,4);
                    break;
                case Glyph.RingFormation:
                    Ring(16,16,10,2);Quad(14,14,4,4);break;
                case Glyph.Info: Ring(16,16,13,1.8f);Quad(14,7,4,13);Quad(14,23,4,4);break;
                case Glyph.Sword: Poly(8,8,23,29,28,30,28,25,11,6);Line(5,13,17,3,3);Line(4,3,9,8,3);break;
                case Glyph.Rifle: Line(6,7,27,27,3);Line(6,6,13,11,6);Line(13,14,18,10,2);break;
                case Glyph.Heal: Quad(12,3,8,26);Quad(3,12,26,8);break;
                case Glyph.Age: Line(8,6,8,25,3);Line(16,6,16,25,3);Line(24,6,24,25,3);Line(5,27,27,27,2);Line(5,4,27,4,2);break;
                case Glyph.Book: Poly(3,6,14,4,14,25,3,28);Poly(18,4,29,6,29,28,18,25);break;
                case Glyph.Horse: Poly(4,5,7,14,13,18,12,25,20,29,26,22,27,15,20,15,21,5);Line(8,5,25,5,3);break;
                case Glyph.Cannon: Ring(11,9,6,2.5f);Line(7,17,28,25,7);Line(15,9,28,5,3);break;
                default: Person(16,5,1);break;
            }
        }
        private void Person(float x,float y,float scale)
        {Ring(x,y+20*scale,4*scale,3*scale);Line(x,y+14*scale,x,y+5*scale,8*scale);Line(x-4*scale,y,x+4*scale,y,2*scale);}
        private Vector2 P(float x,float y)=>new Vector2(rectTransform.rect.xMin+x/32*rectTransform.rect.width,rectTransform.rect.yMin+y/32*rectTransform.rect.height);
        private void Poly(params float[] points)
        {
            int start=mesh.currentVertCount;
            for(int i=0;i<points.Length;i+=2)mesh.AddVert(P(points[i],points[i+1]),drawingTint??color,Vector2.zero);
            for(int i=1;i<points.Length/2-1;i++)mesh.AddTriangle(start,start+i,start+i+1);
        }
        private void Quad(float x,float y,float w,float h,Color? tint=null)
        {var saved=drawingTint;drawingTint=tint??drawingTint;Poly(x,y,x+w,y,x+w,y+h,x,y+h);drawingTint=saved;}
        private void Line(float ax,float ay,float bx,float by,float width,Color? tint=null)
        {
            var delta=new Vector2(bx-ax,by-ay).normalized;var n=new Vector2(-delta.y,delta.x)*width*.5f;
            var saved=drawingTint;drawingTint=tint??drawingTint;
            Poly(ax+n.x,ay+n.y,bx+n.x,by+n.y,bx-n.x,by-n.y,ax-n.x,ay-n.y);drawingTint=saved;
        }
        private void Ring(float x,float y,float radius,float thickness)
        {
            for(int i=0;i<24;i++)
            {float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;Line(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius,x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*radius,thickness);}
        }
    }
}
