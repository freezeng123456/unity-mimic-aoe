using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Denmark="denmark";
        public const string DanishCustomsHouse="dk_customs_house";
        public const string DanishRoundChurch="dk_round_church";
        public const string DanishScout="dk_strait_scout";
        public const string DanishStraitGuard="dk_strait_guard";
        public const string DanishFjordRanger="dk_fjord_ranger";
        public const string DanishCutter="dk_patrol_cutter";
        public const string DanishRequisitionJob="DanishSupply";
        public const string DanishTimberOrder="customs_timber";
        public const string DanishGrainOrder="customs_grain";
        public const float DanishSupplySeconds=26;

        private void AddDanishOpeningCustoms()
        {
            if(HasScenario)return;
            foreach(var state in Players)
            {
                if(state.civilization!=Denmark)continue;
                var town=Entities.Find(e=>e.Alive&&e.owner==state.id&&e.def.id=="town");
                if(town==null)continue;
                var towardCenter=(new Vector2(64,64)-town.position).normalized;
                var offset=new Vector2(towardCenter.y,-towardCenter.x)*8;
                Spawn(DanishCustomsHouse,state.id,MapLandPosition(DanishCustomsHouse,town.position+offset,state.id));
            }
        }

        public float DanishDutyPerArrival(int player)
        {
            var p=P(player);
            return p?.civilization!=Denmark?0:30+6*p.age+(p.technologies.Contains("dk_audited_manifests")?12:0);
        }

        private void CollectDanishShipmentDuties(int sender,EntityState receiver)
        {
            foreach(var state in Players)
            {
                if(state.civilization!=Denmark||!IsPlayerActive(state.id)||!AreEnemies(state.id,sender))continue;
                var office=TraditionSite(state.id);
                if(office!=null){InspectCargo(state,office,receiver);continue;}
                var customs=Entities.Find(e=>e.owner==state.id&&e.def.id==DanishCustomsHouse&&e.Alive&&e.Complete);
                if(customs==null)continue;
                Credit(state.id,ResourceKind.Coin,DanishDutyPerArrival(state.id),customs.id,customs.id,"CustomsDuty");
                FlushGather(customs.id);
            }
        }

        public static Cost DanishRequisitionCost(int age)=>new Cost(0,0,60+40*age);
        public static Cost DanishRequisitionCrates(string item,int age)=>item switch
        {
            DanishTimberOrder=>new Cost(0,100+80*age,0),
            DanishGrainOrder=>new Cost(130+100*age,0,0),
            _=>new Cost()
        };

        public string DanishRequisitionReason(int player,EntityState customs,string item)
        {
            var state=P(player);
            if(state?.civilization!=Denmark||customs==null||customs.def.id!=DanishCustomsHouse||
                customs.owner!=player||!customs.Alive||!customs.Complete)return "Select your completed Customs House";
            if(item is not (DanishTimberOrder or DanishGrainOrder))return "Choose timber or grain";
            if(state.danishSupplyAge>=state.age)return "This age's supply order was collected";
            foreach(var site in Entities)
                if(site.Alive&&site.owner==player&&site.def.id==DanishCustomsHouse&&
                    site.queue.Exists(job=>job.kind==DanishRequisitionJob))return "Supplies already in transit";
            if(customs.queue.Count>=6)return "Production queue full";
            var cost=DanishRequisitionCost(state.age);
            return CanAfford(player,cost)?"":"Need "+cost;
        }

        private CommandResult QueueDanishRequisition(GameCommand command,EntityState customs)
        {
            string reason=DanishRequisitionReason(command.player,customs,command.item);
            if(reason!="")return CommandResult.Fail(reason);
            int age=Players[command.player].age;
            var cost=DanishRequisitionCost(age);
            Pay(command.player,cost,customs.id,"Customs supply order");
            customs.queue.Add(new ProductionJob{kind=DanishRequisitionJob,item=command.item,
                choice=age.ToString(),paid=cost,duration=DanishSupplySeconds});
            Emit("DanishSupplyQueued",command.player,customs.id,command.item);
            return CommandResult.Ok("Customs supplies ordered");
        }

        private void DeliverDanishRequisition(EntityState customs,ProductionJob job)
        {
            int age=int.Parse(job.choice);
            var crates=DanishRequisitionCrates(job.item,age);
            if(!SpawnCrates(customs.owner,customs.position,crates,deliveryReceiver:customs))
            {customs.status="Clear the Customs House entrance for supplies";return;}
            var state=Players[customs.owner];
            state.danishSupplyAge=Math.Max(state.danishSupplyAge,age);
            customs.queue.RemoveAt(0);
            customs.status="Ready";
            Emit("DanishSupplyArrived",customs.owner,customs.id,job.item);
        }

        private static void ValidateDanishPlayer(PlayerSnapshot saved,Action<bool,string> require)
        {
            var state=saved.state;
            require(state.danishSupplyAge>=0&&state.danishSupplyAge<=state.age&&
                (state.danishSupplyAge==0||state.civilization==Denmark),"Danish provision history");
        }

        private static void ValidateDanishRequisition(WorldSnapshot snapshot,EntitySnapshot entity,ProductionJob job,
            Action<bool,string> require)
        {
            int owner=entity.state.owner;
            var state=owner>=0?snapshot.players[owner].state:null;
            require(state?.civilization==Denmark&&entity.definition==DanishCustomsHouse&&entity.state.Alive&&entity.state.Complete&&
                (job.item is DanishTimberOrder or DanishGrainOrder)&&int.TryParse(job.choice,out int age)&&
                age>state.danishSupplyAge&&age<=state.age&&job.count==1&&job.population==0&&job.elapsed<=job.duration&&
                job.duration==DanishSupplySeconds&&job.paid.Equals(DanishRequisitionCost(age)),"Danish supply commitment");
        }
    }
}
