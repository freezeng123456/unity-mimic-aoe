using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string GreatBuddha="great_buddha";
        public const float InformersDuration=20, InformersCooldown=180;
        public static readonly Cost InformersCost=new Cost(0,0,200);

        private static float InformersExpiry(PlayerState player)=>player.informersReadyAt-InformersCooldown+InformersDuration;

        public float InformersCooldownRemaining(int player)=>Mathf.Max(0,(P(player)?.informersReadyAt??0)-Time);

        public float InformersActiveRemaining(int player)=>IsPlayerActive(player)?
            Mathf.Max(0,InformersExpiry(Players[player])-Time):0;

        public string InformersReason(int player,EntityState wonder)
        {
            if(!IsPlayerActive(player)||Players[player].civilization!=Japanese||Players[player].age<2||
                wonder==null||wonder.owner!=player||!wonder.Alive||!wonder.Complete||wonder.def.id!=GreatBuddha)
                return "Select your completed Great Buddha";
            if(InformersCooldownRemaining(player)>0)return "Informers is recharging";
            return CanAfford(player,InformersCost)?"":"Need "+InformersCost;
        }

        private CommandResult UseInformers(GameCommand command)
        {
            var wonder=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=InformersReason(command.player,wonder);
            if(reason!="")return CommandResult.Fail(reason);
            Pay(command.player,InformersCost,wonder.id,"Informers");
            Players[command.player].informersReadyAt=Time+InformersCooldown;
            RefreshWorldVisibility();
            var sight=Emit("InformersUsed",command.player,wonder.id,"Enemy sight shared",InformersDuration);
            sight.visibilityMask=0;
            for(int viewer=0;viewer<Players.Length;viewer++)
                if(AreAllies(viewer,command.player))sight.visibilityMask|=1<<viewer;
            return CommandResult.Ok("Informers is revealing enemy sight");
        }

        private void RevealInformersVision(int player)
        {
            foreach(var enemy in Entities)
                if(AreEnemies(player,enemy.owner)&&IsPlayerActive(enemy.owner)&&Visibility.ProvidesVision(enemy))
                    Fog.Reveal(player,enemy.position,Mathf.CeilToInt(enemy.def.vision));
        }
    }
}
