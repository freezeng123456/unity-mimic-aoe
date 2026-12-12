using System;
using UnityEngine;

namespace Frontier
{
    public enum FolwarkCharter { Mixed, Grain, Remount, Pasture }

    public partial class World
    {
        public const string Poland="poland";
        public const string PolishFolwark="pl_folwark";
        public const string PolishSejm="pl_sejm";
        public const string PolishHetman="pl_hetman";
        public const string PolishLancer="pl_winged_lancer";
        public const string PolishBorderHorse="pl_border_horse";
        public const string PolishMarksman="pl_foot_rifle";
        public static readonly Cost FolwarkCharterCost=new Cost(0,65,20);
        const float LanceRun=5.5f, LanceCooldown=15f;
        const float MaxLanceGap=1.25f;

        public string FolwarkCharterReason(int player,EntityState estate,FolwarkCharter charter)
        {
            var owner=P(player);
            if(owner?.civilization!=Poland||estate?.def.id!=PolishFolwark||estate.owner!=player||
                !estate.Alive||!estate.Complete)return "Select your completed Folwark";
            if(owner.age<2)return "Requires age II";
            if(charter is not (FolwarkCharter.Grain or FolwarkCharter.Remount or FolwarkCharter.Pasture))return "Choose a charter";
            if(estate.folwarkCharter==charter)return "Already chartered";
            if(estate.queue.Count>0)return "Wait for the training queue";
            return CanAfford(player,FolwarkCharterCost)?"":"Need "+FolwarkCharterCost;
        }

        private CommandResult SetFolwarkCharter(GameCommand command,EntityState estate)
        {
            var charter=(FolwarkCharter)command.index;
            var reason=FolwarkCharterReason(command.player,estate,charter);
            if(reason!="")return CommandResult.Fail(reason);
            Pay(command.player,FolwarkCharterCost,estate.id,"Folwark: "+charter);
            if(Players[estate.owner].tradition.site==estate.id&&charter!=FolwarkCharter.Remount)
                ReleaseTraditionSite(Players[estate.owner]);
            estate.folwarkCharter=charter;
            Emit("FolwarkChartered",estate.owner,estate.id,charter.ToString());
            return CommandResult.Ok("Chartered: "+charter);
        }

        public static ResourceKind SejmResource(EntityState site)=>
            site==null?ResourceKind.None:site.tradeMode==ResourceKind.None?ResourceKind.Food:site.tradeMode;

        public float SejmPolicyRate(int player)
        {
            if(P(player)?.civilization!=Poland||!IsPlayerActive(player))return 0;
            int settlers=0;
            foreach(var actor in Entities)
                if(actor.owner==player&&actor.Alive&&actor.Worker&&++settlers>=32)break;
            return settlers*(Players[player].technologies.Contains("pl_commons_levy")?.0875f:.07f);
        }

        private CommandResult SetSejmPolicy(GameCommand command,EntityState site)
        {
            if(P(command.player)?.civilization!=Poland||!site.Alive||!site.Complete||site.owner!=command.player)
                return CommandResult.Fail("Select your completed Sejm");
            var resource=(ResourceKind)command.index;
            if(resource is not (ResourceKind.Food or ResourceKind.Wood or ResourceKind.Coin))
                return CommandResult.Fail("Choose a resource policy");
            if(SejmResource(site)!=resource)
            {
                FlushGather(site.id);
                site.tradeMode=resource;
                Emit("SejmPolicyChanged",site.owner,site.id,resource.ToString());
            }
            return CommandResult.Ok("Sejm policy: "+resource);
        }

        private void RecordLancerStride(EntityState unit,Vector2 next)
        {
            float stride=Vector2.Distance(unit.position,next);
            if(stride<=.01f)return;
            if(Time-unit.polishLastStride>.45f)unit.polishRun=0;
            unit.polishRun=Mathf.Min(LanceRun,unit.polishRun+stride);
            unit.polishLastStride=Time;
        }

        private bool PolishLanceReady(EntityState lancer,EntityState target,DamageKind kind)=>
            lancer.def.id==PolishLancer&&kind==DamageKind.Melee&&target.def.kind==EntityKind.Unit&&
            Time>=lancer.polishChargeReadyAt&&lancer.polishRun>=LanceRun&&Time-lancer.polishLastStride<=MaxLanceGap;

        private void ResolvePolishLance(EntityState lancer,EntityState target,Vector2 impact,float damage)
        {
            lancer.polishChargeReadyAt=Time+LanceCooldown;
            lancer.polishRun=0;
            var line=(impact-lancer.position).normalized;
            EntityState nearest=null;
            float nearestDistance=2.8f;
            foreach(var other in Nearby(impact,3.1f))
            {
                if(other.id==target.id||other.garrisonedIn!=0||other.def.kind!=EntityKind.Unit||other.def.waterborne||
                    !IsHostileTarget(lancer.owner,other)||!Observes075(lancer,other))continue;
                var offset=other.position-impact;
                float along=Vector2.Dot(offset,line);
                if(along<=.12f||along>=nearestDistance||(offset-line*along).sqrMagnitude>.85f*.85f)continue;
                nearest=other;
                nearestDistance=along;
            }
            if(nearest!=null)ApplyDamage(nearest,damage*.42f,DamageKind.Melee,lancer.owner,lancer.id);
            Emit("WingedLanceImpact",lancer.owner,lancer.id,"Lance charge",damage, target.id,impact);
        }

        private static void ValidatePolishSite(WorldSnapshot snapshot,EntityState site,string definition,Action<bool,string> require)
        {
            var owner=site.owner>=0?snapshot.players[site.owner].state:null;
            require(site.folwarkCharter==FolwarkCharter.Mixed||
                definition==PolishFolwark&&owner?.civilization==Poland&&owner.age>=2&&site.Complete&&
                site.folwarkCharter is FolwarkCharter.Grain or FolwarkCharter.Remount or FolwarkCharter.Pasture,"Folwark charter");
            require(SnapshotCodec.Finite(site.polishPigFedSeconds)&&site.polishPigFedSeconds>=0&&
                site.polishPigFedSeconds<=PolishPigMaturity&&
                (site.polishPigFedSeconds==0||definition==PolishPig&&owner?.civilization==Poland),"Pasture feeding progress");
            if(definition==PolishSejm)require((snapshot.hasScenarioDocument||owner?.civilization==Poland)&&
                site.tradeMode is ResourceKind.None or ResourceKind.Food or ResourceKind.Wood or ResourceKind.Coin,"Sejm ownership and policy");
            require(SnapshotCodec.Finite(site.polishRun)&&site.polishRun>=0&&site.polishRun<=LanceRun&&
                SnapshotCodec.Finite(site.polishLastStride)&&site.polishLastStride>=0&&site.polishLastStride<=snapshot.time+.01f&&
                SnapshotCodec.Finite(site.polishChargeReadyAt)&&site.polishChargeReadyAt>=0&&site.polishChargeReadyAt<=snapshot.time+LanceCooldown+.01f&&
                (definition==PolishLancer||site.polishRun==0&&site.polishLastStride==0&&site.polishChargeReadyAt==0),"Lance approach and recovery");
        }
    }
}
