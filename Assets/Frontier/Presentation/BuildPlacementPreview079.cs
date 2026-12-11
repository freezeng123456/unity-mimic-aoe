using UnityEngine;

namespace Frontier
{
    // Advisory only: submitting Build still runs the authoritative command checks.
    // One snapped point and CanBuild reason drive both the outline and HUD text.
    public readonly struct BuildPlacementPreview079
    {
        public readonly bool Active;
        public readonly string BuildingId,Name,Reason;
        private readonly string ready;
        public readonly Vector2 Point;
        public readonly PalisadeLine Line;
        public bool Valid=>Active&&Reason=="";
        public string Label=>!Active?"":"PLACING  "+Name+"\n"+(Valid?ready:Reason);
        private BuildPlacementPreview079(string id,string name,Vector2 point,string reason,string ready="READY · valid footprint",PalisadeLine line=default)
        {Active=true;BuildingId=id;Name=name;Point=point;Reason=reason;this.ready=ready;Line=line;}
        public static BuildPlacementPreview079 EvaluatePalisade(PalisadeLine line,bool anchored)
        {
            if(line.Count<=0)return default;
            string ready=(anchored?"PLACE":"CHOOSE START")+" · "+line.Count+" segment"+(line.Count==1?"":"s")+" · "+line.Cost;
            return new BuildPlacementPreview079(line.Wall,"Palisade",line.Center(0),line.Reason,ready,line);
        }

        public static BuildPlacementPreview079 Evaluate(World world,int player,string id,Vector2 hover,int wagonId=0)
        {
            if(world==null||string.IsNullOrEmpty(id)||!SnapshotCodec.Finite(hover))return default;
            var definition=world?.Rules.Entity(id);
            string wagon=world.Get(wagonId)?.def.id;
            bool california=World.CaliforniaWagonProject(wagon)==id;
            bool alliance=World.AllianceBuilderCanPlace(wagon,id);
            if(player<0||player>=world.Players.Length||definition==null||definition.kind!=EntityKind.Building&&!california&&!alliance)return default;
            var point=world.BuildPoint(player,id,hover);
            if(california)
            {
                string name=id=="mine"?"Prospected Gold Mine":definition.name;
                return new BuildPlacementPreview079(id,name,point,world.CaliforniaWagonDeploymentReason(player,point,wagonId));
            }
            if(alliance)
            {
                string deployment=world.AllianceBuilderDeploymentReason(player,point,wagonId,id);
                return new BuildPlacementPreview079(id,definition.name,point,deployment,UniversityReady(deployment,"READY · no resource cost"));
            }
            string reason=id switch
            {
                "town" when wagonId>0=>world.CoveredWagonDeploymentReason(player,point,wagonId),
                "dock" when wagonId>0=>world.DockWagonDeploymentReason(player,point,wagonId),
                World.MountainMonastery when wagonId>0=>world.MonasteryBuilderDeploymentReason(player,point,wagonId),
                World.Dojo when wagonId>0=>world.DojoRickshawDeploymentReason(player,point,wagonId),
                World.Sheepfold when wagonId>0=>world.PastureWagonDeploymentReason(player,point,wagonId),
                "bank" when world.Get(wagonId)?.def.id==World.BankWagon=>world.BankWagonDeploymentReason(player,point,wagonId),
                World.IncaRidgeCitadel when wagonId>0=>world.RidgeworksDeploymentReason(player,point,wagonId),
                _ when wagonId>0&&world.IsFieldWorksBuilding(player,id)=>world.FieldWorksDeploymentReason(player,point,wagonId,id),
                _=>world.CanBuild(player,id,point)
            };
            if(id==World.MountainMonastery&&wagonId>0)
                return new BuildPlacementPreview079(id,definition.name,point,reason,"READY · no wood cost");
            if(id==World.AztecChinampa&&reason=="")
                return new BuildPlacementPreview079(id,definition.name,point,reason,
                    world.ChinampaIrrigated(point)?"READY · irrigated +30%":
                    world.ChinampaTerrainFactor(point,player)>1?"READY · dry raised beds +25%":"READY · dry raised beds");
            if(id==World.IncaTambo&&reason=="")
            {
                int links=world.PlannedIncaRoadCount(player,point);
                return new BuildPlacementPreview079(id,definition.name,point,reason,
                    $"{links} road {(links==1?"link":"links")} · +{Mathf.RoundToInt(world.IncaRoadBonusFor(player)*100)}% foot speed");
            }
            return new BuildPlacementPreview079(id,definition.name,point,reason,UniversityReady(reason,"READY · valid footprint"));

            string UniversityReady(string invalid,string fallback)
            {
                if(id!=World.HausaUniversity||!world.UniversityDistrictsEnabled||invalid!="")return fallback;
                var links=world.PreviewHausaUniversityLinks(player,point);
                float rate=links.Income*world.HausaUniversityIncomeFactor(player);
                return UniversityIncomeLabel(rate,world.HausaUniversityScholarship(player),links);
            }
        }

        internal static string UniversityIncomeLabel(float rate,bool scholarship,UniversityLinks links)
        {
            string output=$"{rate:0.##} {(scholarship?"XP":"Influence")}/s";
            if(links.Town>0)output+=" · Town Center";
            if(links.Palace>0)output+=" · Palace";
            if(links.TradingPost>0)output+=" · Trading Post";
            return output;
        }
        public static BuildPlacementPreview079 EvaluateWonder(World world,int player,string id,int town,string choice,Vector2 hover)
        {
            var definition=world.Rules.Entity(id);
            if(definition==null||!SnapshotCodec.Finite(hover))return default;
            var point=world.BuildPoint(player,id,hover);
            return new BuildPlacementPreview079(id,definition.name,point,world.WonderPlacementReason(player,world.Get(town),choice,point));
        }
    }
}
