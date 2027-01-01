using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed class BannerArmyMember
    {
        public readonly string unit;
        public readonly int count;
        internal BannerArmyMember(string unit,int count){this.unit=unit;this.count=count;}
    }

    public sealed class BannerArmyDef
    {
        public readonly string id,name,producer;
        public readonly int age;
        public readonly float seconds,palaceSeconds;
        public readonly Cost cost;
        public readonly IReadOnlyList<BannerArmyMember> units;

        internal BannerArmyDef(string id,string name,string producer,int age,Cost cost,float seconds,float palaceSeconds,
            string first,int firstCount,string second,int secondCount)
        {
            this.id=id;this.name=name;this.producer=producer;this.age=age;this.cost=cost;this.seconds=seconds;this.palaceSeconds=palaceSeconds;
            units=Array.AsReadOnly(new[]{new BannerArmyMember(first,firstCount),new BannerArmyMember(second,secondCount)});
        }
    }

    public partial class World
    {
        public const string Chinese="chinese", WarAcademy="war_academy", ChineseCastle="chinese_castle",
            SummerPalace="summer_palace", ChineseVillage="village";
        public const string BannerArmyJob="BannerArmy", SummerPalaceArmyJob="SummerPalaceArmy";
        private const string PalaceBannerPaused="paused";

        public static readonly IReadOnlyList<BannerArmyDef> BannerArmies=Array.AsReadOnly(new[]
        {
            new BannerArmyDef("banner_old_han","Old Han Army",WarAcademy,2,new Cost(255,165,0),30,140,
                "chu_ko_nu",3,"qiang_pikeman",3),
            new BannerArmyDef("banner_standard","Standard Army",WarAcademy,2,new Cost(255,105,50),32,145,
                "chu_ko_nu",3,"steppe_rider",2),
            new BannerArmyDef("banner_ming","Ming Army",WarAcademy,2,new Cost(225,45,115),35,150,
                "qiang_pikeman",2,"keshik",3),
            new BannerArmyDef("banner_territorial","Territorial Army",WarAcademy,3,new Cost(335,0,255),35,195,
                "changdao_swordsman",3,"arquebusier",3),
            new BannerArmyDef("banner_imperial","Imperial Army",WarAcademy,3,new Cost(320,0,310),38,195,
                "arquebusier",3,"iron_flail",2),
            new BannerArmyDef("banner_mongolian","Mongolian Army",ChineseCastle,3,new Cost(145,140,275),40,205,
                "keshik",3,"hand_mortar",3),
            new BannerArmyDef("banner_black_flag","Black Flag Army",ChineseCastle,3,new Cost(145,85,235),40,200,
                "arquebusier",3,"flamethrower",1),
            new BannerArmyDef("banner_forbidden","Forbidden Army",WarAcademy,4,new Cost(345,0,315),42,210,
                "iron_flail",2,"meteor_hammer",2)
        });

        public static BannerArmyDef GetBannerArmy(string id)
        {
            foreach(var banner in BannerArmies)if(banner.id==id)return banner;
            return null;
        }

        private static bool IsBannerProducer(string id)=>id==WarAcademy||id==ChineseCastle||id==SummerPalace;

        private static int BannerPopulation(RuleCatalog rules,BannerArmyDef banner)
        {
            if(banner==null)return -1;
            int population=0;
            foreach(var member in banner.units)
            {
                var unit=rules.Entity(member.unit);
                if(unit==null||unit.kind!=EntityKind.Unit||unit.civilization!=Chinese||unit.waterborne||unit.age>banner.age)return -1;
                population+=unit.population*member.count;
            }
            return population;
        }

        public int BannerArmyPopulation(string id)=>Mathf.Max(0,BannerPopulation(Rules,GetBannerArmy(id)));

        private bool ChineseBannerSite(int player,EntityState site)=>IsPlayerActive(player)&&P(player).civilization==Chinese&&
            site!=null&&site.owner==player&&site.Alive&&site.Complete&&site.garrisonedIn==0&&IsBannerProducer(site.def.id);

        public string BannerArmyReason(int player,EntityState producer,string id)
        {
            var banner=GetBannerArmy(id);
            if(banner==null)return "Choose a Banner Army";
            if(!ChineseBannerSite(player,producer)||producer.def.id!=banner.producer)
                return "Select your completed "+(Rules.Entity(banner.producer)?.name??banner.producer);
            var state=P(player);
            if(state.age<banner.age)return "Requires age "+banner.age;
            if(producer.queue.Count>=6)return "Production queue full";
            int population=BannerPopulation(Rules,banner);
            if(population<=0)return "Banner formation unavailable";
            if(state.usedPopulation+state.reservedPopulation+population>Mathf.Min(state.populationCap,Rules.populationLimit))
                return "Need more housing for the whole Banner Army";
            return CanAfford(player,banner.cost)?"":"Need "+banner.cost;
        }

        private CommandResult QueueBannerArmy(GameCommand command,EntityState producer,BannerArmyDef banner)
        {
            string reason=BannerArmyReason(command.player,producer,banner.id);
            if(reason!="")return CommandResult.Fail(reason);
            int population=BannerArmyPopulation(banner.id);
            Pay(command.player,banner.cost,producer.id,banner.name);
            Players[command.player].reservedPopulation+=population;
            producer.queue.Add(new ProductionJob{item=banner.id,kind=BannerArmyJob,count=1,duration=banner.seconds,
                paid=banner.cost,population=population});
            Emit("ProductionQueued",command.player,producer.id,banner.id,1);
            Emit("BannerArmyQueued",command.player,producer.id,banner.id,population);
            return CommandResult.Ok(banner.name+" queued");
        }

        public static ProductionJob SummerPalaceBannerJob(EntityState site)=>
            site?.def.id==SummerPalace&&site.queue.Count==1&&site.queue[0].kind==SummerPalaceArmyJob?site.queue[0]:null;

        public static bool SummerPalaceBannerPaused(EntityState site)=>SummerPalaceBannerJob(site)?.choice==PalaceBannerPaused;

        public string SummerPalaceModeReason(int player,EntityState site,string id)
        {
            if(!ChineseBannerSite(player,site)||site.def.id!=SummerPalace)return "Select your completed Summer Palace";
            if(string.IsNullOrEmpty(id))return SummerPalaceBannerJob(site)!=null?"":"Choose a Summer Palace banner first";
            var banner=GetBannerArmy(id);
            if(BannerPopulation(Rules,banner)<=0)return "Choose a Banner Army";
            return P(player).age>=banner.age?"":"Requires age "+banner.age;
        }

        private CommandResult SetSummerPalaceMode(GameCommand command)
        {
            var site=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=SummerPalaceModeReason(command.player,site,command.item);
            if(reason!="")return CommandResult.Fail(reason);
            var current=SummerPalaceBannerJob(site);
            if(string.IsNullOrEmpty(command.item))
            {
                current.choice=SummerPalaceBannerPaused(site)?"":PalaceBannerPaused;
                site.status=current.choice==PalaceBannerPaused?"Summer Palace training paused":"Summer Palace training";
                Emit("SummerPalaceTrainingToggled",site.owner,site.id,site.status);
                return CommandResult.Ok(site.status);
            }
            if(current?.item==command.item)current.choice="";
            else
            {
                var banner=GetBannerArmy(command.item);
                site.queue.Clear();
                site.queue.Add(new ProductionJob{item=banner.id,kind=SummerPalaceArmyJob,count=1,duration=banner.palaceSeconds});
                Emit("SummerPalaceBannerSelected",site.owner,site.id,banner.id);
            }
            site.status="Summer Palace training";
            return CommandResult.Ok(site.status);
        }

        private void TickBannerArmy(EntityState site,ProductionJob job,float dt)
        {
            bool automatic=job.kind==SummerPalaceArmyJob;
            if(automatic&&job.choice==PalaceBannerPaused)return;
            if(!automatic)dt*=BannerRotationRate(site,job.item)*(ActiveConsulateRelation(site.owner)==MissionRussia?1.15f:1);
            job.elapsed=Mathf.Min(job.duration,job.elapsed+dt);
            if(job.elapsed<job.duration)return;
            var banner=GetBannerArmy(job.item);
            var state=Players[site.owner];
            if(automatic&&state.usedPopulation+state.reservedPopulation+BannerArmyPopulation(banner.id)>Mathf.Min(state.populationCap,Rules.populationLimit))
            {site.status="Summer Palace waiting for housing";return;}

            var first=Rules.Entity(banner.units[0].unit);
            var second=Rules.Entity(banner.units[1].unit);
            int firstCount=banner.units[0].count,secondCount=banner.units[1].count;
            // Place the larger units first. Both legs must fit before a single
            // reservation is released or an entity is added to the world.
            if(first.radius<second.radius)
            {
                (first,second)=(second,first);
                (firstCount,secondCount)=(secondCount,firstCount);
            }
            if(!FindSpawnPositions(site,firstCount,first.radius,out var firstPoints)||
                !FindSpawnPositions(site,secondCount,second.radius,out var secondPoints,firstPoints,first.radius))
            {site.status=automatic?"Summer Palace exit blocked":"Banner Army exit blocked";return;}

            if(automatic)job.elapsed=0;
            else
            {
                site.queue.RemoveAt(0);
                state.reservedPopulation=Mathf.Max(0,state.reservedPopulation-job.population);
            }
            var produced=new List<EntityState>(firstCount+secondCount);
            SpawnGroup(first,firstPoints);
            SpawnGroup(second,secondPoints);
            if(!automatic&&BannerDistrict(site))
            {
                if(BannerRotationRate(site,banner.id)>1)Emit("BannerRotation",site.owner,site.id,banner.name);
                state.tradition.lastBanner=banner.id;
            }
            AssignProducerRally(site,produced);
            site.status=automatic?"Summer Palace training":"Ready";
            Emit(automatic?"SummerPalaceBannerArrived":"BannerArmyTrained",site.owner,site.id,banner.id,produced.Count);

            void SpawnGroup(EntityDef unit,List<Vector2> points)
            {
                foreach(var point in points)
                {
                    var recruit=Spawn(unit.id,site.owner,point);produced.Add(recruit);state.trained++;
                    if(!automatic)AwardXp(site.owner,unit.trainXp,site.id,"Unit trained");
                    Emit("UnitTrained",site.owner,site.id,unit.id,1,recruit.id);
                }
            }
        }
    }
}
