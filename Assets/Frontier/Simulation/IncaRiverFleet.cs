namespace Frontier
{
    public partial class World
    {
        public const string IncaRaft="inca_reed_guard_raft";
        public const string IncaReedWeave="inca_reed_weave";
        public const string IncaReedPatrol="inca_reed_patrol_3";
        public const int IncaReedWeaveExtraRafts=3;

        private int IncaRaftsInTransit(int player,ShipmentJob arriving)
        {
            int count=0;
            foreach(var shipment in Players[player].shipments)
            {
                if(shipment==arriving)continue;
                var card=Rules.Card(shipment.card);
                if(card?.unit==IncaRaft)count+=ShipmentCargoCount(player,card,shipment);
            }
            return count;
        }
    }
}
