using System;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private Text homeDestination108;

        private static string InformersSummary108(World world,int player)
        {
            float active=world.InformersActiveRemaining(player),cooldown=world.InformersCooldownRemaining(player);
            if(active>0)return "Informers: enemy sight shared · "+Mathf.CeilToInt(active)+"s left";
            return cooldown>0?"Informers: "+Mathf.CeilToInt(cooldown)+"s cooldown":"Informers ready";
        }

        private static string LandShipmentDestination108(World world,int player)
        {
            var receiver=world.LandShipmentDaimyo(player);
            string destination=receiver==null?"LAND SHIPMENTS · HOME":"LAND SHIPMENTS · "+receiver.def.name.ToUpperInvariant()+" #"+receiver.id;
            float bonus=world.ConsulateShipmentRate(player)-1;
            return bonus>0?destination+$"  ·  SPANISH RELATIONS +{bonus:P0} SHIPMENT SPEED":destination;
        }

        private static string DaimyoSummary108(World world,EntityState daimyo)
        {
            string summary=$"Command aura: +{World.DaimyoAuraBonus:P0} attack within {World.DaimyoAuraRadius:0.#}";
            if(world.LandShipmentDaimyo(daimyo.owner)==daimyo)summary+="\nReceiving Edo land shipments";
            return summary;
        }

        private void AddInformersAction108(EntityState wonder,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            string reason=world.InformersReason(player,wonder);
            string tooltip="Share the enemy team's current vision with your allies for "+World.InformersDuration+
                "s. Cooldown: "+World.InformersCooldown+"s.";
            add("INFORMERS\n"+ShortCost(World.InformersCost),()=>{
                SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.Informers,actors=new[]{wonder.id}});
                InvalidateActions();
            },tooltip+"\n"+reason,reason=="");
        }

        private void AddDaimyoActions108(EntityState daimyo,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            add("RECRUIT TROOPS",()=>ShowDaimyoRecruitment108(daimyo),
                "Pay for Japanese infantry or cavalry. Recruits arrive next to the Daimyo.",world.IsDaimyo(daimyo));
            if(world.IndependenceActive)return;
            bool active=world.LandShipmentDaimyo(player)==daimyo;
            string reason=world.DaimyoShipmentReason(player,daimyo);
            string tooltip=active?"Return land shipments to your home settlement."
                :"Send Edo land troops and supply crates to this Daimyo. Naval shipments still arrive at a harbor.";
            add(active?"RESET LAND DROP-OFF":"RECEIVE LAND SHIPMENTS",()=>{
                SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.SetShipmentReceiver,
                    actors=new[]{daimyo.id},index=active?0:1});
                InvalidateActions();
            },tooltip+"\n"+reason,active||reason=="");
        }

        private void ShowDaimyoRecruitment108(EntityState daimyo)
        {
            var world=game.World;
            if(!game.CanSubmitOrders||!world.IsDaimyo(daimyo)){CloseModal();return;}
            int player=game.LocalPlayerSlot;
            var box=Modal(daimyo.def.name.ToUpperInvariant()+" · FIELD RECRUITMENT",445);
            Label(box,"Paid recruits appear in open ground beside the Daimyo.",new Rect(25,78,820,43),20,muted);
            int row=0;
            foreach(var unit in game.Rules.entities)
            {
                int age=world.MinimumTrainingAge(player,unit,daimyo.def.id);
                if(age==int.MaxValue||!world.EntityAvailable(player,unit))continue;
                int count=batchTraining?Mathf.Max(1,unit.batch):1;
                string reason=world.ProductionReason(player,daimyo,unit.id,false,count);
                Button(box,$"{unit.name} ×{count} · AGE {age}\n{ShortCost(world.UnitCost(player,unit)*count)} · {unit.population*count} POP\n{(reason==""?unit.description:reason)}",
                    new Rect(25+(row%2)*414,125+(row/2)*113,400,104),()=>{
                        SubmitModalCommand(new GameCommand{player=player,kind=CommandKind.Train,actors=new[]{daimyo.id},
                            item=unit.id,count=count},box,_=>ShowDaimyoRecruitment108(world.Get(daimyo.id)));
                    },unit.description,reason=="");
                row++;
            }
            Button(box,batchTraining?"TRAIN: BATCH":"TRAIN: SINGLE",new Rect(25,359,220,53),()=>{
                batchTraining=!batchTraining;ShowDaimyoRecruitment108(daimyo);
            },"Choose one unit or the allowed batch per order.");
            Button(box,"BACK TO FIELD",new Rect(634,359,200,53),CloseModal);
        }
    }
}
