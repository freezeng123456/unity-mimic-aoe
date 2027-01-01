using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        // A call belongs to its settlement. Losing and rebuilding the post does not reset its timer.
        public const float SettlementRecovery=180;

        public static string SupportName(string ally)=>ally switch
        {
            "river_guild"=>"Merchant convoy",
            "highland_covenant"=>"Highland watch",
            "coastal_league"=>"Repair crews",
            "somali_caravans"=>"Route informants",
            "berber_caravans"=>"Camel escort",
            "cedar"=>"Field infirmary",
            "prairie"=>"Bison drive",
            "pontoon"=>"Emergency shoring",
            "sound"=>"Harbor landing",
            "ferry"=>"Ferry patrol",
            _=>""
        };

        public static string SupportDescription(string ally)=>ally switch
        {
            "river_guild"=>"Receive 110 wood and 80 coin in crates at this post.",
            "highland_covenant"=>"Two Highland spear guards join at this post. Requires housing.",
            "coastal_league"=>"Restore 30% health to your damaged ships and artillery.",
            "somali_caravans"=>"Watch every trade settlement for 35 seconds.",
            "berber_caravans"=>"A mounted camel escort joins your army. Requires housing.",
            "cedar"=>"Restore up to 65 health to each wounded soldier within 22 of the post.",
            "prairie"=>"Draw one wild bison to this stop. Either side can hunt it.",
            "pontoon"=>"Repair up to 450 health on each finished building within 24 of the post.",
            "sound"=>"Two Pearl Guards land beside the post. Requires housing.",
            "ferry"=>"Two Ferry Runners reinforce this post. Requires housing.",
            _=>""
        };

        private static (string id,int count) Muster(string ally)=>ally switch
        {
            "highland_covenant"=>("ally_highland_guard",2),
            "berber_caravans"=>("ally_berber_camel",1),
            "prairie"=>(LakotaBison,1),
            "sound"=>("ally_sound_guard",2),
            "ferry"=>("ally_ferry_runner",2),
            _=>("",0)
        };

        private float SupportHealing(string ally,EntityState post,EntityState body)
        {
            if(!body.Alive||body.owner!=post.owner||!body.Complete||body.garrisonedIn!=0)return 0;
            float points=ally switch
            {
                "coastal_league" when body.def.kind==EntityKind.Unit&&
                    (body.def.waterborne||(body.def.tags&Tags.Artillery)!=0)=>MaxHp(body)*.30f,
                "cedar" when body.Military&&body.def.canReceiveHealing&&
                    (post.position-body.position).sqrMagnitude<=22*22=>65,
                "pontoon" when body.def.kind==EntityKind.Building&&
                    (post.position-body.position).sqrMagnitude<=24*24=>450,
                _=>0
            };
            return points<=0?0:Mathf.Max(0,Mathf.Min(points,MaxHp(body)-body.hp));
        }

        private string SettlementSupportReason(NeutralAllianceState state,EntityState post)
        {
            if(SupportName(state.id)=="")return "No support available";
            if(Players[state.owner].age<3)return "Requires age 3";
            if(state.supportReadyAt>Time)return "Support ready in "+Mathf.CeilToInt(state.supportReadyAt-Time)+"s";
            if(state.id is "coastal_league" or "cedar" or "pontoon")
            {
                foreach(var e in Entities)if(SupportHealing(state.id,post,e)>0)return "";
                return "No eligible damaged targets";
            }
            var party=Muster(state.id);
            if(party.count==0||party.id==LakotaBison)return "";
            var unit=Rules.Entity(party.id);var leader=Players[state.owner];
            if(unit==null||!EntityAvailable(state.owner,unit))return "Civilization requirement";
            if(leader.usedPopulation+leader.reservedPopulation+party.count*PopulationCost(state.owner,unit)>leader.populationCap)
                return "Need more housing";
            return UnitLimitReason(state.owner,unit,party.count);
        }

        private CommandResult CallSettlementSupport(NeutralAllianceState state,EntityState post)
        {
            int player=post.owner;
            float amount=0;
            var party=Muster(state.id);
            if(party.count>0)
            {
                var unit=Rules.Entity(party.id);
                if(unit==null||!FindSpawnPositions(post,party.count,unit.radius,out var points,null,0,true))
                    return CommandResult.Fail("No safe ground for reinforcements");
                foreach(var point in points)Spawn(party.id,party.id==LakotaBison?-1:player,point);
                amount=party.count;
            }
            else if(state.id=="river_guild")
            {
                if(!SpawnCrates(player,post.position,new Cost(0,110,80),deliveryReceiver:post,sameLand:true))
                    return CommandResult.Fail("No safe ground for reinforcements");
                amount=190;
            }
            else if(state.id=="somali_caravans")
            {
                Players[player].routeWatchUntil=Time+35;
                RefreshWorldVisibility();
                amount=35;
            }
            else
            {
                foreach(var unit in Entities)
                {
                    float hp=SupportHealing(state.id,post,unit);
                    if(hp>0){unit.hp+=hp;amount+=hp;}
                }
            }
            state.supportReadyAt=Time+SettlementRecovery;
            string message=SupportName(state.id);
            Emit("SettlementSupport",player,state.site,message,amount,post.id);
            return CommandResult.Ok(message);
        }
    }
}
