using System;

namespace GuardBridge.Core.Generation
{
    public enum BridgeEventKind
    {
        EnemyWave = 0,
        RollingGemBuff = 1,
        FinaleBoss = 2
    }

    public readonly struct BridgeEventDecision
    {
        public BridgeEventDecision(BridgeEventKind kind, bool canSpawnNow)
        {
            Kind = kind;
            CanSpawnNow = canSpawnNow;
        }

        public BridgeEventKind Kind { get; }

        public bool CanSpawnNow { get; }
    }

    public sealed class BridgeEventScheduler
    {
        private readonly DeterministicRandom _random;
        private BridgeEventKind _lastKind;
        private int _repeatCount;
        private bool _hasHistory;

        public BridgeEventScheduler(int seed)
        {
            _random = new DeterministicRandom(seed);
        }

        public BridgeEventDecision ChooseNext(
            int aliveEnemyCount,
            bool finaleDue)
        {
            if (aliveEnemyCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(aliveEnemyCount));
            }

            if (finaleDue)
            {
                return new BridgeEventDecision(
                    BridgeEventKind.FinaleBoss,
                    aliveEnemyCount == 0);
            }

            if (aliveEnemyCount >= 16)
            {
                return new BridgeEventDecision(
                    BridgeEventKind.RollingGemBuff,
                    false);
            }

            var kind = _random.NextInt(0, 2) == 0
                ? BridgeEventKind.EnemyWave
                : BridgeEventKind.RollingGemBuff;
            if (_hasHistory && kind == _lastKind && _repeatCount >= 2)
            {
                kind = kind == BridgeEventKind.EnemyWave
                    ? BridgeEventKind.RollingGemBuff
                    : BridgeEventKind.EnemyWave;
            }

            Record(kind);
            return new BridgeEventDecision(
                kind,
                kind == BridgeEventKind.EnemyWave || aliveEnemyCount == 0);
        }

        private void Record(BridgeEventKind kind)
        {
            if (_hasHistory && kind == _lastKind)
            {
                _repeatCount++;
                return;
            }

            _lastKind = kind;
            _repeatCount = 1;
            _hasHistory = true;
        }
    }
}

