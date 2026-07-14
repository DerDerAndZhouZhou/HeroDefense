using System;

namespace GuardBridge.Core.Session
{
    public enum GameFlowPhase
    {
        Entry = 0,
        Opening = 1,
        Landing = 2,
        Combat = 3,
        Boss = 4,
        ResultWin = 5,
        ResultFail = 6
    }

    public sealed class GameFlowController
    {
        public event Action<GameFlowPhase> PhaseChanged;

        public GameFlowPhase Phase { get; private set; } = GameFlowPhase.Entry;

        public bool IsTerminal =>
            Phase == GameFlowPhase.ResultWin ||
            Phase == GameFlowPhase.ResultFail;

        public bool TryTransition(GameFlowPhase next)
        {
            if (!IsLegalTransition(Phase, next))
            {
                return false;
            }

            Phase = next;
            PhaseChanged?.Invoke(next);
            return true;
        }

        private static bool IsLegalTransition(
            GameFlowPhase current,
            GameFlowPhase next)
        {
            switch (current)
            {
                case GameFlowPhase.Entry:
                    return next == GameFlowPhase.Opening;
                case GameFlowPhase.Opening:
                    return next == GameFlowPhase.Landing;
                case GameFlowPhase.Landing:
                    return next == GameFlowPhase.Combat;
                case GameFlowPhase.Combat:
                    return next == GameFlowPhase.Boss ||
                           next == GameFlowPhase.ResultFail;
                case GameFlowPhase.Boss:
                    return next == GameFlowPhase.ResultWin ||
                           next == GameFlowPhase.ResultFail;
                default:
                    return false;
            }
        }
    }
}
