# Original Branch-Lane Complete Gameplay Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the incorrect fixed 17-column dual-branch barrage with original-style current-branch full-width combat, then connect the existing opening, left rewards, right enemy batches, Buff gate, Boss, random recipe, dynamic difficulty, and persistent results into one complete playable run.

**Architecture:** Keep deterministic game rules in `GuardBridge.Core` with no `UnityEngine` dependency. A fixed-step `RunSession` owns the recipe and runtime state; branch-aware attack, left-lane, and right-lane controllers emit snapshots/events. Unity presenters consume those snapshots and play pooled visuals only, so rendering frame rate and pool capacity cannot change damage.

**Tech Stack:** Tuanjie/Unity 2022.3-compatible C#, `GuardBridge.Core` no-engine assembly, Unity Test Framework/NUnit EditMode and PlayMode tests, uGUI placeholder presentation, PlayerPrefs-backed editor persistence with platform adapters later.

## Global Constraints

- The player attacks only the currently selected branch; left and right branches never take damage from the same volley.
- Attack direction is always straight forward. Existing volleys retain their original branch after a side switch.
- The old fixed `17` projectiles, fixed `x=0`, and fixed `-0.80..0.80` dual-branch assertions must be removed.
- The common road remains unsplit until the configured split line; left/right branch centers are normalized `-0.46/+0.46`, not `-0.82/+0.82`.
- A right-lane enemy row contains exactly `8` slots; one volley can address every occupied slot, but each slot hits its nearest living row first unless penetration is active.
- A left-lane volley damages the current front obstacle once per logical emitter, regardless of the number of visual tracer columns.
- One person has total fire rate `4.8`; two people have total fire rate `9.6`; people count does not change single-hit damage.
- Buff gates pause new enemy spawning, never clear existing enemies, appear only after natural clear, absorb each logical emitter hit for `+1`, cannot be destroyed, and apply only when crossed on the right.
- There is one challenge entry and no level number. A deterministic recipe predicts `70..90` seconds and ends with one Boss after natural clear.
- Difficulty is calculated only before the next run. It never mutates HP, speed, or rewards during an active run.
- Persist `saveVersion`, `challengeCount`, `clearCount`, recent five outcomes, and active session idempotency.
- Do not generate or import new art until all functional and performance gates in Task 8 pass.
- Do not add packages. Preserve unrelated user files and legacy art.
- `H:\ydxz` is not a Git repository; replace commit steps with review checkpoints recorded in `progress.md` and task review reports.

---

## File Structure Map

### New Core files

- `engine/Assets/Game/Runtime/Core/Combat/CombatBranch.cs`: left/right combat selection enum.
- `engine/Assets/Game/Runtime/Core/Combat/VolleyIntent.cs`: immutable logical fire event.
- `engine/Assets/Game/Runtime/Core/Combat/BranchSlotLayout.cs`: normalized slot coordinates for branch coverage.
- `engine/Assets/Game/Runtime/Core/Combat/LaneAttackSystem.cs`: cadence, branch capture, front-row targeting, penetration, gate hit routing.
- `engine/Assets/Game/Runtime/Core/Effects/RunContext.cs`: mutable run stats with validated changes.
- `engine/Assets/Game/Runtime/Core/Effects/BuffEffectCatalog.cs`: maps content ids to typed effects.
- `engine/Assets/Game/Runtime/Core/Effects/BuffEffectPipeline.cs`: single path for opening, obstacle, and gate effects.
- `engine/Assets/Game/Runtime/Core/Combat/LeftLaneController.cs`: obstacle queue, repositioning, reward flight, and effect application orchestration.
- `engine/Assets/Game/Runtime/Core/Combat/RightLaneDirector.cs`: recipe-driven enemy batch, gate, Boss, win/fail state machine.
- `engine/Assets/Game/Runtime/Core/Session/RunSession.cs`: fixed-step owner of recipe, context, lane systems, and outcomes.
- `engine/Assets/Game/Runtime/Core/Session/GameFlowController.cs`: top-level phase transitions only.
- `engine/Assets/Game/Runtime/Core/Progress/IProgressRepository.cs`: persistence contract.
- `engine/Assets/Game/Runtime/Core/Progress/RunProgressService.cs`: idempotent begin/complete/fail operations.

### New Runtime files

- `engine/Assets/Game/Runtime/Presentation/PlayerPrefsProgressRepository.cs`: editor/standalone persistence adapter.
- Presenters consume the immutable Core `RunSessionSnapshot` directly; no duplicate Runtime snapshot type is permitted.

### Existing files to modify

- `engine/Assets/Game/Runtime/Core/Combat/AutoFireController.cs`: remove every runtime composition reference in Task 1; retain the legacy file only until final dead-code cleanup in Task 8.
- `engine/Assets/Game/Runtime/Core/Combat/CombatHitResolver.cs`: remove every runtime composition reference in Task 1; `LaneAttackSystem` becomes the only gameplay hit authority, and the legacy file is deleted in Task 8.
- `engine/Assets/Game/Runtime/Core/Combat/ObstacleQueueController.cs`: expose reward progress/source metadata needed by presentation.
- `engine/Assets/Game/Runtime/Core/Combat/BuffGateController.cs`: accept logical hit ids rather than rendered projectile identity.
- `engine/Assets/Game/Runtime/Core/Generation/RunRecipe.cs`: expose ordered right-lane events and left-lane reward definitions without Presenter hard-coding.
- `engine/Assets/Game/Runtime/Core/Generation/RunGenerator.cs`: guarantee valid enemy/gate ordering and map content ids to complete runtime definitions.
- `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`: become composition root and snapshot synchronizer.
- `engine/Assets/Game/Runtime/Presentation/BridgeCombatPresenter.cs`: current-branch player placement, pooled branch tracers, reward flight, gate, enemy, and Boss visuals.
- `engine/Assets/Game/Runtime/Presentation/PresenterDebugSnapshot.cs`: replace projectile min/max debug data with branch and state-machine evidence.

### Tests

- Add focused EditMode test files for every new Core unit.
- Rewrite `engine/Assets/Game/Tests/PlayMode/ShanhaijingPresenterPlayModeTests.cs` to remove the invalid 17-column contract.
- Add `engine/Assets/Game/Tests/PlayMode/CompleteRunPlayModeTests.cs` for real-button full-loop coverage.

---

### Task 1: Explicit current-branch attack model

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Combat/CombatBranch.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/VolleyIntent.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/BranchSlotLayout.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/LaneAttackSystem.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Combat/CombatHitResolver.cs`
- Test: `engine/Assets/Game/Tests/EditMode/LaneAttackSystemTests.cs`
- Modify tests: `engine/Assets/Game/Tests/PlayMode/ShanhaijingPresenterPlayModeTests.cs`

**Interfaces:**
- Produces: `CombatBranch`, `VolleyIntent`, `BranchSlotLayout`, `LaneAttackSystem.Step(double, CombatBranch, RunContext, ...)`.
- Consumes later: `RunContext`, `ObstacleQueueController`, `EnemyFormationController`, `BuffGateController`.

The test file must include a private `BranchAttackFixture` that constructs three obstacles, an eight-slot `EnemyFormationController`, a `BuffGateController`, and `LaneAttackSystem`; its `Emit(branch)` helper returns one `VolleyIntent` with damage `18` and penetration `0`. This fixture is test-only and must not enter Runtime code.

- [x] **Step 1: Write failing tests for branch capture and branch isolation**

```csharp
[Test]
public void Volley_CapturesSelectedBranch_AndSideSwitchDoesNotRetargetOldVolley()
{
    var layout = BranchSlotLayout.CreateEightSlots();
    var system = LaneAttackSystem.CreateForTests(layout, fireRate: 4.8d, damage: 18);

    var left = system.Emit(0.0d, CombatBranch.Left, emitterId: 0);
    var right = system.Emit(0.1d, CombatBranch.Right, emitterId: 0);

    Assert.That(left.Branch, Is.EqualTo(CombatBranch.Left));
    Assert.That(right.Branch, Is.EqualTo(CombatBranch.Right));
    Assert.That(left.ForwardX, Is.EqualTo(-0.46d).Within(0.001d));
    Assert.That(right.ForwardX, Is.EqualTo(0.46d).Within(0.001d));
}

[Test]
public void RightVolley_HitsNearestEnemyInEveryOccupiedSlot_ButNeverLeftObstacle()
{
    var fixture = BranchAttackFixture.Create();
    fixture.SpawnTwoRowsOfEight();
    var obstacleHp = fixture.LeftFront.CurrentHealth;

    fixture.System.Resolve(fixture.Emit(CombatBranch.Right));

    Assert.That(fixture.FrontRowAliveEnemies.All(x => x.CurrentHealth == x.MaxHealth - 18), Is.True);
    Assert.That(fixture.BackRowAliveEnemies.All(x => x.CurrentHealth == x.MaxHealth), Is.True);
    Assert.That(fixture.LeftFront.CurrentHealth, Is.EqualTo(obstacleHp));
}

[Test]
public void LeftVolley_HitsFrontObstacleOnce_AndNeverRightEnemies()
{
    var fixture = BranchAttackFixture.Create();
    fixture.SpawnOneRowOfEight();
    var enemyHealth = fixture.AliveEnemies.Select(x => x.CurrentHealth).ToArray();

    fixture.System.Resolve(fixture.Emit(CombatBranch.Left));

    Assert.That(fixture.LeftFront.CurrentHealth, Is.EqualTo(fixture.LeftFront.MaxHealth - 18));
    CollectionAssert.AreEqual(enemyHealth, fixture.AliveEnemies.Select(x => x.CurrentHealth));
}
```

- [x] **Step 2: Run the focused test and verify RED**

Run with Unity MCP:

```text
run_tests(mode="EditMode", test_names=["GuardBridge.Core.Tests.LaneAttackSystemTests"], include_failed_tests=true)
```

Expected: compilation/test failure because the four new types do not exist.

- [x] **Step 3: Add the immutable branch and volley types**

```csharp
namespace GuardBridge.Core.Combat
{
    public enum CombatBranch { Left = 0, Right = 1 }

    public readonly struct VolleyIntent
    {
        public VolleyIntent(long id, double firedAt, CombatBranch branch,
            int emitterId, int damage, int penetration, double forwardX)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (penetration < 0) throw new ArgumentOutOfRangeException(nameof(penetration));
            Id = id;
            FiredAt = firedAt;
            Branch = branch;
            EmitterId = emitterId;
            Damage = damage;
            Penetration = penetration;
            ForwardX = forwardX;
        }

        public long Id { get; }
        public double FiredAt { get; }
        public CombatBranch Branch { get; }
        public int EmitterId { get; }
        public int Damage { get; }
        public int Penetration { get; }
        public double ForwardX { get; }
    }
}
```

- [x] **Step 4: Add slot layout and resolution**

`BranchSlotLayout.CreateEightSlots()` returns eight normalized offsets within one branch. `LaneAttackSystem.Resolve()` must switch only on `intent.Branch`; never infer a branch from projectile `x`. For right volleys, group living enemies by slot and damage the nearest `1 + penetration` targets. For left volleys, call `ObstacleQueueController.ApplyDamage()` exactly once per intent. For a charging right gate, call `BuffGateController.TryAbsorbVolley(intent.Id)` and do not damage enemies behind it.

```csharp
public BranchAttackResult Resolve(VolleyIntent intent)
{
    if (intent.Branch == CombatBranch.Left)
        return ResolveLeft(intent);
    if (_gate.State == BuffGateState.GateCharging)
        return ResolveGate(intent);
    return ResolveRightSlots(intent);
}
```

- [x] **Step 5: Replace the invalid PlayMode expectations**

Delete assertions for `ActiveProjectileCount == 17` and `ProjectileMinimumX/MaximumX == -0.80/0.80`. Add tests named:

```csharp
PlayerOnLeft_DamagesOnlyLeftFrontObstacle
PlayerOnRight_DamagesRightFrontRowAcrossEightSlots
SideSwitch_ChangesNewVolleyBranch_ButExistingTracerKeepsDirection
```

- [x] **Step 6: Run tests and record checkpoint**

Expected: focused EditMode tests pass; existing unrelated EditMode tests remain green. Record Task 1 evidence in `progress.md` and dispatch a spec/code reviewer before Task 2.

---

### Task 2: Unified run stats and Buff effects

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Effects/RunContext.cs`
- Create: `engine/Assets/Game/Runtime/Core/Effects/BuffEffectCatalog.cs`
- Create: `engine/Assets/Game/Runtime/Core/Effects/BuffEffectPipeline.cs`
- Test: `engine/Assets/Game/Tests/EditMode/BuffEffectPipelineTests.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`

**Interfaces:**
- Produces: `RunContext.Attack`, `.PeopleCount`, `.FireRate`, `.Penetration`; `BuffEffectPipeline.Apply(string, int)`.
- Consumed by: `LaneAttackSystem`, `LeftLaneController`, `RunSession`, HUD.

- [x] **Step 1: Write failing stat tests**

```csharp
[Test]
public void OpeningEffects_ApplyInOrder_AndPeopleCapsAtTwo()
{
    var context = RunContext.CreateDefault();
    var pipeline = BuffEffectPipeline.CreateDefault(context);
    pipeline.Apply("attack_x2", 1);
    pipeline.Apply("attack_plus_2", 1);
    pipeline.Apply("people_plus_1", 1);
    pipeline.Apply("people_plus_1", 1);

    Assert.That(context.Attack, Is.EqualTo(38));
    Assert.That(context.PeopleCount, Is.EqualTo(2));
    Assert.That(context.FireRate, Is.EqualTo(9.6d).Within(0.001d));
}

[Test]
public void RewardAndGateEffects_UseSamePipeline()
{
    var context = RunContext.CreateDefault();
    var pipeline = BuffEffectPipeline.CreateDefault(context);
    pipeline.Apply("reward_fire_rate", 2);
    pipeline.Apply("gate_attack", 7);
    Assert.That(context.FireRate, Is.GreaterThan(4.8d));
    Assert.That(context.Attack, Is.EqualTo(25));
}
```

- [x] **Step 2: Verify RED with focused EditMode run**

Expected: new namespace/types missing.

- [x] **Step 3: Implement validated `RunContext`**

```csharp
public sealed class RunContext
{
    private RunContext() { Attack = 18; PeopleCount = 1; BaseFireRate = 4.8d; }
    public int Attack { get; private set; }
    public int PeopleCount { get; private set; }
    public double BaseFireRate { get; }
    public double FireRateMultiplier { get; private set; } = 1d;
    public int Penetration { get; private set; }
    public double FireRate => BaseFireRate * PeopleCount * FireRateMultiplier;
    public static RunContext CreateDefault() => new RunContext();
    public void MultiplyAttack(int factor) { Attack = checked(Attack * factor); }
    public void AddAttack(int amount) { Attack = checked(Attack + amount); }
    public void AddPerson() { PeopleCount = Math.Min(2, PeopleCount + 1); }
    public void AddFireRatePercent(int percent) { FireRateMultiplier += percent / 100d; }
    public void AddPenetration(int amount) { Penetration = checked(Penetration + amount); }
}
```

- [x] **Step 4: Implement catalog and one application path**

Use explicit `BuffEffectKind` data; do not add string `if/else` chains to the Presenter. Unknown ids must throw with the id in the message. Gate numeric value is passed as `magnitude`; opening effects use magnitude `1`.

- [x] **Step 5: Remove Presenter-owned `currentAttack/currentPeopleCount/currentFireRate` mutations**

The Presenter reads `RunContext` for HUD and snapshots. Opening collection, left rewards, and gate resolution all invoke the same pipeline.

- [x] **Step 6: Run focused and full EditMode tests; record review checkpoint**

Expected: existing opening Buff tests plus new effect tests pass without stat rollback through pause/Landing.

---

### Task 3: Complete left-lane reward loop

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Combat/LeftLaneController.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Combat/RewardPickupState.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Combat/ObstacleQueueController.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/BridgeCombatPresenter.cs`
- Test: `engine/Assets/Game/Tests/EditMode/LeftLaneControllerTests.cs`
- Test: `engine/Assets/Game/Tests/PlayMode/CompleteRunPlayModeTests.cs`

**Interfaces:**
- Consumes: `ObstacleQueueController`, `BuffEffectPipeline`, current player world position.
- Produces: `LeftLaneSnapshot`, reward-spawn/arrival events, obstacle reposition events.

- [x] **Step 1: Write failing reward timing test**

```csharp
[Test]
public void DestroyedFront_SpawnsReward_AppliesOnlyAfterArrival_ThenUnlocksNext()
{
    var fixture = LeftLaneFixture.Create(frontHp: 18, travelSeconds: 0.5d);
    fixture.Controller.ApplyVolleyDamage(18);
    Assert.That(fixture.Context.Attack, Is.EqualTo(18));
    Assert.That(fixture.Queue.Front.Status, Is.EqualTo(ObstacleStatus.Repositioning));

    fixture.Controller.Step(0.49d, playerX: -0.46d);
    Assert.That(fixture.Context.Attack, Is.EqualTo(18));
    fixture.Controller.Step(0.01d, playerX: -0.46d);
    Assert.That(fixture.Context.Attack, Is.GreaterThan(18));
}
```

- [x] **Step 2: Verify RED**

Expected: `LeftLaneController` and `LeftLaneSnapshot` absent.

- [x] **Step 3: Implement controller orchestration**

`LeftLaneController.Step()` must advance reward progress even when the player is on the right. Repositioning has its own timer; it cannot be completed directly by the Presenter. Reward events include reward id, source obstacle id, normalized travel progress, source position, and latest destination `playerX`.

- [x] **Step 4: Add pooled reward visual synchronization**

`BridgeCombatPresenter.SyncLeftLane(LeftLaneSnapshot snapshot)` displays actual HP/maximum HP, reward icon, reposition motion, and a pooled reward object flying from the destroyed target to the current player position. Remove the two decorative gems that have no Core state.

- [x] **Step 5: Add PlayMode evidence**

Start combat, select left, destroy the first target, switch right during flight, and verify the reward changes destination and applies on arrival. Verify the second target cannot be hit before reposition completes.

- [x] **Step 6: Run tests and task review**

Expected: focused left-lane EditMode tests, reward PlayMode test, Console 0 errors/warnings.

---

### Task 4: Recipe-driven right-lane state machine

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Combat/RightLaneDirector.cs`
- Create: `engine/Assets/Game/Runtime/Core/Combat/RightLaneSnapshot.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Combat/BuffGateController.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Combat/EnemyFormationController.cs`
- Test: `engine/Assets/Game/Tests/EditMode/RightLaneDirectorTests.cs`

**Interfaces:**
- Consumes: ordered `RunEventCard` list, `RunContext`, `EnemyFormationController`, `BuffGateController`.
- Produces: `RightLanePhase`, `RightLaneSnapshot`, `RunOutcome?`, spawn/gate/Boss events.

- [ ] **Step 1: Write failing natural-clear and gate tests**

```csharp
[Test]
public void GateEvent_StopsNewRows_PreservesLivingEnemies_AndAppearsOnlyAfterClear()
{
    var director = RightLaneFixture.CreateWithEvents(EnemyBatch(), BuffGate(), EnemyBatch());
    director.StepUntilRowsSpawned(4);
    director.RequestNextEvent();
    Assert.That(director.CanSpawnRows, Is.False);
    Assert.That(director.AliveEnemyCount, Is.GreaterThan(0));
    Assert.That(director.Phase, Is.EqualTo(RightLanePhase.GatePending));

    director.KillAllEnemiesNaturally();
    Assert.That(director.Phase, Is.EqualTo(RightLanePhase.GateApproaching));
}

[Test]
public void FourRows_ContainEightEnemiesEach_AndFrontRowBlocksBackRows()
{
    var director = RightLaneFixture.CreateWithEvents(EnemyBatch(rows: 4));
    director.StepUntilRowsSpawned(4);
    Assert.That(director.SpawnedRows.Select(x => x.Count), Is.All.EqualTo(8));
    Assert.That(director.AliveEnemyCount, Is.EqualTo(32));
}
```

- [ ] **Step 2: Verify RED**

Expected: `RightLaneDirector` types absent.

- [ ] **Step 3: Implement explicit phases**

```csharp
public enum RightLanePhase
{
    BatchSpawning, BatchActive, BatchCleared,
    GatePending, GateApproaching, GateCharging, GateResolved,
    BossPending, BossActive, Won, Failed
}
```

Only `RightLaneDirector` advances the recipe cursor. It must honor `CanSpawnNow`; delete any Presenter call that reports a fake zero enemy count. Normal contact or Boss contact latches `Failed` once. Boss death latches `Won` once.

- [ ] **Step 4: Change gate absorption to logical hit ids**

Add `TryAbsorbVolley(long volleyId)` with the same deduplication and `+1` cap behavior. Retain `TryAbsorb(ProjectileState)` temporarily only if old tests require an adapter, then remove it when all call sites migrate.

- [ ] **Step 5: Test Boss pending, win, and failure**

Assert Boss cannot spawn while any normal enemy lives; Boss is a single entity; contact fails immediately; killing Boss produces exactly one win event.

- [ ] **Step 6: Run full EditMode and review checkpoint**

Expected: all right-lane tests pass and existing enemy/gate tests are updated to the explicit phase contract.

---

### Task 5: Run recipe, difficulty, and idempotent persistence

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Progress/IProgressRepository.cs`
- Create: `engine/Assets/Game/Runtime/Core/Progress/RunProgressService.cs`
- Create: `engine/Assets/Game/Runtime/Presentation/PlayerPrefsProgressRepository.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Progress/PlayerProgress.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Generation/RunRecipe.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Generation/RunGenerator.cs`
- Test: `engine/Assets/Game/Tests/EditMode/RunProgressServiceTests.cs`
- Test: `engine/Assets/Game/Tests/EditMode/RunGeneratorTests.cs`
- Test: `engine/Assets/Game/Tests/PlayMode/ProgressPersistencePlayModeTests.cs`

**Interfaces:**
- Produces: `IProgressRepository.Load/Save`, `RunProgressService.Begin`, `.Complete`, `.Fail`.
- Consumed by: `RunSession`, Presenter composition root.

- [ ] **Step 1: Write failing idempotency tests**

```csharp
[Test]
public void SameSession_CannotBeginOrCompleteTwice()
{
    var repository = new InMemoryProgressRepository();
    var service = new RunProgressService(repository);
    service.Begin("session-1");
    service.Begin("session-1");
    service.Complete("session-1");
    service.Complete("session-1");

    var saved = repository.Load();
    Assert.That(saved.ChallengeCount, Is.EqualTo(1));
    Assert.That(saved.ClearCount, Is.EqualTo(1));
    Assert.That(saved.RecentResults, Is.EqualTo(new[] { RunOutcome.Win }));
}
```

- [ ] **Step 2: Verify RED**

Expected: persistence types absent.

- [ ] **Step 3: Implement persistence contract**

```csharp
public interface IProgressRepository
{
    PlayerProgress Load();
    string ActiveSessionId { get; }
    bool ActiveSessionResolved { get; }
    void Save(PlayerProgress progress, string activeSessionId, bool resolved);
}
```

`RunProgressService` must load before every externally visible transition and save atomically after it. Duplicate callbacks with the same session id return without mutation.

- [ ] **Step 4: Implement PlayerPrefs adapter**

Serialize a versioned DTO to one JSON string plus a checksum/version key. Save to a temporary key first, then replace the primary key. Tests use a unique test prefix and delete only that prefix in teardown.

- [ ] **Step 5: Connect complete runtime definitions to recipe cards**

Add typed definitions or a deterministic resolver so each enemy, obstacle, gate, and Boss content id maps to HP, speed, row count, reward/effect id, and duration. The Presenter must not infer these values from the id string.

- [ ] **Step 6: Simulate recipe generation**

For at least 256 deterministic progress/seed combinations, assert predicted duration `70..90`, exactly one finale, no gate before its preceding batch can clear, and difficulty changes only between generated recipes.

- [ ] **Step 7: Run persistence PlayMode test and task review**

Create one challenge, reload repository/scene, complete it, reload again, and verify counts remain 1/1 with one recent win.

---

### Task 6: Fixed-step RunSession and game flow

**Files:**
- Create: `engine/Assets/Game/Runtime/Core/Session/RunSession.cs`
- Create: `engine/Assets/Game/Runtime/Core/Session/RunSessionSnapshot.cs`
- Create: `engine/Assets/Game/Runtime/Core/Session/GameFlowController.cs`
- Test: `engine/Assets/Game/Tests/EditMode/RunSessionTests.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`

**Interfaces:**
- Consumes: `RunRecipe`, `RunContext`, lane controllers, progress service.
- Produces: immutable `RunSessionSnapshot`, one-shot domain events, current flow phase.

- [ ] **Step 1: Write failing end-to-end Core tests**

```csharp
[Test]
public void RunSession_OpeningBuffsPersist_ThenBossWinCompletesOnce()
{
    var session = RunSessionFixture.CreateDeterministic();
    session.Begin();
    session.SelectOpeningLane(ApproachLane.Left);
    session.StepUntilCombat();
    var combatStats = session.Snapshot.Context;
    session.AutoResolveUntilBoss();
    session.KillBoss();

    Assert.That(combatStats.PeopleCount, Is.EqualTo(session.OpeningPeopleCount));
    Assert.That(session.Snapshot.Phase, Is.EqualTo(GameFlowPhase.ResultWin));
    Assert.That(session.Progress.ClearCount, Is.EqualTo(1));
}
```

- [ ] **Step 2: Verify RED**

Expected: session/flow types absent.

- [ ] **Step 3: Implement a fixed-step accumulator**

Use a deterministic simulation step such as `1d / 60d`; cap catch-up iterations per rendered frame but carry remaining time forward. Do not discard elapsed time and do not allow presentation delta to drive damage directly.

```csharp
public void Advance(double deltaTime)
{
    _accumulator += deltaTime;
    var steps = 0;
    while (_accumulator >= FixedStep && steps < MaxCatchUpSteps)
    {
        StepFixed(FixedStep);
        _accumulator -= FixedStep;
        steps++;
    }
}
```

- [ ] **Step 4: Move phase decisions out of Presenter**

`GameFlowController` owns Entry → Opening → Landing → Combat → Boss → Result. `ShanhaijingGamePresenter.Update()` only calls `session.Advance(Time.unscaledDeltaTime)` when not paused and then synchronizes presenters from `session.Snapshot`.

- [ ] **Step 5: Remove hard-coded waves and direct damage from Presenter**

Delete Presenter ownership of `eventTimer`, `rowSpawnTimer`, `completedBatchCount`, direct `ApplyDamage`, fake clear reports, and “three batches then Boss.” All values come from `RunSessionSnapshot`.

- [ ] **Step 6: Run Core session tests and task review**

Expected: deterministic replay returns the same snapshot sequence for the same recipe and input events.

---

### Task 7: Unity presentation and real-button interaction

**Files:**
- Modify: `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/BridgeCombatPresenter.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/ApproachDepthPresenter.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/PresenterDebugSnapshot.cs`
- Test: `engine/Assets/Game/Tests/PlayMode/ShanhaijingPresenterPlayModeTests.cs`
- Test: `engine/Assets/Game/Tests/PlayMode/CompleteRunPlayModeTests.cs`

**Interfaces:**
- Consumes: `RunSessionSnapshot` and one-shot events.
- Produces: visible current-branch formation, pooled tracers, rewards, enemy/gate/Boss visuals, HUD, debug evidence.

- [ ] **Step 1: Write failing real-button tests**

```csharp
[UnityTest]
public IEnumerator LeftAndRightButtons_MoveToBranchCenters_AndChangeOnlyNewVolleyBranch()
{
    var presenter = CreatePresenterAndEnterCombat();
    Click("LeftButton");
    presenter.DebugStepCombat(0.25f, 1);
    Assert.That(presenter.GetDebugSnapshot().CurrentBranch, Is.EqualTo(CombatBranch.Left));
    Assert.That(presenter.GetDebugSnapshot().PlayerX, Is.EqualTo(-0.46d).Within(0.02d));

    Click("RightButton");
    presenter.DebugStepCombat(0.25f, 1);
    Assert.That(presenter.GetDebugSnapshot().CurrentBranch, Is.EqualTo(CombatBranch.Right));
    Assert.That(presenter.GetDebugSnapshot().LatestVolleyBranch, Is.EqualTo(CombatBranch.Right));
    yield return null;
}
```

- [ ] **Step 2: Verify RED**

Expected: debug snapshot lacks branch evidence and current target remains ±0.82.

- [ ] **Step 3: Correct player layout and presentation**

Map normalized branch centers `-0.46/+0.46` to left/right world centers. One or two walking characters move together. The attack tracer begins at the character formation, travels straight, and expands only within the selected branch presentation after the split line. It must never show active damage tracers in the unselected branch.

- [ ] **Step 4: Pool all hot-path visuals**

Maintain pools for tracer, impact, enemy, reward, and gate visuals. No `Instantiate/Destroy`, `new Material`, or `Sprite.Create` is allowed per volley/hit/frame after warm-up. Add debug counters for created/reused/active objects.

- [ ] **Step 5: Synchronize all state from snapshots**

HUD shows attack, rate, people, current branch, batch row count, gate value, Boss HP, challenge count, and clear count. Reward feedback appears only on arrival. Pause/resume must not advance simulation or lose collected effects.

- [ ] **Step 6: Run PlayMode tests and capture evidence**

Capture placeholder screenshots for opening, left attack, reward flight, right 4×8 batch, gate pending/charging/crossing, Boss, fail, and win. These are functional evidence only, not final art.

---

### Task 8: Complete-run, determinism, performance, and handoff gate

**Files:**
- Create: `engine/Assets/Game/Tests/EditMode/CompleteRunSimulationTests.cs`
- Modify: `engine/Assets/Game/Tests/PlayMode/CompleteRunPlayModeTests.cs`
- Update: `H:/ydxz/progress.md`
- Update: `H:/ydxz/findings.md`
- Update: `H:/ydxz/task_plan.md`

**Interfaces:**
- Consumes all prior tasks.
- Produces final functional approval evidence and the only authorization point for restarting effect-image generation.

- [ ] **Step 1: Add deterministic simulation matrix**

Run at least 256 recipes across new, repeated-failure, mixed, and repeated-win progress profiles. Assert recipe duration, one Boss, no in-run difficulty drift, no duplicate completion, and identical summaries for identical seeds.

- [ ] **Step 2: Add full interactive success path**

Use real Challenge/Left/Right/Pause buttons. Collect opening Buffs, destroy at least one left reward, switch right before monsters contact, clear a 4×8 batch, charge and collect one gate, defeat Boss, and verify `challengeCount=1`, `clearCount=1` after repository reload.

- [ ] **Step 3: Add full interactive failure path**

Stay left while right enemies advance, verify first contact fails immediately, reload persistence, and verify challenge increases once while clear count does not.

- [ ] **Step 4: Add low-frame and pool stress tests**

Compare 60 Hz, 30 Hz, and irregular/hitch input sequences for identical logical results. Run two-person maximum configured fire rate through a 4×8 batch and gate. Assert no duplicate volley ids, no dropped logical hits, stable pool counts after warm-up, and no per-frame allocation growth from the presentation pools.

- [ ] **Step 5: Run the complete verification suite**

Run:

```text
refresh_unity(mode="force", scope="all", compile="request", wait_for_ready=true)
run_tests(mode="EditMode", include_failed_tests=true, init_timeout=120000)
run_tests(mode="PlayMode", include_failed_tests=true, init_timeout=120000)
read_console(types=["error","warning"], count=200)
```

Expected: every test passes; Console returns zero errors and zero warnings.

- [ ] **Step 6: Final independent review**

Reviewer must explicitly approve spec compliance and code quality with no open Critical/Important findings. Review must confirm that the old 17-column dual-branch assertions and runtime path are absent.

- [ ] **Step 7: Delete superseded projectile gameplay code**

After `LaneAttackSystem` and pooled presentation tracers have no references to the legacy gameplay projectile path, delete `AutoFireConfig.cs`, `AutoFireController.cs`, `CombatHitResolver.cs`, their obsolete EditMode tests, and unused `ProjectileState/ProjectilePool` files only if `rg` confirms zero non-meta references. Re-run compilation and both test suites immediately; restore any type still required by an approved adapter instead of leaving a broken reference.

- [ ] **Step 8: Update project ledger and unlock art phase**

Mark Phase 28 complete only after all gates pass. Record exact test totals, screenshots, review report, and remaining platform-specific SDK work. Only then create a new art task based on the real runtime screenshots; do not reuse v2 effect images as geometry truth.

---

## Plan Self-Review

- Spec coverage: opening inheritance, current-branch attack, left rewards, right batches, gate natural-clear, Boss, single-mode recipe, dynamic difficulty, persistence, presentation, performance, and art ordering each map to a task.
- Placeholder scan: placeholder tokens and vague deferred-work instructions are absent. Exact interfaces, tests, commands, and expected results are named.
- Type consistency: `CombatBranch`, `VolleyIntent`, `RunContext`, `BuffEffectPipeline`, `LeftLaneController`, `RightLaneDirector`, `RunProgressService`, and `RunSessionSnapshot` are introduced before later consumers.
- Scope: all tasks contribute to one integrated playable run; no unrelated art or platform SDK work is included.
