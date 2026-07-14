using System;
using System.Collections.Generic;
using GuardBridge.Core.Approach;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Effects;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Progress;
using GuardBridge.Core.Session;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GuardBridge.Runtime
{
    [DefaultExecutionOrder(-1000)]
    public sealed class ShanhaijingGamePresenter : MonoBehaviour
    {
        private RunSession session;

        private Camera mainCamera;
        private Sprite pixel;
        private Font font;
        private Transform worldRoot;
        private Canvas canvas;
        private GameObject entryPanel;
        private GameObject hudPanel;
        private GameObject resultPanel;
        private ApproachDepthPresenter approachPresenter;
        private BridgeCombatPresenter combatPresenter;
        private Text phaseText;
        private Text attackText;
        private Text rateText;
        private Text buffFeedbackText;
        private Text resultText;

        private ShanhaijingPhase phase;
        private ShanhaijingPhase phaseBeforePause;
        private float phaseElapsed;
        private float buffFeedbackTimer;
        private int renderedRowCount;
        private RunContext runContext;
        private bool oldPrototypeDisabled;
        private int challengeCount;
        private int clearCount;
        private int rewardAppliedCount;

        public ShanhaijingPhase Phase => phase;

        private void Awake()
        {
            runContext = RunContext.CreateDefault();
            DisableOldPrototype();
            Screen.SetResolution(1080, 1920, false);
            CreateSharedAssets();
            ConfigureCamera();
            EnsureEventSystem();
            CreateWorld();
            CreateUi();
            ShowEntry();
        }

        private void Update()
        {
            if (session == null ||
                phase == ShanhaijingPhase.Paused ||
                phase == ShanhaijingPhase.Entry ||
                phase == ShanhaijingPhase.ResultWin ||
                phase == ShanhaijingPhase.ResultFail)
            {
                return;
            }

            AdvanceSession(Time.unscaledDeltaTime);
        }

        public void StartChallenge()
        {
            Time.timeScale = 1f;
            CreateRunSession();
            session.Begin();
            buffFeedbackTimer = 0f;
            entryPanel.SetActive(false);
            resultPanel.SetActive(false);
            hudPanel.SetActive(true);
            BuildApproach();
            ConsumeDomainEvents();
            SyncFromSnapshot();
        }

        public void SelectLeft()
        {
            if (session != null && phase != ShanhaijingPhase.Paused)
            {
                session.SelectBranch(CombatBranch.Left);
                ConsumeDomainEvents();
                SyncFromSnapshot();
            }
        }

        public void SelectRight()
        {
            if (session != null && phase != ShanhaijingPhase.Paused)
            {
                session.SelectBranch(CombatBranch.Right);
                ConsumeDomainEvents();
                SyncFromSnapshot();
            }
        }

        public void TogglePause()
        {
            if (phase == ShanhaijingPhase.Paused)
            {
                phase = phaseBeforePause;
                Time.timeScale = 1f;
                UpdateHud();
                return;
            }

            if (phase == ShanhaijingPhase.Entry ||
                phase == ShanhaijingPhase.ResultWin ||
                phase == ShanhaijingPhase.ResultFail)
            {
                return;
            }

            phaseBeforePause = phase;
            phase = ShanhaijingPhase.Paused;
            Time.timeScale = 0f;
            UpdateHud();
        }

        public void ReturnToEntry()
        {
            Time.timeScale = 1f;
            ShowEntry();
        }

        public void DebugAdvanceOpening(double normalizedProgress)
        {
            if (session == null || phase == ShanhaijingPhase.Entry)
            {
                StartChallenge();
            }

            var target = Math.Max(0d, Math.Min(1d, normalizedProgress));
            var delta = Math.Max(0d, target - session.Snapshot.OpeningProgress);
            if (delta > 0d)
            {
                AdvanceSessionFully(delta * 10d);
            }
        }

        public void DebugEnterCombat()
        {
            var startedFromEntry = session == null ||
                phase == ShanhaijingPhase.Entry;
            if (session == null || phase == ShanhaijingPhase.Entry)
            {
                StartChallenge();
            }

            if (session.Snapshot.Phase == GameFlowPhase.Opening)
            {
                if (startedFromEntry)
                {
                    session.SelectBranch(CombatBranch.Right);
                    AdvanceSessionFully(5d);
                    session.SelectBranch(CombatBranch.Left);
                }

                AdvanceSessionFully(
                    (1d - session.Snapshot.OpeningProgress) * 10d);
            }

            if (session.Snapshot.Phase == GameFlowPhase.Landing)
            {
                AdvanceSessionFully(0.7d + RunSession.FixedStepSeconds);
            }

            var selectedBranch = session.Snapshot.SelectedBranch;
            session.SelectBranch(CombatBranch.Right);
            var guard = 0;
            while (session.Snapshot.Phase == GameFlowPhase.Combat &&
                   session.Snapshot.RightLane.SpawnedRowCount == 0 &&
                   !session.Snapshot.Result.HasValue &&
                   guard++ < 1000)
            {
                AdvanceSessionFully(0.1d);
            }

            session.SelectBranch(selectedBranch);
            ConsumeDomainEvents();
            SyncFromSnapshot();
        }

        public LeftLaneSnapshot GetLeftLaneSnapshot()
        {
            if (session == null)
            {
                throw new InvalidOperationException(
                    "Left-lane combat has not been initialized.");
            }

            return session.Snapshot.LeftLane;
        }

        public RunSessionSnapshot GetRunSnapshot()
        {
            if (session == null)
            {
                throw new InvalidOperationException(
                    "The run session has not been initialized.");
            }

            return session.Snapshot;
        }

        public void DebugAdvanceToActiveObstacle()
        {
            if (combatPresenter == null)
            {
                DebugEnterCombat();
            }

            session.SelectBranch(CombatBranch.Right);
            var guard = 0;
            while (!HasAttackableObstacle(session.Snapshot.LeftLane) &&
                   !session.Snapshot.Result.HasValue &&
                   guard++ < 1600)
            {
                AdvanceSessionFully(0.1d);
            }

            ConsumeDomainEvents();
            SyncFromSnapshot();
        }

        public void DebugShowBoss()
        {
            if (combatPresenter == null)
            {
                DebugEnterCombat();
            }

            session.SelectBranch(CombatBranch.Left);
            var guard = 0;
            while (session.Snapshot.Phase != GameFlowPhase.Boss &&
                   !session.Snapshot.Result.HasValue &&
                   guard++ < 1200)
            {
                AdvanceSessionFully(0.1d);
            }
        }

        public void DebugShowTwoWaves()
        {
            if (combatPresenter == null)
            {
                DebugEnterCombat();
            }

            session.SelectBranch(CombatBranch.Left);
            var guard = 0;
            while (session.Snapshot.RightLane.SpawnedRowCount < 2 &&
                   !session.Snapshot.Result.HasValue &&
                   guard++ < 200)
            {
                AdvanceSessionFully(0.1d);
            }
        }

        public void DebugShowInterleavedBuff()
        {
            if (combatPresenter == null)
            {
                DebugEnterCombat();
            }

            session.SelectBranch(CombatBranch.Right);
            var guard = 0;
            while (!session.Snapshot.GateActive &&
                   !session.Snapshot.Result.HasValue &&
                   guard++ < 1200)
            {
                AdvanceSessionFully(0.1d);
            }
        }

        public void DebugStepCombat(float deltaTime, int steps)
        {
            if (deltaTime <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            if (steps < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(steps));
            }

            for (var index = 0; index < steps; index++)
            {
                if (phase != ShanhaijingPhase.BridgeCombat &&
                    phase != ShanhaijingPhase.FinaleBoss)
                {
                    break;
                }

                AdvanceSessionFully(Math.Max(
                    deltaTime,
                    (float)RunSession.FixedStepSeconds));
            }
        }

        public void DebugAdvancePhase(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            AdvanceSessionFully(deltaTime + 0.0000001d);
        }

        public PresenterDebugSnapshot GetDebugSnapshot()
        {
            var snapshot = session == null ? null : session.Snapshot;
            var playerX = snapshot == null
                ? 0d
                : GetBranchCenter(snapshot.CurrentBranch);
            return new PresenterDebugSnapshot(
                phase,
                snapshot == null ? 0d : snapshot.OpeningProgress,
                playerX,
                snapshot == null ? 0 : snapshot.RightLane.AliveEnemyCount,
                combatPresenter == null ? 0 : combatPresenter.VisibleObstacleCount,
                combatPresenter == null ? 0 : combatPresenter.VisibleRollingGemCount,
                oldPrototypeDisabled,
                approachPresenter != null && approachPresenter.ValleyFullyRevealed,
                combatPresenter != null && combatPresenter.HasActiveRollingBuff,
                snapshot == null ? 0 : snapshot.RightLane.SpawnedRowCount,
                combatPresenter == null ? 0 : combatPresenter.ActiveTracerCount,
                snapshot == null ? runContext.Attack : snapshot.Attack,
                snapshot == null ? 0 : snapshot.RightLane.GateValue,
                snapshot != null && snapshot.RightLane.CanSpawnRows ? 1 : 0,
                snapshot == null ? runContext.PeopleCount : snapshot.PeopleCount,
                combatPresenter == null ? 0d : combatPresenter.GetTracerMinimumX(),
                combatPresenter == null ? 0d : combatPresenter.GetTracerMaximumX(),
                snapshot == null ? runContext.FireRate : snapshot.FireRate,
                combatPresenter == null ? 0 : combatPresenter.ActiveTracerCount,
                combatPresenter == null ? 0 : combatPresenter.ActiveTracerCount,
                snapshot == null ? 0d : snapshot.ElapsedTime,
                snapshot == null ? CombatBranch.Left : snapshot.SelectedBranch,
                snapshot == null ? CombatBranch.Left : snapshot.CurrentBranch,
                combatPresenter == null
                    ? CombatBranch.Left
                    : combatPresenter.LatestVolleyBranch,
                combatPresenter == null ? 0 : combatPresenter.LatestVolleyId,
                combatPresenter == null ? 0d : combatPresenter.LatestVolleyForwardX,
                combatPresenter == null ? 0 : combatPresenter.ActiveLeftTracerCount,
                combatPresenter == null ? 0 : combatPresenter.ActiveRightTracerCount,
                combatPresenter == null ? 0 : combatPresenter.LatestVolleySlotCoverage,
                snapshot == null ? 0 : snapshot.EnemyRows.Count,
                snapshot == null ? 0 : GetEnemySlotCoverage(snapshot),
                snapshot != null && snapshot.GateActive,
                snapshot == null ? string.Empty : snapshot.RightLane.Phase.ToString(),
                snapshot == null || snapshot.Boss == null
                    ? 0
                    : snapshot.Boss.CurrentHealth,
                challengeCount,
                clearCount,
                combatPresenter == null ? 0 : combatPresenter.TracerCreatedCount,
                combatPresenter == null ? 0 : combatPresenter.TracerReusedCount,
                combatPresenter == null ? 0 : combatPresenter.ImpactCreatedCount,
                combatPresenter == null ? 0 : combatPresenter.ImpactReusedCount,
                combatPresenter == null ? 0 : combatPresenter.ActiveImpactCount,
                combatPresenter == null ? 0 : combatPresenter.EnemyCreatedCount,
                combatPresenter == null ? 0 : combatPresenter.EnemyReusedCount,
                combatPresenter == null ? 0 : combatPresenter.RewardCreatedCount,
                combatPresenter == null ? 0 : combatPresenter.RewardReusedCount,
                combatPresenter == null ? 0 : combatPresenter.GateCreatedCount,
                combatPresenter == null ? 0 : combatPresenter.GateReusedCount,
                combatPresenter == null ? 0 : combatPresenter.BossCreatedCount,
                combatPresenter == null ? 0 : combatPresenter.BossReusedCount,
                snapshot != null && HasInFlightReward(snapshot.LeftLane),
                rewardAppliedCount,
                snapshot == null || !snapshot.Result.HasValue
                    ? string.Empty
                    : snapshot.Result.Value.ToString());
        }

        private void CreateRunSession()
        {
            var repository = new PlayerPrefsProgressRepository(
                "guardbridge.runtime.progress");
            var progress = repository.Load();
            var recipe = new RunGenerator(
                ContentPoolCatalog.CreateFoundationDefault()).Generate(
                    "shanhaijing-presenter",
                    Application.version,
                    progress);
            challengeCount = progress.ChallengeCount + 1;
            clearCount = progress.ClearCount;
            rewardAppliedCount = 0;

            runContext = RunContext.CreateDefault();
            var buffEffects = BuffEffectPipeline.CreateDefault(runContext);
            var enemies = new EnemyFormationController(0.55d, 8);
            var buffGate = new BuffGateController(new BuffGateConfig(0, 120));
            var obstacleDefinitions = new List<ObstacleDefinition>();
            for (var index = 0; index < recipe.BridgeEvents.Count; index++)
            {
                var card = recipe.BridgeEvents[index];
                if (card.Kind == RunEventKind.ObstacleReward)
                {
                    obstacleDefinitions.Add(ObstacleDefinition.FromCard(card));
                }
            }

            var obstacles = new ObstacleQueueController(
                obstacleDefinitions,
                0.65d);
            var leftLane = new LeftLaneController(
                obstacles,
                buffEffects,
                0.45d,
                "reward_fire_rate",
                2);

            var rightEvents = new List<RunEventCard>();
            for (var index = 0; index < recipe.BridgeEvents.Count; index++)
            {
                var card = recipe.BridgeEvents[index];
                if (card.Kind == RunEventKind.EnemyEncounter ||
                    card.Kind == RunEventKind.BuffGate)
                {
                    rightEvents.Add(card);
                }
            }

            rightEvents.Add(recipe.Finale);
            var rightLane = new RightLaneDirector(
                rightEvents,
                runContext,
                enemies,
                buffGate);
            var laneAttacks = new LaneAttackSystem(
                BranchSlotLayout.CreateEightSlots(),
                obstacles,
                enemies,
                buffGate,
                runContext);
            var projectileSimulation = new ProjectileSimulationSystem(
                new ProjectilePool(512),
                BranchSlotLayout.CreateEightSlots(),
                obstacles,
                enemies,
                buffGate,
                0.08d,
                0.65d,
                0.60d,
                1.25d);
            session = new RunSession(
                Guid.NewGuid().ToString("N"),
                recipe,
                runContext,
                buffEffects,
                leftLane,
                rightLane,
                laneAttacks,
                projectileSimulation,
                new RunProgressService(repository));
            renderedRowCount = 0;
        }

        private void AdvanceSession(float deltaTime)
        {
            session.Advance(deltaTime);
            ConsumeDomainEvents();
            SyncFromSnapshot();
        }

        private void AdvanceSessionFully(double deltaTime)
        {
            session.Advance(deltaTime);
            var guard = 0;
            while (session.Snapshot.PendingTime >= RunSession.FixedStepSeconds)
            {
                session.Advance(0d);
                if (++guard > 100000)
                {
                    throw new InvalidOperationException(
                        "RunSession fixed-step backlog did not drain.");
                }
            }

            ConsumeDomainEvents();
            SyncFromSnapshot();
        }

        private void ConsumeDomainEvents()
        {
            if (session == null)
            {
                return;
            }

            var events = session.DrainEvents();
            for (var index = 0; index < events.Count; index++)
            {
                var domainEvent = events[index];
                switch (domainEvent.Kind)
                {
                    case RunSessionEventKind.PhaseChanged:
                        phase = MapPhase(domainEvent.Phase);
                        if (domainEvent.Phase == GameFlowPhase.Combat ||
                            domainEvent.Phase == GameFlowPhase.Boss)
                        {
                            EnsureCombatVisuals();
                        }
                        break;
                    case RunSessionEventKind.NormalRowSpawnRequested:
                        break;
                    case RunSessionEventKind.VolleyRequested:
                        EnsureCombatVisuals();
                        break;
                    case RunSessionEventKind.ProjectileImpacted:
                        EnsureCombatVisuals();
                        if (domainEvent.ProjectileImpact.HasValue)
                        {
                            combatPresenter.RenderProjectileImpact(
                                domainEvent.ProjectileImpact.Value,
                                session.Snapshot.ElapsedTime);
                        }
                        break;
                    case RunSessionEventKind.BuffPickupCollected:
                        ShowBuffFeedback(
                            "Buff生效 · " + domainEvent.ContentId);
                        break;
                    case RunSessionEventKind.BuffPickupMissed:
                        ShowBuffFeedback("Buff未拾取");
                        break;
                    case RunSessionEventKind.RewardApplied:
                        rewardAppliedCount++;
                        ShowBuffFeedback(
                            "Left reward arrived: " + domainEvent.ContentId);
                        break;
                    case RunSessionEventKind.GateAppeared:
                        EnsureCombatVisuals();
                        combatPresenter.SpawnRollingBuff("攻击+0");
                        break;
                    case RunSessionEventKind.GateApplied:
                        if (combatPresenter != null)
                        {
                            combatPresenter.UpdateRollingBuffValue(
                                domainEvent.Magnitude);
                            combatPresenter.CollectRollingBuff();
                        }
                        ShowBuffFeedback(
                            "Buff生效 · 攻击+" + domainEvent.Magnitude);
                        break;
                    case RunSessionEventKind.BossAppeared:
                        EnsureCombatVisuals();
                        var boss = session.Snapshot.Boss;
                        if (boss != null)
                        {
                            combatPresenter.ShowBoss(boss.MaximumHealth);
                        }
                        break;
                    case RunSessionEventKind.RunWon:
                        clearCount++;
                        ShowResult(true);
                        break;
                    case RunSessionEventKind.RunFailed:
                        ShowResult(false);
                        break;
                }
            }
        }

        private void RenderSpawnedRows()
        {
            if (combatPresenter == null || session == null)
            {
                return;
            }

            var rows = session.Snapshot.EnemyRows;
            while (renderedRowCount < rows.Count)
            {
                combatPresenter.SpawnEnemySnapshotRow(
                    rows[renderedRowCount].Enemies);
                renderedRowCount++;
            }
        }

        private void SyncFromSnapshot()
        {
            if (session == null)
            {
                return;
            }

            var snapshot = session.Snapshot;
            if (phase != ShanhaijingPhase.Paused)
            {
                phase = MapPhase(snapshot.Phase);
            }

            phaseElapsed = (float)snapshot.ElapsedTime;
            if (approachPresenter != null &&
                (snapshot.Phase == GameFlowPhase.Opening ||
                 snapshot.Phase == GameFlowPhase.Landing))
            {
                approachPresenter.Sync(
                    snapshot.OpeningProgress,
                    snapshot.SelectedBranch == CombatBranch.Left
                        ? ApproachLane.Left
                        : ApproachLane.Right,
                    snapshot.OpeningBuffIds,
                    phaseElapsed);
            }

            if (snapshot.Phase == GameFlowPhase.Combat ||
                snapshot.Phase == GameFlowPhase.Boss)
            {
                EnsureCombatVisuals();
                combatPresenter.SetPlayerCount(snapshot.PeopleCount);
                combatPresenter.SyncPlayer(
                    GetBranchCenter(snapshot.CurrentBranch));
                combatPresenter.SyncProjectileSnapshots(snapshot.Projectiles);
                combatPresenter.SyncImpactVisuals(snapshot.ElapsedTime);
                combatPresenter.SyncCombatBuffPickups(
                    snapshot.CombatBuffPickups);
                combatPresenter.SyncEnemySnapshots(snapshot.Enemies);
                combatPresenter.SyncLeftLane(snapshot.LeftLane);
            }

            if (combatPresenter != null)
            {
                if (snapshot.GateActive)
                {
                    combatPresenter.UpdateRollingBuffValue(
                        snapshot.RightLane.GateValue);
                }
                else if (combatPresenter.HasActiveRollingBuff)
                {
                    combatPresenter.CollectRollingBuff();
                }

                if (snapshot.Boss != null)
                {
                    combatPresenter.SyncBossSnapshot(snapshot.Boss);
                }
            }

            if (buffFeedbackTimer > 0f &&
                snapshot.ElapsedTime >= buffFeedbackTimer &&
                buffFeedbackText != null)
            {
                buffFeedbackText.text = string.Empty;
                buffFeedbackTimer = 0f;
            }

            if (snapshot.Phase == GameFlowPhase.ResultWin ||
                snapshot.Phase == GameFlowPhase.ResultFail)
            {
                ShowResult(snapshot.Phase == GameFlowPhase.ResultWin);
            }

            UpdateHud();
        }

        private void EnsureCombatVisuals()
        {
            if (combatPresenter != null)
            {
                return;
            }

            if (approachPresenter != null)
            {
                approachPresenter.Hide();
            }

            var root = new GameObject("BridgeCombatRoot");
            root.transform.SetParent(worldRoot, false);
            combatPresenter = root.AddComponent<BridgeCombatPresenter>();
            combatPresenter.Initialize(
                pixel,
                font,
                challengeCount,
                session.Snapshot.LeftLane);
            combatPresenter.SetPlayerCount(session.Snapshot.PeopleCount);
            combatPresenter.SyncPlayer(
                GetBranchCenter(session.Snapshot.CurrentBranch));
            combatPresenter.SyncLeftLane(session.Snapshot.LeftLane);
            ShowBuffFeedback(
                "开局强化已生效 · 攻击 " + session.Snapshot.Attack);
        }

        private void ShowBuffFeedback(string message)
        {
            if (buffFeedbackText == null)
            {
                return;
            }

            buffFeedbackText.text = message;
            buffFeedbackText.color = new Color(1f, 0.86f, 0.30f, 1f);
            buffFeedbackTimer = session == null
                ? 2f
                : (float)session.Snapshot.ElapsedTime + 2f;
        }

        private static bool HasAttackableObstacle(LeftLaneSnapshot snapshot)
        {
            for (var index = 0; index < snapshot.Obstacles.Count; index++)
            {
                if (snapshot.Obstacles[index].Status == ObstacleStatus.Attackable)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasInFlightReward(LeftLaneSnapshot snapshot)
        {
            for (var index = 0; index < snapshot.Rewards.Count; index++)
            {
                if (snapshot.Rewards[index].Progress < 1d)
                {
                    return true;
                }
            }

            return false;
        }

        private void ShowResult(bool won)
        {
            phase = won
                ? ShanhaijingPhase.ResultWin
                : ShanhaijingPhase.ResultFail;
            hudPanel.SetActive(false);
            resultPanel.SetActive(true);
            resultText.text = won ? "守谷成功" : "异兽突破防线";
            UpdateHud();
        }

        private static ShanhaijingPhase MapPhase(GameFlowPhase value)
        {
            switch (value)
            {
                case GameFlowPhase.Entry:
                    return ShanhaijingPhase.Entry;
                case GameFlowPhase.Opening:
                    return ShanhaijingPhase.OpeningApproach;
                case GameFlowPhase.Landing:
                    return ShanhaijingPhase.Landing;
                case GameFlowPhase.Combat:
                    return ShanhaijingPhase.BridgeCombat;
                case GameFlowPhase.Boss:
                    return ShanhaijingPhase.FinaleBoss;
                case GameFlowPhase.ResultWin:
                    return ShanhaijingPhase.ResultWin;
                case GameFlowPhase.ResultFail:
                    return ShanhaijingPhase.ResultFail;
                default:
                    throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        private void BuildApproach()
        {
            if (approachPresenter != null)
            {
                Destroy(approachPresenter.gameObject);
            }

            if (combatPresenter != null)
            {
                Destroy(combatPresenter.gameObject);
                combatPresenter = null;
            }

            var root = new GameObject("OpeningRoot");
            root.transform.SetParent(worldRoot, false);
            approachPresenter = root.AddComponent<ApproachDepthPresenter>();
            approachPresenter.Initialize(pixel, font);
            var snapshot = session.Snapshot;
            approachPresenter.Sync(
                snapshot.OpeningProgress,
                snapshot.SelectedBranch == CombatBranch.Left
                    ? ApproachLane.Left
                    : ApproachLane.Right,
                snapshot.OpeningBuffIds,
                0f);
        }

        private void DisableOldPrototype()
        {
            var behaviours = GetComponents<MonoBehaviour>();
            for (var index = 0; index < behaviours.Length; index++)
            {
                var behaviour = behaviours[index];
                if (behaviour != null && behaviour != this &&
                    behaviour.GetType().Name == "BridgeDefenseGame")
                {
                    behaviour.enabled = false;
                    oldPrototypeDisabled = true;
                }
            }
        }

        private void CreateSharedAssets()
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.name = "GuardBridgePixel";
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            pixel = Sprite.Create(
                texture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                1f);
            font = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "SimHei", "Arial" },
                32);
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
        }

        private void ConfigureCamera()
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                mainCamera = cameraObject.AddComponent<Camera>();
            }

            mainCamera.orthographic = true;
            mainCamera.orthographicSize = 10f;
            mainCamera.transform.position = new Vector3(0f, 0f, -10f);
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color(0.07f, 0.10f, 0.18f, 1f);
        }

        private void EnsureEventSystem()
        {
            var systems = FindObjectsOfType<EventSystem>();
            if (systems.Length == 0)
            {
                var root = new GameObject("EventSystem");
                root.AddComponent<EventSystem>();
                root.AddComponent<StandaloneInputModule>();
                return;
            }

            for (var index = 1; index < systems.Length; index++)
            {
                Destroy(systems[index].gameObject);
            }
        }

        private void CreateWorld()
        {
            var existing = GameObject.Find("ShanhaijingWorld");
            if (existing != null)
            {
                Destroy(existing);
            }

            worldRoot = new GameObject("ShanhaijingWorld").transform;
        }

        private void CreateUi()
        {
            var root = new GameObject("ShanhaijingCanvas", typeof(RectTransform));
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1080f, 1920f);
            root.AddComponent<GraphicRaycaster>();

            entryPanel = CreatePanel("EntryPanel", root.transform, new Color(0.06f, 0.10f, 0.18f, 0.96f));
            CreateText("Title", entryPanel.transform, "守桥大战", 88, new Vector2(0f, 360f), new Vector2(720f, 150f));
            CreateText("Theme", entryPanel.transform, "山海经·守谷", 48, new Vector2(0f, 210f), new Vector2(720f, 100f));
            CreateButton("ChallengeButton", entryPanel.transform, "挑战", new Vector2(0f, -360f), StartChallenge);

            hudPanel = CreatePanel("HudPanel", root.transform, new Color(0f, 0f, 0f, 0f));
            CreateUiBlock(
                "TopStatusBar",
                hudPanel.transform,
                new Vector2(0f, 810f),
                new Vector2(940f, 150f),
                new Color(0.05f, 0.09f, 0.13f, 0.88f));
            attackText = CreateText("Attack", hudPanel.transform, "攻击 18", 38, new Vector2(-250f, 825f), new Vector2(360f, 70f));
            rateText = CreateText("Rate", hudPanel.transform, "射速 4.8", 38, new Vector2(250f, 825f), new Vector2(360f, 70f));
            phaseText = CreateText("Phase", hudPanel.transform, "", 28, new Vector2(0f, 755f), new Vector2(760f, 52f));
            buffFeedbackText = CreateText("BuffFeedback", hudPanel.transform, "", 34, new Vector2(0f, 665f), new Vector2(860f, 70f));
            CreateButton("LeftButton", hudPanel.transform, "←", new Vector2(-390f, -770f), SelectLeft, new Vector2(250f, 120f));
            CreateButton("RightButton", hudPanel.transform, "→", new Vector2(390f, -770f), SelectRight, new Vector2(250f, 120f));
            CreateButton("PauseButton", hudPanel.transform, "Ⅱ", new Vector2(440f, 820f), TogglePause, new Vector2(130f, 90f));

            resultPanel = CreatePanel("ResultPanel", root.transform, new Color(0.04f, 0.06f, 0.12f, 0.95f));
            resultText = CreateText("Result", resultPanel.transform, "守谷结束", 72, new Vector2(0f, 180f), new Vector2(760f, 130f));
            CreateButton("Retry", resultPanel.transform, "再次挑战", new Vector2(0f, -100f), StartChallenge);
            CreateButton("Return", resultPanel.transform, "返回", new Vector2(0f, -300f), ReturnToEntry);
        }

        private void ShowEntry()
        {
            phase = ShanhaijingPhase.Entry;
            phaseElapsed = 0f;
            entryPanel.SetActive(true);
            hudPanel.SetActive(false);
            resultPanel.SetActive(false);
            if (worldRoot != null)
            {
                worldRoot.gameObject.SetActive(false);
            }
        }

        private void UpdateHud()
        {
            if (worldRoot != null)
            {
                worldRoot.gameObject.SetActive(phase != ShanhaijingPhase.Entry);
            }

            if (phaseText != null)
            {
                phaseText.text = phase == ShanhaijingPhase.OpeningApproach
                    ? "双索下滑 " +
                        ((session == null ? 0d : session.Snapshot.OpeningProgress) * 100d)
                        .ToString("0") + "%"
                    : phase == ShanhaijingPhase.BridgeCombat
                        ? combatPresenter != null && combatPresenter.HasActiveRollingBuff
                            ? "强化宝石 · 攻击+" +
                                (session == null ? 0 : session.Snapshot.RightLane.GateValue)
                            : "配方事件 " +
                                (session == null || session.Snapshot.ActiveEvent == null
                                    ? "等待"
                                    : session.Snapshot.ActiveEvent.ContentId)
                        : phase == ShanhaijingPhase.FinaleBoss
                            ? "终局异兽"
                            : phase.ToString();
            }

            if (attackText != null)
            {
                attackText.text = "攻击 " +
                    (session == null ? runContext.Attack : session.Snapshot.Attack);
            }

            if (rateText != null)
            {
                rateText.text = "射速 " +
                    (session == null ? runContext.FireRate : session.Snapshot.FireRate)
                    .ToString("0.0") +
                    " · 人数 " +
                    (session == null ? runContext.PeopleCount : session.Snapshot.PeopleCount);
            }
        }

        private static double GetBranchCenter(CombatBranch branch)
        {
            return branch == CombatBranch.Left
                ? BranchSlotLayout.LeftBranchCenter
                : BranchSlotLayout.RightBranchCenter;
        }

        private static int GetEnemySlotCoverage(RunSessionSnapshot snapshot)
        {
            var maximum = 0;
            for (var index = 0; index < snapshot.EnemyRows.Count; index++)
            {
                maximum = Math.Max(
                    maximum,
                    snapshot.EnemyRows[index].Enemies.Count);
            }

            return maximum;
        }

        private static Image CreateUiBlock(
            string name,
            Transform parent,
            Vector2 position,
            Vector2 dimensions,
            Color color)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var image = root.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private GameObject CreatePanel(string name, Transform parent, Color color)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            root.AddComponent<Image>().color = color;
            return root;
        }

        private Text CreateText(
            string name,
            Transform parent,
            string value,
            int size,
            Vector2 position,
            Vector2 dimensions)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = root.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = value;
            return text;
        }

        private Button CreateButton(
            string name,
            Transform parent,
            string label,
            Vector2 position,
            UnityEngine.Events.UnityAction action,
            Vector2? dimensions = null)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions ?? new Vector2(300f, 130f);
            var image = root.AddComponent<Image>();
            image.color = new Color(0.18f, 0.55f, 0.52f, 0.95f);
            var button = root.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            CreateText("Label", root.transform, label, 48, Vector2.zero, rect.sizeDelta);
            return button;
        }
    }
}
