using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Hausa="hausa", HausaMarket="hausa_livestock_market", HausaUniversity="hausa_university",
            HausaPalace="hausa_palace", HausaZebu="hausa_zebu", Maigadi="maigadi", HausaCannon="hausa_imported_cannon",
            HausaAkanMusketeer="hausa_akan_musketeer", HausaBerberCamel="hausa_berber_camel";
        public const string HausaAkanAlliance="hausa_akan_alliance", HausaBerberAlliance="hausa_berber_alliance";
        public const float HausaMatureAge=240, HausaMarketRadius=12, HausaUniversityRadius=20;
        private const float HausaInfluenceLimit=1000000;

        public float HausaInfluenceCost(string unit)=>HausaInfluencePrice(unit);

        private static int HausaInfluencePrice(string unit)=>unit switch
        {
            Maigadi=>190,
            HausaCannon=>320,
            HausaAkanMusketeer=>125,
            HausaBerberCamel=>145,
            _=>0
        };

        private static string HausaRequiredAlliance(string unit)=>unit switch
        {
            HausaAkanMusketeer=>HausaAkanAlliance,
            HausaBerberCamel=>HausaBerberAlliance,
            _=>""
        };

        private void AddHausaOpeningHerd()
        {
            if(HasScenario)return;
            var cattle=Rules.Entity(HausaZebu);
            if(cattle==null)return;
            foreach(var player in Players)
            {
                if(player.civilization!=Hausa)continue;
                var town=FindReceiver(player.id);
                if(town!=null&&FindSpawnPositions(town,1,cattle.radius,out var points,null,0,sameDryLand:true))
                    Spawn(cattle.id,player.id,points[0]);
            }
        }

        private bool HausaSite(int player,EntityState site,string definition)
            =>P(player)?.civilization==Hausa&&site!=null&&site.Alive&&site.Complete&&site.owner==player&&site.def.id==definition;

        public float HausaUniversityRate(EntityState university)
        {
            if(university==null||!HausaSite(university.owner,university,HausaUniversity))return 0;
            return HausaUniversityHasAnchor(university.owner,university.position)?.9f:.45f;
        }

        public bool HausaUniversityHasAnchor(int player,Vector2 point)
        {
            foreach(var anchor in Nearby(point,HausaUniversityRadius))
                if(anchor.Complete&&anchor.owner==player&&
                    (anchor.def.id is "town" or "trade_post" or HausaPalace)&&
                    DryResourceConnection(point,anchor.position))return true;
            return false;
        }

        private bool HausaMarketCovers(EntityState market,EntityState cow)
            =>HausaSite(cow.owner,market,HausaMarket)&&
                (market.position-cow.position).sqrMagnitude<=HausaMarketRadius*HausaMarketRadius&&
                DryResourceConnection(cow.position,market.position);

        public float HausaCattleInfluenceRate(EntityState cow)
        {
            if(cow==null||cow.def.id!=HausaZebu||!cow.Alive||cow.garrisonedIn!=0)return 0;
            foreach(var market in Nearby(cow.position,HausaMarketRadius))
                if(HausaMarketCovers(market,cow))return Mathf.Lerp(.08f,.25f,cow.hausaCattleAge/HausaMatureAge);
            return 0;
        }

        private void TickHausaSite(EntityState e,float dt)
        {
            if(e.owner<0||Players[e.owner].civilization!=Hausa)return;
            if(e.def.id==HausaUniversity&&e.Complete)
            {
                float earned=HausaUniversityRate(e)*dt;
                if(e.hausaUniversityXp)AwardXp(e.owner,earned,e.id,"University scholarship");
                else ChangeHausaInfluence(e.owner,earned);
            }
            else if(e.def.id==HausaZebu)
            {
                e.hausaCattleAge=Mathf.Min(HausaMatureAge,e.hausaCattleAge+dt);
                ChangeHausaInfluence(e.owner,HausaCattleInfluenceRate(e)*dt);
            }
        }

        private void ChangeHausaInfluence(int player,float amount)
            =>Players[player].influence=Mathf.Clamp(Players[player].influence+amount,0,HausaInfluenceLimit);

        private string HausaInfluenceReason(int player,string unit,int count)
        {
            int cost=HausaInfluencePrice(unit)*count;
            if(cost==0)return "";
            string alliance=HausaRequiredAlliance(unit);
            if(alliance!=""&&!Players[player].technologies.Contains(alliance))return "Requires the "+(alliance==HausaAkanAlliance?"Akan":"Berber")+" alliance";
            return Players[player].influence<cost?"Need "+cost+" Influence":"";
        }

        public EntityState HausaCattleForSale(int player,EntityState market)
        {
            if(!HausaSite(player,market,HausaMarket))return null;
            EntityState oldest=null;
            foreach(var cow in Nearby(market.position,HausaMarketRadius))
                if(cow.Alive&&cow.def.id==HausaZebu&&cow.owner==player&&cow.garrisonedIn==0&&HausaMarketCovers(market,cow)&&
                    (oldest==null||cow.hausaCattleAge>oldest.hausaCattleAge||cow.hausaCattleAge==oldest.hausaCattleAge&&cow.id<oldest.id))
                    oldest=cow;
            return oldest;
        }

        public int HausaCattleSaleValue(EntityState cow,bool forWood)
            =>cow?.def.id==HausaZebu?Mathf.RoundToInt(Mathf.Lerp(forWood?35:45,forWood?110:150,cow.hausaCattleAge/HausaMatureAge)):0;

        private CommandResult SetHausaUniversityMode(GameCommand command)
        {
            var university=command.actors.Length==1?Get(command.actors[0]):null;
            if(!HausaSite(command.player,university,HausaUniversity)||command.index is not (0 or 1))
                return CommandResult.Fail("Select your completed University and a valid output");
            university.hausaUniversityXp=command.index==1;
            return CommandResult.Ok(university.hausaUniversityXp?"University now earns XP":"University now earns Influence");
        }

        private CommandResult SellHausaCattle(GameCommand command)
        {
            var market=command.actors.Length==1?Get(command.actors[0]):null;
            var cow=Get(command.target);
            if(!HausaSite(command.player,market,HausaMarket)||cow?.def.id!=HausaZebu||!cow.Alive||cow.owner!=command.player||
                cow.garrisonedIn!=0||!HausaMarketCovers(market,cow)||command.index is not (0 or 1))
                return CommandResult.Fail("Select your Livestock Market and a nearby Zebu");
            bool wood=command.index==1;
            int amount=HausaCattleSaleValue(cow,wood);
            var owner=Players[command.player];var before=owner.resources;
            var proceeds=wood?new Cost(0,amount,0):new Cost(0,0,amount);
            var after=before+proceeds;
            if(!SnapshotCodec.Finite(after)||!ExactMarketDelta(Sub(after,before),proceeds))
                return CommandResult.Fail("Balance exceeds exchange precision");
            RemoveEntity(cow,-1,true);
            owner.resources=after;
            owner.marketIncome+=proceeds;
            RecordTransaction("HausaCattleSold",owner,market.id,cow.id,wood?"Sold Zebu for wood":"Sold Zebu for coin",proceeds,before);
            return CommandResult.Ok("Sold Zebu for "+amount+(wood?" wood":" coin"));
        }
    }
}
