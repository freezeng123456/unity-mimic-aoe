using System;
using UnityEngine;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private bool constructionPaletteOpen;
        private int constructionPalettePage;
        public bool IsConstructionPaletteOpen=>constructionPaletteOpen;

        public void ShowBuildMenu()
        {
            if(!game.CanSubmitOrders||game.World==null||actionPanel==null)return;
            // Synchronize selection before opening: the next input edge must not
            // mistake this selection for a change made after the palette opened.
            EnsureActionContextCurrent();
            game.Controls.CancelTargetMode();
            var buildings=ConstructionChoices(out bool builder,out bool wagon,out bool coveredWagon,out bool dojoRickshaw);
            if(game.Controls.FirstSelected==null||buildings.Length==0)
            {game.Notify("Select settlers, an Envoy or a construction wagon before opening the building menu");return;}
            if(coveredWagon&&!builder&&!wagon){game.Controls.BeginBuild("town");return;}
            if(dojoRickshaw&&!builder&&!wagon&&!coveredWagon){game.Controls.BeginBuild(World.Dojo);return;}
            if(!builder&&game.Controls.FirstSelected.def.id==World.IncaRidgeworksTrain)
            {game.Controls.BeginBuildFromCommand(World.IncaRidgeCitadel);return;}
            researchPaletteOpen=false;constructionPaletteOpen=true;constructionPalettePage=0;
            RebuildActions(game.Controls.FirstSelected);ResetConstructionScroll();
        }

        public bool CloseConstructionPalette()
        {
            if(!constructionPaletteOpen)return false;
            constructionPaletteOpen=false;Help="";
            if(actionPanel!=null&&game.World!=null&&!game.InMenu)RebuildActions(game.Controls.FirstSelected);
            ResetConstructionScroll();return true;
        }

        private void ResetConstructionScroll()
        {
            if(actionScroll==null)return;
            actionScroll.StopMovement();actionScroll.verticalNormalizedPosition=1;
            ((RectTransform)actionPanel).anchoredPosition=Vector2.zero;
        }

        private bool CanBuildWithSelection(string building)
        {
            var world=game.World;int player=game.LocalPlayerSlot;
            return game.Controls.Selected.Exists(id=>
            {var actor=world.Get(id);return actor!=null&&actor.owner==player&&world.CanConstruct(actor,building);});
        }

        private EntityDef[] ConstructionChoices(out bool builder,out bool wagon,out bool coveredWagon,out bool dojoRickshaw)
        {
            var world=game.World;int player=game.LocalPlayerSlot;
            builder=CanBuildWithSelection("trade_post");
            wagon=game.Controls.Selected.Exists(id=>
            {var actor=world.Get(id);return actor!=null&&actor.Alive&&actor.owner==player&&actor.garrisonedIn==0&&actor.def.id=="factory_wagon";});
            coveredWagon=game.Controls.Selected.Exists(id=>
            {var actor=world.Get(id);return actor?.def.id==World.CoveredWagon&&actor.owner==player&&world.CanConstruct(actor,"town");});
            dojoRickshaw=CanBuildWithSelection(World.Dojo);
            bool factoryWagon=wagon;
            var buildings=Array.FindAll(game.Rules.entities,definition=>definition.kind==EntityKind.Building&&
                world.EntityAvailable(player,definition)&&definition.id!=World.PalisadeWallNorth&&(definition.id!="dock"||world.Layout.HasWater)&&
                (definition.id=="factory"&&factoryWagon||CanBuildWithSelection(definition.id)));
            int featuredCount=0;
            foreach(string id in new[]{World.PalisadeWall,World.Torp,World.Shrine,World.Consulate,World.Dojo,World.ChineseVillage,World.WarAcademy,World.ChineseCastle,World.IncaHouse,World.IncaPlaza,World.IncaReserveHall,World.IncaRidgeCitadel,World.Sheepfold,World.SpanishRecruitmentMission,World.BritishTavern,World.Saloon,World.ItalianLoggia,World.AsianMonastery,World.NativeEmbassy})
            {
                int index=Array.FindIndex(buildings,definition=>definition.id==id);if(index<0)continue;
                var featured=buildings[index];
                if(index>featuredCount)Array.Copy(buildings,featuredCount,buildings,featuredCount+1,index-featuredCount);
                buildings[featuredCount++]=featured;
            }
            return buildings;
        }

        private bool RebuildConstructionPalette()
        {
            var buildings=ConstructionChoices(out _,out bool wagon,out bool coveredWagon,out _);
            if(buildings.Length==0){constructionPaletteOpen=false;return false;}
            // Eighteen tiles fit the command tray without scrolling. Pagination
            // reserves its final row positions so navigation never moves offscreen.
            int pageSize=buildings.Length<=17?17:15;
            int pages=Mathf.CeilToInt(buildings.Length/(float)pageSize);
            constructionPalettePage=Mathf.Clamp(constructionPalettePage,0,pages-1);
            var world=game.World;int player=game.LocalPlayerSlot;
            bool pastureWagon=game.Controls.Selected.Exists(id=>world.Get(id) is EntityState actor&&
                actor.def.id==World.PastureWagon&&actor.owner==player&&world.CanConstruct(actor,World.Sheepfold));
            bool bankWagon=game.Controls.Selected.Exists(id=>world.Get(id) is EntityState actor&&
                actor.def.id==World.BankWagon&&actor.owner==player&&world.CanConstruct(actor,"bank"));
            bool dockWagon=game.Controls.Selected.Exists(id=>world.Get(id) is EntityState actor&&
                actor.def.id==World.DockWagon&&actor.owner==player&&world.CanConstruct(actor,"dock"));
            bool monasteryBuilder=game.Controls.Selected.Exists(id=>world.Get(id) is EntityState actor&&actor.owner==player&&
                actor.def.id==World.MountainMonasteryBuilder&&world.CanConstruct(actor,World.MountainMonastery));
            bool ridgeTrain=game.Controls.Selected.Exists(id=>world.Get(id) is EntityState actor&&
                actor.def.id==World.IncaRidgeworksTrain&&actor.owner==player&&world.CanConstruct(actor,World.IncaRidgeCitadel));
            bool fieldWagon=world.ExpeditionRushActive&&game.Controls.Selected.Exists(id=>world.Get(id) is EntityState actor&&
                actor.def.id==World.FieldWorksWagon&&actor.owner==player&&world.CanConstruct(actor,"market"));
            int first=constructionPalettePage*pageSize;
            for(int i=0;i<pageSize&&first+i<buildings.Length;i++)
            {
                var definition=buildings[first+i];int age=world.UnitAge(player,definition);
                bool deployTown=definition.id=="town"&&coveredWagon;
                bool deployDojo=definition.id==World.Dojo;
                bool deployFactory=definition.id=="factory"&&wagon&&!world.IndependenceActive;
                bool deployPasture=definition.id==World.Sheepfold&&pastureWagon;
                bool deployBank=definition.id=="bank"&&bankWagon;
                bool deployRidge=definition.id==World.IncaRidgeCitadel&&ridgeTrain;
                bool deployField=fieldWagon&&world.IsFieldWorksBuilding(player,definition.id);
                bool deployDock=definition.id=="dock"&&dockWagon;
                bool deployMonastery=definition.id==World.MountainMonastery&&monasteryBuilder;
                bool deployAlliance=game.Controls.Selected.Exists(id=>world.Get(id) is EntityState actor&&actor.owner==player&&
                    World.AllianceBuilderCanPlace(actor.def.id,definition.id)&&world.CanConstruct(actor,definition.id));
                if(deployDock)age=1;
                if(deployMonastery)age=2;
                if(deployField)age=world.FieldWorksAge(player,definition);
                bool free=deployTown||deployDojo||deployFactory||deployPasture||deployBank||deployRidge||deployField||deployDock||deployMonastery||deployAlliance;
                var cost=world.EntityCost(player,definition);
                string reason=world.Players[player].age<age?"Requires age "+age:world.IndustrialBuildingReason(player,definition.id);
                if(reason=="")reason=world.IncaMilitaryBuildingLimitReason(player,definition.id);
                if(reason=="")reason=world.ContractHouseLimitReason(player,definition.id);
                if(reason=="")reason=world.HausaCivicBuildingLimitReason(player,definition.id);
                if(reason==""&&definition.id==World.NativeEmbassy&&!world.MayFoundNativeEmbassy(player))
                    reason="Requires an active settlement alliance";
                if(reason==""&&!free&&!world.CanAfford(player,cost))reason="Need "+ShortCost(cost);
                string deployment=deployField?"Field Works Wagon":deployRidge?"Ridgeworks Pack Train":deployTown?"Covered Wagon":deployDojo?"Dojo Rickshaw":deployFactory?"Factory Wagon":deployPasture?"Pasture Wagon":deployBank?"Bank Wagon":deployDock?"Dock Wagon":deployAlliance?"Builder":"";
                string description=(free?deployment+" · no resource cost":ShortCost(cost))+"\nAge "+age+" · Construction "+(deployDock?definition.time*.5f:definition.time)+"s\n"+
                    ModeDescription(world,definition,definition.description)+(reason==""?"":"\n"+reason);
                if(deployMonastery)
                    description="No wood cost · Construction "+(definition.time/World.MonasteryBuilderSpeed).ToString("0.#")+"s\nChoose a visible, unclaimed coin mine.";
                if(deployAlliance)description="No resource cost · Construction "+definition.time+"s\nChoose a visible construction site.";
                if(World.IsContractHouse(definition.id)||definition.id==World.AfricanWatchTower)
                    foreach(var unit in world.ContractRoster(player,definition.id))
                    {
                        int influence=world.InfluenceCost(player,unit.id);
                        string price=influence>0?influence+" Influence":ShortCost(world.UnitCost(player,unit));
                        description+="\n"+unit.name+" · "+price+" · Age "+unit.age;
                    }
                string title=definition.id==World.PalisadeWall?"PALISADE LINE":deployField?"DEPLOY "+definition.name.ToUpperInvariant():deployRidge?"DEPLOY RIDGE CITADEL":deployTown?"DEPLOY TOWN CENTER":deployDojo?"DEPLOY DOJO":deployPasture?"DEPLOY SHEEPFOLD":deployBank?"DEPLOY BANK":deployDock?"DEPLOY DOCK":definition.name;
                if(deployMonastery)title="DEPLOY MONASTERY";
                if(deployAlliance)title="DEPLOY "+definition.name.ToUpperInvariant();
                if(definition.id==World.PalisadeWall)
                    description="Choose a start and end for a straight line. "+ShortCost(cost)+" per segment.";
                AddCompactCommand(i,title,()=>
                {CloseConstructionPalette();game.Controls.BeginBuildFromCommand(definition.id);},description,reason=="",portraitEntity:definition);
            }
            AddCompactCommand(pages==1?buildings.Length:15,"BACK [Esc]",()=>CloseConstructionPalette(),"Return to unit commands.",true);
            if(pages>1)
            {
                AddCompactCommand(16,"PREVIOUS",()=>ChangeConstructionPage(-1),"Construction page "+(constructionPalettePage+1)+" / "+pages,constructionPalettePage>0);
                AddCompactCommand(17,"NEXT",()=>ChangeConstructionPage(1),"Construction page "+(constructionPalettePage+1)+" / "+pages,constructionPalettePage+1<pages);
            }
            return true;
        }

        private void ChangeConstructionPage(int direction)
        {constructionPalettePage+=direction;RebuildActions(game.Controls.FirstSelected);ResetConstructionScroll();}
    }
}
