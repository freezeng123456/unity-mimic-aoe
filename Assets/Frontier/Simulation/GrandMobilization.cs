using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string GrandMobilizationMode="grand_mobilization";
        public const string GrandMobilizationName="Grand Mobilization";
        public bool MobilizationActive=>MapObjective.mode==GrandMobilizationMode;
        public static readonly Cost MobilizationReserve=new Cost(10000,10000,10000);

        // Equal military population, different opening matchups. These units and extra
        // civilians use the same paths and population caps as ordinary reinforcement.
        public static (string line,int count,string support,int auxiliaries) OpeningCompany(string civ)=>civ switch
        {
            "coast"=>("longbow",5,"pike",3),
            "river"=>("halberdier",4,"carabineer",4),
            "france"=>("skirmisher",2,"cuirassier",2),
            "ottoman"=>("janissary",4,"deli",2),
            "wayfarer"=>("convoy_gunner",4,"outrider",2),
            "highland"=>("shield_guard",4,"culverin",1),
            Portuguese=>("cassador",4,"organ_gun",1),
            Spanish=>("rodelero",4,"lancer",2),
            German=>("doppelsoldner",2,"uhlan",2),
            Swedish=>("carolean",5,"leather_cannon",1),
            Japanese=>("yumi",4,"samurai",2),
            Chinese=>("chu_ko_nu",5,"qiang_pikeman",3),
            Indian=>("sepoy",4,"sowar",4),
            Russian=>("strelet",5,"cossack",3),
            Hausa=>("fulani_archer",4,"hausa_raider",4),
            Ethiopian=>("neftenya",4,"shotel_warrior",4),
            Inca=>("inca_pass_guard",4,"inca_ridgeline_slinger",2),
            Haudenosaunee=>("haud_woodland_marksman",4,"haud_stockade_guard",4),
            Aztec=>("aztec_lake_bowman",4,"aztec_embankment_sapper",2),
            Italian=>("italian_billman",4,"musketeer",4),
            "malta"=>("malta_warden",4,"hussar",2),
            Lakota=>("lakota_cetan_bow",4,"lakota_axe_rider",2),
            UnitedStates=>("usa_regular",4,"usa_volunteer_dragoon",2),
            Mexico=>("mx_guard",4,"mx_vaquero",2),
            Denmark=>("dk_strait_guard",4,"dk_fjord_ranger",4),
            Poland=>("pl_foot_rifle",2,"pl_winged_lancer",2),
            _=>("",0,"",0)
        };

        private string PlanMobilization(out List<(int owner,string unit,Vector2 point)> roster)
        {
            roster=new List<(int,string,Vector2)>();
            if(HasScenario||MaxAge<3)return "Grand Mobilization requires a standard map and age III or higher.";
            foreach(var p in Players)
            {
                var town=ObjectiveTown(p.id);
                var company=OpeningCompany(p.civilization);
                var line=Rules.Entity(company.line);var support=Rules.Entity(company.support);
                var worker=OpeningWorkerDefinition(p.id);
                if(town==null||worker==null||line==null||support==null||!EntityAvailable(p.id,line)||!EntityAvailable(p.id,support)||
                    UnitAge(p.id,line)>3||UnitAge(p.id,support)>3)return "No legal opening force for this civilization";
                int population=company.count*PopulationCost(p.id,line)+company.auxiliaries*PopulationCost(p.id,support);
                int room=p.populationCap-p.usedPopulation-p.reservedPopulation-population;
                if(room<0)return "Opening troops need more housing";
                int workers=Mathf.Min(room,4)/Mathf.Max(1,PopulationCost(p.id,worker));
                int soldiers=company.count+company.auxiliaries;
                float radius=Mathf.Max(worker.radius,Mathf.Max(line.radius,support.radius));
                if(!FindSpawnPositions(town,soldiers+workers,radius,out var positions,null,0,true))
                    return "No clear deployment ground near every town";
                for(int i=0;i<positions.Count;i++)
                    roster.Add((p.id,i<company.count?company.line:i<soldiers?company.support:worker.id,positions[i]));
            }
            return "";
        }

        private void Mobilize(List<(int owner,string unit,Vector2 point)> roster)
        {
            foreach(var p in Players)
            {
                p.age=3;
                p.ageHistory.Clear();
                p.ageHistory.Add("III @ 0s");
                p.resources+=MobilizationReserve;
                p.shipmentTokens+=2;
                if(UsesExport(p.civilization))p.export+=180;
                if(UsesInfluence(p.civilization))ChangeInfluence(p.id,300);
                RecomputePopulationCap(p.id);
                Emit("Mobilized",p.id,ObjectiveTown(p.id).id,GrandMobilizationName);
            }
            foreach(var entry in roster)Spawn(entry.unit,entry.owner,entry.point);
            RefreshWorldVisibility();
        }
    }
}
