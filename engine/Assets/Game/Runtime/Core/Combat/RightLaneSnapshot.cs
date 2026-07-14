using GuardBridge.Core.Generation;
using GuardBridge.Core.Progress;

namespace GuardBridge.Core.Combat
{
    public sealed class RightLaneSnapshot
    {
        public RightLaneSnapshot(
            RightLanePhase phase,
            int recipeIndex,
            RunEventKind? currentEventKind,
            int spawnedRowCount,
            int aliveEnemyCount,
            bool canSpawnRows,
            int gateValue,
            RunOutcome? outcome)
        {
            Phase = phase;
            RecipeIndex = recipeIndex;
            CurrentEventKind = currentEventKind;
            SpawnedRowCount = spawnedRowCount;
            AliveEnemyCount = aliveEnemyCount;
            CanSpawnRows = canSpawnRows;
            GateValue = gateValue;
            Outcome = outcome;
        }

        public RightLanePhase Phase { get; }

        public int RecipeIndex { get; }

        public RunEventKind? CurrentEventKind { get; }

        public int SpawnedRowCount { get; }

        public int AliveEnemyCount { get; }

        public bool CanSpawnRows { get; }

        public int GateValue { get; }

        public RunOutcome? Outcome { get; }
    }
}
