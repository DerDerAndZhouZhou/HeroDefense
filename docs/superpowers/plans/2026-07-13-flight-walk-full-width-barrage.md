# Flight, Walk, People Buff and Full-Width Barrage Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use subagent-driven-development for independent art tasks. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make opening characters visibly fly, combat characters visibly walk, add a one-to-two-people Buff that doubles fire rate, and make every volley cover both bridge branches independently of player position.

**Architecture:** `ShanhaijingGamePresenter` owns people count, derived fire rate and fixed barrage center. `ApproachDepthPresenter` and `BridgeCombatPresenter` render the same people count in different poses. Existing Core projectile/path/collision classes remain unchanged; the Presenter feeds a fixed center x and 17-column configuration into `AutoFireController`.

**Tech Stack:** Unity 2022.3.62t6, C#, uGUI, SpriteRenderer/TextMesh, Unity Test Framework, built-in imagegen for effect-image revisions.

## Global Constraints

- Opening is flying; combat is walking.
- `people_plus_1` changes one person to two people, maximum two, and doubles fire rate from `4.8` to `9.6` without changing per-shot damage.
- Every volley has 17 columns from normalized x `-0.80` to `0.80` at `0.10` spacing, centered independently of player x.
- Projectiles stay vertical and non-tracking; longitudinal collision still respects the nearest blocking target.
- Art remains in `art_review` and is not imported into Unity before user approval.
- The workspace is not a Git repository, so verification uses exact file lists, Unity tests, Console output and screenshots rather than commits.

---

### Task 1: Add failing PlayMode coverage for people count and fixed barrage bounds

**Files:**
- Modify: `engine/Assets/Game/Runtime/Presentation/PresenterDebugSnapshot.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`
- Modify: `engine/Assets/Game/Tests/PlayMode/ShanhaijingPresenterPlayModeTests.cs`

**Interfaces:**
- Produces: `PeopleCount`, `ProjectileMinimumX`, `ProjectileMaximumX`, `EffectiveFireRate` on `PresenterDebugSnapshot`.

- [ ] **Step 1: Extend the debug snapshot contract**

Add four immutable fields and pass them from `GetDebugSnapshot()` using `currentPeopleCount`, current active projectile bounds and `currentFireRate`.

- [ ] **Step 2: Add the people Buff test**

```csharp
[UnityTest]
public IEnumerator PeopleBuff_CreatesTwoWalkersAndDoublesFireRate()
{
    presenter.StartChallenge();
    presenter.SelectLeft();
    presenter.DebugAdvanceOpening(0.30d);
    presenter.SelectLeft();
    presenter.DebugAdvanceOpening(0.55d);
    presenter.DebugEnterCombat();
    var snapshot = presenter.GetDebugSnapshot();
    Assert.That(snapshot.PeopleCount, Is.EqualTo(2));
    Assert.That(snapshot.EffectiveFireRate, Is.EqualTo(9.6d).Within(0.001d));
    yield return null;
}
```

- [ ] **Step 3: Add the full-width barrage test**

```csharp
[UnityTest]
public IEnumerator PlayerSide_DoesNotChangeFullWidthBarrageBounds()
{
    presenter.DebugEnterCombat();
    presenter.SelectLeft();
    presenter.DebugStepCombat(0.05f, 1);
    var left = presenter.GetDebugSnapshot();
    Assert.That(left.ActiveProjectileCount, Is.EqualTo(17));
    Assert.That(left.ProjectileMinimumX, Is.EqualTo(-0.80d).Within(0.001d));
    Assert.That(left.ProjectileMaximumX, Is.EqualTo(0.80d).Within(0.001d));
    yield return null;
}
```

- [ ] **Step 4: Run PlayMode and confirm the new tests fail before implementation**

Run: Unity PlayMode tests. Expected: failures because people count, fixed 17-column barrage and snapshot fields are not implemented.

### Task 2: Implement flying/ walking people states and fixed full-width fire

**Files:**
- Modify: `engine/Assets/Game/Runtime/Presentation/ShanhaijingGamePresenter.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/ApproachDepthPresenter.cs`
- Modify: `engine/Assets/Game/Runtime/Presentation/BridgeCombatPresenter.cs`

**Interfaces:**
- Consumes: `OpeningApproachController.CollectedBuffIds`, `AutoFireController.Step`, `PlayerLateralController.CurrentX`.
- Produces: `SetPlayerCount(int)`, immediate opening duplication, persistent combat walkers and fixed barrage bounds.

- [ ] **Step 1: Add `people_plus_1` to the three opening choices**

Use exactly:

```csharp
new RopeBuffChoice("attack_x2", "attack_plus_2"),
new RopeBuffChoice("people_plus_1", "attack_plus_2"),
new RopeBuffChoice("attack_x2", "people_plus_1")
```

- [ ] **Step 2: Derive combat stats**

`ApplyOpeningBuffs()` starts with attack `18`, people `1`, and processes only explicit IDs. `people_plus_1` sets people to `2`; `currentFireRate = 4.8d * currentPeopleCount`.

- [ ] **Step 3: Configure fixed full-width fire**

Create `AutoFireConfig(currentFireRate, 17, 0.10d, 0.05d, 0.78d, currentAttack)`, enlarge `ProjectilePool` to `256`, and call `autoFire.Step(deltaTime, 0d)` so player movement never recenters the barrage.

- [ ] **Step 4: Render flying people in opening**

`ApproachDepthPresenter` creates one secondary flyer, hides it by default, and shows it when collected IDs contain `people_plus_1`. Both figures share lane movement and depth scaling, remain airborne, and are offset horizontally without creating a third figure.

- [ ] **Step 5: Render walking people in combat**

`BridgeCombatPresenter.SetPlayerCount(int)` shows one or two smaller grounded figures with visible separated legs. `SyncPlayer` moves the group left/right while projectile visuals continue spanning the fixed bridge width.

- [ ] **Step 6: Update HUD**

Show `攻击 N · 人数 M` and `射速 4.8/9.6`. Opening preview ignores the people ID when calculating attack.

- [ ] **Step 7: Run EditMode and PlayMode suites**

Expected: all existing tests plus the new people/full-width tests pass; Console has zero errors and warnings.

### Task 3: Revise four art styles in parallel

**Files:**
- Create: `art_review/shanhaijing_mainline/v2/*.png`
- Create: `art_review/shanhaijing_mainline/v2/manifest.md`

**Interfaces:**
- Consumes: the eight v1 images as style/composition references and the approved design spec.
- Produces: four opening and four combat images with stable versioned names.

- [ ] **Step 1: Dispatch two art workers**

Worker A revises clean guoman and low-poly; Worker B revises woodcut and papercraft. Each uses one built-in imagegen call per output and never overwrites v1.

- [ ] **Step 2: Opening image requirements**

Back-view character is visibly flying; two wind ropes remain; exactly three Buff pairs use the same gem material; one pair visibly communicates `1 person → 2 small people`; strong far-small/near-large depth remains.

- [ ] **Step 3: Combat image requirements**

Two small characters are grounded and walking; full-width vertical projectiles span left and right branches; layout keeps equal width, left two gems plus three rocks, and right four rows of eight mixed monsters.

- [ ] **Step 4: Art QA**

Check original size and 360×640. Record hard counts, pose, barrage coverage, SHA256 and any generation drift in the manifest. Failed hard counts are not marked passed.

### Task 4: Runtime screenshots, contact sheet and records

**Files:**
- Create: `engine/Assets/Screenshots/full_width_barrage_left.png`
- Create: `engine/Assets/Screenshots/full_width_barrage_right.png`
- Create: `engine/Assets/Screenshots/people_buff_two_walkers.png`
- Create: `art_review/shanhaijing_mainline/v2/contact_sheet.jpg`
- Modify: `task_plan.md`
- Modify: `findings.md`
- Modify: `progress.md`

- [ ] **Step 1: Capture Unity proof**

Capture the player at left and right with identical projectile x bounds, plus the two-walker state and HUD fire rate `9.6`.

- [ ] **Step 2: Build the 4×2 art contact sheet**

Top row is opening, bottom row is combat, ordered guoman/low-poly/woodcut/papercraft.

- [ ] **Step 3: Final regression**

Run EditMode and PlayMode, check Console, and inspect the three runtime screenshots and contact sheet.

- [ ] **Step 4: Update durable records**

Mark the new phase complete only after code tests, screenshots and art QA are all recorded.

## Self-Review

- Spec coverage: Tasks 1–2 cover state, people count, doubled fire rate and fixed barrage; Task 3 covers all eight art revisions; Task 4 covers visual and automated verification.
- Placeholder scan: no TODO/TBD or unspecified numeric values.
- Type consistency: snapshot fields and presenter fields use the same names; `SetPlayerCount(int)` is consumed only after combat presenter initialization.
