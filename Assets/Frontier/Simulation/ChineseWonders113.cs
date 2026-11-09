using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string PorcelainTower="porcelain_tower",ConfucianAcademy="confucian_academy",TempleOfHeaven="temple_of_heaven";
        public const float ConfucianCrowSeconds=185,TempleTranscendenceSeconds=180;

        private static int ChineseWonderBit(string id)=>id switch
        {
            SummerPalace=>1,PorcelainTower=>2,ConfucianAcademy=>4,TempleOfHeaven=>8,_=>0
        };

        private bool UsedChineseWonder(int player,string id)=>ChineseWonderBit(id)!=0&&
            Entities.Exists(e=>e.owner==player&&e.def.id==id&&e.ageWonderAge>0&&e.Complete);

        private bool OwnCompletedChineseWonder(EntityState wonder,string id)=>wonder!=null&&wonder.Alive&&wonder.Complete&&
            wonder.def.id==id&&IsPlayerActive(wonder.owner)&&Players[wonder.owner].civilization==Chinese;

        public Cost PorcelainOutput(EntityState tower)
        {
            if(!OwnCompletedChineseWonder(tower,PorcelainTower))return new Cost();
            int era=tower.ageWonderAge>0?tower.ageWonderAge:Players[tower.owner].age;
            float rate=1.2f+.55f*Mathf.Max(0,era-2);
            return tower.tradeMode==ResourceKind.None?new Cost(rate/3,rate/3,rate/3):ResourceCost(tower.tradeMode,rate);
        }

        private CommandResult SetPorcelainMode(GameCommand command,EntityState tower)
        {
            if(tower.owner!=command.player||!OwnCompletedChineseWonder(tower,PorcelainTower))
                return CommandResult.Fail("Select your completed Porcelain Tower");
            if(command.index<0||command.index>(int)ResourceKind.Coin)return CommandResult.Fail("Unknown tower resource");
            tower.tradeMode=(ResourceKind)command.index;
            Emit("PorcelainMode",command.player,tower.id,tower.tradeMode==ResourceKind.None?"Mixed":tower.tradeMode.ToString());
            return CommandResult.Ok("Porcelain Tower production changed");
        }

        public float ConfucianCrowRemaining(EntityState academy)=>OwnCompletedChineseWonder(academy,ConfucianAcademy)?
            (academy.nextEconomyLog<=0?ConfucianCrowSeconds:Mathf.Max(0,academy.nextEconomyLog-Time)):0;

        public float TempleTranscendenceCooldownRemaining(EntityState temple)=>OwnCompletedChineseWonder(temple,TempleOfHeaven)?
            Mathf.Max(0,temple.nextEconomyLog-Time):0;

        private bool CanHealWithTemple(EntityState unit,int player)=>unit.owner==player&&unit.Alive&&unit.Complete&&
            unit.Military&&!unit.def.waterborne&&unit.garrisonedIn==0&&unit.def.canReceiveHealing&&unit.hp<MaxHp(unit);

        public string TempleTranscendenceReason(int player,EntityState temple)
        {
            if(!OwnCompletedChineseWonder(temple,TempleOfHeaven)||temple.owner!=player)return "Select your completed Temple of Heaven";
            if(TempleTranscendenceCooldownRemaining(temple)>0)return "Transcendence is recharging";
            return Entities.Exists(unit=>CanHealWithTemple(unit,player))?"":"No wounded land troops";
        }

        private CommandResult UseTempleTranscendence(GameCommand command)
        {
            var temple=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=TempleTranscendenceReason(command.player,temple);
            if(reason!="")return CommandResult.Fail(reason);
            temple.nextEconomyLog=Time+TempleTranscendenceSeconds;
            float healed=0;
            foreach(var unit in Entities)
            {
                if(!CanHealWithTemple(unit,command.player))continue;
                float amount=Mathf.Min(100,MaxHp(unit)-unit.hp);
                unit.hp+=amount;healed+=amount;
            }
            Emit("TempleTranscendence",command.player,temple.id,"Land army healed",healed);
            return CommandResult.Ok("Transcendence healed your army");
        }

        private void TickChineseWonder(EntityState wonder,float dt)
        {
            if(dt<=0)return;
            var player=Players[wonder.owner];
            if(wonder.def.id==PorcelainTower)
            {
                if(wonder.nextEconomyLog<=0)wonder.nextEconomyLog=Time-dt+1;
                if(Time+.0001f<wonder.nextEconomyLog)return;
                float seconds=Mathf.Floor(Time+.0001f-wonder.nextEconomyLog)+1;
                wonder.nextEconomyLog+=seconds;
                var income=PorcelainOutput(wonder)*seconds;
                player.resources+=income;player.passiveIncome+=income;
                Emit("PorcelainIncome",player.id,wonder.id,income.ToString(),income.food+income.wood+income.coin);
            }
            else if(wonder.def.id==ConfucianAcademy)
            {
                if(wonder.nextEconomyLog<=0)wonder.nextEconomyLog=Time-dt+ConfucianCrowSeconds;
                if(Time+.0001f<wonder.nextEconomyLog)return;
                var crow=Rules.Entity("flying_crow");
                if(player.usedPopulation+player.reservedPopulation+crow.population>Mathf.Min(player.populationCap,Rules.populationLimit))
                {wonder.status="Flying Crow needs housing";return;}
                if(!FindSpawnPositions(wonder,1,crow,out var points))
                {wonder.status="Flying Crow exit blocked";return;}
                var created=Spawn(crow.id,player.id,points[0]);
                AssignProducerRally(wonder,new System.Collections.Generic.List<EntityState>{created});
                wonder.status="Ready";
                wonder.nextEconomyLog=Time+ConfucianCrowSeconds;
                Emit("ConfucianCrowArrived",player.id,wonder.id,"Flying Crow",1,created.id);
            }
        }
    }
}
