using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class SettlementSupportTests
    {
        static CommandResult Issue(World w,int target,CommandKind kind,string item="",int player=0)=>
            w.Issue(new GameCommand{player=player,kind=kind,target=target,item=item});

        static void Seconds(World w,float duration)
        {for(int i=0;i<Mathf.CeilToInt(duration*10);i++)w.Tick();}

        static World Make(string map,int index,out int site,out int post,int player=0)
        {
            var w=new World(Catalog.Load(),314159,"france","ottoman",5,map);
            var alliance=w.NeutralAllies[index];
            var p=w.Players[player];p.resources=new Cost(3000,3000,3000);
            site=alliance.site;
            Vector2 point=w.Get(site).position;
            post=w.Spawn("trade_post",player,point).id;
            w.Spawn("house",player,w.OpeningTownPosition(player)+new Vector2(-5,6));
            w.Spawn("villager",player,w.Navigation.NearestWalkable(point+Vector2.left*5,.4f));
            w.Fog.Tick(w.Entities);
            Assert.IsFalse(Issue(w,site,CommandKind.SettlementSupport,player:player).accepted);
            var before=p.resources;
            var result=Issue(w,site,CommandKind.NeutralAlliance,player:player);
            Assert.IsTrue(result.accepted,result.reason);
            var def=w.NeutralDefinition(alliance.id);
            Assert.AreEqual(before+def.allianceCost*-1,p.resources);
            Seconds(w,def.allianceSeconds+1);
            Assert.AreEqual(player,alliance.owner,map);
            Assert.IsFalse(Issue(w,site,CommandKind.SettlementSupport,player:player).accepted,"Age I");
            return w;
        }

        [TestCase(MapTopology.CedarPass)]
        [TestCase(MapTopology.BisonRange)]
        [TestCase(MapTopology.ThreeBridges)]
        [TestCase(MapTopology.PearlSound)]
        public void RegionalTreatiesUnlockPaidRecruitsAndLaterResearchInStages(string map)
        {
            var w=Make(map,1,out var site,out _);
            var d=w.NeutralDefinition(w.NeutralAt(site).id);
            Assert.IsTrue(d.maps.Contains(map));
            w.Players[0].age=2;
            Assert.IsFalse(Issue(w,site,CommandKind.NeutralRecruit,d.additionalUnits.Single()).accepted);
            Assert.IsFalse(Issue(w,site,CommandKind.NeutralResearch,d.tech).accepted);
            foreach(var id in new[]{d.unit,d.additionalUnits.Single()})
            {
                var e=w.Rules.Entity(id);
                w.Players[0].age=e.age;
                var before=w.Players[0].resources;
                var result=Issue(w,site,CommandKind.NeutralRecruit,id);
                Assert.IsTrue(result.accepted,result.reason);
                Assert.AreEqual(before+w.UnitCost(0,e)*-1,w.Players[0].resources);
                Seconds(w,e.time+1);
                Assert.IsTrue(w.Entities.Exists(x=>x.owner==0&&x.def.id==id&&x.Alive));
                Assert.AreEqual(0,w.Players[0].reservedPopulation);
            }
            foreach(string id in new[]{d.tech,d.additionalTechs.Single()})
            {
                var t=w.Rules.Tech(id);w.Players[0].age=t.age;
                var before=w.Players[0].resources;
                var result=Issue(w,site,CommandKind.NeutralResearch,id);
                Assert.IsTrue(result.accepted,result.reason);
                Assert.AreEqual(before+t.cost*-1,w.Players[0].resources);
                Seconds(w,t.time/2);
                w=World.Restore(w.Rules,w.CaptureState());
                Seconds(w,t.time/2+1);
                Assert.Contains(id,w.Players[0].technologies.ToList());
                Assert.IsFalse(Issue(w,site,CommandKind.NeutralResearch,id).accepted);
            }
        }

        [TestCase(MapTopology.Frontier,0,"crate_wood")]
        [TestCase(MapTopology.Frontier,1,"ally_highland_guard")]
        [TestCase(MapTopology.Frontier,2,"cannon")]
        [TestCase(MapTopology.Highlands,1,"survey")]
        [TestCase(MapTopology.Sahel,1,"ally_berber_camel")]
        [TestCase(MapTopology.CedarPass,1,"musketeer")]
        [TestCase(MapTopology.BisonRange,1,World.LakotaBison)]
        [TestCase(MapTopology.ThreeBridges,1,"trade_post")]
        [TestCase(MapTopology.PearlSound,1,"ally_sound_guard")]
        [TestCase(MapTopology.ThreeBridges,3,"ally_ferry_runner")]
        public void SupportRequiresSecureContactAndRechargeSurvivesRestore(string map,int index,string reward)
        {
            // The eastern ferry is inside the second explorer’s patrol area.
            int player=index==3?1:0;
            var w=Make(map,index,out int site,out int post,player);
            w.Players[player].age=3;
            var point=w.Get(site).position;
            var enemy=w.Spawn("musketeer",1-player,w.Navigation.NearestWalkable(point+Vector2.right*5,.4f));
            Assert.IsFalse(Issue(w,site,CommandKind.SettlementSupport,player:player).accepted);
            w.Remove(enemy);
            EntityState patient=null;
            if(reward is "cannon" or "trade_post" or "musketeer")
            {
                patient=reward=="trade_post"?w.Get(post):w.Spawn(reward,player,w.Navigation.NearestWalkable(point+Vector2.up*6,.5f));
                Assert.IsFalse(Issue(w,site,CommandKind.SettlementSupport,player:player).accepted);
                patient.hp-=50;
            }
            int before=w.Entities.Count(e=>e.def.id==reward&&e.Alive);
            var result=Issue(w,site,CommandKind.SettlementSupport,player:player);
            Assert.IsTrue(result.accepted,result.reason);
            if(patient!=null)Assert.Greater(patient.hp,w.MaxHp(patient)-50);
            else if(reward=="survey")
                foreach(var socket in w.TradeSockets)Assert.AreEqual(VisibilityState.Visible,w.Fog.At(player,w.Get(socket.entity).position));
            else Assert.Greater(w.Entities.Count(e=>e.def.id==reward&&e.Alive),before);
            Assert.AreEqual(1,w.Events.Count(e=>e.kind=="SettlementSupport"));
            var copy=World.Restore(w.Rules,w.CaptureState());
            Assert.AreEqual(w.Time+World.SettlementRecovery,copy.NeutralAt(site).supportReadyAt);
            Assert.IsFalse(Issue(copy,site,CommandKind.SettlementSupport,player:player).accepted);
            copy.Remove(copy.Get(post));Seconds(copy,1);
            Assert.AreEqual(-1,copy.NeutralAt(site).owner);
            Assert.Greater(copy.NeutralAt(site).supportReadyAt,copy.Time);
        }
    }
}
