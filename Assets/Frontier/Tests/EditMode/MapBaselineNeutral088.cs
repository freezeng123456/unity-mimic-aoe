using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    internal static class MapBaselineNeutral088
    {
        // Exact historical fixture catalog, byte-for-byte captured by the
        // individual tests. New empty DTO fields alter only its runtime hash.
        internal static World RestoreHistoricalFixture(string rulesJson,string worldJson)
        {
            const string legacy="b08413261c770b536bcc25f39187f237b5d83e753c93a55b4cfd6cc8b3ad0ba4";
            const string added=",\"additionalUnits\":[],\"additionalTechs\":[]";
            Assert.AreEqual(legacy,SnapshotCodec.Hash(rulesJson),"Pinned raw historical catalog");
            var rules=JsonUtility.FromJson<RuleCatalog>(rulesJson);string modern=JsonUtility.ToJson(rules);
            int count=0,offset=0;while((offset=modern.IndexOf(added,offset,StringComparison.Ordinal))>=0){count++;offset+=added.Length;}
            Assert.AreEqual(3,count,"Only three empty added service fields may be normalized");
            Assert.IsTrue(rules.cards.All(card=>card.coinCost==0));
            Assert.IsTrue(rules.ageChoices.All(choice=>choice.queueSeconds==0&&string.IsNullOrEmpty(choice.wonder)));
            Assert.AreEqual(legacy,SnapshotCodec.Hash(modern.Replace(added,"").Replace(",\"maps\":[]","").Replace(",\"coinCost\":0","")
                .Replace(",\"productionCharters\":[]","").Replace(",\"queueSeconds\":0","").Replace(",\"wonder\":\"\"","")),
                "All original catalog fields and order remain exact");
            var snapshot=JsonUtility.FromJson<WorldSnapshot>(worldJson);
            Assert.AreEqual(legacy,snapshot.rulesHash,"The pinned snapshot belongs to the pinned catalog");
            snapshot.rulesHash=SnapshotCodec.RulesHash(rules);
            return World.Restore(rules,snapshot);
        }
        internal static void AssertExpandedRules(RuleCatalog rules)
        {
            // The migration guard checks the complete prior catalog after
            // projecting out the named additions and the zero price field.
            Assert.DoesNotThrow(()=>NeutralSaveMigration088.ReconstructPreviousRules(rules));
            string[] allies={"river_guild","highland_covenant","coastal_league"};
            string[] units={"ally_river_pike","ally_highland_rifle","ally_coastal_marine"};
            string[] techs={"ally_river_pike_drill","ally_highland_rifle_drill","ally_coastal_marine_drill"};
            Assert.AreEqual(allies.Length,rules.neutralAllies.Count(definition=>definition.maps==null||definition.maps.Length==0));
            for(int i=0;i<allies.Length;i++)
            {
                var d=rules.neutralAllies[i];Assert.AreEqual(allies[i],d.id);
                Assert.IsNotNull(rules.Entity(units[i]));Assert.IsNotNull(rules.Tech(techs[i]));
                CollectionAssert.AreEqual(new[]{d.unit,units[i]},World.NeutralOptions(d,CommandKind.NeutralRecruit));
                CollectionAssert.AreEqual(new[]{d.tech,techs[i]},World.NeutralOptions(d,CommandKind.NeutralResearch));
            }
        }

        internal static string HistoricalOpeningHash(World world,
            (int id,Vector2 before,Vector2 after)[] moved,
            params (int id,int player,int before,int after)[] changedPaths)
        {
            var snapshot=world.CaptureState();
            Assert.AreEqual(SnapshotCodec.RulesHash(world.Rules),snapshot.rulesHash);
            var previous=NeutralSaveMigration088.ReconstructPreviousRules(world.Rules);
            foreach(var player in snapshot.players)
                player.deck=DeckLibrary.Preset(previous,player.state.civilization,"economy").ToArray();
            snapshot.rulesHash=NeutralSaveMigration088.LegacyRulesHash;
            foreach(var path in changedPaths)
            {
                var e=snapshot.events.Single(x=>x.kind=="LandmarkReachability"&&x.entity==path.id&&x.player==path.player);
                var observation=JsonUtility.FromJson<LandmarkReachabilityObservation>(e.message);
                Assert.AreEqual(path.after,observation.pathNodes,$"Current path to landmark {path.id}, player {path.player}");
                observation.pathNodes=path.before;
                e.message=JsonUtility.ToJson(observation);
            }
            // Undo only surveyed position changes so the historical hash still covers
            // every identity, resource amount, event payload and navigation cell.
            foreach(var move in moved)
            {
                var entity=snapshot.entities.Single(x=>x.state.id==move.id);
                var state=entity.state;var rallyOffset=new Vector2(0,-world.Rules.Entity(entity.definition).depth*.5f-3);
                Assert.AreEqual(move.after,state.position,"Current opening position for entity "+move.id);
                Assert.AreEqual(move.after,state.previousPosition);
                Assert.AreEqual(move.after,state.origin);
                Assert.AreEqual(move.after+rallyOffset,state.rally);
                state.position=state.previousPosition=state.origin=move.before;
                state.rally=move.before+rallyOffset;
                foreach(var e in snapshot.events.Where(x=>x.entity==move.id))
                {
                    Assert.AreEqual(move.after,e.position,"Current event position for entity "+move.id+" / "+e.kind);
                    e.position=move.before;
                    if(e.kind=="LandmarkReachability")
                    {
                        var observation=JsonUtility.FromJson<LandmarkReachabilityObservation>(e.message);
                        Assert.AreEqual(move.after,observation.position);
                        observation.position=move.before;
                        e.message=JsonUtility.ToJson(observation);
                    }
                    else if(e.kind=="LandmarkDiscovered")
                    {
                        var observation=JsonUtility.FromJson<LandmarkDiscoveryObservation>(e.message);
                        Assert.AreEqual(move.after,observation.position);
                        observation.position=move.before;
                        e.message=JsonUtility.ToJson(observation);
                    }
                }
            }
            Assert.AreEqual(0,snapshot.tradeRouteTier);
            Assert.IsFalse(snapshot.entities.Any(entity=>entity.state.wagonFoundation));
            Assert.IsTrue(snapshot.entities.All(entity=>entity.state.ageWonderAge==0&&string.IsNullOrEmpty(entity.state.ageWonderChoice)));
            Assert.IsTrue(snapshot.players.All(player=>player.state.spyglassReadyAt==0&&player.state.spyglassPoint==Vector2.zero));
            Assert.IsTrue(snapshot.players.All(player=>player.state.informersReadyAt==0&&player.state.landShipmentDaimyo==0));
            Assert.IsTrue(snapshot.players.All(player=>player.state.export==0&&string.IsNullOrEmpty(player.state.consulateRelation)&&
                string.IsNullOrEmpty(player.state.consulatePendingRelation)&&player.state.consulateRelationReadyAt==0));
            snapshot.schema=5;
            return SnapshotCodec.Hash(JsonUtility.ToJson(snapshot)
                .Replace(",\"tradeRouteTier\":0","").Replace(",\"wagonFoundation\":false","")
                .Replace(",\"ageWonderAge\":0,\"ageWonderChoice\":\"\"","")
                .Replace(",\"informersReadyAt\":0.0","").Replace(",\"landShipmentDaimyo\":0","")
                .Replace(",\"export\":0.0","").Replace(",\"consulateRelation\":\"\"","")
                .Replace(",\"influence\":0.0","").Replace(",\"paidInfluence\":0.0","")
                .Replace(",\"hausaUniversityXp\":false","").Replace(",\"hausaCattleAge\":0.0","")
                .Replace(",\"monasteryMine\":0","").Replace(",\"monasteryMode\":0","")
                .Replace(",\"lakotaCeremony\":0","").Replace(",\"lakotaGiftXp\":0.0","")
                .Replace(",\"consulatePendingRelation\":\"\"","").Replace(",\"consulateRelationReadyAt\":0.0","")
                .Replace(",\"spyglassReadyAt\":0.0,\"spyglassPoint\":{\"x\":0.0,\"y\":0.0}",""));
        }
    }
}
