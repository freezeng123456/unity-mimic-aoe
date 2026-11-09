using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed class DojoDrillDef
    {
        public readonly string unit;
        public readonly int count;
        public readonly float seconds;

        internal DojoDrillDef(string unit,int count,float seconds)
        {this.unit=unit;this.count=count;this.seconds=seconds;}
    }

    public partial class World
    {
        public const string Dojo="dojo",DojoRickshaw="dojo_rickshaw";
        public const string RenpeikanDojoCard="japanese_renpeikan_dojo_3",GenbukanDojoCard="japanese_genbukan_dojo_3";
        private const string DojoDrillJobKind="DojoDrill",DojoDrillPaused="paused";
        private const int DojoLimit=2;

        public static readonly IReadOnlyList<DojoDrillDef> DojoDrills=Array.AsReadOnly(new[]
        {
            new DojoDrillDef("yumi",5,134),
            new DojoDrillDef("ashigaru",5,148),
            new DojoDrillDef("samurai",3,154),
            new DojoDrillDef("naginata",3,154),
            new DojoDrillDef(Yabusame,3,170)
        });

        private static DojoDrillDef GetDojoDrill(string id)
        {
            foreach(var drill in DojoDrills)if(drill.unit==id)return drill;
            return null;
        }

        public string DojoRickshawDeploymentReason(int player,Vector2 point,int wagonId)
        {
            var wagon=Get(wagonId);
            if(wagon?.def.id!=DojoRickshaw||wagon.owner!=player||!CanConstruct(wagon,Dojo)||Players[player].age<3)
                return "Select your Fortress Age Dojo Rickshaw";
            if(!SnapshotCodec.Finite(point))return "Invalid Dojo site";
            int count=0;
            foreach(var building in Entities)
                if(building.Alive&&building.owner==player&&building.def.id==Dojo&&++count>=DojoLimit)
                    return "Dojo limit reached";
            string reason=CanBuild(player,Dojo,point,costCovered:true);
            return reason!=""?reason:WagonSiteReservationReason(player,point,wagonId,Dojo,OrderKind.DeployDojo);
        }

        private CommandResult BeginDojoDeployment(GameCommand command)
        {
            foreach(int actor in command.actors??Array.Empty<int>())
            {
                var wagon=Get(actor);
                if(wagon?.def.id==DojoRickshaw&&wagon.owner==command.player&&CanConstruct(wagon,Dojo))
                    return BeginWagonDeployment(command,wagon,Dojo,OrderKind.DeployDojo);
            }
            return CommandResult.Fail("Select a delivered Dojo Rickshaw");
        }

        public static ProductionJob DojoDrillJob(EntityState dojo)=>
            dojo?.def.id==Dojo&&dojo.queue.Count==1&&dojo.queue[0].kind==DojoDrillJobKind?dojo.queue[0]:null;

        public static bool DojoPaused(EntityState dojo)=>DojoDrillJob(dojo)?.choice==DojoDrillPaused;

        public string DojoModeReason(int player,EntityState dojo,string item)
        {
            if(!IsPlayerActive(player)||Players[player].civilization!=Japanese||Players[player].age<3||
                dojo?.def.id!=Dojo||dojo.owner!=player||!dojo.Alive||!dojo.Complete)
                return "Select your completed Dojo in the Fortress Age";
            if(string.IsNullOrEmpty(item))return DojoDrillJob(dojo)!=null?"":"Choose a Dojo formation first";
            var drill=GetDojoDrill(item);
            return drill!=null&&EntityAvailable(player,MeijiOutputDefinition(player,Rules.Entity(drill.unit)))?
                "":"Choose an available Dojo formation";
        }

        private CommandResult SetDojoMode(GameCommand command)
        {
            var dojo=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=DojoModeReason(command.player,dojo,command.item);
            if(reason!="")return CommandResult.Fail(reason);
            var current=DojoDrillJob(dojo);
            if(string.IsNullOrEmpty(command.item))
            {
                current.choice=DojoPaused(dojo)?"":DojoDrillPaused;
                dojo.status=DojoPaused(dojo)?"Dojo training paused":"Dojo training";
                Emit("DojoTrainingToggled",dojo.owner,dojo.id,dojo.status);
                return CommandResult.Ok(dojo.status);
            }
            if(current?.item==command.item)current.choice="";
            else
            {
                var drill=GetDojoDrill(command.item);
                dojo.queue.Clear();
                dojo.queue.Add(new ProductionJob{kind=DojoDrillJobKind,item=drill.unit,count=drill.count,duration=drill.seconds});
                Emit("DojoFormationSelected",dojo.owner,dojo.id,drill.unit,drill.count);
            }
            dojo.status="Dojo training";
            return CommandResult.Ok(dojo.status);
        }

        private void TickDojoDrill(EntityState dojo,ProductionJob job,float dt)
        {
            if(job.choice==DojoDrillPaused)return;
            job.elapsed=Mathf.Min(job.duration,job.elapsed+dt);
            if(job.elapsed<job.duration)return;
            var unit=MeijiOutputDefinition(dojo.owner,Rules.Entity(job.item));
            if(!EntityAvailable(dojo.owner,unit)){dojo.status="Dojo formation unavailable";return;}
            var state=Players[dojo.owner];
            if(state.usedPopulation+state.reservedPopulation+unit.population*job.count>Mathf.Min(state.populationCap,Rules.populationLimit))
            {dojo.status="Dojo waiting for housing";return;}
            if(!FindSpawnPositions(dojo,job.count,unit,out var points))
            {dojo.status="Dojo exit blocked";return;}
            var produced=new List<EntityState>();
            foreach(var point in points)
            {
                var recruit=Spawn(unit.id,dojo.owner,point);produced.Add(recruit);state.trained++;
                Emit("UnitTrained",dojo.owner,dojo.id,unit.id,1,recruit.id);
            }
            AssignProducerRally(dojo,produced);
            job.elapsed=0;
            dojo.status="Dojo training";
            Emit("DojoBatchArrived",dojo.owner,dojo.id,unit.id,job.count);
        }
    }
}
