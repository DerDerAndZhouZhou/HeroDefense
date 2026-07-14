using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GuardBridge.Runtime.Tests
{
    public sealed class ShanhaijingPresenterPlayModeTests
    {
        private ShanhaijingGamePresenter presenter;

        [UnitySetUp]
        public IEnumerator LoadGameScene()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            yield return null;
            presenter = Object.FindObjectOfType<ShanhaijingGamePresenter>();
            Assert.That(presenter, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator ScenePresenter_TakesOverOldPrototype_AndStartsChallenge()
        {
            Button challengeButton = null;
            var buttons = Object.FindObjectsOfType<Button>();
            for (var index = 0; index < buttons.Length; index++)
            {
                if (buttons[index].name == "ChallengeButton")
                {
                    challengeButton = buttons[index];
                    break;
                }
            }

            Assert.That(challengeButton, Is.Not.Null);
            ClickButton(challengeButton.gameObject);
            var snapshot = presenter.GetDebugSnapshot();
            Assert.That(snapshot.OldPrototypeDisabled, Is.True);
            Assert.That(snapshot.Phase, Is.EqualTo(ShanhaijingPhase.OpeningApproach));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Opening_RevealsValleyOnlyNearDestination()
        {
            presenter.DebugAdvanceOpening(0.60d);
            yield return null;
            Assert.That(presenter.GetDebugSnapshot().ValleyFullyRevealed, Is.False);

            presenter.DebugAdvanceOpening(0.95d);
            yield return null;
            Assert.That(presenter.GetDebugSnapshot().ValleyFullyRevealed, Is.True);
        }

        [UnityTest]
        public IEnumerator Combat_HasRecipeObstaclesNoDecorativeRewardsAndFourByEightBatch()
        {
            presenter.DebugEnterCombat();
            var snapshot = presenter.GetDebugSnapshot();

            Assert.That(snapshot.VisibleRollingGemCount, Is.EqualTo(0));
            Assert.That(snapshot.VisibleObstacleCount,
                Is.EqualTo(presenter.GetLeftLaneSnapshot().Obstacles.Count));
            Assert.That(snapshot.AliveEnemyCount, Is.EqualTo(32));
            Assert.That(snapshot.SpawnedWaveCount, Is.EqualTo(4));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Combat_CanShowTwoRowsAndInterleavedBuffState()
        {
            presenter.DebugShowTwoWaves();
            Assert.That(presenter.GetDebugSnapshot().AliveEnemyCount, Is.EqualTo(32));

            presenter.DebugShowInterleavedBuff();
            var snapshot = presenter.GetDebugSnapshot();
            Assert.That(snapshot.AliveEnemyCount, Is.EqualTo(0));
            Assert.That(snapshot.ActiveCombatBuff, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Combat_OpeningBuffChangesAttack()
        {
            presenter.StartChallenge();
            presenter.DebugAdvanceOpening(1d);
            presenter.DebugEnterCombat();

            var initial = presenter.GetDebugSnapshot();
            Assert.That(initial.CurrentAttack, Is.GreaterThan(18));

            yield return null;
        }

        [UnityTest]
        public IEnumerator Combat_BatchBuildsFourRowsAndBuffAbsorbsShots()
        {
            presenter.DebugEnterCombat();
            presenter.DebugStepCombat(0.1f, 45);
            Assert.That(presenter.GetDebugSnapshot().SpawnedWaveCount, Is.EqualTo(4));

            presenter.DebugShowInterleavedBuff();
            presenter.DebugStepCombat(0.1f, 14);
            var buff = presenter.GetDebugSnapshot();
            Assert.That(buff.ActiveCombatBuff, Is.True);
            Assert.That(buff.CombatBuffValue, Is.GreaterThan(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PeopleBuff_CreatesTwoWalkersAndDoublesFireRate()
        {
            presenter.StartChallenge();
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.30d);
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.55d);
            Assert.That(GameObject.Find("SecondFlyingPlayer"), Is.Not.Null);
            presenter.DebugEnterCombat();

            var snapshot = presenter.GetDebugSnapshot();
            Assert.That(snapshot.PeopleCount, Is.EqualTo(2));
            Assert.That(snapshot.EffectiveFireRate, Is.GreaterThanOrEqualTo(9.6d));
            Assert.That(GameObject.Find("SecondPlayerWalker"), Is.Not.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerOnLeft_DamagesOnlyLeftFrontObstacle()
        {
            presenter.DebugEnterCombat();
            var obstacleId = FindFirstRemainingObstacleId();
            var beforeLeft = FindObstacleHealth(obstacleId);
            var beforeRight = SumAliveEnemyHealth();

            ClickButton("LeftButton");
            var guard = 0;
            while (FindObstacleHealth(obstacleId) == beforeLeft &&
                   !presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 800)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }

            Assert.That(FindObstacleHealth(obstacleId), Is.LessThan(beforeLeft));
            Assert.That(SumAliveEnemyHealth(), Is.EqualTo(beforeRight));
            yield return null;
        }

        [UnityTest]
        public IEnumerator OpeningBuffState_PersistsThroughPauseLandingAndCombat()
        {
            presenter.StartChallenge();
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.30d);
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.55d);

            presenter.TogglePause();
            var paused = presenter.GetDebugSnapshot();
            Assert.That(paused.PeopleCount, Is.EqualTo(2));
            Assert.That(paused.CurrentAttack, Is.GreaterThan(18));
            Assert.That(paused.EffectiveFireRate, Is.EqualTo(9.6d).Within(0.001d));

            presenter.TogglePause();
            presenter.SelectRight();
            presenter.DebugAdvanceOpening(1d);
            var landing = presenter.GetDebugSnapshot();
            Assert.That(landing.Phase, Is.EqualTo(ShanhaijingPhase.Landing));
            Assert.That(landing.PeopleCount, Is.EqualTo(2));
            Assert.That(landing.CurrentAttack,
                Is.GreaterThanOrEqualTo(paused.CurrentAttack));
            Assert.That(landing.EffectiveFireRate, Is.EqualTo(9.6d).Within(0.001d));

            presenter.DebugAdvancePhase(0.7f);
            var combat = presenter.GetDebugSnapshot();
            Assert.That(combat.Phase, Is.EqualTo(ShanhaijingPhase.BridgeCombat));
            Assert.That(combat.PeopleCount, Is.EqualTo(2));
            Assert.That(combat.CurrentAttack, Is.EqualTo(landing.CurrentAttack));
            yield return null;
        }

        [UnityTest]
        public IEnumerator GeneratedOpeningChoices_ApplyOnceAndPeopleStopsAtTwo()
        {
            presenter.StartChallenge();
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.30d);
            var beforePeople = presenter.GetDebugSnapshot();

            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.55d);
            presenter.SelectRight();
            presenter.DebugAdvanceOpening(0.80d);
            var repeated = presenter.GetDebugSnapshot();
            presenter.DebugAdvanceOpening(0.80d);
            var stable = presenter.GetDebugSnapshot();

            Assert.That(beforePeople.CurrentAttack, Is.GreaterThan(18));
            Assert.That(repeated.CurrentAttack,
                Is.GreaterThanOrEqualTo(beforePeople.CurrentAttack));
            Assert.That(stable.CurrentAttack, Is.EqualTo(repeated.CurrentAttack));
            Assert.That(repeated.PeopleCount, Is.EqualTo(2));
            Assert.That(stable.PeopleCount, Is.EqualTo(2));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerOnRight_DamagesWholeFourByEightBatchAcrossEightSlots()
        {
            presenter.DebugEnterCombat();
            var obstacleId = FindFirstRemainingObstacleId();
            var beforeLeft = FindObstacleHealth(obstacleId);
            var beforeRight = SumAliveEnemyHealth();

            ClickButton("RightButton");
            var guard = 0;
            while (SumAliveEnemyHealth() == beforeRight &&
                   !presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 40)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }

            Assert.That(SumAliveEnemyHealth(), Is.LessThan(beforeRight));
            Assert.That(CountDamagedEnemies(), Is.EqualTo(32));
            Assert.That(FindObstacleHealth(obstacleId), Is.EqualTo(beforeLeft));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SideSwitch_ChangesNewVolleyBranch_ButExistingTracerKeepsDirection()
        {
            presenter.DebugEnterCombat();
            ClickButton("LeftButton");
            var guard = 0;
            while ((presenter.GetDebugSnapshot().ActiveLeftTracerCount == 0 ||
                    presenter.GetDebugSnapshot().ActiveRightTracerCount != 0) &&
                   guard++ < 20)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }
            var leftVolley = presenter.GetDebugSnapshot();
            Assert.That(leftVolley.ActiveProjectileCount, Is.GreaterThan(0));
            Assert.That(leftVolley.ProjectileMaximumX, Is.LessThan(0d));
            Assert.That(leftVolley.LatestVolleySlotCoverage, Is.EqualTo(8));

            ClickButton("RightButton");
            guard = 0;
            while ((presenter.GetDebugSnapshot().LatestVolleyId <=
                    leftVolley.LatestVolleyId ||
                    presenter.GetDebugSnapshot().LatestVolleyBranch !=
                    GuardBridge.Core.Combat.CombatBranch.Right) &&
                   guard++ < 20)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }
            var mixed = presenter.GetDebugSnapshot();
            Assert.That(mixed.ActiveLeftTracerCount, Is.GreaterThan(0));
            Assert.That(mixed.ActiveRightTracerCount, Is.GreaterThan(0));
            Assert.That(mixed.ProjectileMinimumX, Is.LessThan(0d));
            Assert.That(mixed.ProjectileMaximumX, Is.GreaterThan(0d));
            yield return null;
        }

        [UnityTest]
        public IEnumerator RealSideButtons_MoveBothWalkersTogether()
        {
            presenter.StartChallenge();
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.30d);
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.55d);
            presenter.DebugEnterCombat();

            ClickButton("LeftButton");
            presenter.DebugStepCombat(0.1f, 6);
            var firstWalker = GameObject.Find("PlayerWalker").transform;
            var secondWalker = GameObject.Find("SecondPlayerWalker").transform;
            Assert.That(presenter.GetDebugSnapshot().PlayerX,
                Is.EqualTo(-0.46d).Within(0.02d));
            Assert.That(firstWalker.position.x / 4.5f,
                Is.EqualTo(-0.46f - 0.42f / 4.5f).Within(0.02f));
            Assert.That(secondWalker.position.x / 4.5f,
                Is.EqualTo(-0.46f + 0.42f / 4.5f).Within(0.02f));

            ClickButton("RightButton");
            presenter.DebugStepCombat(0.1f, 16);
            Assert.That(presenter.GetDebugSnapshot().PlayerX,
                Is.EqualTo(0.46d).Within(0.02d));
            Assert.That(firstWalker.position.x / 4.5f,
                Is.EqualTo(0.46f - 0.42f / 4.5f).Within(0.02f));
            Assert.That(secondWalker.position.x / 4.5f,
                Is.EqualTo(0.46f + 0.42f / 4.5f).Within(0.02f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator LongRunningBarrage_DoesNotTrackDuplicateProjectileReferences()
        {
            presenter.StartChallenge();
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.30d);
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.55d);
            presenter.DebugEnterCombat();
            presenter.DebugStepCombat(0.05f, 100);

            var snapshot = presenter.GetDebugSnapshot();
            Assert.That(snapshot.TrackedProjectileReferenceCount,
                Is.EqualTo(snapshot.UniqueTrackedProjectileReferenceCount));
            Assert.That(snapshot.TrackedProjectileReferenceCount,
                Is.EqualTo(snapshot.ActiveProjectileCount));
            Assert.That(snapshot.TracerReusedCount, Is.GreaterThan(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WarmedVisualPools_DoNotGrowDuringSustainedCombat()
        {
            presenter.DebugEnterCombat();
            ClickButton("RightButton");
            presenter.DebugStepCombat(0.05f, 20);
            var warm = presenter.GetDebugSnapshot();

            presenter.DebugStepCombat(0.05f, 100);
            var sustained = presenter.GetDebugSnapshot();

            Assert.That(sustained.TracerCreatedCount,
                Is.EqualTo(warm.TracerCreatedCount));
            Assert.That(sustained.ImpactCreatedCount,
                Is.EqualTo(warm.ImpactCreatedCount));
            Assert.That(sustained.EnemyCreatedCount,
                Is.EqualTo(warm.EnemyCreatedCount));
            Assert.That(sustained.RewardCreatedCount,
                Is.EqualTo(warm.RewardCreatedCount));
            Assert.That(sustained.GateCreatedCount,
                Is.EqualTo(warm.GateCreatedCount));
            Assert.That(sustained.BossCreatedCount,
                Is.EqualTo(warm.BossCreatedCount));
            Assert.That(sustained.TracerReusedCount,
                Is.GreaterThan(warm.TracerReusedCount));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseButton_FreezesSessionAndVisuals_UntilResume()
        {
            presenter.DebugEnterCombat();
            ClickButton("LeftButton");
            var guard = 0;
            while (presenter.GetDebugSnapshot().ActiveLeftTracerCount == 0 &&
                   guard++ < 20)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }

            ClickButton("PauseButton");
            var paused = presenter.GetDebugSnapshot();
            yield return null;
            yield return null;
            var stillPaused = presenter.GetDebugSnapshot();
            Assert.That(stillPaused.Phase, Is.EqualTo(ShanhaijingPhase.Paused));
            Assert.That(stillPaused.SessionElapsedTime,
                Is.EqualTo(paused.SessionElapsedTime).Within(0.0000001d));
            Assert.That(stillPaused.ProjectileMinimumX,
                Is.EqualTo(paused.ProjectileMinimumX).Within(0.0000001d));
            Assert.That(stillPaused.ActiveProjectileCount,
                Is.EqualTo(paused.ActiveProjectileCount));

            ClickButton("PauseButton");
            presenter.DebugStepCombat(0.05f, 1);
            Assert.That(presenter.GetDebugSnapshot().SessionElapsedTime,
                Is.GreaterThan(paused.SessionElapsedTime));
            yield return null;
        }

        [UnityTest]
        public IEnumerator GateCrossedOnLeft_MissesWithoutAttack_AndRetiresVisualHud()
        {
            presenter.DebugEnterCombat();
            presenter.DebugShowInterleavedBuff();
            Assert.That(presenter.GetDebugSnapshot().GateActive, Is.True);
            Assert.That(GameObject.Find("RollingCombatBuff"), Is.Not.Null);
            var gateContentId = presenter.GetRunSnapshot().ActiveEvent.ContentId;

            var guard = 0;
            while (presenter.GetDebugSnapshot().GateActive &&
                   RemainingActiveEventSeconds() > 0.05d &&
                   guard++ < 3000)
            {
                presenter.DebugStepCombat(0.0167f, 1);
            }

            var attackBeforeMiss = presenter.GetDebugSnapshot().CurrentAttack;
            ClickButton("LeftButton");
            presenter.DebugAdvancePhase(0.1f);

            var missed = presenter.GetDebugSnapshot();
            Assert.That(missed.CurrentBranch,
                Is.EqualTo(GuardBridge.Core.Combat.CombatBranch.Left));
            Assert.That(missed.CurrentAttack, Is.EqualTo(attackBeforeMiss));
            Assert.That(missed.GateActive, Is.False);
            Assert.That(missed.ActiveCombatBuff, Is.False);
            Assert.That(GameObject.Find("RollingCombatBuff"), Is.Null);
            Assert.That(GameObject.Find("Phase").GetComponent<Text>().text,
                Does.Not.Contain("强化宝石"));
            Assert.That(presenter.GetRunSnapshot().ActiveEvent, Is.Not.Null);
            Assert.That(presenter.GetRunSnapshot().ActiveEvent.ContentId,
                Is.Not.EqualTo(gateContentId));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ResultWin_RetiresActualBossVisualWithZeroHealth()
        {
            presenter.StartChallenge();
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.30d);
            presenter.SelectRight();
            presenter.DebugAdvanceOpening(0.55d);
            presenter.SelectLeft();
            presenter.DebugAdvanceOpening(0.80d);
            presenter.DebugAdvanceOpening(1d);
            presenter.DebugEnterCombat();
            ClickButton("RightButton");

            var guard = 0;
            while (!presenter.GetRunSnapshot().Result.HasValue &&
                   guard++ < 5000)
            {
                presenter.DebugStepCombat(0.05f, 1);
            }

            Assert.That(presenter.GetDebugSnapshot().Phase,
                Is.EqualTo(ShanhaijingPhase.ResultWin));
            GameObject pooledBoss = null;
            var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
            for (var index = 0; index < allObjects.Length; index++)
            {
                if (allObjects[index].name == "FinaleBoss" &&
                    allObjects[index].scene.IsValid())
                {
                    pooledBoss = allObjects[index];
                    break;
                }
            }

            Assert.That(pooledBoss, Is.Not.Null);
            Assert.That(pooledBoss.activeInHierarchy, Is.False);
            var health = pooledBoss.transform.Find("BossHp").GetComponent<TextMesh>();
            Assert.That(health.text, Does.StartWith("0/"));
            yield return null;
        }

        private double RemainingActiveEventSeconds()
        {
            var snapshot = presenter.GetRunSnapshot();
            Assert.That(snapshot.ActiveEvent, Is.Not.Null);
            return snapshot.ActiveEvent.DurationSeconds -
                (snapshot.ScheduledTime -
                 snapshot.ActiveEvent.ScheduledStartSeconds);
        }

        private static void ClickButton(string name)
        {
            var target = GameObject.Find(name);
            Assert.That(target, Is.Not.Null, "Missing button " + name);
            ClickButton(target);
        }

        private static void ClickButton(GameObject target)
        {
            Assert.That(target, Is.Not.Null);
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

        private string FindFirstRemainingObstacleId()
        {
            var snapshot = presenter.GetLeftLaneSnapshot();
            for (var index = 0; index < snapshot.Obstacles.Count; index++)
            {
                if (snapshot.Obstacles[index].Status !=
                    GuardBridge.Core.Combat.ObstacleStatus.Destroyed)
                {
                    return snapshot.Obstacles[index].Id;
                }
            }

            Assert.Fail("Expected a remaining left obstacle.");
            return string.Empty;
        }

        private int FindObstacleHealth(string id)
        {
            var snapshot = presenter.GetLeftLaneSnapshot();
            for (var index = 0; index < snapshot.Obstacles.Count; index++)
            {
                if (snapshot.Obstacles[index].Id == id)
                {
                    return snapshot.Obstacles[index].CurrentHealth;
                }
            }

            Assert.Fail("Expected obstacle " + id);
            return 0;
        }

        private int SumAliveEnemyHealth()
        {
            var total = 0;
            var enemies = presenter.GetRunSnapshot().Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                if (enemies[index].IsAlive &&
                    enemies[index].Kind != GuardBridge.Core.Combat.EnemyKind.Boss)
                {
                    total += enemies[index].CurrentHealth;
                }
            }

            return total;
        }

        private int CountDamagedEnemies()
        {
            var count = 0;
            var enemies = presenter.GetRunSnapshot().Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                if (enemies[index].Kind !=
                        GuardBridge.Core.Combat.EnemyKind.Boss &&
                    enemies[index].CurrentHealth < enemies[index].MaximumHealth)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
