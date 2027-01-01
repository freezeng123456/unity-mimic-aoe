using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    [Serializable] public struct BattleSample
    {
        public float time;
        public int player,age,population,army,workers,income,kills,losses,shipments;
    }

    public partial class World
    {
        const int BattleInterval=20,MaxBattlePoints=180;
        readonly List<BattleSample> battleHistory=new List<BattleSample>();

        void CaptureBattlePoint(List<BattleSample> samples)
        {
            foreach(var p in Players)
            {
                var income=p.gathered+p.tradeIncome+p.passiveIncome;
                var sample=new BattleSample{time=Time,player=p.id,age=p.age,population=p.usedPopulation,
                    kills=p.kills,losses=p.losses,shipments=p.shipsSent,income=Mathf.RoundToInt(income.food+income.wood+income.coin)};
                foreach(var unit in Entities)
                {
                    if(!unit.Alive||unit.owner!=p.id||!unit.Complete)continue;
                    if(unit.Worker)sample.workers++;
                    else if(unit.Military&&unit.def.damage>0)sample.army++;
                }
                samples.Add(sample);
            }
        }

        void RecordBattleInterval(float previous)
        {
            // One row per seat, taken on the same simulation tick. Longer games keep
            // the opening and coarsen the whole curve instead of growing without bound.
            float period=BattleInterval;
            while(previous>=MaxBattlePoints*period)period*=2;
            if((int)(Time/period)==(int)(previous/period))return;
            int seats=Players.Length;
            if(battleHistory.Count>=MaxBattlePoints*seats)
                for(int row=MaxBattlePoints-1;row>0;row-=2)battleHistory.RemoveRange(row*seats,seats);
            CaptureBattlePoint(battleHistory);
        }

        public BattleSample[] BattleHistory()
        {
            if(!IsMatchEnded)return Array.Empty<BattleSample>();
            var samples=new List<BattleSample>(battleHistory);
            // A resignation can be issued on the very same tick as an interval.
            if(samples.Count>0&&samples[samples.Count-1].time==Time)
                samples.RemoveRange(samples.Count-Players.Length,Players.Length);
            CaptureBattlePoint(samples);
            return samples.ToArray();
        }

        static bool ValidBattleHistory(WorldSnapshot state,int seats)
        {
            var samples=state.battleHistory;
            if(samples==null)return true;
            if(samples.Length%seats!=0||samples.Length>MaxBattlePoints*seats)return false;
            for(int i=0;i<samples.Length;i++)
            {
                var row=samples[i];
                if(row.player!=i%seats||!SnapshotCodec.Finite(row.time)||row.time<0||row.time>state.time||
                    i%seats!=0&&samples[i-1].time!=row.time||i>=seats&&row.time<=samples[i-seats].time||
                    row.age<1||row.age>5||row.population<0||row.army<0||row.workers<0||
                    row.kills<0||row.losses<0||row.shipments<0||row.income<0)return false;
            }
            return true;
        }
    }
}
