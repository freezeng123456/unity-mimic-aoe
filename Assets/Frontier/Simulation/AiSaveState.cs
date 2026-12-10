using System;
using UnityEngine;

namespace Frontier
{
    // Save DTOs contain owned arrays and values, never live controllers or entity references.
    [Serializable] public sealed class AiAgePlanSnapshot
    {
        public int targetAge;
        public bool saving;
        public float retryAt,resumeAt,progressAt,bestCoverage;
    }
    [Serializable] public sealed class AiWorkforceSnapshot
    { public float rebalanceAt; }
    [Serializable] public sealed class AiSearchSnapshot
    {
        public bool visitedStart;
        public bool[] processed;
        public int current,pass,revision,enemyPlayer=-1,schema;
        public float selectedAt;
    }
    [Serializable] public sealed class AiWaterEconomySnapshot
    {
        public int surveyor;
        public float patrolAt;
        public int[] idleFishingBoats;
        public float retireFishingAt;
        public AiNavalOperationsSnapshot navalOperations;
        public AllyNavalAttackSnapshot[] allyNavalAttacks;
    }
    [Serializable] public sealed class AiCivilizationEconomySnapshot
    { public float manufactureAt; }
    [Serializable] public sealed class AiMedicalRecovery076Snapshot
    { public int id;public float deadline;public Vector2 point;public bool waiting; }
    [Serializable] public sealed class AiMedicalRetry076Snapshot
    { public int id;public float retryAt; }
    [Serializable] public sealed class AiMedicalSupport076Snapshot
    {
        public int schema=1;public float reviewAt;public bool hasStation;public Vector2 station;
        public AiMedicalRecovery076Snapshot[] recovering=Array.Empty<AiMedicalRecovery076Snapshot>();
        public AiMedicalRetry076Snapshot[] cooldowns=Array.Empty<AiMedicalRetry076Snapshot>();
    }
    [Serializable] public sealed class AiSnapshot
    {
        public int player,expeditionSize,rotation,buildSerial;
        public float thinkAt,armyAt;
        public bool expedition,searchingLastReview;
        public IntPointSnapshot[] memory;
        public AiAgePlanSnapshot agePlan;
        public AiWorkforceSnapshot workforce;
        public AiSearchSnapshot search;
        public AiWaterEconomySnapshot waterEconomy;
        public AiCivilizationEconomySnapshot civilizationEconomy;
        public AiArmyPlan072Snapshot armyPlan;
        public AiMedicalSupport076Snapshot medicalSupport;
        public AllyTrainingFocus trainingFocus;
    }
    [Serializable] public sealed class MatchSimulationSnapshot
    {
        public string difficultyId;
        public int stepCount;
        public float accumulator;
        public AiSnapshot[] controllers;
        public RecurringAllyAidSnapshot[] recurringAllyAid;
        public bool coordinatesTeamAgeBudgets;
        public TeamAgeBudgetSnapshot[] teamAgeBudgets;
    }

    [Serializable] public struct RecurringAllyAidSnapshot
    {
        public int recipient,donor;
        public ResourceKind resource;
        public long nextReviewStep;
    }

    internal static class AiSaveValidation
    {
        public static void Require(bool valid,string message)
        { if(!valid)throw new ArgumentException("Invalid saved AI: "+message); }
        public static bool Clock(float value)=>SnapshotCodec.Finite(value)&&value>=0;
    }
}
