using System;
using System.Collections;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Progress;
using GuardBridge.Core.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GuardBridge.Runtime.Tests
{
    public sealed class CompleteRunPlayModeTests
    {
        private const string RuntimeProgressPrefix =
            "guardbridge.runtime.progress";
        private static readonly string[] RuntimeProgressSuffixes =
        {
            ".primary",
            ".primary.checksum",
            ".primary.version",
            ".temporary",
            ".temporary.checksum",
            ".temporary.version"
        };

        private ShanhaijingGamePresenter presenter;
        private bool[] savedProgressKeyPresence;
        private string[] savedProgressStringValues;
        private int[] savedProgressIntValues;

        [UnitySetUp]
        public IEnumerator LoadGameScene()
        {
            Time.timeScale = 1f;
            CaptureRuntimeProgress();
            DeleteRuntimeProgress();
            yield return SceneManager.LoadSceneAsync(
                "SampleScene",
                LoadSceneMode.Single);
            yield return null;
            presenter = UnityEngine.Object.FindObjectOfType<ShanhaijingGamePresenter>();
            Assert.That(presenter, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator CleanRuntimeProgress()
        {
            Time.timeScale = 1f;
            DeleteRuntimeProgress();
            RestoreRuntimeProgress();
            yield return null;
        }

        [UnityTest]
        public IEnumerator RealButtons_CompleteFullRun_PersistsOneChallengeAndOneClear()
        {
            ClickButton("ChallengeButton");
            ClickButton("RightButton");
            Assert.That(presenter.GetDebugSnapshot().ChallengeCount,
                Is.EqualTo(1));

            var beforePause = presenter.GetRunSnapshot().ElapsedTime;
            ClickButton("PauseButton");
            Assert.That(presenter.Phase, Is.EqualTo(ShanhaijingPhase.Paused));
            yield return null;
            yield return null;
            Assert.That(presenter.GetRunSnapshot().ElapsedTime,
                Is.EqualTo(beforePause).Within(0.000000001d));
            ClickButton("PauseButton");

            presenter.DebugAdvancePhase(10.1f);
            presenter.DebugAdvancePhase(0.8f);
            var openingComplete = presenter.GetRunSnapshot();
            Assert.That(openingComplete.OpeningBuffIds.Count, Is.EqualTo(3));
            Assert.That(openingComplete.PeopleCount, Is.EqualTo(2));
            Assert.That(openingComplete.FireRate,
                Is.EqualTo(9.6d).Within(0.000001d));
            Assert.That(openingComplete.Phase, Is.EqualTo(GameFlowPhase.Combat));

            var guard = 0;
            var sawFourByEightBatch = false;
            while (!presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 1200)
            {
                var snapshot = presenter.GetRunSnapshot();
                if (snapshot.EnemyRows.Count >= RightLaneDirector.RowsPerBatch &&
                    CountDeadNormalEnemies(snapshot) >=
                        RightLaneDirector.RowsPerBatch *
                        RightLaneDirector.EnemiesPerRow)
                {
                    sawFourByEightBatch = true;
                    break;
                }

                presenter.DebugStepCombat(0.05f, 1);
            }

            Assert.That(sawFourByEightBatch, Is.True,
                "The first real-button right-lane batch did not naturally clear.");
            var warmPools = presenter.GetDebugSnapshot();

            guard = 0;
            while (!HasAttackableObstacle(presenter.GetRunSnapshot()) &&
                   !presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 1200)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }

            Assert.That(HasAttackableObstacle(presenter.GetRunSnapshot()), Is.True);
            var obstacleId = FindAttackableObstacleId(presenter.GetRunSnapshot());
            ClickButton("LeftButton");
            guard = 0;
            while (presenter.GetDebugSnapshot().RewardAppliedCount == 0 &&
                   !presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 1200)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }

            Assert.That(presenter.GetDebugSnapshot().RewardAppliedCount,
                Is.GreaterThanOrEqualTo(1));
            Assert.That(IsObstacleDestroyed(
                    presenter.GetRunSnapshot(),
                    obstacleId),
                Is.True);
            Assert.That(presenter.GetRunSnapshot().Result, Is.Null);

            ClickButton("RightButton");
            var attackBeforeGate = presenter.GetRunSnapshot().Attack;
            var sawGate = false;
            var maximumGateValue = 0;
            guard = 0;
            while (!presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 2400)
            {
                var snapshot = presenter.GetRunSnapshot();
                sawGate |= snapshot.GateActive;
                maximumGateValue = Math.Max(
                    maximumGateValue,
                    snapshot.RightLane.GateValue);
                if (sawGate && !snapshot.GateActive &&
                    snapshot.Attack > attackBeforeGate)
                {
                    break;
                }

                presenter.DebugStepCombat(0.05f, 1);
            }

            Assert.That(sawGate, Is.True);
            Assert.That(maximumGateValue, Is.GreaterThan(0));
            Assert.That(presenter.GetRunSnapshot().Attack,
                Is.GreaterThan(attackBeforeGate));

            var sawBoss = false;
            guard = 0;
            while (!presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 3000)
            {
                sawBoss |= presenter.GetRunSnapshot().BossActive;
                presenter.DebugStepCombat(0.05f, 1);
            }

            var won = presenter.GetRunSnapshot();
            sawBoss |= won.Boss != null;
            Assert.That(sawBoss, Is.True);
            Assert.That(won.Phase, Is.EqualTo(GameFlowPhase.ResultWin));
            Assert.That(won.Result, Is.EqualTo(RunOutcome.Win));

            var finalPools = presenter.GetDebugSnapshot();
            AssertPoolCreatedCountsEqual(warmPools, finalPools);
            Assert.That(finalPools.TracerReusedCount,
                Is.GreaterThan(warmPools.TracerReusedCount));

            var reloadedRepository =
                new PlayerPrefsProgressRepository(RuntimeProgressPrefix);
            var reloaded = reloadedRepository.Load();
            Assert.That(reloaded.ChallengeCount, Is.EqualTo(1));
            Assert.That(reloaded.ClearCount, Is.EqualTo(1));
            Assert.That(reloaded.RecentResults,
                Is.EqualTo(new[] { RunOutcome.Win }));
            Assert.That(reloadedRepository.ActiveSessionResolved, Is.True);
        }

        [UnityTest]
        public IEnumerator RealButtons_StayLeft_FirstContactFailsAndPersistsNoClear()
        {
            ClickButton("ChallengeButton");
            ClickButton("LeftButton");
            presenter.DebugAdvancePhase(10.1f);
            presenter.DebugAdvancePhase(0.8f);
            Assert.That(presenter.GetRunSnapshot().Phase,
                Is.EqualTo(GameFlowPhase.Combat));

            var guard = 0;
            var previousMinimumProgress = double.PositiveInfinity;
            while (!presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 2000)
            {
                previousMinimumProgress =
                    FindMinimumAliveNormalProgress(presenter.GetRunSnapshot());
                presenter.DebugStepCombat(
                    (float)RunSession.FixedStepSeconds,
                    1);
            }

            var failed = presenter.GetRunSnapshot();
            Assert.That(failed.Phase, Is.EqualTo(GameFlowPhase.ResultFail));
            Assert.That(failed.Result, Is.EqualTo(RunOutcome.Fail));
            Assert.That(previousMinimumProgress, Is.GreaterThan(0d));
            Assert.That(FindMinimumAliveNormalProgress(failed),
                Is.LessThanOrEqualTo(0d));

            var reloadedRepository =
                new PlayerPrefsProgressRepository(RuntimeProgressPrefix);
            var reloaded = reloadedRepository.Load();
            Assert.That(reloaded.ChallengeCount, Is.EqualTo(1));
            Assert.That(reloaded.ClearCount, Is.Zero);
            Assert.That(reloaded.RecentResults,
                Is.EqualTo(new[] { RunOutcome.Fail }));
            Assert.That(reloadedRepository.ActiveSessionResolved, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LeftReward_RetargetsDuringFlight_AppliesOnArrival_AndProtectsRepositioningFront()
        {
            presenter.DebugEnterCombat();
            ClickButton("RightButton");
            var guard = 0;
            while (!HasAttackableObstacle(presenter.GetRunSnapshot()) &&
                   !presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 1200)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }

            Assert.That(HasAttackableObstacle(presenter.GetRunSnapshot()), Is.True);
            ClickButton("LeftButton");
            var initialFireRate = presenter.GetDebugSnapshot().EffectiveFireRate;
            var initial = FindFront(presenter.GetLeftLaneSnapshot());

            guard = 0;
            while (presenter.GetLeftLaneSnapshot().Rewards.Count == 0 &&
                   !presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 800)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }

            var spawned = presenter.GetLeftLaneSnapshot();
            Assert.That(spawned.Rewards.Count, Is.EqualTo(1));
            Assert.That(presenter.GetDebugSnapshot().RewardAppliedCount,
                Is.EqualTo(0));
            Assert.That(presenter.GetDebugSnapshot().EffectiveFireRate,
                Is.EqualTo(initialFireRate).Within(0.000001d));
            Assert.That(spawned.Rewards[0].SourceObstacleId,
                Is.EqualTo(initial.Id));
            Assert.That(spawned.Rewards[0].DestinationX,
                Is.EqualTo(spawned.PlayerX).Within(0.000001d));
            Assert.That(FindFront(spawned).Status,
                Is.EqualTo(ObstacleStatus.Repositioning));
            var rewardVisual = GameObject.Find("LeftReward_1");
            var nextObstacle = FindFront(spawned);
            var repositioningRock = GameObject.Find(nextObstacle.Id);
            Assert.That(rewardVisual, Is.Not.Null);
            Assert.That(repositioningRock, Is.Not.Null);
            Assert.That(
                repositioningRock.transform.Find("Health")
                    .GetComponent<TextMesh>().text,
                Is.EqualTo(nextObstacle.MaximumHealth + "/" +
                    nextObstacle.MaximumHealth));
            Assert.That(
                repositioningRock.transform.Find("RewardIcon")
                    .GetComponent<TextMesh>().text,
                Does.Contain(FindFront(spawned).RewardId));
            var rewardVisualX = rewardVisual.transform.position.x;
            var repositioningY = repositioningRock.transform.position.y;

            var secondHealth = FindFront(spawned).CurrentHealth;
            presenter.DebugStepCombat(0.05f, 1);
            Assert.That(
                FindFront(presenter.GetLeftLaneSnapshot()).CurrentHealth,
                Is.EqualTo(secondHealth));

            ClickButton("RightButton");
            presenter.DebugStepCombat(0.05f, 2);
            var redirected = presenter.GetLeftLaneSnapshot();
            Assert.That(redirected.Rewards[0].DestinationX,
                Is.EqualTo(redirected.PlayerX).Within(0.000001d));
            Assert.That(redirected.Rewards[0].DestinationX,
                Is.GreaterThan(spawned.Rewards[0].DestinationX));
            Assert.That(rewardVisual.transform.position.x,
                Is.GreaterThan(rewardVisualX));
            Assert.That(repositioningRock.transform.position.y,
                Is.LessThan(repositioningY));
            Assert.That(presenter.GetDebugSnapshot().EffectiveFireRate,
                Is.EqualTo(initialFireRate).Within(0.000001d));

            guard = 0;
            while (presenter.GetDebugSnapshot().RewardAppliedCount == 0 &&
                   guard++ < 180)
            {
                presenter.DebugStepCombat(0.0167f, 1);
            }
            var arrived = presenter.GetLeftLaneSnapshot();
            if (presenter.GetDebugSnapshot().RewardAppliedCount != 1)
            {
                Assert.Fail(
                    "Reward did not arrive: phase=" +
                    presenter.GetDebugSnapshot().Phase +
                    " result=" + presenter.GetDebugSnapshot().Result +
                    " rewardProgress=" +
                    (arrived.Rewards.Count == 0
                        ? -1d
                        : arrived.Rewards[0].Progress));
            }
            Assert.That(presenter.GetDebugSnapshot().RewardInFlight, Is.False);
            Assert.That(arrived.Rewards.Count, Is.EqualTo(1));
            Assert.That(arrived.Rewards[0].Progress, Is.EqualTo(1d));
            Assert.That(arrived.Rewards[0].DestinationX,
                Is.EqualTo(arrived.PlayerX).Within(0.000001d));
            if (initial.RewardEffectId == "reward_fire_rate")
            {
                Assert.That(presenter.GetDebugSnapshot().EffectiveFireRate,
                    Is.GreaterThan(initialFireRate));
            }
            else
            {
                Assert.That(presenter.GetDebugSnapshot().EffectiveFireRate,
                    Is.EqualTo(initialFireRate).Within(0.000001d));
            }
            Assert.That(FindFront(arrived).Status,
                Is.EqualTo(ObstacleStatus.Attackable));
            Assert.That(rewardVisual, Is.Not.Null);

            presenter.DebugStepCombat(0.01f, 1);
            Assert.That(presenter.GetLeftLaneSnapshot().Rewards, Is.Empty);
            Assert.That(GameObject.Find("LeftReward_1"), Is.Null);
            yield return null;
        }

        private static LeftLaneObstacleSnapshot FindFront(
            LeftLaneSnapshot snapshot)
        {
            for (var index = 0; index < snapshot.Obstacles.Count; index++)
            {
                var obstacle = snapshot.Obstacles[index];
                if (obstacle.Status != ObstacleStatus.Destroyed)
                {
                    return obstacle;
                }
            }

            Assert.Fail("Expected a remaining left-lane obstacle.");
            return default;
        }

        private static bool HasAttackableObstacle(RunSessionSnapshot snapshot)
        {
            for (var index = 0; index < snapshot.LeftLane.Obstacles.Count; index++)
            {
                if (snapshot.LeftLane.Obstacles[index].Status ==
                    ObstacleStatus.Attackable)
                {
                    return true;
                }
            }

            return false;
        }

        private static string FindAttackableObstacleId(
            RunSessionSnapshot snapshot)
        {
            for (var index = 0; index < snapshot.LeftLane.Obstacles.Count; index++)
            {
                var obstacle = snapshot.LeftLane.Obstacles[index];
                if (obstacle.Status == ObstacleStatus.Attackable)
                {
                    return obstacle.Id;
                }
            }

            Assert.Fail("Expected an attackable obstacle.");
            return string.Empty;
        }

        private static bool IsObstacleDestroyed(
            RunSessionSnapshot snapshot,
            string obstacleId)
        {
            for (var index = 0; index < snapshot.LeftLane.Obstacles.Count; index++)
            {
                var obstacle = snapshot.LeftLane.Obstacles[index];
                if (obstacle.Id == obstacleId)
                {
                    return obstacle.Status == ObstacleStatus.Destroyed;
                }
            }

            return false;
        }

        private static int CountDeadNormalEnemies(RunSessionSnapshot snapshot)
        {
            var count = 0;
            for (var index = 0; index < snapshot.Enemies.Count; index++)
            {
                var enemy = snapshot.Enemies[index];
                if (enemy.Kind == EnemyKind.Normal && !enemy.IsAlive)
                {
                    count++;
                }
            }

            return count;
        }

        private static double FindMinimumAliveNormalProgress(
            RunSessionSnapshot snapshot)
        {
            var minimum = double.PositiveInfinity;
            for (var index = 0; index < snapshot.Enemies.Count; index++)
            {
                var enemy = snapshot.Enemies[index];
                if (enemy.Kind == EnemyKind.Normal && enemy.IsAlive)
                {
                    minimum = Math.Min(minimum, enemy.Progress);
                }
            }

            return minimum;
        }

        private static void AssertPoolCreatedCountsEqual(
            PresenterDebugSnapshot expected,
            PresenterDebugSnapshot actual)
        {
            Assert.That(actual.TracerCreatedCount,
                Is.EqualTo(expected.TracerCreatedCount));
            Assert.That(actual.ImpactCreatedCount,
                Is.EqualTo(expected.ImpactCreatedCount));
            Assert.That(actual.EnemyCreatedCount,
                Is.EqualTo(expected.EnemyCreatedCount));
            Assert.That(actual.RewardCreatedCount,
                Is.EqualTo(expected.RewardCreatedCount));
            Assert.That(actual.GateCreatedCount,
                Is.EqualTo(expected.GateCreatedCount));
            Assert.That(actual.BossCreatedCount,
                Is.EqualTo(expected.BossCreatedCount));
        }

        private static void DeleteRuntimeProgress()
        {
            for (var index = 0;
                 index < RuntimeProgressSuffixes.Length;
                 index++)
            {
                PlayerPrefs.DeleteKey(
                    RuntimeProgressPrefix + RuntimeProgressSuffixes[index]);
            }

            PlayerPrefs.Save();
        }

        private void CaptureRuntimeProgress()
        {
            savedProgressKeyPresence =
                new bool[RuntimeProgressSuffixes.Length];
            savedProgressStringValues =
                new string[RuntimeProgressSuffixes.Length];
            savedProgressIntValues =
                new int[RuntimeProgressSuffixes.Length];
            for (var index = 0;
                 index < RuntimeProgressSuffixes.Length;
                 index++)
            {
                var key = RuntimeProgressPrefix + RuntimeProgressSuffixes[index];
                savedProgressKeyPresence[index] = PlayerPrefs.HasKey(key);
                if (!savedProgressKeyPresence[index])
                {
                    continue;
                }

                if (RuntimeProgressSuffixes[index].EndsWith(
                    ".version",
                    StringComparison.Ordinal))
                {
                    savedProgressIntValues[index] = PlayerPrefs.GetInt(key);
                }
                else
                {
                    savedProgressStringValues[index] =
                        PlayerPrefs.GetString(key);
                }
            }
        }

        private void RestoreRuntimeProgress()
        {
            if (savedProgressKeyPresence == null)
            {
                return;
            }

            for (var index = 0;
                 index < RuntimeProgressSuffixes.Length;
                 index++)
            {
                if (!savedProgressKeyPresence[index])
                {
                    continue;
                }

                var key = RuntimeProgressPrefix + RuntimeProgressSuffixes[index];
                if (RuntimeProgressSuffixes[index].EndsWith(
                    ".version",
                    StringComparison.Ordinal))
                {
                    PlayerPrefs.SetInt(key, savedProgressIntValues[index]);
                }
                else
                {
                    PlayerPrefs.SetString(
                        key,
                        savedProgressStringValues[index]);
                }
            }

            PlayerPrefs.Save();
        }

        private static void ClickButton(string name)
        {
            var canvas = GameObject.Find("ShanhaijingCanvas");
            Assert.That(canvas, Is.Not.Null,
                "Missing runtime ShanhaijingCanvas.");
            GameObject target = null;
            var buttons = canvas.GetComponentsInChildren<Button>(true);
            for (var index = 0; index < buttons.Length; index++)
            {
                if (buttons[index].name == name)
                {
                    target = buttons[index].gameObject;
                    break;
                }
            }

            Assert.That(target, Is.Not.Null,
                "Missing runtime button " + name);
            Assert.That(target.activeInHierarchy, Is.True,
                "Runtime button is not interactive: " + name);
            var button = target.GetComponent<Button>();
            Assert.That(button, Is.Not.Null);
            Assert.That(EventSystem.current, Is.Not.Null);
            var data = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left
            };
            EventSystem.current.SetSelectedGameObject(target);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
        }
    }
}
