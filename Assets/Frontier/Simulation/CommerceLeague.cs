using System;
using UnityEngine;

namespace Frontier
{
    [Serializable]
    public sealed class CommerceLedger
    {
        public Cost milestoneAwards,contractDebt,lastFunding;
        public int contractsFunded,contractScore;
    }

    public partial class World
    {
        public const string CommerceLeagueMode="commerce_league";
        public const string CommerceLeagueName="Commerce League";
        public const int CommerceLeagueSeconds=1200,CommerceLeadSeconds=90,CommerceRequiredLead=2200;
        public const int CommerceFirstAward=500,CommerceFinishAward=250;
        private const int CommerceContractMaximum=400,CommerceContractMinimum=100,CommerceContractPenalty=85;
        private const float CommerceRecoveryPerSecond=1.1f;
        private const string CommerceDeadlineResult="Commerce League time limit";
        private const string CommerceLeadResult="Commerce League lead secured";
        private const string CommerceScoreResult="Commerce League score target reached";
        private static readonly ResourceKind[] CommerceResources={ResourceKind.Food,ResourceKind.Wood,ResourceKind.Coin};

        public bool CommerceLeagueActive=>TryCommerceLeagueRule(MapObjective.mode,out _);
        public static string CommerceContractItem(ResourceKind resource)=>resource switch
        {ResourceKind.Food=>"food",ResourceKind.Wood=>"wood",ResourceKind.Coin=>"coin",_=>""};

        public static Cost CommerceContractCost(ResourceKind resource)=>resource switch
        {
            ResourceKind.Food=>new Cost(400,0,0),
            ResourceKind.Wood=>new Cost(0,320,0),
            ResourceKind.Coin=>new Cost(0,0,340),
            _=>default
        };

        public static int CommerceMilestoneTarget(ResourceKind resource)=>resource switch
        {ResourceKind.Food=>1200,ResourceKind.Wood=>900,ResourceKind.Coin=>850,_=>0};

        private static float CommerceResource(Cost cost,ResourceKind resource)=>resource switch
        {ResourceKind.Food=>cost.food,ResourceKind.Wood=>cost.wood,ResourceKind.Coin=>cost.coin,_=>0};

        private static Cost CommerceProduction(PlayerState player)=>player.gathered+player.tradeIncome+player.passiveIncome;

        public int CommerceMilestoneProgress(int player,ResourceKind resource)=>
            P(player)==null?0:Mathf.FloorToInt(CommerceResource(CommerceProduction(Players[player]),resource));

        public int CommerceMilestoneAward(int player,ResourceKind resource)=>
            CommerceLeagueActive&&P(player)!=null?(int)CommerceResource(MapObjective.commerceLedgers[player].milestoneAwards,resource):0;

        private static int CommercePlayerScore(PlayerState player,CommerceLedger ledger)
        {
            var produced=CommerceProduction(player);
            var awards=ledger.milestoneAwards;
            return Mathf.FloorToInt((produced.food+produced.wood+produced.coin)*.25f)+
                (player.age-1)*400+(int)(awards.food+awards.wood+awards.coin)+ledger.contractScore;
        }

        public int CommercePlayerScore(int player)=>
            CommerceLeagueActive&&P(player)!=null?CommercePlayerScore(Players[player],MapObjective.commerceLedgers[player]):0;

        public int CommerceTeamScore(int team)=>CommerceLeagueActive?CommerceTeamScore(Players,MapObjective.commerceLedgers,team):0;

        private static int CommerceTeamScore(PlayerState[] players,CommerceLedger[] ledgers,int team)
        {
            int total=0,members=0;
            for(int i=0;i<players.Length;i++)
            {
                var player=players[i];
                if(player.team==team)
                {
                    members++;
                    if(!player.eliminated&&!player.resigned)total+=CommercePlayerScore(player,ledgers[i]);
                }
            }
            return members==0?0:total/members;
        }

        public int CommerceRivalScore(int player)
        {
            int highest=0;
            foreach(var rival in Players)
                if(IsPlayerActive(rival.id)&&AreEnemies(player,rival.id))highest=Mathf.Max(highest,CommerceTeamScore(rival.team));
            return highest;
        }

        private float CommerceContractDebt(CommerceLedger ledger,ResourceKind resource)=>
            Mathf.Max(0,CommerceResource(ledger.contractDebt,resource)-
                Mathf.Max(0,Time-CommerceResource(ledger.lastFunding,resource))*CommerceRecoveryPerSecond);

        public int CommerceContractQuote(int player,ResourceKind resource)=>
            CommerceLeagueActive&&P(player)!=null&&CommerceContractItem(resource)!=""?
                Mathf.FloorToInt(CommerceContractMaximum-CommerceContractDebt(MapObjective.commerceLedgers[player],resource)+.0001f):0;

        public string CommerceContractReason(int player,EntityState market,ResourceKind resource)
        {
            if(!CommerceLeagueActive||IsMatchEnded)return "Available during Commerce League";
            if(!IsPlayerActive(player)||market?.Alive!=true||!market.Complete||market.owner!=player||market.def.id!="market")
                return "Select your completed market";
            if(CommerceContractItem(resource)=="")return "Choose a supply contract";
            if(Players[player].age<2)return "Requires Commerce Age";
            var cost=CommerceContractCost(resource);
            return CanAfford(player,cost)?"":"Need "+cost;
        }

        private CommandResult FundCommerceContract(GameCommand command)
        {
            ResourceKind resource=command.item switch
            {"food"=>ResourceKind.Food,"wood"=>ResourceKind.Wood,"coin"=>ResourceKind.Coin,_=>ResourceKind.None};
            var market=command.actors.Length==1?Get(command.actors[0]):null;
            string reason=CommerceContractReason(command.player,market,resource);
            if(reason!="")return CommandResult.Fail(reason);
            var ledger=MapObjective.commerceLedgers[command.player];
            int score=CommerceContractQuote(command.player,resource);
            float previous=CommerceResource(ledger.contractDebt,resource);
            float debt=Mathf.Min(CommerceContractMaximum-CommerceContractMinimum,CommerceContractDebt(ledger,resource)+CommerceContractPenalty);
            Pay(command.player,CommerceContractCost(resource),market.id,"Commerce League supply contract");
            ledger.contractDebt+=ResourceCost(resource,debt-previous);
            ledger.lastFunding+=ResourceCost(resource,Time-CommerceResource(ledger.lastFunding,resource));
            ledger.contractScore+=score;
            ledger.contractsFunded++;
            PublicObjectiveEvent("CommerceContractFunded",command.player,resource+" contract funded",score);
            return CommandResult.Ok("Supply contract funded · +"+score+" points");
        }

        private void SettleCommerceMilestones()
        {
            if(RankedCommerceMilestones)
            {
                SettleRankedCommerceMilestones();
                return;
            }
            foreach(var resource in CommerceResources)
            {
                bool claimed=false;
                foreach(var ledger in MapObjective.commerceLedgers)
                    if(CommerceResource(ledger.milestoneAwards,resource)>0){claimed=true;break;}
                int award=claimed?CommerceFinishAward:CommerceFirstAward;
                foreach(var player in Players)
                {
                    var ledger=MapObjective.commerceLedgers[player.id];
                    if(!IsPlayerActive(player.id)||CommerceResource(ledger.milestoneAwards,resource)>0||
                        CommerceMilestoneProgress(player.id,resource)<CommerceMilestoneTarget(resource))continue;
                    AwardCommerceMilestone(player.id,resource,award);
                }
            }
        }

        private void AwardCommerceMilestone(int player,ResourceKind resource,int amount)
        {
            MapObjective.commerceLedgers[player].milestoneAwards+=ResourceCost(resource,amount);
            PublicObjectiveEvent("CommerceMilestone",player,resource+" production milestone",amount);
        }

        private int CommerceStanding(out int score)
        {
            int top=-1;
            score=-1;
            bool tied=false;
            int seenTeams=0;
            foreach(var player in Players)
            {
                int teamBit=1<<player.team;
                if(!IsPlayerActive(player.id)||(seenTeams&teamBit)!=0)continue;
                seenTeams|=teamBit;
                int teamScore=CommerceTeamScore(player.team);
                if(teamScore>score){top=player.id;score=teamScore;tied=false;}
                else if(teamScore==score)tied=true;
            }
            return tied||top<0?-2:top;
        }

        private int CommerceLeadContender(int leader,int score)
        {
            if(leader<0||score-CommerceRivalScore(leader)<CommerceRequiredLead)return -1;
            foreach(var ally in Players)
                if(IsPlayerActive(ally.id)&&AreAllies(leader,ally.id)&&ally.age==MaxAge)return leader;
            return -1;
        }

        private void TickCommerceLeague(float dt)
        {
            var state=MapObjective;
            TryCommerceLeagueRule(state.mode,out var rule);
            state.elapsed=Mathf.Min(Time,rule.Deadline);
            SettleCommerceMilestones();

            int leader=CommerceStanding(out int score);
            if(rule.ScoreTarget>0&&leader>=0&&score>=rule.ScoreTarget)
            {
                FinishCommerceLeague(leader,CommerceScoreResult);
                return;
            }

            int contender=CommerceLeadContender(leader,score);
            if(contender<0)
            {
                if(state.player>=0)PublicObjectiveEvent("CommerceLeadLost",state.player,"Economic lead interrupted");
                state.player=-1;
                state.progress=0;
            }
            else
            {
                if(!AreAllies(state.player,contender))
                {
                    state.progress=0;
                    PublicObjectiveEvent("CommerceLeadStarted",contender,"Economic lead countdown started");
                }
                else state.progress=Mathf.Min(CommerceLeadSeconds,state.progress+dt);
                state.player=contender;
                if(state.progress>=CommerceLeadSeconds){FinishCommerceLeague(contender,CommerceLeadResult);return;}
            }
            if(state.elapsed>=rule.Deadline)FinishCommerceLeague(leader,CommerceDeadlineResult);
        }

        private void FinishCommerceLeague(int winner,string reason)
        {
            Winner=winner;
            MapObjective.status=winner>=0?"won":"ended";
            MapObjective.player=winner>=0?winner:-1;
            if(reason!=CommerceLeadResult)MapObjective.progress=0;
            MapObjective.reason=reason;
            PublicObjectiveEvent(winner>=0?"MapObjectiveWon":"MapObjectiveEnded",winner,reason);
            PublicObjectiveEvent("MatchEnded",winner,reason);
        }

        private static bool ValidCommerceObjective(MapObjectiveState state,int players,int winner,CommerceLeagueRule rule)
        {
            if(state.commerceLedgers?.Length!=players||state.target!=0||state.escort!=0||state.waypoint!=0||
                state.enemyPlayer!=-1||state.route.Length!=0||state.center!=Vector2.zero||
                state.enemyProgress!=0||state.nextProgressAt!=0||state.contested||state.moving||
                !SnapshotCodec.Finite(state.elapsed)||state.elapsed<0||state.elapsed>rule.Deadline||
                !SnapshotCodec.Finite(state.progress)||state.progress<0||state.progress>CommerceLeadSeconds||
                state.player < -1||state.player>=players)return false;
            bool ranked=state.commerceMilestoneTimes?.Length>0;
            if(ranked&&state.commerceMilestoneTimes.Length!=players*CommerceResources.Length)return false;
            for(int player=0;player<players;player++)
            {
                var ledger=state.commerceLedgers[player];
                if(ledger==null||ledger.contractsFunded<0||ledger.contractScore<(long)ledger.contractsFunded*CommerceContractMinimum||
                    ledger.contractScore>(long)ledger.contractsFunded*CommerceContractMaximum)return false;
                foreach(var resource in CommerceResources)
                {
                    float award=CommerceResource(ledger.milestoneAwards,resource);
                    float debt=CommerceResource(ledger.contractDebt,resource);
                    float clock=CommerceResource(ledger.lastFunding,resource);
                    bool validAward=ranked?ValidRankedCommerceMilestone(state,player,resource,award):
                        award==0||award==CommerceFirstAward||award==CommerceFinishAward;
                    if(!validAward||
                        !SnapshotCodec.Finite(debt)||debt<0||debt>CommerceContractMaximum-CommerceContractMinimum+.001f||
                        !SnapshotCodec.Finite(clock)||clock<0||clock>state.elapsed+.001f)return false;
                }
            }

            if(state.status=="active")
                return winner==-1&&state.reason==""&&state.elapsed<rule.Deadline&&state.progress<CommerceLeadSeconds&&
                    (state.player>=0||state.progress==0);
            if(state.reason==CommerceLeadResult)
                return state.status=="won"&&winner>=0&&state.player==winner&&state.progress==CommerceLeadSeconds;
            if(state.reason==CommerceDeadlineResult)
                return rule.Minutes>0&&state.elapsed==rule.Deadline&&state.progress==0&&
                    (winner>=0?state.status=="won"&&state.player==winner:winner==-2&&state.status=="ended"&&state.player==-1);
            if(state.reason==CommerceScoreResult)
                return rule.ScoreTarget>0&&state.status=="won"&&winner>=0&&state.player==winner&&state.progress==0;
            return state.status=="ended"&&winner!=-1&&state.reason=="Elimination or resignation"&&state.player==-1&&state.progress==0;
        }

        private static bool CommerceScoreWinnerValid(WorldSnapshot snapshot,CommerceLeagueRule rule)
        {
            var players=Array.ConvertAll(snapshot.players,saved=>saved.state);
            var ledgers=snapshot.mapObjective.commerceLedgers;
            int winningTeam=players[snapshot.winner].team;
            int score=CommerceTeamScore(players,ledgers,winningTeam);
            if(score<rule.ScoreTarget)return false;
            foreach(var rival in players)
                if(rival.team!=winningTeam&&!rival.eliminated&&!rival.resigned&&
                    CommerceTeamScore(players,ledgers,rival.team)>=score)return false;
            return true;
        }
    }
}
