using System;
using System.Collections.Generic;

namespace Frontier
{
    public sealed class ItalianTradeContract
    {
        public readonly string Id,Name;
        public readonly Cost Cost,Delivery,TradePostBonus;
        public readonly float Seconds;

        internal ItalianTradeContract(string id,string name,Cost cost,Cost delivery,Cost tradePostBonus,float seconds)
        {
            Id=id;
            Name=name;
            Cost=cost;
            Delivery=delivery;
            TradePostBonus=tradePostBonus;
            Seconds=seconds;
        }
    }

    public partial class World
    {
        public const string Italian="italian";
        public const string ItalianLoggia="italian_loggia";
        public const string ItalianBillman="italian_billman";
        public const string ItalianContractJob="ItalianTradeContract";

        public static IReadOnlyList<ItalianTradeContract> ItalianContracts { get; }=Array.AsReadOnly(new[]
        {
            new ItalianTradeContract("grain_cargo","Export grain",new Cost(190,0,0),new Cost(0,0,145),new Cost(0,0,25),45),
            new ItalianTradeContract("timber_cargo","Export timber",new Cost(0,150,0),new Cost(0,0,130),new Cost(0,0,25),46),
            new ItalianTradeContract("yard_timber","Import timber",new Cost(0,0,220),new Cost(0,180,0),new Cost(0,20,0),50)
        });

        public static ItalianTradeContract GetItalianContract(string id)
        {
            foreach(var contract in ItalianContracts)
                if(contract.Id==id)return contract;
            return null;
        }

        public bool HasItalianTradePost(int player)=>Entities.Exists(entity=>
            entity.Alive&&entity.Complete&&entity.owner==player&&entity.def.id=="trade_post");

        public string ItalianContractReason(int player,EntityState loggia,ItalianTradeContract contract)
        {
            var owner=P(player);
            if(owner==null||!IsPlayerActive(player)||owner.civilization!=Italian)return "Available to the Italians";
            if(owner.age<2)return "Requires Age II";
            if(loggia==null||Get(loggia.id)!=loggia||!loggia.Alive||!loggia.Complete||
                loggia.owner!=player||loggia.def.id!=ItalianLoggia)return "Select your completed Mercantile Loggia";
            if(contract==null)return "Choose an available trade contract";
            if(loggia.queue.Count>=6)return "Production queue full";
            if(Entities.Exists(entity=>entity.Alive&&entity.owner==player&&
                entity.def.id==ItalianLoggia&&entity.queue.Exists(job=>job.kind==ItalianContractJob)))
                return "Only one contract can be active";
            if(!CanAfford(player,contract.Cost))return "Need "+contract.Cost;
            var after=Sub(owner.resources,contract.Cost);
            return SnapshotCodec.Finite(after)&&ExactMarketDelta(Sub(owner.resources,after),contract.Cost)
                ?"": "Balance exceeds exchange precision";
        }

        CommandResult QueueItalianContract(GameCommand command)
        {
            if(command.actors.Length!=1)return CommandResult.Fail("Select one Mercantile Loggia");
            var loggia=Get(command.actors[0]);
            var contract=GetItalianContract(command.item);
            string reason=ItalianContractReason(command.player,loggia,contract);
            if(reason!="")return CommandResult.Fail(reason);

            Pay(command.player,contract.Cost,loggia.id,contract.Name);
            loggia.queue.Add(new ProductionJob{kind=ItalianContractJob,item=contract.Id,paid=contract.Cost,
                duration=contract.Seconds,count=1});
            Emit("ItalianContractQueued",command.player,loggia.id,contract.Name);
            return CommandResult.Ok("Trade contract paid");
        }

        void TickItalianTradeContract(EntityState loggia,float dt)
        {
            var job=loggia.queue.Find(order=>order.kind==ItalianContractJob);
            if(job==null)return;
            job.elapsed=Math.Min(job.duration,job.elapsed+dt);
            if(job.elapsed>=job.duration)SettleItalianContract(loggia,job);
        }

        void SettleItalianContract(EntityState loggia,ProductionJob job)
        {
            var contract=GetItalianContract(job.item);
            var owner=Players[loggia.owner];
            bool bonus=HasItalianTradePost(owner.id);
            var delivery=contract.Delivery+(bonus?contract.TradePostBonus:new Cost());
            var insured=UnderwriteDelivery(owner,loggia,delivery);
            float premium=delivery.coin+delivery.wood-insured.coin-insured.wood;
            delivery=insured;
            var before=owner.resources;
            var after=before+delivery;
            if(!SnapshotCodec.Finite(after)||!ExactMarketDelta(Sub(after,before),delivery))
            {
                loggia.status="Trade order awaiting treasury space";
                return;
            }
            if(premium>0)
            {
                owner.tradition.insurance+=3*premium;
                Emit("InsuranceWritten",owner.id,loggia.id,"Trade insurance",premium*3);
            }
            owner.resources=after;
            owner.tradeIncome+=delivery;
            loggia.queue.Remove(job);
            loggia.status="Trade contract delivered";
            RecordTransaction("ItalianContractDelivered",owner,loggia.id,0,
                contract.Name+(bonus?" · Trade post premium":""),delivery,before);
        }
    }
}
