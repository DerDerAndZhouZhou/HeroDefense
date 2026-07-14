namespace GuardBridge.Core.Progress
{
    public interface IProgressRepository
    {
        PlayerProgress Load();

        string ActiveSessionId { get; }

        bool ActiveSessionResolved { get; }

        void Save(
            PlayerProgress progress,
            string activeSessionId,
            bool resolved);
    }
}
