using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Sheep="sheep";
        private readonly HashSet<int> gatheredWildlife=new HashSet<int>();

        private static bool CanGraze(EntityState entity)
            =>entity!=null&&entity.Alive&&entity.owner<0&&entity.def.id is "deer" or Sheep or BeefCattle or LakotaBison;

        private void TickWildlife(float dt)
        {
            if(HasScenario)return;
            gatheredWildlife.Clear();
            foreach(var worker in Entities)
            {
                if(!worker.Alive||!worker.Worker||worker.garrisonedIn!=0||
                    worker.orders.Count==0||worker.orders.Peek().kind!=OrderKind.Gather)continue;
                var animal=Get(worker.orders.Peek().target);
                if(CanGraze(animal)&&(worker.position-animal.position).sqrMagnitude<=7*7)
                    gatheredWildlife.Add(animal.id);
            }

            foreach(var animal in Entities)
            {
                if(!CanGraze(animal)||gatheredWildlife.Contains(animal.id))continue;
                float time=Time+(animal.id%23)*1.17f;
                if(Mathf.Repeat(time,10)>2.75f)continue;
                uint heading=unchecked((uint)animal.id*747796405u+(uint)(time/10)*2891336453u);
                float angle=(heading>>16)*(2*Mathf.PI/65536);
                float radius=1.4f+(heading&255)*(1f/255);
                var destination=animal.origin+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*radius;
                float pace=animal.def.id is Sheep or BeefCattle?.85f:animal.def.id==LakotaBison?.9f:1.2f;
                var next=Vector2.MoveTowards(animal.position,destination,pace*dt);
                var move=next-animal.position;
                if(move.sqrMagnitude<.000001f||Layout.LandRegion(animal.origin)!=Layout.LandRegion(next)||
                    IsWater(next)||!Navigation.ClearLine(animal.position,next,animal.def.id==BeefCattle?animal.def.radius:.27f))continue;
                animal.facing=move.normalized;
                animal.position=next;
            }
        }
    }
}
