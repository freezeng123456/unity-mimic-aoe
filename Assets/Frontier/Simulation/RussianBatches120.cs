using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        public const string Russian="russia";
        public const string Blockhouse="blockhouse";
        public const string Strelet="strelet";
        public const string RussianMusketeer="russian_musketeer";
        private const float RussianSettlerBatchSeconds=46;
        private static readonly Cost RussianSettlerCost=new Cost(80,0,0);

        private static bool IsRussianInfantry(string unit)=>unit==Strelet||unit==RussianMusketeer;

        public int TrainingBatchSize(int player,string unit)
            =>FixedTrainingBatch(P(player)?.civilization,unit);

        private static int FixedTrainingBatch(string civilization,string unit)
        {
            if(civilization!=Russian)return 1;
            if(unit=="villager")return 3;
            if(unit==RussianPoleGuard)return 3;
            return IsRussianInfantry(unit)?5:1;
        }

        private int TrainingCountForRequest(int player,EntityDef unit,int count)
        {
            int fixedCount=TrainingBatchSize(player,unit.id);
            return fixedCount>1?fixedCount:Mathf.Clamp(count,1,TrainingBatchLimit(player,unit));
        }

        public float TrainingDuration(int player,EntityDef unit)
            =>TrainingDuration(P(player)?.civilization,unit);

        private static float TrainingDuration(string civilization,EntityDef unit)
            =>civilization==Russian&&unit.id=="villager"?RussianSettlerBatchSeconds:unit.time;
    }
}
