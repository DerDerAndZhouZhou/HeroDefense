# Guard Bridge Playable Rescue Team-B Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use subagent-driven-development to execute the assigned task with TDD and an independent review gate.

**Goal:** Produce a greybox Unity build that can be played from Challenge through opening, branch combat, rewards, gate, boss, and result without violating the approved single-branch attack rule.

**Architecture:** Freeze the current `RunSession -> Snapshot/Event -> Presentation` boundary. Core and Presentation work in isolated Git worktrees against a frozen impact contract; QA owns Unity compilation, tests, and natural Game View smoke validation. The release owner alone merges shared files and the main scene.

**Tech Stack:** Tuanjie/Unity 2022.3.62t6, C#, Unity Test Framework, Git worktrees.

## Global Constraints

- An attack only lands on the currently selected left or right branch; it never damages both split branches at once.
- Every projectile is independent and damage occurs only on collision.
- The active 4x8 monster batch receives same-slot damage together; each monster retains independent HP and death.
- Pickup contact removes the pickup immediately and applies people, attack, or fire-rate effects once.
- No art, SDK, numerical reverse-engineering, refactor, or new gameplay work before the greybox playable candidate passes.
- `RunSession`, shared DTOs, `SampleScene`, ProjectSettings, and final merge are release-owner-only files.

---

### Task 1: Core projectile correction

**Owner:** Core engineer

**Files:**
- Modify: `engine/Assets/Game/Runtime/Core/Combat/ProjectileImpact.cs`
- Modify: `engine/Assets/Game/Runtime/Core/Combat/ProjectileSimulationSystem.cs`
- Test: `engine/Assets/Game/Tests/EditMode/ProjectileSimulationSystemTests.cs`

**Interfaces:**
- Produces: `ProjectileImpact.TargetX` and `ProjectileImpact.TargetProgress`.
- Preserves: `ProjectileState.Branch` as the exclusive collision branch.

- [ ] Add/verify a failing test proving eight independent boss projectiles apply eight damage packets.
- [ ] Add/verify a failing test proving left projectiles never damage right enemies and right projectiles never damage left obstacles.
- [ ] Add/verify a failing test proving 4 rows report their own target coordinates.
- [ ] Implement the minimum Core correction without touching Session or Presentation.
- [ ] Run focused `ProjectileSimulationSystemTests` and report the Unity job ID.
- [ ] Commit only the listed files.

### Task 2: Presentation projection and fixed pools

**Owner:** Presentation engineer

**Files:**
- Modify: `engine/Assets/Game/Runtime/Presentation/BridgeCombatPresenter.cs`
- Test: `engine/Assets/Game/Tests/PlayMode/ShanhaijingPresenterPlayModeTests.cs`

**Interfaces:**
- Consumes: `ProjectileImpact.TargetX`, `ProjectileImpact.TargetProgress`, and branch-centre player coordinates from snapshots.
- Preserves: Presenter never selects targets or applies damage.

- [ ] Add a PlayMode assertion that reward destination equals the visible player/formation centre.
- [ ] Add a PlayMode assertion that same-slot impacts on four rows have distinct target positions.
- [ ] Add a high-fire-rate pool assertion that created counts do not grow after warm-up.
- [ ] Project impacts to target coordinates and keep tracer/impact pools fixed during combat.
- [ ] Run focused Presenter PlayMode tests and report the Unity job ID.
- [ ] Commit only the listed files.

### Task 3: QA acceptance matrix

**Owner:** QA engineer

**Files:**
- Modify: `engine/Assets/Game/Tests/EditMode/RunSessionTests.cs`
- Modify: `engine/Assets/Game/Tests/PlayMode/CompleteRunPlayModeTests.cs`
- Create: `.superpowers/sdd/phase-31-playable-acceptance.md`

**Interfaces:**
- Consumes only public RunSession/Presenter APIs; production code is read-only.

- [ ] Verify the current selected branch is the only damaged branch.
- [ ] Cover all three generated combat pickups through contact, disappearance, single application, and real projectile change.
- [ ] Run focused acceptance tests after Tasks 1 and 2 are merged.
- [ ] Record exact pass/fail evidence and unresolved blockers; do not repair production code.
- [ ] Commit tests and the acceptance record only.

### Task 4: Release integration and playable checkpoint

**Owner:** Release owner

**Files:**
- Modify if required: `engine/Assets/Game/Runtime/Core/Session/RunSession.cs`
- Modify if required: `engine/Assets/Game/Runtime/Core/Session/RunSessionSnapshot.cs`
- No scene rewrite unless compilation or smoke validation proves the existing entry is broken.

- [ ] Merge Task 1, Task 2, then Task 3; resolve shared-contract conflicts centrally.
- [ ] Refresh Unity and require Console 0 errors.
- [ ] Run all EditMode tests; the count must not fall below the previous 134 baseline.
- [ ] Run all PlayMode tests; the count must not fall below the previous 26 baseline.
- [ ] Perform natural Game View smoke: Challenge -> opening choices -> landing -> left/right single-branch combat -> obstacle/reward -> 4x8 enemies -> combat pickup -> gate -> boss -> result -> restart.
- [ ] Tag the first passing greybox checkpoint and deliver it for user validation before any additional cleanup.
