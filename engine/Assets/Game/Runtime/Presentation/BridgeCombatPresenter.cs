using System;
using System.Collections.Generic;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Session;
using UnityEngine;

namespace GuardBridge.Runtime
{
    public sealed class BridgeCombatPresenter : MonoBehaviour
    {
        private sealed class EnemyVisual
        {
            public GameObject Root;
            public TextMesh Health;
            public TextMesh Kind;
        }

        private sealed class ObstacleVisual
        {
            public GameObject Root;
            public TextMesh Health;
            public TextMesh Reward;
        }

        private sealed class TracerVisual
        {
            public GameObject Root;
            public long ProjectileId;
            public long VolleyId;
            public CombatBranch Branch;
            public double NormalizedX;
            public double ForwardX;
            public double FiredAt;
            public int SlotIndex;
        }

        private sealed class ImpactVisual
        {
            public GameObject Root;
            public double ExpiresAt;
        }

        private sealed class RewardVisual
        {
            public GameObject Root;
            public TextMesh Label;
        }

        private sealed class GateVisual
        {
            public GameObject Root;
            public TextMesh Label;
        }

        private sealed class BossVisual
        {
            public GameObject Root;
            public TextMesh Health;
        }

        private readonly Dictionary<string, EnemyVisual> enemyVisuals =
            new Dictionary<string, EnemyVisual>(StringComparer.Ordinal);
        private readonly Stack<EnemyVisual> enemyVisualPool =
            new Stack<EnemyVisual>(32);
        private readonly HashSet<string> activeEnemyIds =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> staleEnemyIds = new List<string>(32);
        private readonly Dictionary<string, ObstacleVisual> obstacleVisuals =
            new Dictionary<string, ObstacleVisual>(StringComparer.Ordinal);
        private readonly List<TracerVisual> activeTracers =
            new List<TracerVisual>(ProjectileVisualCapacity);
        private readonly Dictionary<long, TracerVisual> projectileVisuals =
            new Dictionary<long, TracerVisual>();
        private readonly HashSet<long> activeProjectileIds = new HashSet<long>();
        private readonly List<long> staleProjectileIds =
            new List<long>(ProjectileVisualCapacity);
        private readonly Stack<TracerVisual> tracerPool =
            new Stack<TracerVisual>(ProjectileVisualCapacity);
        private readonly List<ImpactVisual> activeImpacts =
            new List<ImpactVisual>(ImpactVisualCapacity);
        private readonly Stack<ImpactVisual> impactPool =
            new Stack<ImpactVisual>(ImpactVisualCapacity);
        private readonly Dictionary<long, RewardVisual> rewardVisuals =
            new Dictionary<long, RewardVisual>();
        private readonly Stack<RewardVisual> rewardVisualPool =
            new Stack<RewardVisual>(8);
        private readonly HashSet<long> activeRewardIds = new HashSet<long>();
        private readonly List<long> staleRewardIds = new List<long>(8);
        private readonly Stack<GateVisual> gateVisualPool =
            new Stack<GateVisual>(1);
        private readonly Stack<BossVisual> bossVisualPool =
            new Stack<BossVisual>(1);

        private Sprite pixel;
        private Font font;
        private GameObject player;
        private GameObject secondaryPlayer;
        private GameObject rollingBuff;
        private TextMesh rollingBuffValue;
        private GameObject combatBuffPickup;
        private TextMesh combatBuffPickupLabel;
        private GameObject boss;
        private TextMesh bossHealth;
        private GateVisual activeGateVisual;
        private BossVisual activeBossVisual;
        private float rollingBuffY;

        private int tracerCreated;
        private int tracerReused;
        private int impactCreated;
        private int impactReused;
        private int enemyCreated;
        private int enemyReused;
        private int rewardCreated;
        private int rewardReused;
        private int gateCreated;
        private int gateReused;
        private int bossCreated;
        private int bossReused;
        private long latestVolleyId;
        private CombatBranch latestVolleyBranch;
        private double latestVolleyForwardX;
        private int latestVolleySlotCoverage;

        private const double TracerLifetimeSeconds = 0.72d;
        private const double ImpactLifetimeSeconds = 0.16d;
        private const double SlotCoordinateCenter = 0.47d;
        private const int ProjectileVisualCapacity = 512;
        private const int ImpactVisualCapacity = 512;

        public int VisibleObstacleCount => obstacleVisuals.Count;
        public int VisibleRollingGemCount => rewardVisuals.Count;
        public int VisibleEnemyCount => enemyVisuals.Count;
        public bool HasActiveRollingBuff => rollingBuff != null;
        public bool HasActiveCombatBuffPickup =>
            combatBuffPickup != null && combatBuffPickup.activeSelf;
        public double RollingBuffProgress => rollingBuff == null
            ? 1d
            : Mathf.Clamp01(Mathf.InverseLerp(-5.45f, 5.35f, rollingBuffY));

        public int ActiveTracerCount => activeTracers.Count;
        public int ActiveImpactCount => activeImpacts.Count;
        public int ActiveLeftTracerCount => CountTracers(CombatBranch.Left);
        public int ActiveRightTracerCount => CountTracers(CombatBranch.Right);
        public long LatestVolleyId => latestVolleyId;
        public CombatBranch LatestVolleyBranch => latestVolleyBranch;
        public double LatestVolleyForwardX => latestVolleyForwardX;
        public int LatestVolleySlotCoverage => latestVolleySlotCoverage;
        public int TracerCreatedCount => tracerCreated;
        public int TracerReusedCount => tracerReused;
        public int ImpactCreatedCount => impactCreated;
        public int ImpactReusedCount => impactReused;
        public int EnemyCreatedCount => enemyCreated;
        public int EnemyReusedCount => enemyReused;
        public int RewardCreatedCount => rewardCreated;
        public int RewardReusedCount => rewardReused;
        public int GateCreatedCount => gateCreated;
        public int GateReusedCount => gateReused;
        public int BossCreatedCount => bossCreated;
        public int BossReusedCount => bossReused;

        public void Initialize(
            Sprite pixelSprite,
            Font displayFont,
            int seed,
            LeftLaneSnapshot leftLane)
        {
            pixel = pixelSprite ?? throw new ArgumentNullException(nameof(pixelSprite));
            font = displayFont ?? throw new ArgumentNullException(nameof(displayFont));
            gameObject.name = "BridgeCombatRoot";

            // Lower section is one undivided lane. Only the upper section forks.
            CreateBlock(
                "CommonRockPlatform",
                new Vector3(0f, -3.4f, 3f),
                new Vector3(8.4f, 6.8f, 1f),
                new Color(0.43f, 0.31f, 0.22f, 1f),
                -20);
            CreateBlock(
                "LeftRewardMountain",
                new Vector3(-2.1f, 3.6f, 3f),
                new Vector3(4.2f, 7.2f, 1f),
                new Color(0.28f, 0.40f, 0.31f, 1f),
                -20);
            CreateBlock(
                "RightMonsterRoad",
                new Vector3(2.1f, 3.6f, 3f),
                new Vector3(4.2f, 7.2f, 1f),
                new Color(0.31f, 0.27f, 0.23f, 1f),
                -20);
            CreateBlock(
                "ForkDivider",
                new Vector3(0f, 3.6f, 2.8f),
                new Vector3(0.12f, 7.2f, 1f),
                new Color(0.10f, 0.09f, 0.08f, 1f),
                -15);
            if (leftLane == null)
            {
                throw new ArgumentNullException(nameof(leftLane));
            }

            for (var index = 0; index < leftLane.Obstacles.Count; index++)
            {
                var obstacle = leftLane.Obstacles[index];
                var obstacleId = obstacle.Id;
                var rock = CreateBlock(
                    obstacleId,
                    new Vector3(-2.1f, 2.35f + index * 1.55f, -1f),
                    new Vector3(1.55f, 1.05f, 1f),
                    new Color(0.30f + index * 0.04f, 0.53f, 0.42f, 1f),
                    15);
                var health = CreateText(
                    "Health",
                    rock.transform,
                    obstacle.MaximumHealth + "/" + obstacle.MaximumHealth,
                    26,
                    Color.white,
                    new Vector3(0f, -0.28f, -0.2f),
                    22,
                    0.032f);
                var reward = CreateText(
                    "RewardIcon",
                    rock.transform,
                    "◆ " + obstacle.RewardId,
                    30,
                    new Color(1f, 0.79f, 0.22f, 1f),
                    new Vector3(0f, 0.48f, -0.2f),
                    22,
                    0.032f);
                obstacleVisuals.Add(
                    obstacleId,
                    new ObstacleVisual
                    {
                        Root = rock,
                        Health = health,
                        Reward = reward
                    });
            }

            player = CreateWalker("PlayerWalker", 0f);
            CreateText(
                "Facing",
                player.transform,
                "▲",
                72,
                Color.white,
                new Vector3(0f, 0f, -0.2f),
                42,
                0.034f);
            secondaryPlayer = CreateWalker("SecondPlayerWalker", 0f);
            CreateText(
                "Facing",
                secondaryPlayer.transform,
                "▲",
                64,
                Color.white,
                new Vector3(0f, 0f, -0.2f),
                42,
                0.032f);
            secondaryPlayer.SetActive(false);
            WarmVisualPools();
        }

        public void SpawnEnemySnapshotRow(IReadOnlyList<RunEnemySnapshot> row)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            for (var index = 0; index < row.Count; index++)
            {
                var state = row[index];
                if (state.Kind == EnemyKind.Boss ||
                    enemyVisuals.ContainsKey(state.Id))
                {
                    continue;
                }

                var visual = AcquireEnemyVisual(state.Id);
                visual.Root.GetComponent<SpriteRenderer>().color =
                    ArchetypeColor(state.ArchetypeId);
                visual.Health.text = state.MaximumHealth.ToString();
                visual.Kind.text = ArchetypeMark(state.ArchetypeId);
                enemyVisuals.Add(state.Id, visual);
            }
        }

        public void SyncEnemySnapshots(IReadOnlyList<RunEnemySnapshot> states)
        {
            if (states == null)
            {
                throw new ArgumentNullException(nameof(states));
            }

            activeEnemyIds.Clear();
            for (var index = 0; index < states.Count; index++)
            {
                var state = states[index];
                if (state.Kind == EnemyKind.Boss || !state.IsAlive)
                {
                    continue;
                }

                activeEnemyIds.Add(state.Id);
            }

            staleEnemyIds.Clear();
            foreach (var pair in enemyVisuals)
            {
                if (!activeEnemyIds.Contains(pair.Key))
                {
                    staleEnemyIds.Add(pair.Key);
                }
            }

            for (var index = 0; index < staleEnemyIds.Count; index++)
            {
                var id = staleEnemyIds[index];
                if (enemyVisuals.TryGetValue(id, out var staleVisual))
                {
                    ReleaseEnemyVisual(id, staleVisual);
                }
            }

            for (var index = 0; index < states.Count; index++)
            {
                var state = states[index];
                if (state.Kind == EnemyKind.Boss || !state.IsAlive)
                {
                    continue;
                }

                if (!enemyVisuals.TryGetValue(state.Id, out var visual))
                {
                    visual = AcquireEnemyVisual(state.Id);
                    visual.Root.GetComponent<SpriteRenderer>().color =
                        ArchetypeColor(state.ArchetypeId);
                    visual.Kind.text = ArchetypeMark(state.ArchetypeId);
                    enemyVisuals.Add(state.Id, visual);
                }

                var y = Mathf.Lerp(-5.55f, 4.75f, (float)state.Progress);
                var x = (float)state.X * 4.5f;
                visual.Root.transform.localPosition = new Vector3(x, y, -1f);
                var depthScale = Mathf.Lerp(
                    0.72f, 1.18f, 1f - (float)state.Progress);
                visual.Root.transform.localScale =
                    new Vector3(0.42f, 0.62f, 1f) * depthScale;
                visual.Health.text = state.CurrentHealth.ToString();
            }
        }

        public void RenderVolley(VolleyIntent intent, double observedElapsedTime)
        {
            latestVolleyId = intent.Id;
            latestVolleyBranch = intent.Branch;
            latestVolleyForwardX = intent.ForwardX;
            latestVolleySlotCoverage = BranchSlotLayout.RequiredSlotCount;
            for (var slotIndex = 0;
                 slotIndex < BranchSlotLayout.RequiredSlotCount;
                 slotIndex++)
            {
                var tracer = AcquireTracerVisual();
                var slotCoordinate = 0.12d + (slotIndex * 0.10d);
                tracer.VolleyId = intent.Id;
                tracer.Branch = intent.Branch;
                tracer.ForwardX = intent.ForwardX;
                tracer.FiredAt = observedElapsedTime;
                tracer.SlotIndex = slotIndex;
                tracer.NormalizedX = intent.ForwardX +
                    (slotCoordinate - SlotCoordinateCenter);
                tracer.Root.name = "Tracer_" + intent.Id + "_" + slotIndex;
                tracer.Root.transform.localPosition = new Vector3(
                    (float)tracer.NormalizedX * 4.5f,
                    -5.55f,
                    -2f);
                activeTracers.Add(tracer);
            }
        }

        public void SyncVolleyVisuals(double elapsedTime)
        {
            for (var index = activeTracers.Count - 1; index >= 0; index--)
            {
                var tracer = activeTracers[index];
                var progress = Math.Max(0d, Math.Min(
                    1d,
                    (elapsedTime - tracer.FiredAt) / TracerLifetimeSeconds));
                tracer.Root.transform.localPosition = new Vector3(
                    (float)tracer.NormalizedX * 4.5f,
                    Mathf.Lerp(-5.55f, 5.75f, (float)progress),
                    -2f);
                if (progress < 1d)
                {
                    continue;
                }

                var impact = AcquireImpactVisual();
                impact.Root.transform.localPosition =
                    tracer.Root.transform.localPosition;
                impact.ExpiresAt = elapsedTime + ImpactLifetimeSeconds;
                activeImpacts.Add(impact);
                ReleaseTracerVisual(tracer);
                activeTracers.RemoveAt(index);
            }

            for (var index = activeImpacts.Count - 1; index >= 0; index--)
            {
                var impact = activeImpacts[index];
                if (elapsedTime + 0.0000001d < impact.ExpiresAt)
                {
                    continue;
                }

                impact.Root.SetActive(false);
                impactPool.Push(impact);
                activeImpacts.RemoveAt(index);
            }
        }

        public void SyncProjectileSnapshots(
            IReadOnlyList<RunProjectileSnapshot> states)
        {
            if (states == null)
            {
                throw new ArgumentNullException(nameof(states));
            }

            var hasSecondEmitter = false;
            for (var index = 0; index < states.Count; index++)
            {
                hasSecondEmitter |= states[index].EmitterId > 1;
            }

            activeProjectileIds.Clear();
            for (var index = 0; index < states.Count; index++)
            {
                activeProjectileIds.Add(states[index].Id);
            }

            staleProjectileIds.Clear();
            foreach (var pair in projectileVisuals)
            {
                if (!activeProjectileIds.Contains(pair.Key))
                {
                    staleProjectileIds.Add(pair.Key);
                }
            }

            for (var index = 0; index < staleProjectileIds.Count; index++)
            {
                var id = staleProjectileIds[index];
                if (!projectileVisuals.TryGetValue(id, out var stale))
                {
                    continue;
                }

                activeTracers.Remove(stale);
                projectileVisuals.Remove(id);
                ReleaseTracerVisual(stale);
            }

            for (var index = 0; index < states.Count; index++)
            {
                var state = states[index];
                latestVolleyId = Math.Max(latestVolleyId, state.VolleyId);
                latestVolleyBranch = state.Branch;
                latestVolleyForwardX = state.X;
                latestVolleySlotCoverage = BranchSlotLayout.RequiredSlotCount;
                if (!projectileVisuals.TryGetValue(state.Id, out var visual))
                {
                    visual = AcquireTracerVisual();
                    visual.ProjectileId = state.Id;
                    visual.Root.name = "Projectile_" + state.Id;
                    projectileVisuals.Add(state.Id, visual);
                    activeTracers.Add(visual);
                }

                visual.VolleyId = state.VolleyId;
                visual.Branch = state.Branch;
                visual.SlotIndex = state.SlotIndex;
                visual.NormalizedX = state.X;
                var emitterOffset = !hasSecondEmitter
                    ? 0f
                    : state.EmitterId == 1 ? -0.035f : 0.035f;
                visual.Root.transform.localPosition = new Vector3(
                    ((float)state.X + emitterOffset) * 4.5f,
                    Mathf.Lerp(-5.55f, 5.75f,
                        Mathf.Clamp01((float)(state.Progress / 1.25d))),
                    -2f);
                var strength = Mathf.Clamp((state.Damage - 18) / 54f, 0f, 1f);
                visual.Root.transform.localScale = Vector3.Lerp(
                    new Vector3(0.10f, 0.30f, 1f),
                    new Vector3(0.18f, 0.46f, 1f),
                    strength);
                var renderer = visual.Root.GetComponent<SpriteRenderer>();
                renderer.color = Color.Lerp(
                    new Color(0.45f, 1f, 0.88f, 1f),
                    new Color(1f, 0.72f, 0.12f, 1f),
                    strength);
            }
        }

        public void RenderProjectileImpact(
            ProjectileImpact impact,
            double elapsedTime)
        {
            var effect = AcquireImpactVisual();
            if (IsFinite(impact.TargetX) && IsFinite(impact.TargetProgress))
            {
                effect.Root.transform.localPosition = GetImpactLocalPosition(impact);
            }
            else if (projectileVisuals.TryGetValue(
                         impact.ProjectileId,
                         out var projectile))
            {
                effect.Root.transform.localPosition =
                    projectile.Root.transform.localPosition;
            }
            else
            {
                effect.Root.transform.localPosition = new Vector3(
                    0f,
                    impact.Kind == ProjectileImpactKind.BuffGate ? 0.3f : 2.2f,
                    -2.2f);
            }

            var strength = Mathf.Clamp((impact.Damage - 18) / 54f, 0f, 1f);
            effect.Root.transform.localScale = Vector3.Lerp(
                new Vector3(0.22f, 0.22f, 1f),
                new Vector3(0.42f, 0.42f, 1f),
                strength);
            effect.ExpiresAt = elapsedTime + ImpactLifetimeSeconds;
            activeImpacts.Add(effect);
        }

        private static Vector3 GetImpactLocalPosition(ProjectileImpact impact)
        {
            var x = (float)impact.TargetX * 4.5f;
            float y;
            switch (impact.Kind)
            {
                case ProjectileImpactKind.Obstacle:
                    y = 2.35f;
                    break;
                case ProjectileImpactKind.BuffGate:
                    y = 0.3f;
                    break;
                default:
                    y = Mathf.Lerp(
                        -5.55f,
                        4.75f,
                        Mathf.Clamp01((float)impact.TargetProgress));
                    break;
            }

            return new Vector3(x, y, -2.2f);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        public void SyncImpactVisuals(double elapsedTime)
        {
            for (var index = activeImpacts.Count - 1; index >= 0; index--)
            {
                var impact = activeImpacts[index];
                if (elapsedTime + 0.0000001d < impact.ExpiresAt)
                {
                    continue;
                }

                impact.Root.SetActive(false);
                impactPool.Push(impact);
                activeImpacts.RemoveAt(index);
            }
        }

        public void SyncCombatBuffPickups(
            IReadOnlyList<RunBuffPickupSnapshot> pickups)
        {
            if (pickups == null)
            {
                throw new ArgumentNullException(nameof(pickups));
            }

            if (pickups.Count == 0)
            {
                if (combatBuffPickup != null)
                {
                    combatBuffPickup.SetActive(false);
                }

                return;
            }

            var pickup = pickups[0];
            if (combatBuffPickup == null)
            {
                combatBuffPickup = CreateBlock(
                    "CombatBuffPickup",
                    Vector3.zero,
                    new Vector3(0.84f, 0.84f, 1f),
                    BuffGemColor,
                    34);
                combatBuffPickup.transform.localEulerAngles =
                    new Vector3(0f, 0f, 45f);
                combatBuffPickupLabel = CreateText(
                    "BuffLabel",
                    combatBuffPickup.transform,
                    string.Empty,
                    22,
                    Color.white,
                    Vector3.zero,
                    38,
                    0.032f);
                combatBuffPickupLabel.transform.localEulerAngles =
                    new Vector3(0f, 0f, -45f);
            }

            combatBuffPickup.SetActive(true);
            combatBuffPickup.name = "CombatBuffPickup_" + pickup.Id;
            combatBuffPickupLabel.text = FormatBuffLabel(
                pickup.EffectId,
                pickup.Magnitude);
            var normalized = Mathf.Clamp01((float)pickup.Progress);
            var x = pickup.Branch == CombatBranch.Left ? -2.1f : 2.1f;
            combatBuffPickup.transform.localPosition = new Vector3(
                x,
                Mathf.Lerp(-5.45f, 5.35f, normalized),
                -1.5f);
            var nearScale = Mathf.Lerp(1.08f, 0.58f, normalized);
            combatBuffPickup.transform.localScale =
                new Vector3(0.84f, 0.84f, 1f) * nearScale;
        }

        private static string FormatBuffLabel(string effectId, int magnitude)
        {
            switch (effectId)
            {
                case "people_plus_1":
                    return "人数+1";
                case "attack_x2":
                    return "攻击x2";
                case "attack_plus_2":
                    return "攻击+2";
                case "reward_fire_rate":
                    return "攻速+" + magnitude;
                default:
                    return effectId;
            }
        }

        public double GetTracerMinimumX()
        {
            var minimum = double.PositiveInfinity;
            for (var index = 0; index < activeTracers.Count; index++)
            {
                minimum = Math.Min(minimum, activeTracers[index].NormalizedX);
            }

            return double.IsPositiveInfinity(minimum) ? 0d : minimum;
        }

        public double GetTracerMaximumX()
        {
            var maximum = double.NegativeInfinity;
            for (var index = 0; index < activeTracers.Count; index++)
            {
                maximum = Math.Max(maximum, activeTracers[index].NormalizedX);
            }

            return double.IsNegativeInfinity(maximum) ? 0d : maximum;
        }

        private EnemyVisual AcquireEnemyVisual(string id)
        {
            EnemyVisual visual;
            if (enemyVisualPool.Count > 0)
            {
                visual = enemyVisualPool.Pop();
                enemyReused++;
            }
            else
            {
                visual = CreateEnemyVisual();
            }

            visual.Root.name = "Enemy_" + id;
            visual.Root.SetActive(true);
            return visual;
        }

        private void ReleaseEnemyVisual(string id, EnemyVisual visual)
        {
            visual.Root.SetActive(false);
            enemyVisuals.Remove(id);
            enemyVisualPool.Push(visual);
        }

        private TracerVisual AcquireTracerVisual()
        {
            TracerVisual visual;
            if (tracerPool.Count > 0)
            {
                visual = tracerPool.Pop();
                tracerReused++;
            }
            else
            {
                throw new InvalidOperationException(
                    "The fixed projectile visual pool was exhausted.");
            }

            visual.Root.SetActive(true);
            return visual;
        }

        private void ReleaseTracerVisual(TracerVisual visual)
        {
            visual.Root.SetActive(false);
            tracerPool.Push(visual);
        }

        private ImpactVisual AcquireImpactVisual()
        {
            ImpactVisual visual;
            if (impactPool.Count > 0)
            {
                visual = impactPool.Pop();
                impactReused++;
            }
            else
            {
                if (activeImpacts.Count == 0)
                {
                    throw new InvalidOperationException(
                        "The fixed impact visual pool was exhausted.");
                }

                visual = activeImpacts[0];
                activeImpacts.RemoveAt(0);
                impactReused++;
            }

            visual.Root.SetActive(true);
            return visual;
        }

        public void SyncLeftLane(LeftLaneSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            for (var index = 0; index < snapshot.Obstacles.Count; index++)
            {
                var state = snapshot.Obstacles[index];
                if (!obstacleVisuals.TryGetValue(state.Id, out var visual))
                {
                    continue;
                }

                if (state.Status == ObstacleStatus.Destroyed)
                {
                    visual.Root.SetActive(false);
                    continue;
                }

                visual.Root.SetActive(true);
                visual.Root.transform.localPosition = new Vector3(
                    -2.1f,
                    2.35f + (float)state.QueuePosition * 1.55f,
                    -1f);
                visual.Health.text =
                    state.CurrentHealth + "/" + state.MaximumHealth;
                visual.Reward.text = "R " + state.RewardId;
            }

            activeRewardIds.Clear();
            for (var index = 0; index < snapshot.Rewards.Count; index++)
            {
                var reward = snapshot.Rewards[index];
                activeRewardIds.Add(reward.Id);
                if (!rewardVisuals.TryGetValue(reward.Id, out var visual))
                {
                    visual = AcquireRewardVisual(reward.Id);
                    rewardVisuals.Add(reward.Id, visual);
                }

                visual.Label.text = reward.RewardId;
                var source = new Vector3(
                    -2.1f,
                    2.35f + (float)reward.SourcePosition * 1.55f,
                    -2f);
                var destination = new Vector3(
                    (float)reward.DestinationX * 4.5f,
                    -6.35f,
                    -2f);
                visual.Root.transform.localPosition = Vector3.Lerp(
                    source,
                    destination,
                    (float)reward.Progress);
            }

            staleRewardIds.Clear();
            foreach (var pair in rewardVisuals)
            {
                if (activeRewardIds.Contains(pair.Key))
                {
                    continue;
                }

                pair.Value.Root.SetActive(false);
                rewardVisualPool.Push(pair.Value);
                staleRewardIds.Add(pair.Key);
            }

            for (var index = 0; index < staleRewardIds.Count; index++)
            {
                rewardVisuals.Remove(staleRewardIds[index]);
            }
        }

        private RewardVisual AcquireRewardVisual(long rewardId)
        {
            if (rewardVisualPool.Count > 0)
            {
                var reused = rewardVisualPool.Pop();
                rewardReused++;
                reused.Root.name = "LeftReward_" + rewardId;
                reused.Root.SetActive(true);
                return reused;
            }

            return CreateRewardVisual(rewardId);
        }

        private RewardVisual CreateRewardVisual(long rewardId)
        {
            var root = CreateBlock(
                "LeftReward_" + rewardId,
                Vector3.zero,
                new Vector3(0.68f, 0.68f, 1f),
                BuffGemColor,
                36);
            root.transform.localEulerAngles = new Vector3(0f, 0f, 45f);
            var label = CreateText(
                "RewardLabel",
                root.transform,
                string.Empty,
                24,
                Color.white,
                Vector3.zero,
                38,
                0.035f);
            label.transform.localEulerAngles = new Vector3(0f, 0f, -45f);
            rewardCreated++;
            return new RewardVisual { Root = root, Label = label };
        }

        public void SpawnRollingBuff(string label)
        {
            if (rollingBuff != null)
            {
                return;
            }

            rollingBuffY = 5.35f;
            activeGateVisual = AcquireGateVisual();
            rollingBuff = activeGateVisual.Root;
            rollingBuffValue = activeGateVisual.Label;
            rollingBuffValue.text = label;
            rollingBuff.transform.localPosition =
                new Vector3(2.1f, rollingBuffY, -1f);
            rollingBuff.transform.localScale = new Vector3(0.90f, 0.90f, 1f);
        }

        public void UpdateRollingBuffValue(int value)
        {
            if (rollingBuffValue != null)
            {
                rollingBuffValue.text = "攻击+" + value;
            }
        }

        public bool StepRollingBuff(float deltaTime)
        {
            if (rollingBuff == null)
            {
                return false;
            }

            rollingBuffY -= deltaTime * 1.55f;
            var depth = Mathf.InverseLerp(5.35f, -5.35f, rollingBuffY);
            var scale = Mathf.Lerp(0.60f, 1.05f, depth);
            rollingBuff.transform.localPosition = new Vector3(2.1f, rollingBuffY, -1f);
            rollingBuff.transform.localScale = new Vector3(0.90f, 0.90f, 1f) * scale;
            return rollingBuffY <= -5.35f;
        }

        public void CollectRollingBuff()
        {
            if (rollingBuff != null)
            {
                rollingBuff.SetActive(false);
                gateVisualPool.Push(activeGateVisual);
                rollingBuff = null;
                rollingBuffValue = null;
                activeGateVisual = null;
            }
        }

        public void SyncPlayer(double x)
        {
            var centerX = (float)x * 4.5f;
            if (secondaryPlayer.activeSelf)
            {
                player.transform.localPosition = new Vector3(centerX - 0.42f, -6.35f, -3f);
                secondaryPlayer.transform.localPosition = new Vector3(centerX + 0.42f, -6.35f, -3f);
            }
            else
            {
                player.transform.localPosition = new Vector3(centerX, -6.35f, -3f);
            }
        }

        public void SetPlayerCount(int count)
        {
            if (count < 1 || count > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            var twoPeople = count == 2;
            secondaryPlayer.SetActive(twoPeople);
            player.transform.localScale = twoPeople
                ? new Vector3(0.88f, 0.88f, 1f)
                : Vector3.one;
            secondaryPlayer.transform.localScale = new Vector3(0.88f, 0.88f, 1f);
            SyncPlayer(0d);
        }

        public void ShowBoss(int maximumHealth)
        {
            ClearEnemyWaveVisuals();
            if (boss != null)
            {
                ReleaseBossVisual();
            }

            if (bossVisualPool.Count > 0)
            {
                activeBossVisual = bossVisualPool.Pop();
                bossReused++;
                boss = activeBossVisual.Root;
                bossHealth = activeBossVisual.Health;
                boss.SetActive(true);
                boss.transform.localPosition = new Vector3(2.1f, 5.0f, -1f);
                boss.transform.localScale = new Vector3(2.25f, 2.25f, 1f);
                bossHealth.text = maximumHealth + "/" + maximumHealth;
                return;
            }

            boss = CreateBlock(
                "FinaleBoss",
                new Vector3(2.1f, 5.0f, -1f),
                new Vector3(2.25f, 2.25f, 1f),
                new Color(0.49f, 0.15f, 0.31f, 1f),
                20);
            bossHealth = CreateText(
                "BossHp",
                boss.transform,
                maximumHealth + "/" + maximumHealth,
                34,
                Color.white,
                new Vector3(0f, 1.18f, -0.2f),
                24,
                0.040f);
            CreateText(
                "BossMark",
                boss.transform,
                "魁",
                52,
                Color.white,
                Vector3.zero,
                24,
                0.045f);
            bossCreated++;
        }

        public void SyncBossSnapshot(RunEnemySnapshot state)
        {
            if (boss == null || state == null)
            {
                return;
            }

            if (!state.IsAlive)
            {
                if (bossHealth != null)
                {
                    bossHealth.text = "0/" + state.MaximumHealth;
                }

                ReleaseBossVisual();
                return;
            }

            var y = Mathf.Lerp(-5.1f, 5.0f, (float)state.Progress);
            boss.transform.localPosition = new Vector3(
                (float)state.X * 4.5f, y, -1f);
            bossHealth.text = state.CurrentHealth + "/" + state.MaximumHealth;
        }

        public void ClearEnemyWaveVisuals()
        {
            staleEnemyIds.Clear();
            foreach (var pair in enemyVisuals)
            {
                staleEnemyIds.Add(pair.Key);
            }

            for (var index = 0; index < staleEnemyIds.Count; index++)
            {
                var id = staleEnemyIds[index];
                if (enemyVisuals.TryGetValue(id, out var visual))
                {
                    ReleaseEnemyVisual(id, visual);
                }
            }
        }

        private void WarmVisualPools()
        {
            for (var index = 0; index < ProjectileVisualCapacity; index++)
            {
                var visual = CreateTracerVisual();
                visual.Root.SetActive(false);
                tracerPool.Push(visual);
            }

            for (var index = 0; index < ImpactVisualCapacity; index++)
            {
                var visual = CreateImpactVisual();
                visual.Root.SetActive(false);
                impactPool.Push(visual);
            }

            for (var index = 0; index < 32; index++)
            {
                var visual = CreateEnemyVisual();
                visual.Root.SetActive(false);
                enemyVisualPool.Push(visual);
            }

            for (var index = 0; index < 8; index++)
            {
                var visual = CreateRewardVisual(-(index + 1));
                visual.Root.SetActive(false);
                rewardVisualPool.Push(visual);
            }

            var gateVisual = CreateGateVisual();
            gateVisual.Root.SetActive(false);
            gateVisualPool.Push(gateVisual);

            var bossVisual = CreateBossVisual();
            bossVisual.Root.SetActive(false);
            bossVisualPool.Push(bossVisual);
        }

        private EnemyVisual CreateEnemyVisual()
        {
            var root = CreateBlock(
                "Enemy_Pooled",
                Vector3.zero,
                new Vector3(0.42f, 0.62f, 1f),
                Color.white,
                18);
            var health = CreateText(
                "Hp",
                root.transform,
                string.Empty,
                22,
                Color.white,
                new Vector3(0f, 0.63f, -0.2f),
                24,
                0.045f);
            var kind = CreateText(
                "Kind",
                root.transform,
                string.Empty,
                30,
                Color.white,
                Vector3.zero,
                23,
                0.045f);
            enemyCreated++;
            return new EnemyVisual { Root = root, Health = health, Kind = kind };
        }

        private TracerVisual CreateTracerVisual()
        {
            var root = CreateBlock(
                "Tracer_Pooled",
                Vector3.zero,
                new Vector3(0.10f, 0.42f, 1f),
                new Color(1f, 0.79f, 0.18f, 1f),
                35);
            tracerCreated++;
            return new TracerVisual { Root = root };
        }

        private ImpactVisual CreateImpactVisual()
        {
            var root = CreateBlock(
                "Impact_Pooled",
                Vector3.zero,
                new Vector3(0.24f, 0.24f, 1f),
                new Color(1f, 0.45f, 0.12f, 0.88f),
                36);
            root.transform.localEulerAngles = new Vector3(0f, 0f, 45f);
            impactCreated++;
            return new ImpactVisual { Root = root };
        }

        private GateVisual CreateGateVisual()
        {
            var root = CreateBlock(
                "RollingCombatBuff",
                Vector3.zero,
                new Vector3(0.90f, 0.90f, 1f),
                BuffGemColor,
                26);
            root.transform.localEulerAngles = new Vector3(0f, 0f, 45f);
            var label = CreateText(
                "BuffLabel",
                root.transform,
                string.Empty,
                30,
                Color.white,
                Vector3.zero,
                28,
                0.040f);
            gateCreated++;
            return new GateVisual { Root = root, Label = label };
        }

        private GateVisual AcquireGateVisual()
        {
            GateVisual visual;
            if (gateVisualPool.Count > 0)
            {
                visual = gateVisualPool.Pop();
                gateReused++;
            }
            else
            {
                visual = CreateGateVisual();
            }

            visual.Root.SetActive(true);
            return visual;
        }

        private BossVisual CreateBossVisual()
        {
            var root = CreateBlock(
                "FinaleBoss",
                Vector3.zero,
                new Vector3(2.25f, 2.25f, 1f),
                new Color(0.49f, 0.15f, 0.31f, 1f),
                20);
            var health = CreateText(
                "BossHp",
                root.transform,
                string.Empty,
                34,
                Color.white,
                new Vector3(0f, 1.18f, -0.2f),
                24,
                0.040f);
            CreateText(
                "BossMark",
                root.transform,
                "B",
                52,
                Color.white,
                Vector3.zero,
                24,
                0.045f);
            bossCreated++;
            return new BossVisual { Root = root, Health = health };
        }

        private BossVisual AcquireBossVisual()
        {
            BossVisual visual;
            if (bossVisualPool.Count > 0)
            {
                visual = bossVisualPool.Pop();
                bossReused++;
            }
            else
            {
                visual = CreateBossVisual();
            }

            visual.Root.SetActive(true);
            return visual;
        }

        private void ReleaseBossVisual()
        {
            if (activeBossVisual == null)
            {
                boss = null;
                bossHealth = null;
                return;
            }

            activeBossVisual.Root.SetActive(false);
            bossVisualPool.Push(activeBossVisual);
            activeBossVisual = null;
            boss = null;
            bossHealth = null;
        }

        private int CountTracers(CombatBranch branch)
        {
            var count = 0;
            for (var index = 0; index < activeTracers.Count; index++)
            {
                if (activeTracers[index].Branch == branch)
                {
                    count++;
                }
            }

            return count;
        }

        private GameObject CreateBlock(
            string name,
            Vector3 position,
            Vector3 scale,
            Color color,
            int order)
        {
            var block = new GameObject(name);
            block.transform.SetParent(transform, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            var renderer = block.AddComponent<SpriteRenderer>();
            renderer.sprite = pixel;
            renderer.color = color;
            renderer.sortingOrder = order;
            return block;
        }

        private GameObject CreateWalker(string name, float x)
        {
            var body = CreateBlock(
                name,
                new Vector3(x, -6.35f, -3f),
                new Vector3(1.05f, 1.15f, 1f),
                new Color(0.07f, 0.23f, 0.37f, 1f),
                40);
            var leftLeg = CreateBlock(
                name + "_LeftLeg",
                Vector3.zero,
                new Vector3(0.22f, 0.52f, 1f),
                new Color(0.04f, 0.12f, 0.20f, 1f),
                39);
            leftLeg.transform.SetParent(body.transform, false);
            leftLeg.transform.localPosition = new Vector3(-0.24f, -0.72f, 0f);
            var rightLeg = CreateBlock(
                name + "_RightLeg",
                Vector3.zero,
                new Vector3(0.22f, 0.52f, 1f),
                new Color(0.04f, 0.12f, 0.20f, 1f),
                39);
            rightLeg.transform.SetParent(body.transform, false);
            rightLeg.transform.localPosition = new Vector3(0.24f, -0.72f, 0f);
            return body;
        }

        private TextMesh CreateText(
            string name,
            Transform parent,
            string value,
            int size,
            Color color,
            Vector3 position,
            int order,
            float characterSize)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            var mesh = root.AddComponent<TextMesh>();
            mesh.text = value;
            mesh.font = font;
            mesh.fontSize = size;
            mesh.characterSize = characterSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            var renderer = mesh.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.sortingOrder = order;
            return mesh;
        }

        private static Color ArchetypeColor(string archetypeId)
        {
            switch (archetypeId)
            {
                case "stone_shell": return new Color(0.60f, 0.45f, 0.26f, 1f);
                case "feather_ear": return new Color(0.24f, 0.72f, 0.75f, 1f);
                case "moss_horn": return new Color(0.37f, 0.60f, 0.31f, 1f);
                default: return new Color(0.73f, 0.31f, 0.24f, 1f);
            }
        }

        private static readonly Color BuffGemColor =
            new Color(0.20f, 0.88f, 0.80f, 1f);

        private static string ArchetypeMark(string archetypeId)
        {
            switch (archetypeId)
            {
                case "stone_shell": return "甲";
                case "feather_ear": return "羽";
                case "moss_horn": return "角";
                default: return "风";
            }
        }
    }
}
