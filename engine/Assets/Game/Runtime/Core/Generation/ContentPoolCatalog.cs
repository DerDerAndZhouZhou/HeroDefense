using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GuardBridge.Core.Progress;

namespace GuardBridge.Core.Generation
{
    public sealed class ContentPoolCatalog
    {
        private readonly ReadOnlyCollection<ContentPoolEntry> _entries;

        public ContentPoolCatalog(IEnumerable<ContentPoolEntry> entries)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            var copy = new List<ContentPoolEntry>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (entry == null)
                {
                    throw new ArgumentException("Catalog entries cannot be null.", nameof(entries));
                }

                if (!ids.Add(entry.Id))
                {
                    throw new ArgumentException(
                        "Duplicate content id: " + entry.Id,
                        nameof(entries));
                }

                copy.Add(entry);
            }

            _entries = copy.AsReadOnly();
        }

        public IReadOnlyList<ContentPoolEntry> Entries => _entries;

        public List<ContentPoolEntry> GetUnlocked(
            RunEventKind kind,
            PlayerProgress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            var unlocked = new List<ContentPoolEntry>();
            for (var index = 0; index < _entries.Count; index++)
            {
                var entry = _entries[index];
                if (entry.Kind == kind && entry.IsUnlocked(progress))
                {
                    unlocked.Add(entry);
                }
            }

            return unlocked;
        }

        public static ContentPoolCatalog CreateFoundationDefault()
        {
            return new ContentPoolCatalog(
                new[]
                {
                    new ContentPoolEntry("attack_x2", RunEventKind.RopeBuff, 10d, 0, 4, 0, 0, 0, 3),
                    new ContentPoolEntry("attack_plus_2", RunEventKind.RopeBuff, 10d, 0, 4, 0, 0, 0, 3),
                    new ContentPoolEntry("people_plus_1", RunEventKind.RopeBuff, 8d, 0, 5, 0, 0, 0, 3),

                    new ContentPoolEntry("enemy_basic", RunEventKind.EnemyEncounter, 10d, 10, 0, 8, 0, 0, 4),
                    new ContentPoolEntry("obstacle_basic", RunEventKind.ObstacleReward, 8d, 2, 10, 7, 0, 0, 3),
                    new ContentPoolEntry("gate_damage", RunEventKind.BuffGate, 4d, 0, 8, 7, 0, 0, 1),
                    new ContentPoolEntry("combat_attack_plus_2", RunEventKind.CombatBuffPickup, 5d, 0, 5, 4, 0, 0, 1),
                    new ContentPoolEntry("combat_people_plus_1", RunEventKind.CombatBuffPickup, 4d, 0, 6, 4, 0, 0, 1),
                    new ContentPoolEntry("combat_reward_fire_rate", RunEventKind.CombatBuffPickup, 5d, 0, 5, 4, 0, 0, 1),
                    new ContentPoolEntry("enemy_elite", RunEventKind.EnemyEncounter, 6d, 16, 0, 9, 3, 1, 2),
                    new ContentPoolEntry("gate_fire_rate", RunEventKind.BuffGate, 3d, 0, 8, 7, 3, 1, 1),
                    new ContentPoolEntry("obstacle_relic", RunEventKind.ObstacleReward, 4d, 4, 14, 8, 6, 2, 2),
                    new ContentPoolEntry("enemy_mixed", RunEventKind.EnemyEncounter, 5d, 20, 0, 10, 6, 2, 2),
                    new ContentPoolEntry("gate_pierce", RunEventKind.BuffGate, 3d, 0, 9, 7, 6, 2, 1),

                    new ContentPoolEntry("boss_warden", RunEventKind.FinaleBoss, 10d, 0, 0, 9, 0, 0, 1),
                    new ContentPoolEntry("boss_charger", RunEventKind.FinaleBoss, 5d, 0, 0, 8, 6, 2, 1)
                });
        }
    }
}
