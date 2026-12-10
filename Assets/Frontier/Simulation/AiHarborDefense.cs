using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class SkirmishAI
    {
        private (EntityState dock,EntityDef definition,List<Vector2> sites) PlanHarborDefense(
            List<EntityState> own,EntityState town,List<EntityState> threats)
        {
            if(town?.Complete!=true||world.HasScenario||!world.Layout.HasWater||
                !own.Exists(site=>site.def.id=="dock"&&site.Complete))return default;
            string building=world.FieldWorksDefense(player);
            var definition=world.Rules.Entity(building);
            if(definition==null||world.Players[player].age<world.UnitAge(player,definition)||Unfinished(own,building))return default;

            var vessel=world.Rules.Entity("gunboat");
            if(vessel==null)return default;
            foreach(var dock in own)
            {
                if(dock.def.id!="dock"||!dock.Complete)continue;
                var waterfront=world.DockWaterDirection(dock.position);
                if(waterfront==Vector2.zero)continue;
                var berth=dock.position+waterfront*(World.DockQuayLength+vessel.radius+2);
                var navigableBerth=world.WaterNavigation.NearestWalkable(berth,vessel.radius);
                if(!world.WaterNavigation.IsWalkable(navigableBerth,vessel.radius)||(navigableBerth-berth).sqrMagnitude>9)continue;
                var target=new EntityState{def=vessel,position=navigableBerth};
                if(world.Entities.Exists(site=>site.Alive&&site.def.kind==EntityKind.Building&&
                    world.AreAllies(player,site.owner)&&HarborWeaponCovers(site,target)))continue;

                var sites=HarborDefenseSites(dock,definition,waterfront,target,threats);
                if(sites.Count>0)return (dock,definition,sites);
            }
            return default;
        }

        private bool HarborWeaponCovers(EntityState defense,EntityState vessel)
        {
            if(defense.def.civilian||defense.def.damage<=0||defense.def.damageKind==DamageKind.Melee)return false;
            float range=world.WeaponRange(defense,vessel);
            float distance=world.EdgeDistance(defense,vessel);
            return range>2&&distance>=defense.def.minRange&&distance<=range;
        }

        private List<Vector2> HarborDefenseSites(EntityState dock,EntityDef definition,Vector2 waterfront,EntityState berth,List<EntityState> threats)
        {
            var side=new Vector2(-waterfront.y,waterfront.x);
            var target=new EntityState{def=berth.def};
            var candidate=new EntityState{def=definition,owner=player};
            var frontage=new List<Vector2>();
            for(int flank=-1;flank<=1;flank++)
                for(int advance=0;advance<=1;advance++)
                {
                    var sample=berth.position+side*(flank*5)+waterfront*(advance*3.5f);
                    if(world.WaterNavigation.IsWalkable(sample,berth.def.radius))frontage.Add(sample);
                }

            Vector2? mouth=null;
            float nearest=22*22;
            foreach(var bridge in world.Layout.Bridges)
            {
                var bank=Mathf.Sign(bridge.Local(dock.position).x);
                var approach=bridge.Point(bank*(bridge.HalfLength+bridge.RampLength+3),0);
                float distance=(approach-dock.position).sqrMagnitude;
                if(distance<nearest&&world.Navigation.IsWalkable(approach,.45f))
                {nearest=distance;mouth=approach;}
            }

            var ranked=new List<(Vector2 point,float score)>();
            for(int depth=3;depth<=9;depth+=2)
                for(int offset=5;offset<=13;offset+=2)
                    for(int flank=-1;flank<=1;flank+=2)
                    {
                        var point=(Vector2)Vector2Int.RoundToInt(dock.position-waterfront*depth+side*(flank*offset));
                        if((point-dock.position).sqrMagnitude>16*16||world.IsWater(point)||BlocksBridgeExit(point))continue;
                        candidate.position=point;
                        if(!HarborWeaponCovers(candidate,berth)||world.CanBuild(player,definition.id,point,costCovered:true)!=""||
                            !AiResourceContinuity072.Safe(world,player,point,threats))continue;
                        int covered=0;
                        foreach(var sample in frontage)
                        {
                            target.position=sample;
                            if(HarborWeaponCovers(candidate,target))covered++;
                        }
                        float score=covered*4-Vector2.Distance(point,dock.position)*.12f;
                        if(mouth.HasValue&&Vector2.Distance(point,mouth.Value)<=world.WeaponRange(candidate))score+=3;
                        ranked.Add((point,score));
                    }
            ranked.Sort((a,b)=>a.score!=b.score?b.score.CompareTo(a.score):
                a.point.x!=b.point.x?a.point.x.CompareTo(b.point.x):a.point.y.CompareTo(b.point.y));
            return ranked.ConvertAll(site=>site.point);

            bool BlocksBridgeExit(Vector2 point)
            {
                foreach(var bridge in world.Layout.Bridges)
                {
                    Vector2 local=bridge.Local(point);
                    float radius=Mathf.Max(definition.width,definition.depth)*.75f;
                    float end=bridge.HalfLength+bridge.RampLength;
                    if(Mathf.Abs(local.x)<end+6+radius&&Mathf.Abs(local.y)<bridge.HalfWidth+radius)return true;
                }
                return false;
            }
        }
    }
}
