using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class DevelopmentPathTests
    {
        static GameCommand Research(EntityState town,string tech)=>
            new GameCommand{kind=CommandKind.Research,actors=new[]{town.id},item=tech};
        static EntityState Town(World w)=>w.Entities.First(e=>e.owner==0&&e.def.id=="town");

        [Test] public void AllCivilizationsHaveTwoPaidOptionsAndDistinctLateBenefits()
        {
            var rules=Catalog.Load();
            Assert.AreEqual(26,rules.civs.Length);
            foreach(var civ in rules.civs)
            {
                string id=civ.id;
                var paths=World.DevelopmentFor(id);
                Assert.NotNull(paths,id);
                var w=new World(rules,44,id,"ottoman",5);
                var p=w.Players[0];p.resources=new Cost(2000,2000,2000);
                var town=Town(w);
                var tech=rules.Tech(paths.economy);
                var military=rules.Tech(paths.military);
                Assert.NotNull(rules.Entity(paths.building),id);
                p.age=2;
                Assert.AreNotEqual("",w.ProductionReason(0,town,paths.economy,true),id);
                p.age=3;
                Assert.AreEqual("",w.ProductionReason(0,town,paths.economy,true),id);
                Assert.AreEqual("",w.ProductionReason(0,town,paths.military,true),id);
                var resource=w.Entities.First(e=>e.def.id==(tech.resource==ResourceKind.Wood?"tree":tech.resource==ResourceKind.Food?"berry":"mine"));
                var worker=w.Entities.First(e=>e.owner==0&&e.Worker);
                float before=w.GatherRate(worker,resource);
                var result=w.Issue(Research(town,paths.economy));
                Assert.IsTrue(result.accepted,id+" "+result.reason);
                Assert.AreEqual(2000-tech.cost.wood,p.resources.wood,id);
                Assert.AreNotEqual("",w.ProductionReason(0,town,paths.military,true),id);
                w.TickEconomy(40);
                Assert.IsTrue(p.technologies.Contains(paths.economy),id);
                Assert.Greater(w.GatherRate(worker,resource),before,id);
                for(int i=0;i<4;i++)w.Spawn(paths.building,0,new Vector2(45+i*8,16));
                w.Tick(1);
                Assert.IsFalse(w.Events.Any(e=>e.kind=="DevelopmentIncome"),id);
                p.age=4;w.Tick(1);
                var income=w.Events.Last(e=>e.kind=="DevelopmentIncome");
                Assert.AreEqual(1.5f,income.amount,.001f,id);
                Assert.AreEqual(paths.output.ToString(),income.message,id);
                p.age=5;w.Tick(1);
                Assert.AreEqual(2.4f,w.Events.Last(e=>e.kind=="DevelopmentIncome").amount,.001f,id);

                w=new World(rules,44,id,"ottoman",5);
                p=w.Players[0];p.age=3;p.resources=new Cost(2000,2000,2000);
                var pos=w.OpeningTownPosition(0)+Vector2.right*(paths.focus==World.BattleFocus.Expedition?51:7);
                var unit=w.Spawn(military.units[0],0,pos);
                var target=w.Spawn(paths.focus switch
                {
                    World.BattleFocus.Artillery=>"cannon",World.BattleFocus.Cavalry=>"hussar",
                    World.BattleFocus.Siege=>"house",_=>"musketeer"
                },1,pos+Vector2.up*5);
                float strength=w.MaxHp(unit)+w.Attack(unit);
                result=w.Issue(Research(Town(w),paths.military));
                Assert.IsTrue(result.accepted,id+" "+result.reason);
                w.TickEconomy(40);
                Assert.Greater(w.MaxHp(unit)+w.Attack(unit),strength,id);
                Assert.AreEqual(0,w.DoctrineAttackBonus(unit,target),id);
                p.age=4;Assert.AreEqual(.15f,w.DoctrineAttackBonus(unit,target),id);
                p.age=5;Assert.AreEqual(.25f,w.DoctrineAttackBonus(unit,target),id);
                if(paths.focus is World.BattleFocus.Defense or World.BattleFocus.Expedition)
                    unit.position=w.OpeningTownPosition(0)+Vector2.right*35;
                Assert.AreEqual(0,w.DoctrineAttackBonus(unit,w.Entities.First(e=>e.owner==1&&e.Worker)),id);
            }
        }

        [Test] public void SecondTownCannotBypassAChoiceAndCancellationUnlocksBoth()
        {
            var w=new World(Catalog.Load(),42,"france","ottoman",5);
            var p=w.Players[0];p.age=3;p.resources=new Cost(1500,1500,1500);
            var a=Town(w);
            var b=w.Spawn("town",0,new Vector2(48,18));
            var path=World.DevelopmentFor("france");
            Assert.IsTrue(w.Issue(Research(a,path.economy)).accepted);
            Assert.IsFalse(w.Issue(Research(b,path.military)).accepted);
            w.Tick();
            w=World.Restore(w.Rules,SnapshotCodec.Clone(w.CaptureState()));
            Assert.IsFalse(w.Issue(Research(b,path.military)).accepted);
            Assert.IsTrue(w.Issue(new GameCommand{kind=CommandKind.CancelQueue,actors=new[]{a.id},index=0}).accepted);
            Assert.IsTrue(w.Issue(Research(b,path.military)).accepted);
            w.Tick(38);
            Assert.IsFalse(w.Issue(Research(a,path.economy)).accepted);
            var state=SnapshotCodec.Clone(w.CaptureState());
            var copy=World.Restore(w.Rules,state);
            Assert.IsTrue(copy.Players[0].technologies.Contains(path.military));
            state.players[0].technologies=state.players[0].technologies.Append(path.economy).ToArray();
            Assert.Throws<ArgumentException>(()=>World.ValidateSnapshot(w.Rules,state));
        }

        [Test] public void StandardAiUsesItsRouteFromAnUnmodifiedOpening()
        {
            var w=new World(Catalog.Load(),314159,"france","ottoman",5,MapTopology.TwinTrails);
            // Mirror StartMatch: the local preset and the seeded opponent preset
            // materially change pressure on the second town and its gatherers.
            foreach(var p in w.Players)
            {
                string preset=p.id==0?"economy":DeckLibrary.OpponentPreset(p.civilization,314159,p.id);
                p.deck.Clear();p.deck.AddRange(DeckLibrary.Preset(w.Rules,p.civilization,preset));
            }
            var match=new MatchSimulation(w,0,1);
            var ages=new float[2];var picks=new float[2];var activation=new float[2];
            int eventCursor=0;bool sale=false,recruit=false;
            for(int i=0;i<9600&&match.Step();i++)
            {
                for(int player=0;player<2;player++)
                {
                    var p=w.Players[player];
                    if(ages[player]==0&&p.age>=3)ages[player]=w.Time;
                    if(ages[player]!=0&&picks[player]==0&&p.technologies.Any(World.DevelopmentResearch))picks[player]=w.Time;
                }
                for(;eventCursor<w.Events.Count;eventCursor++)
                {
                    var e=w.Events[eventCursor];
                    if(e.kind=="TraditionUsed"&&activation[e.player]==0)activation[e.player]=w.Time;
                    if(e.kind=="FurAuction"&&e.player==0)sale=true;
                    if(e.kind=="SchoolRecruit"&&e.player==1)recruit=true;
                }
                if(picks.All(v=>v>0)&&sale&&recruit)break;
            }
            TestContext.WriteLine("Age III "+string.Join(",",ages)+" route "+string.Join(",",picks)+
                " tradition "+string.Join(",",activation)+" sale "+sale+" intake "+recruit);
            Assert.IsTrue(sale,"France never sold pelts");
            Assert.IsTrue(recruit,"Ottoman school never trained a soldier");
            for(int i=0;i<2;i++)
            {
                Assert.Greater(ages[i],0);
                Assert.That(picks[i]-ages[i],Is.InRange(30f,180f),"Late route for "+w.Players[i].civilization);
            }
        }

        [Test] public void OttomanAiCanCloseAnExactDevelopmentGapWithoutFreeCoin()
        {
            var w=new World(Catalog.Load(),314159,"ottoman","france",5,MapTopology.TwinTrails);
            var p=w.Players[0];p.age=3;p.resources=new Cost(161,475,4);
            w.Spawn("market",0,new Vector2(37,16));
            w.Spawn("mosque",0,new Vector2(30,10));
            var ai=new SkirmishAI(w,0);ai.Tick(.1f);
            Assert.AreEqual(200,p.marketSold.wood);
            Assert.AreEqual(137,p.marketIncome.coin);
            Assert.AreEqual("prosperity_ottoman",Town(w).queue.Single().item);
            Assert.AreEqual(1,p.resources.coin,.01f);
            Assert.IsNull(w.PreferredDevelopment(0,false));
            w.TickEconomy(40);
            Assert.IsTrue(p.technologies.Contains("prosperity_ottoman"));
        }

        [Test] public void Earlier324MatchRetainsItsState()
        {
            var rules=Catalog.Load();var old=SnapshotCodec.Clone(rules);
            old.techs=old.techs.Where(t=>!World.IsCivicOrder(t.id)&&!World.DevelopmentResearch(t.id)).ToArray();
            var w=new World(old,42,"france","ottoman",5,MapTopology.Sahel);
            w.Tick(3);
            var copy=World.Restore(rules,SnapshotCodec.Clone(w.CaptureState()));
            Assert.AreEqual(w.Time,copy.Time);
            CollectionAssert.AreEqual(w.Players[0].deck,copy.Players[0].deck);
        }

        [TestCase(750,400,true)]
        [TestCase(1850,1100,false)]
        public void AiInvestsEarlyButProtectsAnImminentAgeAdvance(int food,int coin,bool invest)
        {
            var w=new World(Catalog.Load(),314159,"france","ottoman",5,MapTopology.TwinTrails);
            var p=w.Players[0];p.age=3;p.resources=new Cost(food,1200,coin);
            for(int i=0;i<30;i++)w.Spawn("coureur",0,new Vector2(6+i%10*2,17+i/10*2));
            for(int i=0;i<12;i++)w.Spawn("musketeer",0,new Vector2(8+i*2,31));
            var ai=new SkirmishAI(w,0);ai.Tick(.1f);
            Assert.IsTrue(ai.CaptureState().agePlan.saving);
            Assert.AreEqual(invest,Town(w).queue.Any(q=>World.DevelopmentResearch(q.item)));
        }

        [TestCase(false)] [TestCase(true)]
        public void StandardAiChoosesBasedOnArmyAndPays(bool cavalry)
        {
            var w=new World(Catalog.Load(),42,"france","ottoman",3,MapTopology.TwinTrails);
            var p=w.Players[0];p.age=3;p.resources=new Cost(5000,5000,5000);
            if(cavalry)for(int i=0;i<4;i++)w.Spawn("cuirassier",0,new Vector2(15+i*2,30));
            var ai=new SkirmishAI(w,0);
            var plan=World.DevelopmentFor("france");
            var expected=cavalry?plan.military:plan.economy;
            for(int i=0;i<800&&!p.technologies.Contains(expected);i++){ai.Tick(.1f);w.Tick();}
            Assert.IsTrue(p.technologies.Contains(expected),string.Join(",",p.technologies));
            Assert.IsTrue(w.Events.Any(e=>e.player==0&&e.kind=="Payment"&&e.message.Contains(w.Rules.Tech(expected).name)));
        }
    }
}
