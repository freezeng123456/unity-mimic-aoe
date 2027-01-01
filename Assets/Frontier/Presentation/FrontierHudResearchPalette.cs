using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private bool researchPaletteOpen;
        private int researchPalettePage,researchPaletteProducer;
        private readonly HashSet<string> pendingResearch=new HashSet<string>();
        public bool IsResearchPaletteOpen=>researchPaletteOpen;

        private void ShowTechnologies(EntityState producer,int page)
        {
            if(!game.CanSubmitOrders||game.World==null||actionPanel==null||producer==null)return;
            EnsureActionContextCurrent();
            producer=game.World.Get(producer.id);
            if(producer==null||!producer.Alive||!producer.Complete||producer.owner!=game.LocalPlayerSlot||
                producer.def.kind!=EntityKind.Building||game.Controls.FirstSelected?.id!=producer.id||ResearchChoices(producer).Count==0)return;
            game.Controls.CancelTargetMode();
            if(ModalVisible)CloseModal();
            constructionPaletteOpen=false;researchPaletteOpen=true;
            researchPaletteProducer=producer.id;researchPalettePage=page;
            RebuildActions(producer);ResetConstructionScroll();
        }

        public bool CloseResearchPalette()
        {
            if(!researchPaletteOpen)return false;
            researchPaletteOpen=false;researchPaletteProducer=0;Help="";
            if(actionPanel!=null&&game.World!=null&&!game.InMenu)RebuildActions(game.Controls.FirstSelected);
            ResetConstructionScroll();return true;
        }

        private List<TechDef> ResearchChoices(EntityState producer)
        {
            var world=game.World;var player=world.Players[game.LocalPlayerSlot];var choices=new List<TechDef>();
            foreach(var technology in game.Rules.techs)
                if(!World.IsCivicOrder(technology.id)&&technology.levyCount==0&&technology.id!=World.IncaTerraceFestival&&world.ResearchBuilding(technology)==producer.def.id&&
                    world.ResearchFitsRevolution(player.id,technology)&&!world.DevelopmentExcluded(player.id,technology)&&
                    (technology.id is not (World.BritishArtilleryEngineers or World.BritishArmyResearch)||world.HasHausaBritishAlliance(player.id))&&
                    (technology.id!=World.FactoryMassProduction||!world.HasTexasRobberBarons(player.id))&&
                    (technology.id!=World.EmbassyArmsTrade||World.HasTribalEmbassy(player.civilization))&&
                    (!technology.requiresRevolution||player.politicalPhase!=PoliticalPhase.Empire&&
                        !world.RevolutionRetainsSettlers(player.id))&&
                    (string.IsNullOrEmpty(technology.civilization)||technology.civilization==player.civilization))choices.Add(technology);
            choices.Sort((a,b)=>a.age!=b.age?a.age.CompareTo(b.age):string.CompareOrdinal(a.id,b.id));
            return choices;
        }

        private string ResearchPendingKey(string technology)=>game.MatchId+"|"+game.LocalPlayerSlot+"|"+technology;

        private bool RebuildResearchPalette(EntityState producer)
        {
            if(producer.id!=researchPaletteProducer||!producer.Alive||!producer.Complete||producer.def.kind!=EntityKind.Building)
            {researchPaletteOpen=false;researchPaletteProducer=0;return false;}
            var choices=ResearchChoices(producer);
            if(choices.Count==0){researchPaletteOpen=false;researchPaletteProducer=0;return false;}
            int pageSize=choices.Count<=17?17:15;
            int pages=Mathf.CeilToInt(choices.Count/(float)pageSize);
            researchPalettePage=Mathf.Clamp(researchPalettePage,0,pages-1);
            var world=game.World;int player=game.LocalPlayerSlot,first=researchPalettePage*pageSize;
            for(int i=0;i<pageSize&&first+i<choices.Count;i++)
            {
                var technology=choices[first+i];
                string reason=pendingResearch.Contains(ResearchPendingKey(technology.id))?"Awaiting host confirmation":world.ProductionReason(player,producer,technology.id,true);
                string description=world.IndependenceActive&&technology.id=="ottoman_spahi_horses"?"Fort-trained Spahi gain 15% base health.":technology.description;
                string name=world.ResearchName(player,technology);
                if(name=="Tercio")description="Pikemen gain 40% base health and attack.";
                else if(world.CanTrainBritishRangers(player)&&name!=technology.name)description="Improves current, queued and future Rangers.";
                if(technology.id==World.AkanPalmOil&&world.SharedTeamResources)
                    description+=" This uses your team's shared food stockpile.";
                int influence=world.InfluenceCost(technology.id);
                string price=influence>0?influence+" INFLUENCE":ShortCost(world.ResearchCost(technology,player));
                if(string.IsNullOrEmpty(price))price="Free";
                string summary=name=="Tercio"||World.DevelopmentResearch(technology.id)?"":TechSummary(technology);
                float seconds=world.ResearchSeconds(technology,player);
                string tooltip=price+" · "+seconds.ToString("0.#")+"s research\nAge "+technology.age+
                    (string.IsNullOrEmpty(summary)?"":"\n"+summary)+"\n"+description;
                if(world.AttractsApprentice(player,technology))tooltip+="\nGuilds · one settler at the Town Center on completion";
                if(World.DevelopmentResearch(technology.id))
                {
                    var path=World.DevelopmentFor(technology.civilization);
                    var order=game.Rules.Tech((technology.id==path.economy?"supply_order_":"company_order_")+technology.civilization);
                    tooltip+="\n"+TraditionLocation(technology.civilization);
                    if(order!=null)tooltip+="\nIV orders · "+game.Rules.Entity(order.building).name+" · "+order.name;
                }
                if(world.HasSonghaiAlliance(player)&&technology.id is (World.TimbuktuChronicle or World.MansaMusaEpic)&&
                    !world.Players[player].technologies.Contains(technology.id))
                    tooltip+="\nCurrent return · "+world.SonghaiPayout(player,technology.id).ToString("0.#")+
                        (technology.id==World.TimbuktuChronicle?" Influence":" Coin");
                string prerequisite=world.ResearchPrerequisite(player,technology);
                if(!string.IsNullOrEmpty(prerequisite))
                {
                    string requirement="Requires "+(world.ResearchName(player,game.Rules.Tech(prerequisite))??prerequisite);
                    tooltip+="\n"+requirement;
                    if(reason!=""&&reason!=requirement&&reason!="Requires "+prerequisite)tooltip+="\n"+reason;
                }
                else if(reason!="")tooltip+="\n"+reason;
                AddCompactCommand(i,name+"\nRESEARCH",()=>SubmitResearch(producer.id,technology.id),tooltip,reason=="",study:technology);
            }
            AddCompactCommand(pages==1?choices.Count:15,"BACK [Esc]",()=>CloseResearchPalette(),"Return to building commands.",true);
            if(pages>1)
            {
                AddCompactCommand(16,"PREVIOUS",()=>ChangeResearchPage(-1),"Research page "+(researchPalettePage+1)+" / "+pages,researchPalettePage>0);
                AddCompactCommand(17,"NEXT",()=>ChangeResearchPage(1),"Research page "+(researchPalettePage+1)+" / "+pages,researchPalettePage+1<pages);
            }
            return true;
        }

        private void SubmitResearch(int producerId,string technology)
        {
            if(!World.IsCivicOrder(technology)&&(!researchPaletteOpen||researchPaletteProducer!=producerId))return;
            if(!game.CanSubmitOrders||game.World==null||game.Controls.FirstSelected?.id!=producerId)return;
            int player=game.LocalPlayerSlot;string match=game.MatchId,key=ResearchPendingKey(technology);
            if(pendingResearch.Contains(key))return;
            string reason=game.World.ProductionReason(player,game.World.Get(producerId),technology,true);
            if(reason!=""){game.Notify(reason);InvalidateActions();return;}
            pendingResearch.Add(key);InvalidateActions();
            SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.Research,actors=new[]{producerId},item=technology},result=>
            {
                if(this==null)return;
                pendingResearch.Remove(key);
                // A receipt refreshes availability without reopening a palette
                // that the player has closed or replacing a newer modal.
                if(match==game.MatchId&&player==game.LocalPlayerSlot)InvalidateActions();
            });
        }

        private void ChangeResearchPage(int direction)
        {researchPalettePage+=direction;RebuildActions(game.Controls.FirstSelected);ResetConstructionScroll();}
    }
}
