using GuardBridge.Core.Combat;

namespace GuardBridge.Runtime
{
    public readonly struct PresenterDebugSnapshot
    {
        public PresenterDebugSnapshot(
            ShanhaijingPhase phase,
            double openingProgress,
            double playerX,
            int aliveEnemyCount,
            int visibleObstacleCount,
            int visibleRollingGemCount,
            bool oldPrototypeDisabled,
            bool valleyFullyRevealed,
            bool activeCombatBuff,
            int spawnedWaveCount,
            int activeProjectileCount,
            int currentAttack,
            int combatBuffValue,
            int rowsRemainingInBatch,
            int peopleCount,
            double projectileMinimumX,
            double projectileMaximumX,
            double effectiveFireRate,
            int trackedProjectileReferenceCount,
            int uniqueTrackedProjectileReferenceCount,
            double sessionElapsedTime,
            CombatBranch selectedBranch,
            CombatBranch currentBranch,
            CombatBranch latestVolleyBranch,
            long latestVolleyId,
            double latestVolleyForwardX,
            int activeLeftTracerCount,
            int activeRightTracerCount,
            int latestVolleySlotCoverage,
            int batchRowCount,
            int enemySlotCoverage,
            bool gateActive,
            string gateState,
            int bossHealth,
            int challengeCount,
            int clearCount,
            int tracerCreatedCount,
            int tracerReusedCount,
            int impactCreatedCount,
            int impactReusedCount,
            int activeImpactCount,
            int enemyCreatedCount,
            int enemyReusedCount,
            int rewardCreatedCount,
            int rewardReusedCount,
            int gateCreatedCount,
            int gateReusedCount,
            int bossCreatedCount,
            int bossReusedCount,
            bool rewardInFlight,
            int rewardAppliedCount,
            string result)
        {
            Phase = phase;
            OpeningProgress = openingProgress;
            PlayerX = playerX;
            AliveEnemyCount = aliveEnemyCount;
            VisibleObstacleCount = visibleObstacleCount;
            VisibleRollingGemCount = visibleRollingGemCount;
            OldPrototypeDisabled = oldPrototypeDisabled;
            ValleyFullyRevealed = valleyFullyRevealed;
            ActiveCombatBuff = activeCombatBuff;
            SpawnedWaveCount = spawnedWaveCount;
            ActiveProjectileCount = activeProjectileCount;
            CurrentAttack = currentAttack;
            CombatBuffValue = combatBuffValue;
            RowsRemainingInBatch = rowsRemainingInBatch;
            PeopleCount = peopleCount;
            ProjectileMinimumX = projectileMinimumX;
            ProjectileMaximumX = projectileMaximumX;
            EffectiveFireRate = effectiveFireRate;
            TrackedProjectileReferenceCount = trackedProjectileReferenceCount;
            UniqueTrackedProjectileReferenceCount = uniqueTrackedProjectileReferenceCount;
            SessionElapsedTime = sessionElapsedTime;
            SelectedBranch = selectedBranch;
            CurrentBranch = currentBranch;
            LatestVolleyBranch = latestVolleyBranch;
            LatestVolleyId = latestVolleyId;
            LatestVolleyForwardX = latestVolleyForwardX;
            ActiveLeftTracerCount = activeLeftTracerCount;
            ActiveRightTracerCount = activeRightTracerCount;
            LatestVolleySlotCoverage = latestVolleySlotCoverage;
            BatchRowCount = batchRowCount;
            EnemySlotCoverage = enemySlotCoverage;
            GateActive = gateActive;
            GateState = gateState;
            BossHealth = bossHealth;
            ChallengeCount = challengeCount;
            ClearCount = clearCount;
            TracerCreatedCount = tracerCreatedCount;
            TracerReusedCount = tracerReusedCount;
            ImpactCreatedCount = impactCreatedCount;
            ImpactReusedCount = impactReusedCount;
            ActiveImpactCount = activeImpactCount;
            EnemyCreatedCount = enemyCreatedCount;
            EnemyReusedCount = enemyReusedCount;
            RewardCreatedCount = rewardCreatedCount;
            RewardReusedCount = rewardReusedCount;
            GateCreatedCount = gateCreatedCount;
            GateReusedCount = gateReusedCount;
            BossCreatedCount = bossCreatedCount;
            BossReusedCount = bossReusedCount;
            RewardInFlight = rewardInFlight;
            RewardAppliedCount = rewardAppliedCount;
            Result = result;
        }

        public ShanhaijingPhase Phase { get; }
        public double OpeningProgress { get; }
        public double PlayerX { get; }
        public int AliveEnemyCount { get; }
        public int VisibleObstacleCount { get; }
        public int VisibleRollingGemCount { get; }
        public bool OldPrototypeDisabled { get; }
        public bool ValleyFullyRevealed { get; }
        public bool ActiveCombatBuff { get; }
        public int SpawnedWaveCount { get; }
        public int ActiveProjectileCount { get; }
        public int CurrentAttack { get; }
        public int CombatBuffValue { get; }
        public int RowsRemainingInBatch { get; }
        public int PeopleCount { get; }
        public double ProjectileMinimumX { get; }
        public double ProjectileMaximumX { get; }
        public double EffectiveFireRate { get; }
        public int TrackedProjectileReferenceCount { get; }
        public int UniqueTrackedProjectileReferenceCount { get; }
        public double SessionElapsedTime { get; }
        public CombatBranch SelectedBranch { get; }
        public CombatBranch CurrentBranch { get; }
        public CombatBranch LatestVolleyBranch { get; }
        public long LatestVolleyId { get; }
        public double LatestVolleyForwardX { get; }
        public int ActiveLeftTracerCount { get; }
        public int ActiveRightTracerCount { get; }
        public int LatestVolleySlotCoverage { get; }
        public int BatchRowCount { get; }
        public int EnemySlotCoverage { get; }
        public bool GateActive { get; }
        public string GateState { get; }
        public int BossHealth { get; }
        public int ChallengeCount { get; }
        public int ClearCount { get; }
        public int TracerCreatedCount { get; }
        public int TracerReusedCount { get; }
        public int ImpactCreatedCount { get; }
        public int ImpactReusedCount { get; }
        public int ActiveImpactCount { get; }
        public int EnemyCreatedCount { get; }
        public int EnemyReusedCount { get; }
        public int RewardCreatedCount { get; }
        public int RewardReusedCount { get; }
        public int GateCreatedCount { get; }
        public int GateReusedCount { get; }
        public int BossCreatedCount { get; }
        public int BossReusedCount { get; }
        public bool RewardInFlight { get; }
        public int RewardAppliedCount { get; }
        public string Result { get; }
    }
}
