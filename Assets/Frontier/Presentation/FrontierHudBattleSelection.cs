using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private RectTransform compactSelection,queueStrip;
        private RectTransform compactSelectionHealthFill;
        private Text compactSelectionOwner,compactSelectionHealth,compactSelectionBadge;
        private Image compactSelectionOwnerStripe;
        private FrontierHover compactSelectionHover;
        private BattleCommandIcon compactSelectionIcon;

        private void BuildCompactSelection(Transform bottom)
        {
            bottom.GetComponent<Image>().color=BattleEnamel;
            BindCover((RectTransform)bottom,true);
            compactSelection=Panel(bottom,"Selected object",new Rect(0,0,330,164),Color.clear);
            compactSelection.GetComponent<Image>().raycastTarget=false;
            // The hover target is confined to the information above the queue.
            var hoverArea=Panel(compactSelection,"Selection details hover",new Rect(13,12,102,102),Color.clear);
            compactSelectionHover=hoverArea.gameObject.AddComponent<FrontierHover>();
            compactSelectionHover.hud=this;
            compactSelectionHover.message="";

            var badge=Panel(compactSelection,"Object badge",new Rect(13,12,102,102),new Color(.065f,.13f,.18f));
            badge.GetComponent<Image>().raycastTarget=false;
            compactSelectionOwnerStripe=Panel(badge,"Owner color",new Rect(3,3,96,96),gold).GetComponent<Image>();
            compactSelectionOwnerStripe.raycastTarget=false;
            compactSelectionBadge=Label(badge,"",new Rect(3,0,33,36),17,gold);
            compactSelectionBadge.alignment=TextAnchor.MiddleCenter;compactSelectionBadge.enabled=false;
            compactSelectionIcon=Rect(badge,"Unit pictogram",new Rect(25,25,52,52)).gameObject.AddComponent<BattleCommandIcon>();
            compactSelectionIcon.raycastTarget=false;compactSelectionIcon.color=gold;
            var face=new Rect(5,5,92,92);
            PassiveEconomyPanel(badge,"Portrait backing",face,BattleEnamel).SetSiblingIndex(1);
            selectionPortrait=AddEntityPortrait(badge,face,compactSelectionIcon);
            var painted=Rect(badge,"Field portrait",face).gameObject.AddComponent<RawImage>();
            painted.raycastTarget=false;
            selectionPortrait.InspectOnHover(compactSelectionHover,painted);
            Gilt(badge);

            selection=Label(compactSelection,"",new Rect(126,9,195,27),20,EconomyGold);
            selection.font=cjkFont??font;
            selection.resizeTextForBestFit=true;
            selection.resizeTextMinSize=13;
            selection.resizeTextMaxSize=20;
            selection.verticalOverflow=VerticalWrapMode.Truncate;
            compactSelectionOwner=Label(compactSelection,"",new Rect(126,36,195,18),13,EconomySilver);
            compactSelectionOwner.verticalOverflow=VerticalWrapMode.Truncate;
            compactSelectionOwner.resizeTextForBestFit=true;
            compactSelectionOwner.resizeTextMinSize=10;compactSelectionOwner.resizeTextMaxSize=13;
            compactSelectionHealth=Label(compactSelection,"",new Rect(126,54,195,18),13,ink);
            compactSelectionHealth.alignment=TextAnchor.MiddleRight;

            var healthTrack=Panel(compactSelection,"Health track",new Rect(126,74,195,6),new Color(.015f,.029f,.042f));
            healthTrack.GetComponent<Image>().raycastTarget=false;
            compactSelectionHealthFill=Panel(healthTrack,"Health remaining",new Rect(0,0,195,6),new Color(.36f,.73f,.54f));
            compactSelectionHealthFill.GetComponent<Image>().raycastTarget=false;
            MenuLine(healthTrack,new Rect(0,0,195,1),new Color(1,.98f,.81f,.32f));
            for(int i=1;i<4;i++)
                MenuLine(healthTrack,new Rect(Mathf.Round(195*i*.25f),0,1,6),new Color(.01f,.03f,.04f,.52f));
            details=Label(compactSelection,"",new Rect(126,82,195,38),14,ink);
            details.font=cjkFont??font;
            details.verticalOverflow=VerticalWrapMode.Truncate;
            queueStrip=Panel(compactSelection,"Queue strip",new Rect(0,-42,320,40),BattleEnamel);
            Gilt(queueStrip,true);
            queuePanel=Rect(queueStrip,"Production queue",new Rect(8,4,306,31));
            queuePanel.localScale=Vector3.one;
            queuePanel.gameObject.SetActive(false);
            BuildSelectionRoster();
            compactSelection.gameObject.SetActive(false);
        }

        private void LayoutCompactSelection(float canvasWidth)
        {
            if(compactSelection==null)return;
            Position(compactSelection,0,0,330,164);
            queuePanel.localScale=Vector3.one;
        }

        // Call after the existing complete details text has been assembled.
        private void RefreshCompactSelection(EntityState selected,string description=null)
        {
            if(compactSelection==null)return;
            RefreshSelectionRoster();
            details.enabled=!InlineGroups;
            bool visible=selected!=null;
            compactSelection.gameObject.SetActive(visible);
            if(!visible)
            {
                if(description!=null)details.text=description;
                return;
            }

            var world=game.World;
            string name=ObjectName(world,selected);
            int count=game.Controls.Selected.Count;
            bool mixed=selectionRosterGroups.Count>1;
            selection.text=mixed?count+" SELECTED":name+(count>1?" ×"+count:"");
            compactSelectionHover.SetMessage(selection.text+"\n"+(description??details.text));

            string role=selected.def.kind==EntityKind.Resource?"Resource":
                selected.def.kind==EntityKind.Building?"Building":selected.Worker?"Worker":
                selected.Healer?"Healer":selected.Scout?"Scout":selected.def.waterborne?"Ship":"Unit";
            BindEntityPortrait(selectionPortrait,selected.def,selected.owner);
            compactSelectionBadge.text=role.Substring(0,1);
            var glyph=CommandSymbol(name);if(compactSelectionIcon.Symbol!=glyph){compactSelectionIcon.Symbol=glyph;compactSelectionIcon.SetVerticesDirty();}
            compactSelectionOwner.text=(selected.owner<0?"Neutral":game.Rules.Civ(world.Players[selected.owner].civilization)?.name??world.Players[selected.owner].civilization)+" · "+role;
            compactSelectionOwnerStripe.color=selected.owner<0?muted:ProceduralArt.OwnerColor(selected.owner);
            if(mixed)
            {
                compactSelectionOwner.text=selectionRosterGroups.Count+" groups · "+selectionRosterOwners.Count+" owner"+(selectionRosterOwners.Count==1?"":"s");
                if(selectionRosterOwners.Count>1)compactSelectionOwnerStripe.color=muted;
            }

            float hp=count>1?selectionRosterHp:selected.hp;
            float maxHp=count>1?selectionRosterMaxHp:world.MaxHp(selected);
            float fraction=maxHp>0?Mathf.Clamp01(hp/maxHp):0;
            compactSelectionHealth.text=$"HP {hp:0} / {maxHp:0}";
            compactSelectionHealthFill.sizeDelta=new Vector2(195*fraction,6);
            compactSelectionHealthFill.GetComponent<Image>().color=fraction>.5f?new Color(.36f,.73f,.54f):
                fraction>.25f?new Color(.92f,.68f,.29f):new Color(.90f,.32f,.22f);

            details.resizeTextForBestFit=true;
            details.resizeTextMinSize=10;details.resizeTextMaxSize=14;
            details.fontSize=14;
            if(count>1&&selectionRoster.gameObject.activeSelf)
            {
                string rosterSummary="";
                for(int i=0;i<Mathf.Min(2,selectionRosterGroups.Count);i++)
                {
                    var group=selectionRosterGroups[i];
                    rosterSummary+=(i==0?"":" · ")+ObjectName(world,world.Get(group.firstId))+" ×"+group.count;
                }
                if(selectionRosterGroups.Count>2)rosterSummary+=" · +"+(selectionRosterGroups.Count-2)+" groups";
                if(InlineGroups&&mixed&&selectionRosterOwners.Count==1&&selectionRosterGroups.Count<=2)
                    compactSelectionOwner.text=rosterSummary;
                details.text=rosterSummary;
                details.resizeTextForBestFit=true;details.resizeTextMinSize=11;details.resizeTextMaxSize=13;
                compactSelectionHover.SetMessage(selection.text+"\n"+compactSelectionHealth.text+"\n"+details.text+
                    "\nClick a group to keep it · Shift-click to remove it");
                return;
            }
            if(selected.def.id=="bank")
            {
                string income = selected.Complete ? "Produces coin automatically" : $"Construction {selected.construction:P0}";
                if (selected.owner == game.ObserverPlayer)
                {
                    int slots = 0;
                    foreach (var entity in world.Entities)
                        if (entity.Alive && entity.owner == selected.owner && entity.def.id == "bank") slots++;
                    if (selected.Complete) income = $"Coin +{world.CountingHouseRate(selected.owner):0.##}/s";
                    income += $"\nBanks {slots} / {world.CountingHouseLimit(selected.owner)}";
                }
                details.text = income;
                compactSelectionHover.SetMessage(selection.text + "\n" + compactSelectionHealth.text + "\n" + details.text);
                return;
            }
            if(selected.owner==game.ObserverPlayer&&world.HasFeitoriaIncome(selected))
            {
                details.text="Feitorias · income per second\n+0.5 food · +0.24 wood · +0.24 coin";
                compactSelectionHover.SetMessage(selection.text+"\n"+compactSelectionHealth.text+"\n"+details.text);
                return;
            }
            if((selected.def.id is World.IncaCourier or World.IncaTambo)&&selected.owner==game.ObserverPlayer&&selected.Complete)
            {
                bool isStation=selected.def.id==World.IncaTambo;
                string delivery=world.LandShipmentInca(selected.owner)==selected?"Receiving land shipments":
                    world.IncaShipmentReceiverReason(selected.owner,selected);
                if(delivery=="")delivery="Available as land drop-off";
                details.text=isStation?$"{world.IncaRoadLinkCount(selected.id)} roads +{Mathf.RoundToInt(world.IncaRoadBonusFor(selected.owner)*100)}% · {selected.occupants.Count}/{selected.def.garrison} sheltered\n"+delivery:
                    $"Couriers {world.UnitCountIncludingProduction(selected.owner,World.IncaCourier)}/{World.IncaCourierLimit(world.Players[selected.owner].age)}\n"+delivery;
                compactSelectionHover.SetMessage(selection.text+"\n"+compactSelectionHealth.text+"\n"+details.text);
                return;
            }
            if(World.IsIncaMilitaryShelter(selected.def.id)&&selected.owner==game.ObserverPlayer&&selected.Complete)
            {
                details.text=IncaFortificationDetails(world,selected);
                compactSelectionHover.SetMessage(selection.text+"\n"+compactSelectionHealth.text+"\n"+details.text);
                return;
            }
            if(selected.def.id==World.IncaHouse&&selected.owner==game.ObserverPlayer)
            {
                string income=selected.Complete
                    ?$"+{world.IncaHouseRate(selected):0.###} {World.IncaHouseResource(selected).ToString().ToLowerInvariant()}/s · {selected.def.capacity} housing"
                    :$"Construction {selected.construction:P0}";
                if(selected.queue.Count>0&&selected.queue[0].item==World.IncaTerraceFestival&&
                    selected.queue[0].elapsed>=selected.queue[0].duration)
                    income+="\n"+selected.status;
                details.text=income;
                compactSelectionHover.SetMessage(selection.text+"\n"+compactSelectionHealth.text+"\n"+details.text);
                return;
            }
            if(selected.def.id==World.IncaPlaza&&selected.owner==game.ObserverPlayer&&selected.Complete)
            {
                var (workers,llamas,priestesses)=world.IncaCeremonyRoster(selected);
                float power=workers+llamas*.25f+priestesses*2;
                string rite=selected.incaCeremony switch
                {
                    IncaCeremonyMode.Timber=>$"+{power*World.IncaTimberPerWorker:0.##} wood/s",
                    IncaCeremonyMode.Muster=>$"Muster {selected.incaMusterWork/World.IncaMusterWork:P0}",
                    IncaCeremonyMode.Healers=>$"Healers' Rite {selected.incaHealerWork/World.IncaHealerWork:P0}",
                    IncaCeremonyMode.StoneOath=>$"Stone Oath {selected.incaStoneOathWork/World.IncaStoneOathWork:P0}",
                    _=>"Rite paused"
                };
                details.text=$"{rite}\n{workers+llamas+priestesses}/{selected.def.garrison} participants";
                compactSelectionHover.SetMessage(selection.text+"\n"+details.text+$"\n{workers} settlers · {llamas} llamas · {priestesses} priestesses");
                return;
            }
            if(selected.def.id==World.IncaPriestess&&selected.owner==game.ObserverPlayer)
            {
                var order=selected.orders.Count>0?selected.orders.Peek():null;
                var target=order?.kind==OrderKind.Convert?world.Get(order.target):null;
                string status=target!=null&&world.IsVisible(game.ObserverPlayer,target)&&order.elapsed>0
                    ?$"Convert {order.elapsed/world.IncaConversionSeconds(selected.owner,target):P0}"
                    :selected.incaConvertReadyAt>world.Time?$"Convert ready in {selected.incaConvertReadyAt-world.Time:0}s":MovementStatus084(selected);
                details.text=$"Heal {world.HealRate(selected):0.#}/s · Rite ×2\n"+status;
                return;
            }
            if(selected.def.resource!=ResourceKind.None)
            {
                string remaining=selected.def.id==World.HumpbackWhale?"Sustainable coin · 4 fishing positions":
                    World.Sustainable(selected)?"Sustainable":selected.remaining.ToString("0")+" remaining";
                details.text=selected.def.resource+" · "+remaining+$"\nGather {selected.def.gatherRate:0.##}/s per settler";
            }
            else
            {
                string stats=selected.Healer?$"Heal {selected.def.healRate:0.#}/s · Range {selected.def.healRange:0.#}":
                    $"ATK {world.Attack(selected):0} · RNG {world.WeaponRange(selected):0.#} · POP {world.PopulationCost(selected.owner,selected.def)}";
                if(selected.owner==game.ObserverPlayer&&selected.def.kind==EntityKind.Building&&selected.def.garrison>0)
                    stats=$"Sheltered {selected.occupants.Count}/{selected.def.garrison}";
                string status=selected.Complete?MovementStatus084(selected):$"Construction {selected.construction:P0}";
                if(selected.owner==game.ObserverPlayer)
                {
                    if(world.SpanishUnctionSource(selected))status+=" · Unction";
                    else
                    {
                        float unction=world.SpanishUnctionAttackFactor(selected)-1;
                        if(unction>0)status+=$" · Unction +{unction*100:0.#}%";
                    }
                }
                if(selected.def.id=="town"&&selected.Complete&&selected.owner==game.ObserverPlayer)
                {
                    var owner=world.Players[selected.owner];
                    var path=World.DevelopmentFor(owner.civilization);
                    if(owner.age>=3&&path!=null&&selected.queue.Count==0)
                    {
                        if(owner.technologies.Contains(path.economy))
                        {
                            status=world.Rules.Tech(path.economy).name;
                            if(owner.age>=4)status+=" · "+FrontierLocale.Translate(interfaceLanguage,path.output.ToString())+
                                $" +{world.DevelopmentRate(owner.id,out _):0.#}/s";
                        }
                        else if(owner.technologies.Contains(path.military))status=world.Rules.Tech(path.military).name;
                        else status="Choose a path in Technologies";
                    }
                }
                if(selected.def.id=="town"&&selected.owner==game.ObserverPlayer&&world.Players[selected.owner].apprenticesWaiting>0)
                    status="Guild apprentices waiting · "+world.Players[selected.owner].apprenticesWaiting;
                if(selected.def.id=="trade_post"&&selected.Complete&&selected.owner==game.ObserverPlayer&&
                    MapTopology.HasRegionalTrade(world.MapId)&&world.SocketAt(selected.position) is EntityState socket)
                {
                    if(world.MapId==MapTopology.TwinTrails)
                        status=socket.id==world.TradeSockets[1].entity?"Shared hub":
                            world.LinkedTrail(selected.owner,socket.id)?"Both trails held · +50%":"Hold the other trail for +50%";
                    if(world.MapId==MapTopology.SaltBasin&&socket.id==world.TradeSockets[1].entity)status="Salt trade · +30 coin";
                    if(world.MapId==MapTopology.CedarPass)status=world.CedarEscort(selected)?"Escorted · +35 coin":"Bring two soldiers within 10";
                    if(world.MapId==MapTopology.BisonRange)status="Stored pelts · "+Mathf.FloorToInt(world.Players[selected.owner].rangePelts)+"/60";
                    if(world.MapId==MapTopology.ThreeBridges)
                    {
                        float left=world.Players[selected.owner].bridgeWatchUntil-world.Time;
                        status=left>0?"Bridge watch · "+Mathf.CeilToInt(left)+"s":"Next caravan scouts the bridge";
                    }
                    if(world.MapId==MapTopology.PearlSound)status="Pearl trade · +"+world.PearlCatch(selected.owner)+" coin";
                    if(world.MapId==MapTopology.CoralIsles)status="Island trade · +"+world.IslandFood(selected.owner)+" food";
                }
                if(selected.def.id==World.NizamFusilier)status=NizamStanceLabel(world,selected)+" · "+status;
                if(selected.def.id==World.IncaRavineRunner&&selected.owner==game.ObserverPlayer)
                {
                    float remaining=selected.ravineSprintReadyAt-world.Time;
                    if(World.RavineSprintActive(selected,world.Time))status="Sprinting · "+status;
                    else if(remaining>0)status+=" · Sprint "+Mathf.CeilToInt(remaining)+"s";
                }
                if(World.IsSteamer(selected.def.id)&&selected.owner==game.ObserverPlayer)
                {
                    float remaining=selected.fullSteamReadyAt-world.Time;
                    if(World.FullSteamActive(selected,world.Time))status="Full Steam · "+status;
                    else if(remaining>0)status+=" · Full Steam "+Mathf.CeilToInt(remaining)+"s";
                }
                if(selected.def.kind==EntityKind.Building&&world.IsSiegeBurning(selected))status+=" · Burning";
                if(selected.hillsideWound.pulses>0)status+=" · Arrow wound";
                if(selected.def.id==World.IncaRunner&&selected.owner==game.ObserverPlayer&&world.Players[selected.owner].age>=2)
                {
                    float remaining=selected.ridgeJavelinReadyAt-world.Time;
                    status+=remaining>0?" · Javelin "+Mathf.CeilToInt(remaining)+"s":" · Javelin ready";
                }
                details.text=stats+"\n"+status;
            }
        }

        private static string IncaFortificationDetails(World world,EntityState selected)
        {
            string secondary=selected.def.id==World.IncaReserveHall?$"{world.IncaReservePopulationSaved(selected)} population saved":
                $"{world.Attack(selected):0} land attack · {world.GarrisonFirepowerCount(selected)}/{selected.def.garrisonAttackLimit} firing crew";
            return $"{selected.occupants.Count}/{selected.def.garrison} sheltered\n{secondary}";
        }
    }
}
