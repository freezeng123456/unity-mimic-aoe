using System;

namespace Frontier
{
    public sealed partial class GameController
    {
        Action restoreBeforeWatch;

        Action BeforeWatch()
        {
            var original=selectedScenario069;
            string map=SelectedMap,objective=SelectedObjective,format=SkirmishMode,player=PlayerCivilization,
                enemy=OpponentCivilization,ally=AllyCivilization,third=ThirdCivilization,fourth=FourthCivilization;
            int seed=MatchSeed,cap=AgeLimit;
            return ()=>
            {
                selectedScenario069=original;SelectedMap=map;SelectedObjective=objective;SkirmishMode=format;
                PlayerCivilization=player;OpponentCivilization=enemy;AllyCivilization=ally;ThirdCivilization=third;
                FourthCivilization=fourth;MatchSeed=seed;AgeLimit=cap;
            };
        }

        public bool StartTwinWatch(bool host,int port=47621)
        {
            if(!InMenu||IsLan||ScenarioEditorOpen)return false;
            var undo=BeforeWatch();
            bool entered=false;
            try
            {
                var mission=TwinWatch.Create(Rules);
                AgeLimit=5;
                if(host)
                {
                    if(!SelectAuthoredScenario(mission))return false;
                    PlayerCivilization=mission.starts[0].civilization;
                    HostLan(port);
                    entered=IsLanHost;
                }
                else entered=StartAuthoredScenario(mission,false);
                return entered;
            }
            catch(Exception error)when(error is InvalidOperationException||error is ArgumentException)
            {Notify("Cannot open Twin Watch · "+error.Message);return false;}
            finally
            {
                if(entered)restoreBeforeWatch=undo;
                else undo();
            }
        }
    }
}
