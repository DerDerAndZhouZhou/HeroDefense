# Bridge Defense V1 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build one fully playable Unity 2D round inspired by the recording's bridge-defense mode.

**Architecture:** Use one focused runtime controller for V1 to minimize scene setup and asset dependencies. The controller generates original 2D art and UI at runtime, then drives the entry screen, stage loop, gates, combat, boss, and result screen.

**Tech Stack:** Unity/Tuanjie 2022.3.62t6, C# MonoBehaviour, uGUI, SpriteRenderer, procedurally generated Texture2D sprites.

## Global Constraints
- Project root: `E:\ydxz\engine`.
- Use original visual references only for broad style and gameplay language; do not copy original sprites, names, logos, exact icons, fonts, screenshots, or trademarked text.
- Deliver a complete playable first round before polishing secondary systems.
- Keep V1 asset-free except for code-generated sprites.
- Verify via Unity compile/console and Play Mode.

---

### Task 1: Runtime Controller

**Files:**
- Create: `E:\ydxz\engine\Assets\Scripts\BridgeDefenseGame.cs`

**Interfaces:**
- Produces: `BridgeDefenseGame : MonoBehaviour`, attached to a scene GameObject.
- Produces: public `StartChallenge()`, `RestartRound()`, `ReturnToEntry()` methods used by UI buttons.

- [ ] Create the script folder.
- [ ] Implement `BridgeDefenseGame.cs` with runtime-generated sprites, entry UI, stage loop, input, gates, enemies, boss, and result UI.
- [ ] Keep the script self-contained for V1.

### Task 2: Scene Bootstrap

**Files:**
- Modify/create scene objects through UnityMCP or editor script in `Assets/Scenes/SampleScene.scene`.

**Interfaces:**
- Consumes: `BridgeDefenseGame` component from Task 1.
- Produces: `BridgeDefenseRoot` GameObject with `BridgeDefenseGame`.

- [ ] Attach `BridgeDefenseGame` to a root GameObject.
- [ ] Ensure a 2D orthographic camera exists.
- [ ] Save `SampleScene`.

### Task 3: Compile And Runtime Verify

**Files:**
- No new files expected unless fixing compile errors.

**Interfaces:**
- Consumes: Unity compilation and play mode.
- Produces: verified playable stage.

- [ ] Refresh Unity and wait for compile.
- [ ] Check console errors and fix.
- [ ] Enter Play Mode.
- [ ] Confirm entry page appears.
- [ ] Confirm challenge starts, dragging moves squad, gates modify stats, combat resolves, and result panel appears.

