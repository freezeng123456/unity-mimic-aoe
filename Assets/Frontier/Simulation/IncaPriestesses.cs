using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string IncaPriestess="inca_court_priestess";
        public const float IncaConvertCooldown=48;

        public bool CanUseIncaConversion(EntityState priestess)=>priestess?.def.id==IncaPriestess&&CanHeal(priestess)&&
            Players[priestess.owner].civilization==Inca&&Players[priestess.owner].age>=2;

        public float IncaConversionRange(int player)=>7.5f+1.25f*(Players[player].age-2);

        public float IncaConversionSeconds(int player,EntityState target)
        {
            float seconds=5.2f-.65f*(Players[player].age-2);
            return (target.def.tags&(Tags.HeavyCavalry|Tags.HeavyInfantry))!=0?seconds*1.25f:seconds;
        }

        private static bool IncaConvertibleDefinition(EntityDef unit)=>
            unit.kind==EntityKind.Unit&&!unit.waterborne&&!unit.civilian&&!unit.healer&&!unit.scout&&unit.trainingLimit<=0&&
            !unit.revolutionary&&string.IsNullOrEmpty(unit.requiredRevolution)&&
            (unit.tags&(Tags.Infantry|Tags.HeavyInfantry|Tags.LightInfantry|Tags.Cavalry|Tags.HeavyCavalry|Tags.LightCavalry))!=0&&
            (unit.tags&(Tags.Villager|Tags.Explorer|Tags.Guardian|Tags.Artillery|Tags.SiegeTrooper|Tags.Mercenary))==0&&
            unit.id is not (NizamFusilier or BritishRanger or BlackWatchHighlander)&&!IsModernMeijiUnit(unit.id);

        public string IncaConversionReason(int player,EntityState priestess,EntityState target)
        {
            if(priestess?.owner!=player||!CanUseIncaConversion(priestess))return "Select an active Court Priestess";
            if(priestess.incaConvertReadyAt>Time)return "Conversion is recharging";
            if(target==null||!target.Alive||!target.Complete||target.garrisonedIn!=0||target.owner<0||
                !AreEnemies(player,target.owner)||!IsPlayerActive(target.owner)||!IsVisible(player,target))
                return "Choose a visible enemy soldier";
            if(!IncaConvertibleDefinition(target.def))return "This soldier cannot be converted";
            if(!IsHostileTarget(player,target))return "Conversion is unavailable during a truce";
            var owner=Players[player];
            int population=PopulationCost(player,target.def);
            if(owner.usedPopulation+owner.reservedPopulation+population>Mathf.Min(owner.populationCap,Rules.populationLimit))
                return "Need housing for this recruit";
            return "";
        }

        private CommandResult IssueIncaConversion(GameCommand command)
        {
            var target=Get(command.target);
            string reason="Select an active Court Priestess";
            foreach(int id in command.actors)
            {
                var priestess=Get(id);
                if(priestess?.def.id!=IncaPriestess||priestess.owner!=command.player)continue;
                reason=IncaConversionReason(command.player,priestess,target);
                if(reason!="")continue;
                priestess.orders.Clear();
                InvalidateCommandPath(priestess);
                ClearHealing076(priestess);
                priestess.work=default;
                priestess.attackTarget=0;
                priestess.fireAt=-1;
                priestess.hold=false;
                priestess.orders.Enqueue(new UnitOrder(OrderKind.Convert,target.position,target.id));
                return CommandResult.Ok("Conversion ordered");
            }
            return CommandResult.Fail(reason);
        }

        private void TickIncaConversion(EntityState priestess,UnitOrder order,float dt)
        {
            var target=Get(order.target);
            string reason=IncaConversionReason(priestess.owner,priestess,target);
            if(reason!="")
            {
                priestess.orders.Dequeue();
                InvalidateCommandPath(priestess);
                priestess.work=default;
                priestess.status=reason;
                return;
            }
            if(EdgeDistance(priestess,target)>IncaConversionRange(priestess.owner)||
                !Navigation.ClearLine(priestess.position,target.position,.10f))
            {
                order.elapsed=0;
                MoveTowardsTarget(priestess,WorkPoint(target,priestess),dt);
                return;
            }
            if(order.elapsed==0)InvalidateCommandPath(priestess);
            var aim=target.position-priestess.position;
            if(aim.sqrMagnitude>.0001f)priestess.facing=aim.normalized;
            if(priestess.healingBlockedUntil>Time)
            {
                order.elapsed=0;
                priestess.work=default;
                priestess.status="Conversion interrupted by combat";
                return;
            }
            order.elapsed+=dt;
            priestess.status="Converting";
            priestess.work=new WorkActivity{kind=WorkKind.Convert,target=target.id,time=Time};
            if(order.elapsed<IncaConversionSeconds(priestess.owner,target))return;

            int oldOwner=target.owner;
            float healthFraction=target.hp/MaxHp(target);
            ClearPatientHealingLinks076(target);
            target.orders.Clear();
            InvalidateCommandPath(target);
            target.work=default;
            target.fireAt=-1;
            target.attackTarget=0;
            target.hold=false;
            target.status="Converted";
            target.hillsideWound=default;
            target.meleeSnareUntil=0;
            Players[oldOwner].usedPopulation-=PopulationCost(oldOwner,target.def);
            target.owner=priestess.owner;
            target.hp=MaxHp(target)*healthFraction;
            Players[target.owner].usedPopulation+=PopulationCost(target.owner,target.def);
            priestess.orders.Dequeue();
            priestess.work=default;
            priestess.status="Conversion complete";
            priestess.incaConvertReadyAt=Time+IncaConvertCooldown;
            Emit("IncaConvertedUnit",priestess.owner,priestess.id,target.def.name+" joined the Inca",1,target.id,target.position);
        }
    }
}
