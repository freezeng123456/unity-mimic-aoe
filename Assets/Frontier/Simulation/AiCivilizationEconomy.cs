using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    // Civilization choices use the same paid queues, visible threats and command
    // authority as players. No worker progress, cargo or resources are injected.
    public sealed class AiCivilizationEconomy
    {
        readonly World world;
        readonly int player;
        readonly AiResourceContinuity072 continuity;
        float manufactureAt;
        public AiCivilizationEconomy(World world,int player,AiResourceContinuity072 continuity=null)
        {this.world=world;this.player=player;this.continuity=continuity??new AiResourceContinuity072(world,player);}
        public AiCivilizationEconomySnapshot CaptureState()=>new AiCivilizationEconomySnapshot{manufactureAt=manufactureAt};
        public void RestoreState(AiCivilizationEconomySnapshot state)
        {
            AiSaveValidation.Require(state!=null&&AiSaveValidation.Clock(state.manufactureAt),"manufacturing clock");
            manufactureAt=state.manufactureAt;
        }
        public string Building=>world.Players[player].civilization switch
        {
            "wayfarer"=>"waystation","highland"=>"workshop","ottoman"=>"mosque",
            World.Italian=>World.ItalianLoggia,
            World.Inca=>World.IncaTambo,
            World.UnitedStates=>World.AmericanArmory,
            World.Mexico=>World.MexicanHacienda,
            World.Denmark=>World.DanishCustomsHouse,
            World.Poland=>World.PolishSejm,
            World.Haudenosaunee when world.Entities.Exists(e=>e.Alive&&e.Complete&&e.owner==player&&e.def.id==World.HaudLonghouse)
                =>World.HaudRelay,
            World.Indian when world.Players[player].age>=2=>World.SacredField,_=>""
        };
        public static bool CanReassign(EntityState worker)=>worker.Alive&&worker.Worker&&worker.garrisonedIn==0&&!worker.hold&&worker.orders.Count<=1&&(worker.orders.Count==0||worker.orders.Peek().kind==OrderKind.Gather);
        public void Tick(List<EntityState> own,List<EntityState> workers,List<EntityState> visible,Cost reserve,bool saving,bool underAttack,bool medicalPriority=false)
        {
            if(world.Paused||world.IsMatchEnded||!world.IsPlayerActive(player))return;
            if(Building=="waystation")Trade(own,visible,reserve,saving,underAttack);
            if(Building=="workshop")Manufacture(own,workers,visible,reserve,saving,underAttack);
            if(Building=="mosque"&&!saving&&!underAttack)ResearchMosque(own,reserve,medicalPriority);
            if(Building==World.SacredField&&!saving&&!underAttack)DevelopSacredHerd(own,visible,reserve);
            if(Building==World.ItalianLoggia&&!saving&&!underAttack)TradeAtLoggia(own,reserve);
            if(Building==World.DanishCustomsHouse&&!saving&&!underAttack)RequisitionDanishSupplies(own,reserve);
            if(Building==World.PolishSejm)ManagePolishEconomy(own,reserve,saving||underAttack);
            if(world.Players[player].civilization==World.Haudenosaunee)ReviewRelay(own,visible,underAttack);
            if(world.Players[player].civilization==World.Inca)ReviewIncaDelivery(own,visible,underAttack);
        }
        private void ReviewIncaDelivery(List<EntityState> own,List<EntityState> visible,bool underAttack)
        {
            if(world.IndependenceActive)return;
            var state=world.Players[player];
            var station=underAttack?null:own.Find(e=>e.def.id==World.IncaTambo&&
                world.IncaShipmentReceiverReason(player,e)==""&&AiResourceContinuity072.Safe(world,player,e.position,visible));
            int destination=station?.id??0;
            if(state.LandShipmentReceiverId==destination)return;
            Send(new GameCommand{kind=CommandKind.SetShipmentReceiver,index=station==null?0:1,
                actors=station==null?Array.Empty<int>():new[]{station.id}});
        }
        void ManagePolishEconomy(List<EntityState> own,Cost reserve,bool conserve)
        {
            var sejm=own.Find(e=>e.def.id==World.PolishSejm&&e.Complete&&e.Alive);
            var stock=world.Players[player].resources;
            if(sejm!=null)
            {
                var resource=World.SejmResource(sejm);
                var wanted=stock.coin<reserve.coin+300?ResourceKind.Coin:
                    stock.wood<reserve.wood+210?ResourceKind.Wood:
                    stock.food<reserve.food+260?ResourceKind.Food:resource;
                if(resource!=wanted)Send(new GameCommand{kind=CommandKind.TradeMode,actors=new[]{sejm.id},index=(int)wanted});
            }
            var pig=own.Find(e=>e.def.id==World.PolishPig&&e.Alive&&e.polishPigFedSeconds>=World.PolishPigMaturity&&
                world.PolishPigPasture(e)!=null);
            if(pig!=null)Send(new GameCommand{kind=CommandKind.ProcessPolishPig,actors=new[]{pig.id}});
            if(conserve||world.Players[player].age<2)return;
            var pasture=own.Find(e=>e.def.id==World.PolishFolwark&&e.Complete&&e.Alive&&e.folwarkCharter==FolwarkCharter.Pasture);
            if(pasture!=null)
            {
                var definition=world.Rules.Entity(World.PolishPig);
                if(pasture.queue.Count==0&&world.UnitCountIncludingProduction(player,World.PolishPig)<2&&
                    CanSpend(world.UnitCost(player,definition),reserve))
                    Send(new GameCommand{kind=CommandKind.Train,actors=new[]{pasture.id},item=World.PolishPig});
            }
            if(!CanSpend(World.FolwarkCharterCost,reserve))return;
            bool frontier=world.HasPolishFrontierHost(player)&&
                !own.Exists(e=>e.def.id==World.PolishFolwark&&e.Alive&&e.folwarkCharter==FolwarkCharter.Remount);
            var estate=own.Find(e=>e.def.id==World.PolishFolwark&&e.Complete&&e.Alive&&e.folwarkCharter==FolwarkCharter.Mixed);
            if(frontier&&estate==null)
                estate=own.Find(e=>e.def.id==World.PolishFolwark&&e.Complete&&e.Alive&&e.folwarkCharter==FolwarkCharter.Grain);
            if(estate==null)return;
            var charter=frontier?FolwarkCharter.Remount:pasture==null?FolwarkCharter.Pasture:
                !own.Exists(e=>e.def.id==World.PolishFolwark&&e.Alive&&e.folwarkCharter==FolwarkCharter.Grain)
                    ?FolwarkCharter.Grain:FolwarkCharter.Remount;
            Send(new GameCommand{kind=CommandKind.FolwarkCharter,actors=new[]{estate.id},index=(int)charter});
        }

        void RequisitionDanishSupplies(List<EntityState> own,Cost reserve)
        {
            var site=own.Find(e=>e.def.id==World.DanishCustomsHouse&&e.Complete&&e.queue.Count==0);
            if(site==null)return;
            var p=world.Players[player];
            if(p.age<2||p.resources.wood>=300&&p.resources.food>=390)return;
            string order=p.resources.wood<300?World.DanishTimberOrder:World.DanishGrainOrder;
            if(world.DanishRequisitionReason(player,site,order)==""&&CanSpend(World.DanishRequisitionCost(p.age),reserve))
                Send(new GameCommand{kind=CommandKind.DanishRequisition,actors=new[]{site.id},item=order});
        }
        void ReviewRelay(List<EntityState> own,List<EntityState> visible,bool underAttack)
        {
            var state=world.Players[player];
            var relay=underAttack?null:own.Find(entity=>entity.def.id==World.HaudRelay&&
                world.RelayShipmentReason(player,entity)==""&&AiResourceContinuity072.Safe(world,player,entity.position,visible));
            if(relay!=null&&state.LandShipmentReceiverId!=relay.id)
                Send(new GameCommand{kind=CommandKind.SetShipmentReceiver,index=1,actors=new[]{relay.id}});
            else if(relay==null&&state.LandShipmentReceiverId!=0)
                Send(new GameCommand{kind=CommandKind.SetShipmentReceiver,index=0});
        }
        void TradeAtLoggia(List<EntityState> own,Cost reserve)
        {
            var loggia=own.Find(entity=>entity.def.id==World.ItalianLoggia&&entity.Alive&&entity.Complete&&entity.queue.Count==0);
            if(loggia==null)return;
            var resources=world.Players[player].resources;
            string trade=resources.wood<250&&resources.coin>reserve.coin+400?"yard_timber":
                resources.coin>=450?null:resources.food>reserve.food+410?"grain_cargo":
                resources.wood>reserve.wood+400?"timber_cargo":null;
            var contract=World.GetItalianContract(trade);
            if(contract!=null&&world.ItalianContractReason(player,loggia,contract)==""&&CanSpend(contract.Cost,reserve))
                Send(new GameCommand{kind=CommandKind.ItalianTradeContract,actors=new[]{loggia.id},item=trade});
        }
        public Cost Forecast(List<EntityState> own,bool saving)
        {
            if(saving)return new Cost();
            var p=world.Players[player];
            if(Building=="mosque")return NextMosqueTechnology(own)?.cost??new Cost();
            if(p.age<2)return new Cost();
            if(Building=="waystation")
            {
                if(p.resources.coin>=TradeCoinTarget(own))return new Cost();
                int carts=world.UnitCountIncludingProduction(player,"caravan");
                return World.CaravanLoadCost*(carts*2)+(carts<Math.Min(4,p.age)?world.UnitCost(player,world.Rules.Entity("caravan")):new Cost());
            }
            if(Building=="workshop"&&p.prefabCharges<1)
                foreach(var recipe in world.Rules.manufactureRecipes)
                    if(string.IsNullOrEmpty(recipe.requires)||p.technologies.Contains(recipe.requires))return recipe.cost;
            if(Building==World.SacredField&&own.Exists(e=>e.Alive&&e.Complete&&e.def.id==World.SacredField)&&
                world.UnitCountIncludingProduction(player,World.SacredCow)<3)
                return world.UnitCost(player,world.Rules.Entity(World.SacredCow));
            return new Cost();
        }
        void DevelopSacredHerd(List<EntityState> own,List<EntityState> visible,Cost reserve)
        {
            var field=own.Find(e=>e.Alive&&e.Complete&&e.def.id==World.SacredField&&!Threatened(e,visible));
            if(field==null)return;
            var cowDefinition=world.Rules.Entity(World.SacredCow);
            var cow=own.Find(e=>e.Alive&&e.Complete&&e.def.id==World.SacredCow&&e.garrisonedIn==0&&e.orders.Count==0&&
                world.SacredCowXpRate(e)==0&&!Threatened(e,visible)&&(e.position-field.position).sqrMagnitude<30*30);
            if(cow!=null&&world.FindSpawnPositions(field,1,cowDefinition,out var positions)&&
                (positions[0]-field.position).sqrMagnitude<=World.SacredFieldRadius*World.SacredFieldRadius)
                Send(new GameCommand{kind=CommandKind.Order,actors=new[]{cow.id},order=OrderKind.Move,point=positions[0]});

            if(field.queue.Count==0&&world.UnitCountIncludingProduction(player,World.SacredCow)<3&&
                world.ProductionReason(player,field,World.SacredCow)==""&&CanSpend(world.UnitCost(player,cowDefinition),reserve))
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{field.id},item=World.SacredCow});
        }
        // Free settlers still need a paid infrastructure economy. Keep mosque
        // investment visible to gathering and other military queues so repeated
        // recruitment cannot consume every wood/coin increment first.
        public Cost TechnologyReserve(List<EntityState> own,bool saving,bool underAttack,bool medicalPriority=false)
        {
            var next=NextMosqueTechnology(own);
            return saving||underAttack||next==null||medicalPriority&&next.villagerLimit<=0?new Cost():world.ResearchCost(next,player);
        }
        TechDef NextMosqueTechnology(List<EntityState> own)
        {
            if(Building!="mosque"||!own.Exists(e=>e.Alive&&e.Complete&&e.def.id=="mosque"&&e.queue.Count==0))return null;
            var p=world.Players[player];int workers=0;
            foreach(var e in own)if(e.Alive&&e.Worker)workers++;
            bool needLimit=workers>=world.WorkerLimit(player)-4;
            TechDef speed=null,limit=null;
            foreach(var t in world.Rules.techs)
            {
                if(t.building!="mosque"||t.age>p.age||p.technologies.Contains(t.id)||
                    !string.IsNullOrEmpty(t.civilization)&&t.civilization!=p.civilization||
                    !string.IsNullOrEmpty(t.requires)&&!p.technologies.Contains(t.requires))continue;
                bool pending=own.Exists(e=>e.queue.Exists(j=>j.kind=="Research"&&j.item==t.id))||p.shipments.Exists(s=>world.Rules.Card(s.card)?.tech==t.id);
                if(pending)continue;
                if(t.villagerLimit>0&&limit==null)limit=t;
                if((t.autoVillagerSpeed>0||t.autoVillagerSecondsSaved>0)&&speed==null)speed=t;
            }
            return needLimit&&limit!=null?limit:speed;
        }
        void ResearchMosque(List<EntityState> own,Cost reserve,bool medicalPriority)
        {
            var upgrade=NextMosqueTechnology(own);if(upgrade==null||medicalPriority&&upgrade.villagerLimit<=0||!CanSpend(world.ResearchCost(upgrade,player),reserve))return;
            var mosque=own.Find(e=>e.Alive&&e.Complete&&e.def.id=="mosque"&&e.queue.Count==0);
            if(world.ProductionReason(player,mosque,upgrade.id,true)=="")Send(new GameCommand{kind=CommandKind.Research,actors=new[]{mosque.id},item=upgrade.id});
        }
        void Trade(List<EntityState> own,List<EntityState> visible,Cost reserve,bool saving,bool underAttack)
        {
            var stations=own.FindAll(e=>e.Alive&&e.Complete&&e.def.id=="waystation");
            var p=world.Players[player];
            bool tradeNeeded=!saving&&p.resources.coin<TradeCoinTarget(own);
            // Loading happens automatically between AI reviews at only 60F,
            // below every infantry and settler cost. Protect the next worker
            // plus one affordable infantry order before allowing empty carts
            // to reload, even before an age-saving plan can become eligible.
            float foodBudget=Mathf.Max(0,p.resources.food-reserve.food-RecruitmentFoodReserve(own));
            foreach(var cart in own)
            {
                if(!cart.Alive||cart.def.id!="caravan"||cart.garrisonedIn!=0)continue;
                if(cart.routeLeg==2)continue; // Paid cargo always gets its chance to arrive.
                if(!tradeNeeded||foodBudget<World.CaravanLoadCost.food)
                {
                    if(cart.routeLeg==1||cart.routeLeg==3)Send(new GameCommand{kind=CommandKind.Order,actors=new[]{cart.id},order=OrderKind.Stop});
                    continue;
                }
                // Each empty cart reserves its own next load. Several carts
                // must not all be authorized against the same 60 food.
                if(cart.routeLeg!=0){foodBudget-=World.CaravanLoadCost.food;continue;}
                EntityState chosen=null;float best=float.MaxValue;
                foreach(var station in stations)
                {
                    if(Threatened(station,visible)||world.CaravanRouteReason(player,cart,station)!="")continue;
                    float distance=(station.position-cart.position).sqrMagnitude;
                    if(distance<best){best=distance;chosen=station;}
                }
                if(chosen!=null&&Send(new GameCommand{kind=CommandKind.TradeRoute,actors=new[]{cart.id},target=chosen.id}).accepted)foodBudget-=World.CaravanLoadCost.food;
            }
            if(!tradeNeeded||underAttack||foodBudget<World.CaravanLoadCost.food)return;
            int goal=Math.Min(4,p.age);
            if(world.UnitCountIncludingProduction(player,"caravan")>=goal)return;
            foreach(var station in stations)
            {
                if(station.queue.Count>0||Threatened(station,visible)||world.ProductionReason(player,station,"caravan")!="")continue;
                var cost=world.UnitCost(player,world.Rules.Entity("caravan"));if(!CanSpend(cost,reserve+World.CaravanLoadCost))return;
                Send(new GameCommand{kind=CommandKind.Train,actors=new[]{station.id},item="caravan"});return;
            }
        }
        float RecruitmentFoodReserve(List<EntityState> own)
        {
            float minimum=float.PositiveInfinity;var p=world.Players[player];
            foreach(var producer in own)
            {
                if(!producer.Alive||!producer.Complete||producer.def.kind!=EntityKind.Building||producer.queue.Count>0)continue;
                foreach(var unit in world.Rules.entities)
                {
                    if(unit.kind!=EntityKind.Unit||unit.civilian||unit.scout||unit.healer||(unit.tags&Tags.Villager)!=0||world.MinimumTrainingAge(player,unit,producer.def.id)>p.age||!world.EntityAvailable(player,unit))continue;
                    float food=world.UnitCost(player,unit).food;if(food>0)minimum=Mathf.Min(minimum,food);
                }
            }
            return float.IsPositiveInfinity(minimum)?0:minimum;
        }
        float TradeCoinTarget(List<EntityState> own)
        {
            var p=world.Players[player];float target=p.age<world.MaxAge?world.Rules.Age(p.age+1)?.cost.coin??0:0;
            // Fund the next era and two ordinary recruitment rounds at current
            // producers. Coin already above those real costs does not justify
            // exchanging scarce food indefinitely.
            foreach(var producer in own)
            {
                if(!producer.Alive||!producer.Complete||producer.def.kind!=EntityKind.Building)continue;
                float largest=0;
                foreach(var unit in world.Rules.entities)
                    if(unit.kind==EntityKind.Unit&&!unit.civilian&&!unit.scout&&!unit.healer&&(unit.tags&Tags.Villager)==0&&world.MinimumTrainingAge(player,unit,producer.def.id)<=p.age&&world.EntityAvailable(player,unit))
                        largest=Mathf.Max(largest,world.UnitCost(player,unit).coin);
                target+=largest*2;
            }
            return target;
        }
        void Manufacture(List<EntityState> own,List<EntityState> workers,List<EntityState> visible,Cost reserve,bool saving,bool underAttack)
        {
            var workshop=own.Find(e=>e.Alive&&e.Complete&&e.def.id=="workshop");
            var assigned=new List<EntityState>();
            foreach(var worker in workers)
            {
                if(worker.orders.Count==0||worker.orders.Peek().kind!=OrderKind.Manufacture)continue;
                if(workshop!=null&&worker.orders.Peek().target==workshop.id)assigned.Add(worker);
                else Send(new GameCommand{kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Stop});
            }
            if(workshop==null)return;
            bool threatened=Threatened(workshop,visible);
            // Keep an economy outside the workshop; early investment is two
            // workers, later queues may use three or four. Travelling assignees
            // count here so each decision does not recruit another four workers.
            int desired=threatened?0:Math.Min(4,Math.Max(1,workers.Count/8));
            if(saving&&workshop.queue.Count==0)desired=0;
            for(int i=assigned.Count-1;i>=desired;i--)
            {Send(new GameCommand{kind=CommandKind.Order,actors=new[]{assigned[i].id},order=OrderKind.Stop});assigned.RemoveAt(i);}
            var candidates=workers.FindAll(CanReassign);
            candidates.Sort((a,b)=>(a.position-workshop.position).sqrMagnitude.CompareTo((b.position-workshop.position).sqrMagnitude));
            foreach(var worker in candidates)
            {
                if(assigned.Count>=desired)break;
                var result=Send(new GameCommand{kind=CommandKind.Order,actors=new[]{worker.id},order=OrderKind.Manufacture,target=workshop.id});
                if(result.accepted)assigned.Add(worker);
            }
            var p=world.Players[player];
            if(saving||underAttack||threatened||workshop.queue.Count>0||world.AssignedArtisans(workshop)==0||p.prefabCharges>=1||world.Time<manufactureAt)return;
            foreach(var recipe in world.Rules.manufactureRecipes)
            {
                if(world.ManufactureReason(player,workshop,recipe.id)!=""||!CanSpend(recipe.cost,reserve))continue;
                var result=Send(new GameCommand{kind=CommandKind.Manufacture,actors=new[]{workshop.id},item=recipe.id});
                if(result.accepted)manufactureAt=world.Time+90;
                return;
            }
        }
        public bool Support(EntityState unit,List<EntityState> ownArmy,List<EntityState> visible)
        {
            if(unit.def.repairArtillery)
            {
                EntityState target=null;float nearest=float.MaxValue;
                foreach(var candidate in ownArmy)
                {
                    if(!candidate.Alive||(candidate.def.tags&Tags.Artillery)==0||candidate.hp>=world.MaxHp(candidate)-.01f)continue;
                    float distance=(unit.position-candidate.position).sqrMagnitude;
                    if(distance<nearest){target=candidate;nearest=distance;}
                }
                // Engineers travel with the army; repairs use the normal paid
                // order and are not interrupted by each strategic review.
                if(target!=null&&nearest<24*24&&AiResourceContinuity072.MayRepair(world,player,target))
                {
                    if(unit.orders.Count==0||unit.orders.Peek().kind!=OrderKind.Repair||unit.orders.Peek().target!=target.id)
                        return Send(new GameCommand{kind=CommandKind.Order,actors=new[]{unit.id},order=OrderKind.Repair,target=target.id}).accepted;
                    return true;
                }
            }
            if(unit.def.shieldAbility)
            {
                bool coveringGuns=ownArmy.Exists(e=>e.Alive&&(e.def.tags&Tags.Artillery)!=0&&(e.position-unit.position).sqrMagnitude<8*8);
                float deployDistance=coveringGuns?10:Mathf.Max(3,world.RangedRange(unit)+1);
                bool enemyNear=visible.Exists(e=>e.Alive&&(e.Military||(e.Scout||e.def.healer)&&(e.def.damage>0||e.def.meleeDamage>0||e.def.siegeDamage>0))&&world.IsVisible(player,e)&&(unit.position-e.position).sqrMagnitude<deployDistance*deployDistance);
                if(enemyNear)
                {
                    if(!unit.shielded&&world.Time>=unit.shieldReadyAt)
                        return Send(new GameCommand{kind=CommandKind.ToggleShield,actors=new[]{unit.id}}).accepted;
                    if(unit.shielded)return true;
                }
            }
            return false;
        }
        bool Threatened(EntityState location,List<EntityState> visible)=>!AiResourceContinuity072.Safe(world,player,location.position,visible);
        bool CanSpend(Cost cost,Cost reserve)
        {
            if(!world.CanAfford(player,cost))return false;
            return AiResourceContinuity072.CanSpend(world,player,cost,continuity.EnsureProtectedReserve(reserve));
        }
        CommandResult Send(GameCommand command)
        {command.player=player;var result=world.Issue(command);if(result.accepted)continuity.InvalidateSourceSurvey();return result;}
    }
}
