using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        string TraditionLocation(string civ)
        {
            var action=World.TraditionFor(civ);
            var path=World.DevelopmentFor(civ);
            return action==null||path==null?"":"III · "+game.Rules.Entity(path.building).name+" · "+action.name;
        }

        void AddTraditionAction(EntityState selected,int player,ref int index)
        {
            var w=game.World;var owner=w.Players[player];
            var action=World.TraditionFor(owner.civilization);
            if(action==null||w.MaxAge<3)return;
            bool here=World.TraditionBuilding(owner,selected);
            if(!here&&(selected.def.id!="town"||owner.age<3))return;
            var seat=w.TraditionSite(player);
            bool open=selected==seat;
            if(!here)
            {
                // This is a camera shortcut, never a remote purchase.
                var target=seat??w.Entities.Find(e=>World.TraditionBuilding(owner,e)&&w.TraditionReason(player,e)=="")
                    ??w.Entities.Find(e=>World.TraditionBuilding(owner,e));
                string tip=TraditionLocation(owner.civilization)+"\n"+action.description;
                if(target==null)tip+="\nBuild this site first";
                var focus=AddCompactCommand(index++,"Locate civic site",()=>{
                    if(!World.TraditionBuilding(owner,target))return;
                    game.Controls.Focus(target.position);game.Controls.Select(target);InvalidateActions();
                },tip,target!=null,game.Rules.Entity(action.portrait));
                TraditionBadge(focus,"III",seat!=null,false);return;
            }
            var command=w.TraditionCommand(player,selected);
            var reason=w.TraditionReason(player,selected);
            string badge="III",status=owner.age>=3?w.TraditionStatus(selected,out badge):"";
            string mode=action.sustained?(open?(reason==""?"Active · Click to stop":"Active"):seat!=null?"Transfer here":"Click to activate"):
                "Recovery · "+action.cooldown+"s";
            string tipText=mode+"\n"+action.description+(status!=""?"\n"+status:"")+
                (reason!=""&&reason!="Recharging"?"\n"+reason:"");
            var button=AddCompactCommand(index++,action.name,()=>SubmitUiCommand(command,_=>InvalidateActions()),
                tipText,reason==""&&game.CanSubmitOrders,game.Rules.Entity(action.portrait));
            TraditionBadge(button,badge,open,true);
        }

        void TraditionBadge(Button button,string value,bool active,bool local)
        {
            var gold=new Color(.94f,.76f,.39f);
            var trim=active?new Color(.36f,.90f,.72f):gold;
            var rim=button.gameObject.AddComponent<Outline>();
            rim.effectColor=trim;rim.effectDistance=new Vector2(1,-1);
            var mark=Panel(button.transform,"Tradition seal",new Rect(4,4,8,8),trim);
            mark.localRotation=Quaternion.Euler(0,0,45);mark.GetComponent<Image>().raycastTarget=false;
            if(!local||string.IsNullOrEmpty(value))return;
            var band=Panel(button.transform,"Tradition meter",new Rect(6,29,33,14),new Color(.055f,.065f,.061f,.92f));
            band.GetComponent<Image>().raycastTarget=false;
            var label=Label(band,value,new Rect(0,-1,33,15),11,trim);
            label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
        }

        string TraditionUnitNote(World w,EntityState unit)
        {
            if(unit.def.id=="bank"&&w.Players[unit.owner].tradition.debt>0)
                return "\nDebt outstanding · "+Mathf.CeilToInt(w.Players[unit.owner].tradition.debt)+" C";
            if(unit.def.id=="trade_post"&&w.TraditionSite(unit.owner)==unit)
                return "\nPelts stored · "+Mathf.FloorToInt(w.Players[unit.owner].tradition.pelts);
            if(unit.spoils>0)return "\nIn saddlebags · "+unit.spoils.ToString("0")+" C";
            if(unit.returnPost>0)return "\nReturn mail · "+unit.returnPost.ToString("0")+" XP";
            if(w.InWoodlandCover(unit))return "\nForest pickets · Active";
            if(w.FederalLine(unit))return "\nFederal line · Active";
            if(unit.def.id==World.AztecChinampa&&w.CanalFactor(unit)!=1)
                return "\nCanal head · ×"+w.CanalFactor(unit).ToString("0.##");
            return "";
        }
    }
}
