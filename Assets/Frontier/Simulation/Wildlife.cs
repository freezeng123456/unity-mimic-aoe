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

        private static bool IsHuntableHerd(EntityState animal)=>animal.owner<0&&animal.def.id is "deer" or LakotaBison;

        // A fresh kill starts one flight, even with several hunters on the same target.
        // Keep the original region and the new grazing centre in sync with the run.
        private void DriveHerd(EntityState hunter,EntityState quarry)
        {
            if(HasScenario||!hunter.Worker)return;
            var heading=(quarry.position-hunter.position).normalized;
            if(heading.sqrMagnitude<.5f)return;
            int region=Layout.LandRegion(quarry.position);
            foreach(var other in Nearby(quarry.position,9))
            {
                if(other==quarry||!other.Alive||other.owner>=0||other.def.id!=quarry.def.id||
                    other.remaining<other.def.amount||gatheredWildlife.Contains(other.id)||
                    other.herdRunUntil>Time||Layout.LandRegion(other.position)!=region||
                    (other.position-quarry.position).sqrMagnitude>81||
                    !Navigation.ClearLine(quarry.position,other.position,.2f))continue;
                var spread=(other.position-quarry.position).normalized;
                other.facing=(heading+.26f*spread).normalized;
                other.herdRunUntil=Time+1.65f;
            }
        }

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
                if(!CanGraze(animal))continue;
                if(gatheredWildlife.Contains(animal.id)||IsHuntableHerd(animal)&&animal.remaining<animal.def.amount)
                {animal.herdRunUntil=0;continue;}
                if(animal.herdRunUntil>Time)
                {
                    var point=animal.position+animal.facing*(Mathf.Min(3.6f,animal.def.speed)*dt);
                    if(Layout.LandRegion(animal.origin)!=Layout.LandRegion(point)||IsWater(point)||
                        !Navigation.ClearLine(animal.position,point,animal.def.radius))
                    {animal.herdRunUntil=0;continue;}
                    animal.position=animal.origin=point;
                    continue;
                }
                animal.herdRunUntil=0;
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
