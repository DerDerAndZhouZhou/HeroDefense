using System;
using System.Globalization;
using GuardBridge.Core.Progress;
using UnityEngine;

namespace GuardBridge.Runtime
{
    public sealed class PlayerPrefsProgressRepository : IProgressRepository
    {
        private const int DataFormatVersion = 1;
        private readonly string primaryKey;
        private readonly string primaryChecksumKey;
        private readonly string primaryVersionKey;
        private readonly string temporaryKey;
        private readonly string temporaryChecksumKey;
        private readonly string temporaryVersionKey;
        private string activeSessionId;
        private bool activeSessionResolved;

        public PlayerPrefsProgressRepository(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix))
            {
                throw new ArgumentException(
                    "A PlayerPrefs key prefix is required.",
                    nameof(prefix));
            }

            primaryKey = prefix + ".primary";
            primaryChecksumKey = prefix + ".primary.checksum";
            primaryVersionKey = prefix + ".primary.version";
            temporaryKey = prefix + ".temporary";
            temporaryChecksumKey = prefix + ".temporary.checksum";
            temporaryVersionKey = prefix + ".temporary.version";
        }

        public string ActiveSessionId => activeSessionId;

        public bool ActiveSessionResolved => activeSessionResolved;

        public PlayerProgress Load()
        {
            LoadedRecord record;
            if (TryLoad(
                    temporaryKey,
                    temporaryChecksumKey,
                    temporaryVersionKey,
                    out record))
            {
                PromoteTemporary();
                return Apply(record);
            }

            if (HasTemporaryData())
            {
                DeleteTemporary();
                PlayerPrefs.Save();
            }

            if (TryLoad(
                primaryKey,
                primaryChecksumKey,
                primaryVersionKey,
                out record))
            {
                return Apply(record);
            }

            activeSessionId = null;
            activeSessionResolved = false;
            return new PlayerProgress();
        }

        public void Save(
            PlayerProgress progress,
            string activeSessionId,
            bool resolved)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            if (activeSessionId != null &&
                string.IsNullOrWhiteSpace(activeSessionId))
            {
                throw new ArgumentException(
                    "An active session id cannot be blank.",
                    nameof(activeSessionId));
            }

            if (resolved && activeSessionId == null)
            {
                throw new ArgumentException(
                    "A resolved save requires an active session id.",
                    nameof(activeSessionId));
            }

            if (activeSessionId != null &&
                !progress.HasBegunSession(activeSessionId))
            {
                throw new InvalidOperationException(
                    "The active session must exist in the begun-session ledger.");
            }

            var outcomes = new int[progress.RecentResults.Count];
            for (var index = 0; index < outcomes.Length; index++)
            {
                outcomes[index] = (int)progress.RecentResults[index];
            }

            var begunSessionIds = new string[progress.BegunSessionIds.Count];
            for (var index = 0; index < begunSessionIds.Length; index++)
            {
                begunSessionIds[index] = progress.BegunSessionIds[index];
            }

            var data = new SaveData
            {
                saveVersion = progress.SaveVersion,
                challengeCount = progress.ChallengeCount,
                clearCount = progress.ClearCount,
                recentOutcomes = outcomes,
                begunSessionIds = begunSessionIds,
                activeSessionId = activeSessionId,
                activeSessionResolved = resolved
            };
            var json = JsonUtility.ToJson(data);
            var checksum = ComputeChecksum(json);

            WriteRecord(
                temporaryKey,
                temporaryChecksumKey,
                temporaryVersionKey,
                json,
                checksum);
            PlayerPrefs.Save();

            WriteRecord(
                primaryKey,
                primaryChecksumKey,
                primaryVersionKey,
                json,
                checksum);
            PlayerPrefs.Save();

            DeleteTemporary();
            PlayerPrefs.Save();

            this.activeSessionId = activeSessionId;
            activeSessionResolved = resolved;
        }

        private static void WriteRecord(
            string jsonKey,
            string checksumKey,
            string versionKey,
            string json,
            string checksum)
        {
            PlayerPrefs.SetString(jsonKey, json);
            PlayerPrefs.SetString(checksumKey, checksum);
            PlayerPrefs.SetInt(versionKey, DataFormatVersion);
        }

        private static bool TryLoad(
            string jsonKey,
            string checksumKey,
            string versionKey,
            out LoadedRecord record)
        {
            record = null;
            if (!PlayerPrefs.HasKey(jsonKey) ||
                PlayerPrefs.GetInt(versionKey, 0) != DataFormatVersion)
            {
                return false;
            }

            var json = PlayerPrefs.GetString(jsonKey, string.Empty);
            var expectedChecksum = PlayerPrefs.GetString(
                checksumKey,
                string.Empty);
            if (string.IsNullOrEmpty(json) ||
                !string.Equals(
                    ComputeChecksum(json),
                    expectedChecksum,
                    StringComparison.Ordinal))
            {
                return false;
            }

            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (data == null ||
                data.saveVersion <= 0 ||
                data.recentOutcomes == null ||
                data.recentOutcomes.Length > PlayerProgress.RecentCapacity ||
                (data.activeSessionResolved &&
                 string.IsNullOrEmpty(data.activeSessionId)))
            {
                return false;
            }

            var recent = new RunOutcome[data.recentOutcomes.Length];
            for (var index = 0; index < recent.Length; index++)
            {
                recent[index] = (RunOutcome)data.recentOutcomes[index];
            }

            var begunSessionIds = data.begunSessionIds;
            if (begunSessionIds == null)
            {
                begunSessionIds = string.IsNullOrEmpty(data.activeSessionId)
                    ? new string[0]
                    : new[] { data.activeSessionId };
            }

            PlayerProgress progress;
            try
            {
                progress = new PlayerProgress(
                    data.challengeCount,
                    data.clearCount,
                    recent,
                    data.saveVersion,
                    begunSessionIds);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(data.activeSessionId) &&
                !progress.HasBegunSession(data.activeSessionId))
            {
                return false;
            }

            record = new LoadedRecord(
                progress,
                string.IsNullOrEmpty(data.activeSessionId)
                    ? null
                    : data.activeSessionId,
                data.activeSessionResolved);
            return true;
        }

        private PlayerProgress Apply(LoadedRecord record)
        {
            activeSessionId = record.ActiveSessionId;
            activeSessionResolved = record.ActiveSessionResolved;
            return record.Progress;
        }

        private void PromoteTemporary()
        {
            WriteRecord(
                primaryKey,
                primaryChecksumKey,
                primaryVersionKey,
                PlayerPrefs.GetString(temporaryKey),
                PlayerPrefs.GetString(temporaryChecksumKey));
            PlayerPrefs.Save();
            DeleteTemporary();
            PlayerPrefs.Save();
        }

        private bool HasTemporaryData()
        {
            return PlayerPrefs.HasKey(temporaryKey) ||
                   PlayerPrefs.HasKey(temporaryChecksumKey) ||
                   PlayerPrefs.HasKey(temporaryVersionKey);
        }

        private void DeleteTemporary()
        {
            PlayerPrefs.DeleteKey(temporaryKey);
            PlayerPrefs.DeleteKey(temporaryChecksumKey);
            PlayerPrefs.DeleteKey(temporaryVersionKey);
        }

        private static string ComputeChecksum(string value)
        {
            const ulong offset = 14695981039346656037ul;
            const ulong prime = 1099511628211ul;
            var hash = offset;
            for (var index = 0; index < value.Length; index++)
            {
                hash ^= value[index];
                hash *= prime;
            }

            return hash.ToString("X16", CultureInfo.InvariantCulture);
        }

        [Serializable]
        private sealed class SaveData
        {
            public int saveVersion;
            public int challengeCount;
            public int clearCount;
            public int[] recentOutcomes;
            public string[] begunSessionIds;
            public string activeSessionId;
            public bool activeSessionResolved;
        }

        private sealed class LoadedRecord
        {
            public LoadedRecord(
                PlayerProgress progress,
                string activeSessionId,
                bool activeSessionResolved)
            {
                Progress = progress;
                ActiveSessionId = activeSessionId;
                ActiveSessionResolved = activeSessionResolved;
            }

            public PlayerProgress Progress { get; }

            public string ActiveSessionId { get; }

            public bool ActiveSessionResolved { get; }
        }
    }
}
