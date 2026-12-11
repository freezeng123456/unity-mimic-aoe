using System;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string AmericanSteamer="usa_steamer";
        public const string AmericanIronclad="usa_ironclad";
        public const string AmericanDualFleetCard="usa_paired_steam_fleet";
        public const string MississippiSteamersCard="usa_mississippi_steamers";
        public const string MississippiSteamers="usa_mississippi_steamers_upgrade";

        public const float FullSteamDuration=8f;
        public const float FullSteamCooldown=40f;
        public const float FullSteamSpeedFactor=1.4f;

        public static bool IsSteamer(string unit)=>unit is TexasSteamer or AmericanSteamer;
        public static bool IsIronclad(string unit)=>unit is TexasIronclad or AmericanIronclad;

        public static string PairedFleetSteamer(string card)=>card switch
        {
            TexasDualFleetCard=>TexasSteamer,
            AmericanDualFleetCard=>AmericanSteamer,
            _=>null
        };

        public static bool FullSteamActive(EntityState ship,float time)=>
            IsSteamer(ship?.def.id)&&ship.Alive&&ship.garrisonedIn==0&&
            ship.fullSteamReadyAt-time>FullSteamCooldown-FullSteamDuration;

        public bool CanUseFullSteam(int player,EntityState ship)=>
            IsSteamer(ship?.def.id)&&ship.Alive&&ship.Complete&&ship.owner==player&&ship.garrisonedIn==0&&
            IsWater(ship.position)&&!IsTrainingTransportRecruiting(ship)&&Time>=ship.fullSteamReadyAt;

        private CommandResult EngageFullSteam(GameCommand command)
        {
            int started=0;
            foreach(int id in command.actors)
            {
                var ship=Get(id);
                if(!CanUseFullSteam(command.player,ship))continue;
                ship.fullSteamReadyAt=Time+FullSteamCooldown;
                Emit("FullSteam",command.player,ship.id,"Full Steam",FullSteamDuration);
                started++;
            }
            return started>0?CommandResult.Ok("Full Steam"):
                CommandResult.Fail("Select a Steamer in the water with Full Steam ready and no recruits queued");
        }

        private float MississippiSteamerSightBonus(EntityState ship)=>
            ship.def.id==AmericanSteamer&&P(ship.owner)?.technologies.Contains(MississippiSteamers)==true?2:0;

        internal static bool RemoveAmericanSteamFleetRules(RuleCatalog rules)
        {
            if(rules.Entity(AmericanSteamer)==null)return false;
            rules.entities=Array.FindAll(rules.entities,unit=>unit.id is not (AmericanSteamer or AmericanIronclad));
            rules.cards=Array.FindAll(rules.cards,card=>card.id is not (MississippiSteamersCard or AmericanDualFleetCard));
            rules.techs=Array.FindAll(rules.techs,tech=>tech.id!=MississippiSteamers);
            return true;
        }
    }
}
