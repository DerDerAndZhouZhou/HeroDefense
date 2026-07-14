# Bridge Defense V4 Art Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a formal art pass for the corrected bridge-defense gameplay without changing the playable loop or V3 fallback.

**Architecture:** Add a new deterministic asset generator for `Assets/Resources/BridgeDefenseV4`, then switch `BridgeDefenseGame` to load V4 sprites. Keep V3 assets untouched so the project can compare or roll back.

**Tech Stack:** Unity uGUI + SpriteRenderer, PowerShell `System.Drawing`, existing MCP screenshot verification.

## Global Constraints

- Do not directly crop or ship protected original game art.
- Keep the corrected gameplay: bottom army drags horizontally and attacks bridge enemies/targets.
- Preserve the current playable round length and V3 numeric tuning.
- Save final review screenshots and contact sheet under `E:/ydxz/captures`.

---

### Task 1: Generate V4 Formal Assets

**Files:**
- Create: `E:/ydxz/tools/GenerateBridgeDefenseV4Art.ps1`
- Create output: `E:/ydxz/engine/Assets/Resources/BridgeDefenseV4/*.png`

**Interfaces:**
- Produces sprites with the same logical names as V3, but in `BridgeDefenseV4`.

- [ ] **Step 1:** Create a PowerShell generator with reusable drawing helpers.
- [ ] **Step 2:** Generate bridge background, gold/white soldiers, attack flame, zombie, red platform, boss, boost icons, reward tower, and impact sprite.
- [ ] **Step 3:** Run the generator and visually inspect representative assets.

### Task 2: Switch Runtime To V4

**Files:**
- Modify: `E:/ydxz/engine/Assets/Scripts/BridgeDefenseGame.cs`

**Interfaces:**
- Consumes the same sprite field names already used by the V3 gameplay.
- Produces identical gameplay behavior with V4 visuals.

- [ ] **Step 1:** Change `LoadSprite("BridgeDefenseV3/...")` calls to `BridgeDefenseV4`.
- [ ] **Step 2:** Adjust pixels-per-unit only if formal assets need better on-screen scale.
- [ ] **Step 3:** Compile in Unity and check Console errors.

### Task 3: Playtest And Screenshot Review

**Files:**
- Create screenshots: `E:/ydxz/engine/Assets/Screenshots/v4_finalseq_*.png`
- Create review sheet: `E:/ydxz/captures/v4_final_review_contact_sheet.jpg`

**Interfaces:**
- Uses `BridgeDefenseGame.StartChallenge()` and `DebugAdvance(float seconds)`.

- [ ] **Step 1:** Start Play Mode and run the deterministic review sequence.
- [ ] **Step 2:** Capture boost, early wave, red platform, fire column, late targets, Boss, and result frames.
- [ ] **Step 3:** Build contact sheet and inspect it for clarity, density, UI overlap, and complete-round result.
