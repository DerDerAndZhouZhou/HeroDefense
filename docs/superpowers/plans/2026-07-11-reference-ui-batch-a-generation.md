# Reference UI Batch A Generation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Generate the first review-only overview image for the approved Batch A game UI kit without importing anything into Unity.

**Architecture:** Use the preserved 2160×3840 video-frame crops as visual references and the approved design spec as the asset contract. Generate one cohesive overview board first; only after user approval will individual transparent components be produced.

**Tech Stack:** Built-in OpenAI image generation, local reference JPGs, PNG review output.

## Global Constraints

- Do not modify `H:\ydxz\engine` or import assets into Unity.
- Do not copy original pixels, logos, game names, or exact typography.
- Match the reference palette, material language, silhouette weight, hierarchy, and commercial-mobile-game polish with original details.
- Produce no baked text inside reusable UI components.
- First deliverable is review-only and must be saved under `H:\ydxz\art_review\ui_batch_a\`.
- Do not generate transparent final cutouts until the user approves the overview.

---

### Task 1: Generate the cohesive Batch A UI overview V1

**Files:**
- Read: `H:\ydxz\docs\superpowers\specs\2026-07-11-reference-ui-batch-a-design.md`
- Read: `H:\ydxz\docs\reference_ui_inventory.md`
- Reference: `H:\ydxz\captures\reference_ui\01_entry_full.jpg`
- Reference: `H:\ydxz\captures\reference_ui\03_entry_rewards.jpg`
- Reference: `H:\ydxz\captures\reference_ui\05_tutorial_drag_choice.jpg`
- Reference: `H:\ydxz\captures\reference_ui\07_combat_header_pause.jpg`
- Reference: `H:\ydxz\captures\reference_ui\08_reward_ladder.jpg`
- Reference: `H:\ydxz\captures\reference_ui\09_attribute_gate.jpg`
- Reference: `H:\ydxz\captures\reference_ui\12_exit_modal.jpg`
- Create: `H:\ydxz\art_review\ui_batch_a\ui_batch_a_overview_v1.png`

**Interfaces:**
- Consumes: approved UI component list and seven original-video reference crops.
- Produces: one review board containing the full visual language for later individual assets.

- [ ] **Step 1: Verify every reference and create the review directory**

Run a read-only existence check for the seven reference JPGs and create only `H:\ydxz\art_review\ui_batch_a\` if missing.

Expected: all seven inputs exist; no files under `H:\ydxz\engine` change.

- [ ] **Step 2: Generate one overview board with the built-in image tool**

Use case: `stylized-concept`.

Generate a professional mobile-game UI asset-board preview containing:

- parchment main panel and title ribbon;
- preview frame, chapter arrows, selected medallion;
- blue/pink reward tabs, reward-card frame, blue gem and treasure chest;
- orange-gold primary button states, red secondary button states;
- red return button and circular pause button;
- red default and cyan selected bottom tabs;
- repeatable golden reward-ladder base and purple rarity glow;
- purple/green/gold boost medallions;
- red debuff and blue buff flags;
- translucent orange settlement banner;
- parchment confirmation modal and dim-overlay sample.

Prompt constraints:

- original near-reference design, not a pixel copy;
- warm parchment, dark carved wood, red lacquer, orange-gold highlights, black-brown outlines;
- heavy readable silhouettes and consistent upper-left lighting;
- blank components with no letters, fake glyphs, numbers, logos, watermark, characters, or background scene;
- clean neutral presentation board with generous spacing and no overlaps;
- shippable 2D painted mobile-game UI quality, not concept-art scenery and not programmatic placeholders.

- [ ] **Step 3: Inspect and save the selected result**

Inspect the generated image for component coverage, style consistency, unwanted text, overlap, and missing states. Copy the selected built-in output from its generated-image path to:

```text
H:\ydxz\art_review\ui_batch_a\ui_batch_a_overview_v1.png
```

Expected: PNG exists in the workspace and contains every listed component family.

- [ ] **Step 4: Report without importing**

Return the saved path, the exact final prompt, tool mode (`built-in image_gen`), reference paths used, and any visible limitations. Do not modify Unity or generate individual cutouts in this task.
