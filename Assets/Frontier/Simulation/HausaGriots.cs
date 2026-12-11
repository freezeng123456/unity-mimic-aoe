using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Griot="hausa_griot";
        public const string TimbuktuUniversity="hausa_timbuktu_university";
        public const string TimbuktuUniversityCard="hausa_timbuktu_university_card";
        public const float GriotInspireRadius=32;
        public const float GriotIntimidationSeconds=2;
        private const float GriotWorkReach=2.5f;
        private const float GriotIntimidationRadius=1f;
        private readonly List<EntityState> griots=new List<EntityState>();
        private readonly List<EntityState> intimidatedUnits=new List<EntityState>();

        public int UniversityLimit(int player)=>HausaUniversityLimit+
            (P(player)?.technologies.Contains(TimbuktuUniversity)==true?1:0)+
            (P(player)?.technologies.Contains(BanzaBakwai)==true?3:0);

        public bool CanGriotInspire(EntityState griot,EntityState target)
            =>griot?.def.id==Griot&&griot.Alive&&griot.owner>=0&&griot.garrisonedIn==0&&
                target?.Alive==true&&target.def.kind==EntityKind.Building&&target.owner==griot.owner;

        private bool GriotAtWork(EntityState griot,EntityState building)
        {
            if(!CanGriotInspire(griot,building))return false;
            if(building.def.id=="dock")
                return DockLandEdgeDistance(griot,building)<=GriotWorkReach&&DryResourceConnection(griot.position,GriotDockApproach(building));
            return EdgeDistance(griot,building)<=GriotWorkReach&&
                DryResourceConnection(griot.position,WorkContactSurface(building,griot.position));
        }

        private Vector2 GriotDockApproach(EntityState dock)
            =>dock.position-BuildingDirection(dock.def,dock.position)*(dock.def.width*.5f+1.2f);

        private void TickGriotInspiration(EntityState griot,UnitOrder order,float dt)
        {
            var building=Get(order.target);
            if(!CanGriotInspire(griot,building))
            {
                griot.orders.Dequeue();
                InvalidateCommandPath(griot);
                griot.status="Building unavailable";
                return;
            }
            if(!GriotAtWork(griot,building))
            {
                var approach=building.def.id=="dock"?Navigation.NearestWalkable(GriotDockApproach(building),griot.def.radius):WorkPoint(building,griot);
                MoveTowardsTarget(griot,approach,dt);
                return;
            }
            griot.path.Clear();
            griot.facing=(building.position-griot.position).normalized;
            griot.status="Inspiring";
        }

        public EntityState GriotInspiring(EntityState building)
        {
            if(griots.Count==0||building?.def.kind!=EntityKind.Building)return null;
            foreach(var griot in griots)
                if(griot.orders.Count>0&&griot.orders.Peek().kind==OrderKind.Inspire&&
                    griot.orders.Peek().target==building.id&&GriotAtWork(griot,building))
                    return griot;
            return null;
        }

        private float GriotBuildingRate(EntityState building,ProductionJob job=null)
        {
            if(GriotInspiring(building)==null)return 1;
            if(!building.Complete)return 1.75f;
            if(building.def.id=="town")return 1.10f;
            if(building.def.id=="dock"&&job?.kind=="Train")
                return Rules.Entity(job.item)?.fishingBoat==true?1.10f:1.30f;
            return 1.50f;
        }

        private float GriotMarchRate(EntityState unit)
        {
            if(griots.Count==0||unit.owner<0||unit.def.kind!=EntityKind.Unit||unit.def.waterborne)return 1;
            foreach(var griot in griots)
                if(griot!=unit&&griot.owner==unit.owner&&griot.Alive&&griot.garrisonedIn==0&&
                    (griot.position-unit.position).sqrMagnitude<=GriotInspireRadius*GriotInspireRadius&&
                    Layout.LandRegion(griot.position)==Layout.LandRegion(unit.position))
                    return 1.05f;
            return 1;
        }

        public bool GriotIntimidated(EntityState unit)=>unit.griotIntimidatedUntil>Time;

        private void FireGriotIntimidation(EntityState griot,EntityState target,float damage)
        {
            intimidatedUnits.Clear();
            foreach(var unit in Nearby(target.position,GriotIntimidationRadius))
                if(unit!=target&&unit.owner>=0&&unit.def.kind==EntityKind.Unit&&!unit.def.waterborne&&unit.garrisonedIn==0&&
                    AreEnemies(griot.owner,unit.owner)&&IsVisible(griot.owner,unit)&&
                    DryResourceConnection(target.position,unit.position))
                    intimidatedUnits.Add(unit);
            Strike(target);
            foreach(var unit in intimidatedUnits)Strike(unit);
            Emit("GriotIntimidation",griot.owner,griot.id,"Enemies intimidated",intimidatedUnits.Count+1,target.id,target.position);

            void Strike(EntityState unit)
            {
                ApplyDamage(unit,damage,DamageKind.Siege,griot.owner,griot.id);
                if(unit.Alive&&unit.owner>=0)unit.griotIntimidatedUntil=Time+GriotIntimidationSeconds;
            }
        }

        internal static bool RemoveGriotRules(RuleCatalog rules)
        {
            if(rules.Entity(Griot)==null)return false;
            rules.entities=Array.FindAll(rules.entities,entity=>entity.id!=Griot);
            rules.cards=Array.FindAll(rules.cards,card=>card.id!=TimbuktuUniversityCard);
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=TimbuktuUniversity);
            return true;
        }
    }
}
