using System;
using System.Collections.Generic;

namespace Frontier
{
    public partial class World
    {
        private static void ValidateTransportSnapshot(RuleCatalog rules,WorldSnapshot snapshot)
        {
            void Require(bool valid,string message){if(!valid)throw new ArgumentException("Invalid saved transport: "+message);}
            var entities=snapshot.entities;
            var byId=new Dictionary<int,EntitySnapshot>();foreach(var e in entities)byId.Add(e.state.id,e);
            int playerCount=snapshot.players.Length;
            var used=new int[playerCount];var halls=new int[playerCount];var citadels=new int[playerCount];
            foreach(var saved in entities)
            {
                var host=saved.state;var definition=rules.Entity(saved.definition);
                if(host.Alive&&host.owner>=0&&snapshot.players[host.owner].state.civilization==Inca)
                {
                    if(definition.kind==EntityKind.Unit)
                    {
                        int cost=PopulationCost(definition,snapshot.players[host.owner].technologies);
                        string shelter=byId.TryGetValue(host.garrisonedIn,out var parentBuilding)?parentBuilding.definition:null;
                        used[host.owner]+=cost-IncaShelterPopulationDiscount(shelter,cost);
                    }
                    if(definition.id==IncaReserveHall)halls[host.owner]++;
                    if(definition.id==IncaRidgeCitadel)citadels[host.owner]++;
                }
                if(definition.transportShip)
                {
                    Require(definition.waterborne&&definition.kind==EntityKind.Unit&&definition.transportCapacity>0,"host definition");
                    int load=0;var unique=new HashSet<int>();
                    foreach(int id in saved.occupants)
                    {
                        Require(unique.Add(id)&&byId.TryGetValue(id,out _),"cargo identity");
                        var cargo=byId[id];var unit=rules.Entity(cargo.definition);
                        Require(host.Alive&&cargo.state.Alive&&cargo.state.garrisonedIn==host.id&&cargo.state.owner==host.owner&&unit.kind==EntityKind.Unit&&!unit.waterborne,"cargo relationship");
                        load+=Math.Max(1,unit.population);
                    }
                    Require(load<=definition.transportCapacity,"capacity");
                }
                else if(saved.occupants.Length>0)
                {
                    Require(definition.kind==EntityKind.Building&&definition.garrison>=saved.occupants.Length,"shelter definition or capacity");
                    var unique=new HashSet<int>();foreach(int id in saved.occupants)
                    {
                        Require(unique.Add(id)&&byId.TryGetValue(id,out _),"shelter occupant identity");
                        var cargo=byId[id];var unit=rules.Entity(cargo.definition);
                        Require(unit.kind==EntityKind.Unit&&!unit.waterborne&&cargo.state.owner==host.owner&&cargo.state.garrisonedIn==host.id,"shelter relationship");
                        if(definition.id==IncaTambo)Require(host.Complete&&CanShelterInTambo(unit),"Tambo shelter occupant");
                        if(IsIncaMilitaryShelter(definition.id))
                            Require(host.Complete&&cargo.state.Alive&&cargo.state.Complete&&IncaMilitaryShelterUnit(unit),
                                "Inca military shelter occupant");
                        if(definition.id==IncaPlaza)
                            Require(host.Complete&&cargo.state.Alive&&cargo.state.Complete&&
                                (CanAttendLakotaCeremony(unit)||unit.id==IncaPriestess||
                                    unit.id==IncaLlama&&!cargo.state.livestockHarvesting),"Inca ceremony attendee");
                    }
                }
                if(!host.Alive||host.garrisonedIn==0)continue;
                Require(byId.TryGetValue(host.garrisonedIn,out var parent),"missing host");
                var parentDef=rules.Entity(parent.definition);
                if(definition.id==IncaLlama)Require(parentDef.id==IncaPlaza,"llama away from Assembly Court");
                if(!parentDef.transportShip)
                {Require(parentDef.kind==EntityKind.Building&&parentDef.garrison>0&&definition.kind==EntityKind.Unit&&!definition.waterborne&&host.owner==parent.state.owner&&Array.IndexOf(parent.occupants,host.id)>=0,"unlisted shelter occupant");continue;}
                Require(!definition.waterborne&&definition.kind==EntityKind.Unit&&host.owner==parent.state.owner&&parent.state.Alive&&Array.IndexOf(parent.occupants,host.id)>=0,"unlisted passenger");
            }
            for(int player=0;player<playerCount;player++)
            {
                var state=snapshot.players[player].state;
                if(state.civilization!=Inca)continue;
                Require(state.usedPopulation==used[player],"Inca sheltered population");
                if(!snapshot.hasScenarioDocument)
                    Require(halls[player]<=IncaMilitaryBuildingLimit(IncaReserveHall,state.age)&&
                        citadels[player]<=IncaMilitaryBuildingLimit(IncaRidgeCitadel,state.age),"Inca military building limits");
            }
        }
    }
}
