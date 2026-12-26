using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private Transform bannerBox113;
        private World bannerWorld113;
        private int bannerSite113;
        private Text bannerStatus113, bannerToggleCaption113;
        private Button bannerToggle113;
        private readonly List<(Button button,Text label,string id,EntityPortraitBinding[] portraits)> bannerButtons113=new();

        private static bool IsBannerSite113(string id)=>id==World.WarAcademy||id==World.ChineseCastle||id==World.SummerPalace;

        private static bool HasChineseWonderControls113(string id)=>
            id==World.PorcelainTower||id==World.ConfucianAcademy||id==World.TempleOfHeaven;

        private static string ChineseWonderSummary113(World world,EntityState site)
        {
            if(site.def.id==World.PorcelainTower)
            {
                var income=world.PorcelainOutput(site);
                return $"{(site.tradeMode==ResourceKind.None?"Mixed":site.tradeMode.ToString())} production · {income.food:0.##} F / {income.wood:0.##} W / {income.coin:0.##} C per second";
            }
            if(site.def.id==World.ConfucianAcademy)
            {
                float wait=world.ConfucianCrowRemaining(site);
                return wait>0?$"Flying Crow · {Mathf.CeilToInt(wait)}s until the next gun":"Flying Crow ready · Waiting for housing or a clear exit";
            }
            float cooldown=world.TempleTranscendenceCooldownRemaining(site);
            return cooldown>0?$"Transcendence · {Mathf.CeilToInt(cooldown)}s cooldown":"Transcendence · Heal eligible wounded land troops";
        }

        private void AddChineseWonderActions113(EntityState site,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            if(site.def.id==World.PorcelainTower)
            {
                foreach(var mode in new[]{ResourceKind.None,ResourceKind.Food,ResourceKind.Wood,ResourceKind.Coin})
                {
                    string name=mode==ResourceKind.None?"MIXED":mode.ToString().ToUpperInvariant();
                    add((site.tradeMode==mode?"[ACTIVE] ":"")+name,()=>{
                        SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.TradeMode,actors=new[]{site.id},index=(int)mode});
                        InvalidateActions();
                    },mode==ResourceKind.None?"Produce food, wood and coin together.":"Focus production on "+mode.ToString().ToLowerInvariant()+".",game.CanSubmitOrders);
                }
            }
            else if(site.def.id==World.TempleOfHeaven)
            {
                string reason=world.TempleTranscendenceReason(player,site);
                add("TRANSCENDENCE",()=>{
                    SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.TempleTranscendence,actors=new[]{site.id}});
                    InvalidateActions();
                },"Heal eligible wounded land troops by up to 100 HP each. "+reason,game.CanSubmitOrders&&reason=="");
            }
        }

        private static string BannerComposition113(World world,string id)
        {
            var banner=World.GetBannerArmy(id);
            return banner==null?"":string.Join(" + ",banner.units.Select(member=>
                (world.Rules.Entity(member.unit)?.name??member.unit)+" × "+member.count));
        }

        private static string BannerSiteSummary113(World world,EntityState site)
        {
            bool palace=site.def.id==World.SummerPalace;
            ProductionJob job=palace?World.SummerPalaceBannerJob(site):
                site.queue.Find(candidate=>World.GetBannerArmy(candidate.item)!=null);
            var banner=job==null?null:World.GetBannerArmy(job.item);
            if(banner==null)return palace?"Choose a banner army for automatic recruitment.":"Train mixed armies as one order.";
            string result=banner.name+" · "+BannerComposition113(world,banner.id);
            if(palace&&World.SummerPalaceBannerPaused(site))return result+$"\nPaused · {job.elapsed:0}/{job.duration:0}s";
            if(job.elapsed<job.duration)return result+$"\n{Mathf.CeilToInt(job.duration-job.elapsed)}s until the banner is ready";
            var player=world.Players[site.owner];
            int occupied=player.usedPopulation+player.reservedPopulation;
            int needed=palace?world.BannerArmyPopulation(banner.id):0;
            return result+(occupied+needed>Math.Min(player.populationCap,world.Rules.populationLimit)?
                "\nWaiting for housing":"\nWaiting for clear exits");
        }

        private void AddBannerActions113(EntityState site,Action<string,Action,string,bool> add)
        {
            var world=game.World;
            int player=game.LocalPlayerSlot;
            bool palace=site.def.id==World.SummerPalace;
            add(palace?"PALACE BANNERS":"TRAIN BANNER ARMIES",()=>ShowBannerArmies113(site.id),
                palace?"Choose a mixed army to assemble automatically. The complete group needs housing and clear exits.":
                    "Choose a mixed army. Resources and population are committed for the entire group.",game.CanSubmitOrders);
            if(!palace)return;
            string reason=world.SummerPalaceModeReason(player,site,"");
            add(World.SummerPalaceBannerPaused(site)?"RESUME BANNER":"PAUSE BANNER",()=>{
                SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.SummerPalaceMode,actors=new[]{site.id},item=""});
                InvalidateActions();
            },"Pause or resume while preserving the current progress. "+reason,reason=="");
        }

        private void ShowBannerArmies113(int siteId)
        {
            var world=game.World;
            var site=world?.Get(siteId);
            int player=game.LocalPlayerSlot;
            if(!game.CanSubmitOrders||site==null||!site.Alive||!site.Complete||site.owner!=player||!IsBannerSite113(site.def.id))return;
            bool palace=site.def.id==World.SummerPalace;
            int options=World.BannerArmies.Count(banner=>palace||banner.producer==site.def.id);
            int footer=190+Mathf.CeilToInt(options*.5f)*91;
            var box=Modal(palace?"SUMMER PALACE · BANNER ARMIES":site.def.name.ToUpperInvariant()+" · BANNER ARMIES",footer+72);
            bannerBox113=box;bannerWorld113=world;bannerSite113=siteId;
            Label(box,palace?"The palace assembles your chosen army for free. The full group arrives together.":
                "Each order pays for a complete mixed army and reserves all of its population slots.",
                new Rect(25,76,815,43),18,muted);
            bannerStatus113=Label(box,"",new Rect(25,124,815,57),18,gold);
            int i=0;
            foreach(var banner in World.BannerArmies)
            {
                if(!palace&&banner.producer!=site.def.id)continue;
                string id=banner.id;
                var button=Button(box,banner.name,new Rect(25+(i%2)*414,188+(i/2)*91,400,83),()=>Choose(id),"",false);
                var label=button.GetComponentInChildren<Text>();
                var portraits=new EntityPortraitBinding[banner.units.Count];
                for(int j=0;j<portraits.Length;j++)
                    portraits[j]=AddRecruitmentPortrait(button,new Rect(9+j*49,18,46,46));
                FitRecruitmentLabel(label,16+portraits.Length*49);
                bannerButtons113.Add((button,label,id,portraits));
                i++;
            }
            if(palace)
            {
                bannerToggle113=Button(box,"PAUSE BANNER",new Rect(25,footer,397,51),()=>Choose(""),
                    "Pause or resume the current banner while preserving progress.",false);
                bannerToggleCaption113=bannerToggle113.GetComponentInChildren<Text>();
            }
            Button(box,"BACK TO FIELD",new Rect(palace?443:25,footer,palace?397:815,51),CloseModal);
            RefreshBannerArmies113();

            void Choose(string id)
            {
                var reason=palace?world.SummerPalaceModeReason(player,site,id):world.BannerArmyReason(player,site,id);
                if(reason!=""){game.Notify(reason);return;}
                var kind=palace?CommandKind.SummerPalaceMode:CommandKind.Train;
                SubmitModalCommand(new GameCommand{player=player,kind=kind,actors=new[]{site.id},item=id},box,_=>{
                    InvalidateActions();RefreshBannerArmies113();
                });
            }
        }

        private void RefreshBannerArmies113()
        {
            if(bannerBox113==null)return;
            var world=game.World;
            var site=world?.Get(bannerSite113);
            int player=game.LocalPlayerSlot;
            if(!ReferenceEquals(world,bannerWorld113)||site==null||!site.Alive||!site.Complete||site.owner!=player||!IsBannerSite113(site.def.id))
            {CloseModal();return;}
            bool palace=site.def.id==World.SummerPalace;
            string summary=BannerSiteSummary113(world,site);
            if(bannerStatus113.text!=summary)bannerStatus113.text=summary;
            if(palace&&bannerToggle113!=null)
            {
                string toggle=World.SummerPalaceBannerPaused(site)?"RESUME BANNER":"PAUSE BANNER";
                if(bannerToggleCaption113.text!=toggle)bannerToggleCaption113.text=toggle;
                bannerToggle113.interactable=game.CanSubmitOrders&&world.SummerPalaceModeReason(player,site,"")=="";
            }
            var current=palace?World.SummerPalaceBannerJob(site):null;
            foreach(var option in bannerButtons113)
            {
                var banner=World.GetBannerArmy(option.id);
                if(banner==null)continue;
                bool selected=current?.item==banner.id;
                string reason=palace?world.SummerPalaceModeReason(player,site,banner.id):world.BannerArmyReason(player,site,banner.id);
                string price=palace?"FREE":ShortCost(banner.cost);
                string title=(selected?"[SELECTED] ":"")+banner.name.ToUpperInvariant()+"\n"+BannerComposition113(world,banner.id)+
                    $"\n{price} · {world.BannerArmyPopulation(banner.id)} POP · {(palace?banner.palaceSeconds:banner.seconds):0}s";
                if(reason!="")title+=" · "+reason;
                option.button.interactable=game.CanSubmitOrders&&reason=="";
                for(int j=0;j<option.portraits.Length;j++)
                    BindEntityPortrait(option.portraits[j],world.Rules.Entity(banner.units[j].unit),player,option.button.interactable);
                if(option.label.text!=title)option.label.text=title;
                var hover=option.button.GetComponent<FrontierHover>();
                if(hover!=null)hover.SetMessage(title+(palace?"\nChanging armies restarts progress.":""));
            }
        }

        private void CloseBannerArmies113()
        {
            bannerBox113=null;bannerWorld113=null;bannerSite113=0;bannerStatus113=null;
            bannerToggle113=null;bannerToggleCaption113=null;bannerButtons113.Clear();
        }
    }
}
