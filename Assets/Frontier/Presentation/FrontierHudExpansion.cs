using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private Texture2D mapPreview;
        private Button tradeMonopolyStart;
        private Text transportCargoHeading079,transportCargoPassengers079;
        private int transportCargoShip079=-1,transportCargoModalGeneration079=-1;
        private int neutralModalSite=-1,neutralModalEmbassy;private string neutralModalSignature="";
        private int neutralServiceSite=-1,neutralRecruitPage,neutralResearchPage;
        private string NeutralSignature(int site,int embassy)
        {
            var world=game.World;var state=world?.NeutralAt(site);if(state==null)return "";
            var player=world.Players[game.ObserverPlayer];var definition=world.NeutralDefinition(state.id);
            bool ownService=state.owner==game.ObserverPlayer;
            var signature=new System.Text.StringBuilder();
            signature.Append(state.owner).Append('/').Append(state.claimant).Append('/').Append((int)state.claimProgress)
                .Append('/').Append(state.contested).Append('/').Append(ownService?state.jobs.Count:0)
                .Append('/').Append(ownService&&state.jobs.Count>0?(int)state.jobs[0].elapsed:0)
                .Append('/').Append((int)player.resources.food).Append('/').Append((int)player.resources.wood)
                .Append('/').Append((int)player.resources.coin).Append('/').Append((int)player.influence).Append('/').Append(player.technologies.Count)
                .Append('/').Append(player.usedPopulation).Append('/').Append(player.reservedPopulation)
                .Append('/').Append(player.age).Append('/').Append(game.CanSubmitOrders);
            // Query the same authority that enables each button, so visibility,
            // contact, post destruction, contest and other eligibility changes refresh it.
            if(embassy==0)signature.Append('|').Append(world.NeutralCommandReason(game.LocalPlayerSlot,site,
                ownService?CommandKind.SettlementSupport:CommandKind.NeutralAlliance));
            foreach(var id in World.NeutralOptions(definition,CommandKind.NeutralRecruit))
                signature.Append('|').Append(id).Append(':').Append(world.NeutralCommandReason(game.LocalPlayerSlot,site,CommandKind.NeutralRecruit,id,embassy));
            if(embassy==0)foreach(var id in World.NeutralOptions(definition,CommandKind.NeutralResearch))
                signature.Append('|').Append(id).Append(':').Append(world.NeutralCommandReason(game.LocalPlayerSlot,site,CommandKind.NeutralResearch,id));
            return signature.ToString();
        }
        private void UpdateExpansionPanels()
        {RefreshTransportCargo079();if(neutralModalSite>=0&&ModalVisible&&!(uiPointer?.IsPressed??false)&&neutralModalSignature!=NeutralSignature(neutralModalSite,neutralModalEmbassy))ShowNeutralSettlement(neutralModalSite,neutralModalEmbassy);}
        readonly Texture2D[] mapPlates=new Texture2D[MapTopology.All.Length];
        int plateSeed,platePlayers;
        // Keep the picker interactive while the seeded terrain is being prepared.
        System.Collections.IEnumerator DrawMapPlates(RawImage[] slots,int seed,int players)
        {
            bool refresh=plateSeed!=seed||platePlayers!=players;
            if(refresh)
            {
                foreach(var old in mapPlates)if(old!=null)Destroy(old);
                Array.Clear(mapPlates,0,mapPlates.Length);
                plateSeed=seed;platePlayers=players;
            }
            int first=Math.Max(0,Array.IndexOf(MapTopology.All,game.SelectedMap));
            for(int n=0;n<slots.Length;n++)
            {
                int i=n==0?first:n<=first?n-1:n;
                if(mapPlates[i]==null)
                {
                    yield return null;
                    if(slots[i]==null||!slots[i].gameObject.activeInHierarchy)yield break;
                    const int side=96;
                    var layout=MapLayout.Create(MapTopology.All[i],seed,players);
                    var plate=new Texture2D(side,side,TextureFormat.RGBA32,false)
                        {name=layout.Id+" chart",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    plate.SetPixels32(MinimapCartography.Overview(layout,game.Rules,side));
                    plate.Apply(false,true);mapPlates[i]=plate;
                }
                slots[i].texture=mapPlates[i];
                slots[i].enabled=true;
            }
        }

        private void ShowMapList()
        {
            var box=Modal("MAP LIST",620,ShowMapOptions);
            var slots=new RawImage[MapTopology.All.Length];
            for(int i=0;i<MapTopology.All.Length;i++)
            {
                string id=MapTopology.All[i];
                var area=new Rect(22+(i%3)*274,78+(i/3)*87,263,77);
                var option=Button(box,MapTopology.Name(id),area,()=>
                {
                    game.SelectedMap=id;
                    game.SelectAuthoredScenario(null);
                    ShowMapOptions();
                },World.RegionalTradeRule(id));
                var title=option.GetComponentInChildren<Text>();
                Position(title.rectTransform,79,4,178,69);
                title.fontSize=17;
                if(id==game.SelectedMap&&game.SelectedScenario==null)
                {
                    title.color=gold;
                    Gilt((RectTransform)option.transform,true);
                }
                slots[i]=Rect(option.transform,"Coastline",new Rect(6,5,67,67)).gameObject.AddComponent<RawImage>();
                slots[i].raycastTarget=false;slots[i].enabled=false;
            }
            StartCoroutine(DrawMapPlates(slots,game.MatchSeed,game.RosterCivilizations().Length));
        }

        private void ShowMapOptions()
        {
            var authored=game.SelectedScenario;var preview=authored==null?new World(game.Rules,game.MatchSeed,game.RosterCivilizations(),game.RosterTeams(),game.AgeLimit,game.SelectedMap):new World(game.Rules,authored,game.RosterCivilizations(),game.RosterTeams(),game.AgeLimit);
            var box=Modal("MAP & MISSION",880);
            bool beaconAvailable=preview.TryBeaconSite(out Vector2 beacon);
            Button(box,"MAP LIST",new Rect(350,75,145,48),ShowMapList);
            var mapButton=Button(box,game.MapName,new Rect(25,75,314,48),()=>{game.CycleMap();ShowMapOptions();},"Cycle authored and generated maps.");
            if(authored!=null)mapButton.GetComponentInChildren<FrontierInterfaceText>().SetLiteral(authored.name);
            Label(box,MapTopology.HasRegionalTrade(preview.MapId)?World.RegionalTradeRule(preview.MapId):preview.Layout.HasLandRelief?LandReliefPresentation.Description(preview.MapId):preview.Layout.Generated?"Generated terrain: this seed changes shores, crossings, spawns and resources.":"Authored terrain: the seed preserves this fixed map.",new Rect(25,138,470,70),18,muted);
            Label(box,"SEED",new Rect(25,220,100,32),20,gold);
            var field=Rect(box,"Map seed",new Rect(130,216,210,46));field.gameObject.AddComponent<Image>().color=background;
            var input=field.gameObject.AddComponent<InputField>();var value=Label(field,"",new Rect(10,6,190,36),22,translate:false);
            input.textComponent=value;input.characterValidation=InputField.CharacterValidation.Integer;input.contentType=InputField.ContentType.IntegerNumber;input.characterLimit=11;input.text=game.MatchSeed.ToString();
            Button(box,"APPLY",new Rect(354,216,140,46),()=>{if(int.TryParse(input.text,out int seed)){game.MatchSeed=seed;ShowMapOptions();}else game.Notify("Enter a signed 32-bit integer seed");});
            bool commerce=World.TryCommerceLeagueRule(game.SelectedObjective,out var leagueRule);
            bool showTradeSites=MapTopology.HasRegionalTrade(preview.MapId)||game.SelectedObjective==World.TradeMonopolyMode||game.SelectedObjective==World.IndependenceMode||commerce;
            bool showTreatyTerritory=!preview.HasScenario&&(World.IsTreatyMode(game.SelectedObjective)||commerce);
            var terrain=Rect(box,"Terrain preview",new Rect(530,75,280,280));var image=terrain.gameObject.AddComponent<RawImage>();
            Vector2? beaconMarker=beaconAvailable&&game.SelectedObjective==World.BeaconHoldMode?beacon:null;
            image.texture=RenderMapPreview(preview,showTradeSites,showTreatyTerritory,beaconMarker);image.raycastTarget=false;
            Gilt(image.rectTransform);
            string mapLegend="P1 blue · P2 red · P3 green · P4 purple";
            mapLegend+=preview.MapId==MapTopology.CedarPass?"\nSlate: steep paths · Gold: ore":
                preview.MapId==MapTopology.BisonRange?"\nIvory: bison herds":
                preview.MapId is MapTopology.PearlSound or MapTopology.CoralIsles?"\nWhite: harbor sites":preview.MapId==MapTopology.TwinTrails?"\nGold: outer mines":preview.MapId==MapTopology.SaltBasin?"\nPale ground: salt flats":preview.MapId==MapTopology.Highlands?"\nSlate: cliffs · Gold: summit ore":preview.MapId==MapTopology.Sahel?"\nDark earth: seasonal washes":"\nGold: bridges · White: harbor sites";
            if(showTradeSites)mapLegend+="\nOrange: trade route sites";
            if(preview.NeutralAllies.Exists(state=>preview.NeutralDefinition(state.id)?.maps?.Length>0))mapLegend+="\nTeal diamond: regional ally";
            if(showTreatyTerritory)mapLegend+="\nTeal: your team's treaty build area";
            Label(box,mapLegend,new Rect(530,365,280,68),preview.Layout.HasLandRelief||showTradeSites||showTreatyTerritory?14:17,muted);
            Label(box,preview.Layout.RequiresTransport?"Two separated shores: an army needs a transport to cross.":"Land routes and shores are checked when the match is created.",new Rect(25,279,470,70),18,gold);
            Button(box,"RIVER EXPEDITIONS",new Rect(25,365,470,58),ShowRiverContent070,"Choose Traders' Bend or three linked original missions; each can also be edited in the workshop.");
            string[] modes={"elimination","capture_harbor","defend_bridge","escort_caravan",World.TradeMonopolyMode,"treaty_10","treaty_20","treaty_40",World.RegicideMode,World.IndependenceMode,World.BeaconHoldMode,World.ExpeditionRushMode,World.CommerceLeagueMode,World.GrandMobilizationMode};
            for(int i=0;i<modes.Length;i++)
            {
                string id=modes[i];var definition=preview.ObjectiveDefinition(id);string reason=preview.HasScenario&&(authored.objectives.Length>0||!authored.enableElimination)&&id!="elimination"?
                    "This document uses its authored objectives. Edit them in the workshop.":id==World.BeaconHoldMode?BeaconAvailability(beaconAvailable):preview.MapObjectiveAvailability(id);
                string missionHelp=id==World.TradeMonopolyMode
                    ?"Control a majority of trade posts, then pay "+ShortCost(World.TradeMonopolyCost)+" to start the public victory countdown."
                    :World.IsTreatyMode(id)?"Prepare your economy and army while rival factions cannot attack each other. Build within your team's starting territory. Docks may use any normally legal shore. Neutral guardians stay active."
                    :id==World.RegicideMode?"Protect your Regent. A player falls when their Regent dies. The last team with a Regent wins."
                    :id==World.IndependenceMode?"Build an economy without Home City shipments. Settlers gather faster, and trade routes provide food, wood and coin from the start."
                    :id==World.CommerceLeagueMode?"Earn points through production, milestones and market contracts. The truce lasts for the full match."
                    :id==World.GrandMobilizationMode?"Start in age III with a national company, extra workers, two shipments and 10,000 of each resource."
                    :id==World.ExpeditionRushMode?"Start with extra workers and supplies for your civilization. Faster shipments and age-ups deliver construction wagons."
                    :id==World.BeaconHoldMode?"Hold the beacon for five minutes with land troops. Enemy troops contest the clock."
                    :"Use this mission at match start. Progress and failure conditions appear in the game HUD.";
                bool selected=game.SelectedObjective==id||commerce&&id==World.CommerceLeagueMode;
                Button(box,(selected?"[SELECTED] ":"")+(definition?.name??"Elimination"),new Rect(25+(i%2)*400,446+(i/2)*45,385,41),()=>
                {
                    if(!selected)
                    {
                        game.SelectedObjective=id;
                        game.NotifyLanScenarioChanged();
                    }
                    ShowMapOptions();
                },reason==""?missionHelp:reason,reason=="");
            }
            string selectedReason=game.SelectedObjective==World.BeaconHoldMode
                ?BeaconAvailability(beaconAvailable):preview.MapObjectiveAvailability(game.SelectedObjective);
            string selectedMission=game.SelectedObjective==World.RegicideMode
                ?"Protect your Regent. The last team with a surviving Regent wins."
                :game.SelectedObjective==World.IndependenceMode?"Faster gathering and resource deliveries replace Home City support."
                :commerce?CommerceRuleLabel(leagueRule)
                :game.SelectedObjective==World.GrandMobilizationMode?"Age III · 10,000 of each resource · two shipments · eliminate rivals"
                :game.SelectedObjective==World.ExpeditionRushMode?"Faster shipments · Field Works Wagons · Elimination victory"
                :game.SelectedObjective==World.BeaconHoldMode?"Hold the marked ground with land troops for five minutes."
                :"Mission: "+(preview.ObjectiveDefinition(game.SelectedObjective)?.name??"Elimination");
            Label(box,selectedReason==""?selectedMission:selectedReason,new Rect(25,774,780,35),17,selectedReason==""?muted:gold);
            if(commerce)
                Button(box,"COMMERCE RULES",new Rect(25,817,330,48),ShowCommerceLeagueRules,"Choose the duration or score target.",selectedReason=="");
            Button(box,"DONE",new Rect(590,817,220,48),()=>{CloseModal();ShowMenu();});
        }
        private static string BeaconAvailability(bool available)=>
            available?"":"No open beacon site with a land route from every start";
        private void AddTradeMonopolyHud()
        {
            tradeMonopolyStart=null;
            if(game.World.MapObjective?.mode!=World.TradeMonopolyMode||game.IsWatching||game.Autoplay)return;
            var definition=game.World.ObjectiveDefinition(World.TradeMonopolyMode);
            tradeMonopolyStart=Button(gamePanel,"START TRADE MONOPOLY · "+ShortCost(World.TradeMonopolyCost),
                new Rect(22,184,355,42),()=>
                {
                    if(!game.CanSubmitOrders)return;
                    int player=game.LocalPlayerSlot;
                    string reason=game.World.TradeMonopolyReason(player);
                    if(reason!=""){game.Notify(reason);return;}
                    SubmitUiCommand(new GameCommand{player=player,kind=CommandKind.StartTradeMonopoly});
                },"Pay to announce the countdown. Keep a majority of trade posts for "+definition.holdSeconds.ToString("0")+" seconds to win.",false);
        }
        private void RefreshTradeMonopolyHud(World world)
        {
            var state=world.MapObjective;
            int observer=game.ObserverPlayer;
            int posts=world.TradeMonopolyPosts(observer);
            string status;
            bool canAttempt=state.player<0&&!world.IsMatchEnded&&observer==game.LocalPlayerSlot&&!game.IsWatching&&!game.Autoplay;
            string reason=canAttempt?world.TradeMonopolyReason(game.LocalPlayerSlot):"";
            if(tradeMonopolyStart!=null)
            {
                if(tradeMonopolyStart.gameObject.activeSelf!=canAttempt)
                {
                    tradeMonopolyStart.gameObject.SetActive(canAttempt);
                    MarkUiLayoutDirty();
                }
                tradeMonopolyStart.interactable=canAttempt&&game.CanSubmitOrders&&reason=="";
            }
            if(state.player>=0)
            {
                string team=world.AreAllies(observer,state.player)?"Your team":"P"+(state.player+1)+"'s team";
                if(state.status=="won")status=team+" won the trade monopoly.";
                else if(world.IsMatchEnded)status="Match ended before the countdown finished.";
                else
                {
                    float hold=world.ObjectiveDefinition(state.mode).holdSeconds;
                    int seconds=Mathf.CeilToInt(Mathf.Max(0,hold-state.progress)-.0001f);
                    status=team+" declared a monopoly · "+(seconds/60)+":"+(seconds%60).ToString("00")+" remaining";
                }
            }
            else if(world.IsMatchEnded)status="Match ended.";
            else if(!canAttempt)status="Hold a majority of trade posts to declare a monopoly.";
            else if(reason!="")status=reason;
            else status=game.CanSubmitOrders?"Ready to declare. Keep control through the public countdown.":"Orders are currently unavailable.";
            string summary="TRADE MONOPOLY · Team posts "+posts+" / "+world.TradeMonopolyRequiredPosts+" required\n"+status;
            if(objectiveLabel.text!=summary)objectiveLabel.text=summary;
        }
        private Texture2D RenderMapPreview(World world,bool showTradeSites,bool showTreatyTerritory,Vector2? beacon=null)
        {
            showTradeSites|=MapTopology.HasRegionalTrade(world.MapId);
            if(mapPreview==null)mapPreview=MinimapCartography.CreateTexture("Skirmish terrain preview");
            var pixels=MinimapCartography.RenderTerrain(world);
            if(showTreatyTerritory)
                for(int y=0;y<MinimapCartography.WorldSize;y++)for(int x=0;x<MinimapCartography.WorldSize;x++)
                {
                    var point=new Vector2(x+.5f,y+.5f);
                    if(world.Layout.IsWater(point)||!world.TreatyBuildZoneContains(0,point))continue;
                    int at=y*2*MinimapCartography.MapResolution+x*2;
                    for(int dy=0;dy<2;dy++)for(int dx=0;dx<2;dx++)
                    {
                        int index=at+dy*MinimapCartography.MapResolution+dx;
                        pixels[index]=Color32.Lerp(pixels[index],new Color32(79,156,137,255),.6f);
                    }
                }
            foreach(var coast in world.Layout.DockSites)foreach(var point in coast)
                MinimapCartography.Dot(pixels,point,new Color32(235,228,200,255),3);
            if(world.MapId==MapTopology.BisonRange)
                foreach(var anchor in world.Layout.SharedResources)
                    if(anchor.Definition==World.LakotaBison)MinimapCartography.Dot(pixels,anchor.Position,new Color32(235,225,190,255),2);
            if(world.MapId is MapTopology.Highlands or MapTopology.TwinTrails or MapTopology.CedarPass)
                foreach(var anchor in world.Layout.SharedResources)
                    if(anchor.Definition=="mine")MinimapCartography.Diamond(pixels,anchor.Position,new Color32(235,191,90,255),5);
            for(int i=0;i<world.Players.Length;i++)
                MinimapCartography.Town(pixels,world.OpeningTownPosition(i),ProceduralArt.OwnerColor(i));
            if(showTradeSites)foreach(var socket in world.TradeSockets)
            {
                var site=world.Get(socket.entity);
                if(site!=null)MinimapCartography.Diamond(pixels,site.position,new Color32(238,144,69,255),5);
            }
            foreach(var state in world.NeutralAllies)
                if(world.NeutralDefinition(state.id)?.maps?.Length>0&&world.Get(state.site) is EntityState site)
                    MinimapCartography.Diamond(pixels,site.position,new Color32(119,225,202,255),6);
            if(beacon.HasValue)MinimapCartography.Diamond(pixels,beacon.Value,new Color32(227,214,178,255),6);
            mapPreview.SetPixels32(pixels);mapPreview.Apply(false);return mapPreview;
        }
        private string ObjectiveSummary()
        {
            var scenario=ScenarioHudDocument(game.World);
            if(scenario!=null&&scenario.objectives.Length>0)return ScenarioObjectiveSummary069(scenario);
            var state=game.World.MapObjective;if(state==null||state.mode=="elimination")return "";
            var d=game.World.ObjectiveDefinition(state.mode);if(d==null)return "";
            if(game.World.IndependenceActive)
                return "INDEPENDENCE · Faster settler gathering\nTrade routes pay resources · Win by eliminating rivals";
            if(game.World.CommerceLeagueActive)return CommerceObjectiveSummary();
            if(state.mode==World.GrandMobilizationMode)return "GRAND MOBILIZATION · Eliminate rival teams";
            if(state.mode==World.ExpeditionRushMode)
                return "EXPEDITION RUSH · "+(game.World.IsMatchEnded?"Match ended":"Field Works Wagons arrive with shipments and age-ups");
            if(state.mode==World.RegicideMode)return RegicideSummary();
            if(state.mode==World.BeaconHoldMode)return BeaconSummary(game.World,state);
            if(World.IsTreatyMode(state.mode))
            {
                if(game.World.IsMatchEnded)return "TREATY · Match ended";
                if(!game.World.TreatyActive)return "TREATY ENDED · Fight for elimination";
                int seconds=Mathf.CeilToInt(game.World.TreatyRemainingSeconds);
                return $"TREATY · {seconds/60}:{seconds%60:00} remaining\nRival factions cannot attack each other. The teal border marks your team's build area.";
            }
            string progress=state.mode=="escort_caravan"?"Checkpoint "+Mathf.Min(state.waypoint,state.route.Length)+" / "+state.route.Length:state.progress.ToString("0")+" / "+d.holdSeconds.ToString("0")+"s";
            return d.name.ToUpperInvariant()+" · "+state.status.ToUpperInvariant()+"\n"+progress+" · "+(state.contested?"CONTESTED":state.reason)+" · "+Mathf.Max(0,d.deadline-state.elapsed).ToString("0")+"s remaining";
        }
        private string BeaconSummary(World world,MapObjectiveState state)
        {
            if(state.status=="ended")return "SIGNAL BEACON · Match ended by elimination";
            string team=state.player<0?"":world.AreAllies(game.ObserverPlayer,state.player)
                ?"Your team":$"Team {world.Players[state.player].team+1}";
            int seconds=Mathf.CeilToInt(Mathf.Max(0,World.BeaconHoldSeconds-state.progress)-.0001f);
            if(state.status=="won")return "SIGNAL BEACON · "+team+" held the beacon";
            if(state.contested)return "SIGNAL BEACON · Contested"+(state.player<0?"":$" · {team} paused at {seconds/60}:{seconds%60:00}");
            return state.player<0?"SIGNAL BEACON · Send land troops to claim":
                $"SIGNAL BEACON · {team} holds · {seconds/60}:{seconds%60:00} remaining";
        }
        private string RegicideSummary()
        {
            var world=game.World;int observer=game.ObserverPlayer,team=world.Players[observer].team;
            var total=new int[4];var surviving=new int[4];
            foreach(var player in world.Players)
            {
                total[player.team]++;
                if(world.IsPlayerActive(player.id)&&world.Regent(player.id)?.Alive==true)surviving[player.team]++;
            }
            var regent=world.Regent(observer);
            var carrier=regent==null?null:world.Get(regent.garrisonedIn);
            string personal=world.Players[observer].resigned?"Resigned":
                regent?.Alive!=true?"Regent lost":carrier!=null?"Regent aboard "+carrier.def.name:"Regent on land";
            string summary=$"REGICIDE · Your team  {surviving[team]}/{total[team]} Regents · {personal}";
            string rivals="";
            for(int i=0;i<total.Length;i++)
                if(i!=team&&total[i]>0)rivals+=(rivals==""?"":" · ")+$"T{i+1}  {surviving[i]}/{total[i]}";
            return summary+"\nRival Regents · "+rivals;
        }
        private void ShowNeutralSettlement(int site,int embassy=0)
        {
            var world=game.World;var state=world.NeutralAt(site);if(state==null)return;var d=world.NeutralDefinition(state.id);
            if(neutralServiceSite!=site){neutralServiceSite=site;neutralRecruitPage=0;neutralResearchPage=0;}
            var units=World.NeutralOptions(d,CommandKind.NeutralRecruit);
            var techs=embassy==0?World.NeutralOptions(d,CommandKind.NeutralResearch):Array.Empty<string>();
            int unitPages=Mathf.Max(1,(units.Length+1)/2),techPages=Mathf.Max(1,(techs.Length+1)/2);
            neutralRecruitPage=Mathf.Clamp(neutralRecruitPage,0,unitPages-1);
            neutralResearchPage=Mathf.Clamp(neutralResearchPage,0,techPages-1);
            var box=Modal(d.name.ToUpperInvariant(),560);
            string Price(Cost ordinary,bool recruitment=false)
            {
                int influence=world.SettlementInfluenceCost(game.LocalPlayerSlot,ordinary,recruitment);
                return influence>0?influence+" Influence":ShortCost(ordinary);
            }
            neutralModalSite=site;neutralModalEmbassy=embassy;neutralModalSignature=NeutralSignature(site,embassy);
            string instructions=embassy==0?"Build your trading post and keep a land unit nearby. Enemy troops contest service.":
                "Recruits arrive at your Native Embassy while the treaty remains active.";
            Label(box,"Treaty: "+(state.owner<0?state.claimant<0?"unclaimed":"negotiating":"player "+(state.owner+1))+" · "+(state.contested?"contested":"unopposed")+
                (state.owner==game.ObserverPlayer&&state.jobs.Count>0?" · Service "+Mathf.Max(0,state.jobs[0].duration-state.jobs[0].elapsed).ToString("0")+"s":"")+
                "\n"+instructions,new Rect(25,82,780,90),18,muted);
            void Service(CommandKind kind,string item,string title,string description,Rect bounds)
            {
                string reason=world.NeutralCommandReason(game.LocalPlayerSlot,site,kind,item,embassy);
                var button=Button(box,title,bounds,()=>SubmitModalCommand(new GameCommand{player=game.LocalPlayerSlot,kind=kind,target=site,item=item,
                    actors=embassy==0?Array.Empty<int>():new[]{embassy}},box,r=>ShowNeutralSettlement(site,embassy)),
                    description+"\n"+reason,game.CanSubmitOrders&&reason=="");
                if(kind==CommandKind.NeutralRecruit)AddRecruitmentPortrait(button,bounds,world.Rules.Entity(item));
            }
            if(embassy==0&&state.owner==game.ObserverPlayer&&World.SupportName(state.id)!="")
            {
                int left=Mathf.CeilToInt(state.supportReadyAt-world.Time);
                string clock=left>0?" · "+left+"s":" · III";
                Service(CommandKind.SettlementSupport,"",World.SupportName(state.id)+clock,
                    World.SupportDescription(state.id)+"\nSettlement support recharges in 180s.",new Rect(25,185,780,60));
            }
            else if(embassy==0)Service(CommandKind.NeutralAlliance,"","NEGOTIATE · "+ShortCost(d.allianceCost),
                "Paid treaty; enemy presence pauses or disrupts service.",new Rect(25,185,780,60));
            Label(box,"RECRUIT "+(neutralRecruitPage+1)+"/"+unitPages,new Rect(25,260,380,30),18,gold);
            if(embassy==0)Label(box,"RESEARCH "+(neutralResearchPage+1)+"/"+techPages,new Rect(425,260,380,30),18,gold);
            for(int row=0;row<2;row++)
            {
                int i=neutralRecruitPage*2+row;if(i>=units.Length)break;
                var unit=world.Rules.Entity(units[i]);if(unit==null)continue;
                Service(CommandKind.NeutralRecruit,unit.id,unit.name+" · "+Price(world.UnitCost(game.LocalPlayerSlot,unit),recruitment:true),unit.description,new Rect(25,298+row*78,380,62));
            }
            for(int row=0;row<2;row++)
            {
                int i=neutralResearchPage*2+row;if(i>=techs.Length)break;
                var tech=world.Rules.Tech(techs[i]);if(tech==null)continue;
                Service(CommandKind.NeutralResearch,tech.id,tech.name+" · "+Price(tech.cost),tech.description,new Rect(425,298+row*78,380,62));
            }
            if(unitPages>1)
            {
                Button(box,"PREV RECRUIT",new Rect(25,458,180,48),()=>{neutralRecruitPage--;ShowNeutralSettlement(site,embassy);},"Previous recruits",neutralRecruitPage>0);
                Button(box,"NEXT RECRUIT",new Rect(225,458,180,48),()=>{neutralRecruitPage++;ShowNeutralSettlement(site,embassy);},"More recruits",neutralRecruitPage+1<unitPages);
            }
            if(techPages>1)
            {
                Button(box,"PREV RESEARCH",new Rect(425,458,180,48),()=>{neutralResearchPage--;ShowNeutralSettlement(site,embassy);},"Previous research",neutralResearchPage>0);
                Button(box,"NEXT RESEARCH",new Rect(625,458,180,48),()=>{neutralResearchPage++;ShowNeutralSettlement(site,embassy);},"More research",neutralResearchPage+1<techPages);
            }
        }
        private void ShowTransportCargo(EntityState ship)
        {
            var box=Modal("TRANSPORT PASSENGERS",560);
            transportCargoShip079=ship.id;transportCargoModalGeneration079=modalGeneration;
            transportCargoHeading079=Label(box,"",new Rect(25,80,780,85),20,gold);
            transportCargoPassengers079=Label(box,"",new Rect(25,186,780,330),18);RefreshTransportCargo079();
        }
        public static string FormatTransportCargoSummary079(TransportCargoSummary summary)=>
            "Cargo "+summary.AboardSlots+" + "+summary.IncomingSlots+" incoming /"+summary.Capacity+" slots · "+summary.AboardUnits+" aboard · "+summary.IncomingUnits+" incoming";
        public string TransportCargoSummary079(EntityState ship)=>game.World!=null&&game.World.TryGetTransportCargoSummary(game.ObserverPlayer,ship,out var summary)?FormatTransportCargoSummary079(summary):"";
        private void RefreshTransportCargo079()
        {
            if(!ModalVisible||transportCargoModalGeneration079!=modalGeneration||transportCargoHeading079==null||transportCargoPassengers079==null)return;
            var ship=game.World?.Get(transportCargoShip079);
            string summary=TransportCargoSummary079(ship);
            if(summary=="")
            {transportCargoHeading079.text="Passenger details are available for your own living transport.";transportCargoPassengers079.text="";return;}
            transportCargoHeading079.text=summary+"\nSinking loses the passengers. Use UNLOAD and choose an open land shore.";
            string names="";var seen=new HashSet<int>();
            foreach(int id in ship.occupants)
            {
                var unit=game.World.Get(id);
                if(unit?.Alive==true&&unit.owner==game.ObserverPlayer&&unit.garrisonedIn==ship.id&&seen.Add(id))
                    names+=unit.def.name+" · "+game.World.TransportSlotCost(unit)+" slots · HP "+unit.hp.ToString("0")+"\n";
            }
            transportCargoPassengers079.text=names==""?"No passengers aboard":names;
        }
        private void OnDestroy()
        {
            if(mapPreview!=null)Destroy(mapPreview);
            if(editorMap069!=null)Destroy(editorMap069);
            foreach(var plate in mapPlates)if(plate!=null)Destroy(plate);
        }
    }
}
