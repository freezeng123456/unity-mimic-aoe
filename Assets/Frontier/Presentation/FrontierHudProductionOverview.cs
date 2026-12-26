using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private const int ProductionSlots=5;
        private const float ProductionTileWidth=58, ProductionTilePitch=62;

        private sealed class ProductionTile
        {
            internal Button button;
            internal Text clock, waiting;
            internal BattleCommandIcon icon;
            internal EntityPortraitBinding portrait;
            internal RectTransform progress;
            internal FrontierHover hover;
            internal int producer;
        }

        // Entry 0 is the Home City, all other entries are live entity IDs.
        private readonly List<int> productionSources=new List<int>();
        private readonly ProductionTile[] productionTiles=new ProductionTile[ProductionSlots];
        private readonly StringBuilder productionTooltip=new StringBuilder(512);
        private RectTransform productionOverview;
        private Button productionPrevious, productionNext;
        private int productionPage, productionObserver=-1;
        private string productionMatch;
        private float nextProductionRefresh;

        private void BuildProductionOverview()
        {
            productionSources.Clear();
            productionMatch=null;
            productionObserver=-1;
            nextProductionRefresh=0;
            productionOverview=Rect(gamePanel,"Production overview",new Rect(0,0,0,36));
            for(int i=0;i<ProductionSlots;i++)
            {
                var tile=new ProductionTile();
                tile.button=Button(productionOverview,"Production item",new Rect(0,0,ProductionTileWidth,36),
                    ()=>FollowProduction(tile.producer));
                tile.button.GetComponent<Image>().color=new Color(.15f,.13f,.09f,.96f);
                tile.button.GetComponentInChildren<Text>().enabled=false;
                tile.hover=tile.button.GetComponent<FrontierHover>();
                tile.icon=Rect(tile.button.transform,"Production icon",new Rect(3,3,25,25)).gameObject.AddComponent<BattleCommandIcon>();
                tile.icon.color=gold;
                tile.icon.raycastTarget=false;
                tile.portrait=AddEntityPortrait(tile.button.transform,new Rect(1,1,29,29),tile.icon);
                tile.clock=Label(tile.button.transform,"",new Rect(30,16,26,16),10);
                tile.clock.alignment=TextAnchor.MiddleRight;
                tile.waiting=Label(tile.button.transform,"",new Rect(33,1,22,15),10,gold);
                tile.waiting.alignment=TextAnchor.UpperRight;
                tile.progress=Panel(tile.button.transform,"Production progress",new Rect(2,32,0,2),gold);
                tile.progress.GetComponent<Image>().raycastTarget=false;
                productionTiles[i]=tile;
            }
            productionPrevious=Button(productionOverview,"‹",new Rect(0,0,27,36),()=>ChangeProductionPage(-1),"Previous production page");
            productionPrevious.gameObject.name="Previous production page";
            productionNext=Button(productionOverview,"›",new Rect(0,0,27,36),()=>ChangeProductionPage(1),"Next production page");
            productionNext.gameObject.name="Next production page";
            productionOverview.gameObject.SetActive(false);
        }

        private void LayoutProductionOverview(float width)
        {
            if(productionOverview==null||productionSources.Count==0)return;
            bool paged=productionSources.Count>ProductionSlots;
            int visible=VisibleProductionCount();
            float left=paged?31:0;
            float rowWidth=left+visible*ProductionTilePitch+(paged?27:0)-4;
            Position(productionOverview,width-14-rowWidth,47,rowWidth,36);
            if(paged)
            {
                Position((RectTransform)productionPrevious.transform,0,0,27,36);
                Position((RectTransform)productionNext.transform,rowWidth-27,0,27,36);
            }
            for(int i=0;i<visible;i++)
                Position((RectTransform)productionTiles[i].button.transform,left+i*ProductionTilePitch,0,ProductionTileWidth,36);
            MarkUiLayoutDirty();
        }

        private int VisibleProductionCount()=>Mathf.Min(ProductionSlots,productionSources.Count-productionPage*ProductionSlots);

        private void ChangeProductionPage(int direction)
        {
            productionPage=Mathf.Clamp(productionPage+direction,0,(productionSources.Count-1)/ProductionSlots);
            nextProductionRefresh=0;
            RefreshProductionOverview();
            LayoutProductionOverview(CanvasSize.x);
        }

        private void RefreshProductionOverview()
        {
            if(productionOverview==null||(uiPointer?.IsPressed??false))return;
            int observer=game.ObserverPlayer;
            bool changedView=productionMatch!=game.MatchId||productionObserver!=observer;
            if(!changedView&&Time.unscaledTime<nextProductionRefresh)return;
            nextProductionRefresh=Time.unscaledTime+.2f;
            if(changedView)
            {
                productionMatch=game.MatchId;
                productionObserver=observer;
                productionPage=0;
            }
            var world=game.World;
            var player=world.Players[observer];
            int previousCount=productionSources.Count, previousPage=productionPage;
            productionSources.Clear();
            if(player.shipments.Count>0)productionSources.Add(0);
            bool hasAutomaticRecruitment=world.AutoRecruitInterval(observer)>0;
            foreach(var entity in world.Entities)
                if(entity.owner==observer&&IsProductionSource(entity,hasAutomaticRecruitment))
                    productionSources.Add(entity.id);
            productionPage=Mathf.Clamp(productionPage,0,Mathf.Max(0,(productionSources.Count-1)/ProductionSlots));
            bool hasProduction=productionSources.Count>0;
            if(productionOverview.gameObject.activeSelf!=hasProduction)
            {
                productionOverview.gameObject.SetActive(hasProduction);
                MarkUiLayoutDirty();
            }
            if(!hasProduction)return;

            int visible=VisibleProductionCount();
            bool paged=productionSources.Count>ProductionSlots;
            productionPrevious.gameObject.SetActive(paged);
            productionNext.gameObject.SetActive(paged);
            productionPrevious.interactable=productionPage>0;
            productionNext.interactable=(productionPage+1)*ProductionSlots<productionSources.Count;
            if(changedView||previousCount!=productionSources.Count||previousPage!=productionPage)LayoutProductionOverview(CanvasSize.x);
            for(int i=0;i<ProductionSlots;i++)
            {
                var tile=productionTiles[i];
                bool displayed=i<visible;
                if(tile.button.gameObject.activeSelf!=displayed)
                {
                    tile.button.gameObject.SetActive(displayed);
                    MarkUiLayoutDirty();
                }
                if(!displayed)continue;
                tile.producer=productionSources[productionPage*ProductionSlots+i];
                if(tile.producer==0)RenderShipmentTile(tile,world,player);
                else RenderProducerTile(tile,world,world.Get(tile.producer));
            }
        }

        private static bool IsProductionSource(EntityState e,bool automaticRecruitment)
        {
            if(e==null||!e.Alive||!e.Complete||e.def.id==World.Torp)return false;
            return e.queue.Count>0||e.def.id=="town"&&automaticRecruitment||
                e.def.id=="factory"&&e.factoryMode=="artillery"||World.TexasMusterCount(e.texasMusterUnit)>0;
        }

        private void FollowProduction(int producerId)
        {
            var world=game.World;
            if(world==null||game.InMenu||game.MatchId!=productionMatch||game.ObserverPlayer!=productionObserver)return;
            if(producerId==0)
            {
                if(world.Players[productionObserver].shipments.Count>0)ShowHomeCity();
                return;
            }
            var producer=world.Get(producerId);
            if(producer?.owner!=productionObserver||
                !IsProductionSource(producer,world.AutoRecruitInterval(productionObserver)>0))return;
            game.Controls.CancelTargetMode();
            game.Controls.Select(producer);
            game.Controls.Focus(producer.position);
        }

        private void RenderProducerTile(ProductionTile tile,World world,EntityState producer)
        {
            var queue=producer.queue;
            EntityDef output;
            BattleCommandIcon.Glyph glyph;
            float elapsed,duration,remaining;
            string state="";
            productionTooltip.Clear();
            productionTooltip.Append(ObjectName(world,producer)).Append('\n');

            bool automatic=producer.def.id=="town"&&world.AutoRecruitInterval(producer.owner)>0;
            if(queue.Count>0)
            {
                var job=queue[0];
                var description=DescribeProduction(world,producer,job);
                output=description.output;
                glyph=ProductionJobIcon(world,job,description.banner);
                elapsed=job.elapsed;duration=job.duration;remaining=description.remaining;
                if(World.DojoPaused(producer))state="Paused by player";
                else if(producer.def.id=="workshop"&&(job.kind is "Train" or "Manufacture")&&world.AssignedArtisans(producer)==0)
                    state="Assign settlers to manufacture";
                else if(elapsed>=duration)state=producer.status;
                AppendProductionJob(description.name,job.count,remaining,state);
                for(int i=1;i<queue.Count;i++)
                {
                    var pending=DescribeProduction(world,producer,queue[i]);
                    productionTooltip.Append('\n').Append(pending.caption);
                    if(queue[i].count>1)productionTooltip.Append(" ×").Append(queue[i].count);
                    productionTooltip.Append(" · Queued");
                }
                if(automatic)
                {
                    productionTooltip.Append('\n');
                    AppendRecruitment(world,producer,out _,out _,out _,out _);
                }
                if(World.TexasMusterCount(producer.texasMusterUnit)>0)
                {
                    productionTooltip.Append('\n');
                    AppendTexasMuster(world,producer,true,out _,out _,out _,out _);
                }
            }
            else if(automatic)
            {
                AppendRecruitment(world,producer,out output,out elapsed,out duration,out state);
                remaining=Mathf.Max(0,duration-elapsed);
                glyph=BattleCommandIcon.Glyph.Person;
            }
            else if(World.TexasMusterCount(producer.texasMusterUnit)>0)
            {
                AppendTexasMuster(world,producer,false,out output,out elapsed,out duration,out state);
                remaining=Mathf.Max(0,duration-elapsed);
                glyph=BattleCommandIcon.Glyph.Group;
            }
            else
            {
                output=world.FactoryArtilleryDefinition(producer.owner);
                elapsed=producer.factoryElapsed;duration=Mathf.Max(1,world.FactoryArtillerySeconds(producer.owner));
                remaining=Mathf.Max(0,duration-elapsed);
                if(elapsed>=duration)state=producer.status;
                glyph=BattleCommandIcon.Glyph.Cannon;
                AppendProductionJob(output?.name??"Factory artillery",1,remaining,state);
            }

            productionTooltip.Append("\nFocus producer");
            UpdateProductionTile(tile,output,glyph,producer.owner,queue.Count-1,
                elapsed,duration,remaining,state,productionTooltip.ToString());
        }

        private void AppendRecruitment(World world,EntityState producer,out EntityDef recruit,out float elapsed,out float duration,out string state)
        {
            recruit=world.AutoRecruitUnit(producer.owner);
            elapsed=producer.autoRecruitElapsed;
            duration=world.AutoRecruitInterval(producer.owner);
            state=world.AutoRecruitReason(producer);
            AppendProductionJob(recruit?.name??"Automatic recruitment",world.AutoRecruitBatch(producer.owner),
                Mathf.Max(0,duration-elapsed),state);
        }

        private void AppendTexasMuster(World world,EntityState fort,bool paidQueue,out EntityDef recruit,out float elapsed,out float duration,out string state)
        {
            recruit=world.Rules.Entity(fort.texasMusterUnit);
            elapsed=fort.texasMusterElapsed;
            duration=World.TexasMusterSeconds(fort.texasMusterUnit);
            state=paidQueue?"Paused for paid orders":elapsed>=duration?fort.status:"";
            AppendProductionJob(recruit.name,World.TexasMusterCount(recruit.id),Mathf.Max(0,duration-elapsed),state);
        }

        private BattleCommandIcon.Glyph ProductionJobIcon(World world,ProductionJob job,BannerArmyDef banner,
            BattleCommandIcon.Glyph fallback=BattleCommandIcon.Glyph.Hammer)
        {
            if(job.kind is "Age" or "Revolution" or World.RegionalRevoltJob)return BattleCommandIcon.Glyph.Age;
            if(job.kind=="Research"&&world.Rules.Tech(job.item) is TechDef technology)return ResearchSymbol(technology);
            return banner!=null?BattleCommandIcon.Glyph.Group:fallback;
        }

        private void AppendProductionJob(string name,int count,float remaining,string state)
        {
            productionTooltip.Append(name);
            if(count>1)productionTooltip.Append(" ×").Append(count);
            if(state!="")productionTooltip.Append(" · ").Append(state);
            else productionTooltip.Append(" · ").Append(ProductionSeconds(remaining));
        }

        private void RenderShipmentTile(ProductionTile tile,World world,PlayerState player)
        {
            var shipments=player.shipments;
            var first=shipments[0];
            float rate=world.ShipmentTravelRate(player.id);
            foreach(var job in shipments)
                if(job.waiting==""&&(first.waiting!=""||world.Rules.Card(job.card).travel-job.elapsed<world.Rules.Card(first.card).travel-first.elapsed))
                    first=job;
            float duration=world.Rules.Card(first.card).travel;
            productionTooltip.Clear();
            productionTooltip.Append("Shipments in transit");
            for(int i=0;i<Mathf.Min(6,shipments.Count);i++)
                productionTooltip.Append('\n').Append(ShipmentEta109(world,player.id,shipments[i]," · "));
            if(shipments.Count>6)productionTooltip.Append('\n').Append(shipments.Count-6).Append(" more shipments");
            productionTooltip.Append("\nOpen Home City");
            UpdateProductionTile(tile,null,BattleCommandIcon.Glyph.Ship,player.id,shipments.Count-1,
                first.elapsed,duration,Mathf.Max(0,duration-first.elapsed)/rate,
                world.IsShipmentBlockaded(player.id)?World.BlockadeShipmentReason:first.waiting,productionTooltip.ToString());
        }

        private void UpdateProductionTile(ProductionTile tile,EntityDef output,BattleCommandIcon.Glyph glyph,int owner,int pending,
            float elapsed,float duration,float remaining,string state,string tooltip)
        {
            if(tile.icon.Symbol!=glyph){tile.icon.Symbol=glyph;tile.icon.SetVerticesDirty();}
            BindEntityPortrait(tile.portrait,output,owner);
            int seconds=Mathf.CeilToInt(remaining);
            tile.clock.text=state!=""?"…":$"{seconds/60}:{seconds%60:00}";
            tile.waiting.text=pending>0?"+"+pending:"";
            tile.progress.sizeDelta=new Vector2((ProductionTileWidth-4)*Mathf.Clamp01(elapsed/Mathf.Max(.01f,duration)),2);
            if(tile.hover.message!=tooltip)tile.hover.SetMessage(tooltip);
        }

        private static string ProductionSeconds(float remaining)=>Mathf.CeilToInt(remaining)+"s";

        private static EntityDef OrderPortrait(World world,int player,TechDef order)
        {
            if(order==null)return null;
            if(order.levyCount>0)return world.TownLevyUnit(player,order.id);
            if(!World.IsCivicOrder(order.id))return null;
            var path=World.DevelopmentFor(world.Players[player].civilization);
            return path!=null&&order.requires==path.military
                ?world.ModernizedOutputDefinition(player,world.Rules.Entity(path.lead)):null;
        }

        private (string name,string caption,EntityDef output,BannerArmyDef banner,float remaining) DescribeProduction(World world,
            EntityState producer,ProductionJob job)
        {
            int player=producer.owner;
            var original=world.Rules.Entity(job.item);
            var output=job.kind=="Train"?world.TrainingOutputDefinition(player,original,producer.def.id):
                world.ModernizedOutputDefinition(player,original);
            var banner=World.GetBannerArmy(job.item);
            bool consulate=job.kind==World.ConsulateContingentJob||job.kind==World.MeijiRestorationJob||job.kind==World.MeijiImperialJob||
                job.kind==World.ConsulateResearchJob;
            string name=consulate?ConsulateJobName111(world,job)??job.item:
                job.kind=="Age"?"Age "+job.item:job.kind=="Revolution"?world.RevolutionDefinition(player,job.item)?.name??job.item:
                job.kind==World.DanishRequisitionJob?(job.item==World.DanishTimberOrder?"Timber order":"Grain order"):
                job.kind==World.ItalianContractJob?World.GetItalianContract(job.item)?.Name??job.item:
                banner?.name??UnitDisplayName(output,world.Players[player].civilization)??world.ResearchName(player,world.Rules.Tech(job.item))??
                Array.Find(world.Rules.manufactureRecipes,r=>r.id==job.item)?.name??job.item;
            string caption=name;
            if(job.kind=="Age"&&int.TryParse(job.item,out int age))
            {
                string choice=world.AgeChoiceName(player,age,job.choice);
                if(!string.IsNullOrEmpty(choice)){caption=choice;name+=" · "+choice;}
            }
            float remaining=Mathf.Max(0,job.duration-job.elapsed);
            if(job.kind=="Train"&&original!=null)remaining=world.TrainingSeconds(player,original,remaining);
            // Multi-unit orders retain their own name and composition in the tooltip.
            if(banner!=null)output=world.Rules.Entity(banner.units[0].unit);
            else if(job.kind=="Research")output=OrderPortrait(world,player,world.Rules.Tech(job.item));
            return (name,caption,output,banner,remaining);
        }
    }
}
