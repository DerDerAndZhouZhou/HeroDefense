# 守桥大战完整场景效果图 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 先制作并验收 8 张统一风格的 9:16 完整游戏效果图，再进入任何单件 UI/美术资源拆分。

**Architecture:** 先以桥面双路常规战斗图作为视觉母版，锁定镜头、桥宽、角色比例、光照、材质和 HUD 安全区；其余 7 张均把母版作为风格与几何参考。图像生成阶段不依赖模型生成中文，最终评审图通过本地合成器加入准确文字并统一裁切为 1080×1920。

**Tech Stack:** 内置 `image_gen`、本地 `view_image`、Python 3 + Pillow 文本/裁切合成、PowerShell `Get-FileHash`、Markdown 评审清单。

## Global Constraints

- 目标为微信/抖音竖屏小游戏完整截图，最终评审尺寸固定 1080×1920。
- 仅输出到 `H:\ydxz\art_review\scene_concepts\v1`，不得写入 `H:\ydxz\engine\Assets`。
- 一张独立场景使用一次独立 `image_gen` 调用；不得用一张拼板代替 8 张最终场景。
- 参考图只用于构图、比例、色彩、材质、轮廓和表现密度；不得复制商标、角色、图标、标题或原始像素。
- 所有场景使用原创《守桥大战》角色与资产；不得出现对标游戏名称。
- 图像生成阶段禁止中文、英文、数字、伪文字、乱码和水印；保留干净 UI 安全区，准确文字由本地合成器后加。
- 统一视觉语言：暖色羊皮纸、深色雕花木材、红漆、橙金高光、蓝色正向 Buff、粗深色轮廓、手绘 2D/2.5D 商业手游质感。
- 统一镜头：加宽的竖向桥体贯穿画面并约占画布宽度 84%，玩家位于底部公共宽路；桥面约在画面中段才出现中央分流并形成远端左右支路，威胁从上方进入；入口/结算页沿用同一材质体系。
- 不拆透明单件，不生成 SpriteAtlas，不创建 Prefab，不修改功能代码。
- 当前工作区不是 Git 仓库；不得擅自初始化。每个任务以版本化文件名、SHA256 和 manifest 记录代替 commit。

---

## Reference Roles

- `H:\ydxz\captures\scene_change_contact_sheet.jpg`：原始录播的竖屏桥面构图、角色/目标比例和表现密度参考。
- `H:\ydxz\captures\reference_ui\reference_ui_contact_sheet.jpg`：入口、HUD、Buff 门、结果弹窗的层级和材质参考。
- `H:\ydxz\captures\reference_ui\01_entry_full.jpg`：入口页信息架构参考。
- `H:\ydxz\captures\reference_ui\07_combat_header_pause.jpg`：对局 HUD 安全区参考。
- `H:\ydxz\captures\reference_ui\09_attribute_gate.jpg`：Buff 门轮廓、颜色和数值区域参考。
- `H:\ydxz\captures\reference_ui\12_exit_modal.jpg`：结算面板材质参考。
- `H:\ydxz\art_review\ui_batch_a\ui_batch_a_overview_v1.png`：已批准方向中的颜色、按钮、木框和羊皮纸材质参考；不作为布局母版。

## Shared Image Prompt

每张场景提示词必须包含以下基础段，并追加各任务的场景差异段：

```text
Use case: stylized-concept
Asset type: full-screen 9:16 portrait mobile-game screenshot concept for art-direction approval
Primary request: Create an original, production-quality full gameplay keyframe for the Chinese mobile mini-game Guard Bridge Battle. Match the supplied references in overall polish, readable hierarchy, warm parchment and carved-wood material language, chunky dark outlines, orange-gold highlights, saturated blue positive effects, and dense but readable casual-game presentation, while redesigning every character, ornament, icon, bridge detail, and silhouette so no protected asset is copied.
Input images: Image 1 is a reference-only contact sheet for vertical bridge composition, depth, gameplay scale, and effect density. Image 2 is a reference-only UI contact sheet for hierarchy and materials. Image 3, when supplied, is the approved Guard Bridge Battle master scene and must be followed for camera, bridge width, player scale, lighting direction, outlines, and palette.
Style/medium: premium hand-painted 2D/2.5D Chinese casual mobile-game art, crisp production rendering, strong readable silhouettes, controlled texture, commercially polished.
Composition/framing: strict tall 9:16 portrait composition with all critical gameplay and UI elements inside the central safe area; the foreground from the player to roughly mid-screen is one uninterrupted wide bridge, and only beyond that split line does a central divider create left and right branches; leave clear top HUD and bottom interaction zones; no cropped subject.
Lighting/mood: warm upper-left key light, cool purple-blue atmospheric depth beyond the bridge, energetic and readable rather than dark or realistic.
Constraints: complete game-screen composition including world, characters, VFX, HUD frames, and UI plates. Keep every text-bearing plate blank for accurate local typography. No Chinese characters, English letters, numbers, pseudo-text, fake glyphs, runes, logo, trademark, watermark, cursor, or copied character. No landscape aspect ratio, no split-screen, no inventory-board layout, no isolated asset sheet.
```

### Task 1: Reference inspection and style bible

**Files:**
- Create: `H:\ydxz\art_review\scene_concepts\v1\00_style_bible_v1.md`
- Create: `H:\ydxz\art_review\scene_concepts\v1\manifest_v1.md`

**Interfaces:**
- Consumes: the seven reference files listed in `Reference Roles`.
- Produces: a fixed visual contract used verbatim by Tasks 3-10.

- [ ] **Step 1: Inspect all reference images**

Use `view_image` on the contact sheets and individual entry/HUD/gate/modal frames. Record only composition, palette, material, outline, lighting, UI safe area and effect density; do not treat protected motifs as reusable assets.

- [ ] **Step 2: Write the visual contract**

Write these exact locked values into `00_style_bible_v1.md`:

```markdown
# 守桥大战场景视觉规范 V1
- Canvas: 1080×1920 portrait review output
- Camera: elevated three-quarter view, vertical bridge, player anchored near y=1580
- Bridge: one shared foreground road, total width about 84% of canvas; a clear Y/median split begins around y=1040, and only the upper half contains left/right functional branches
- Player scale: body height about 8% of canvas
- Normal enemy scale: 6%~8%; Boss: 18%~24%
- UI safe area: top 120px, bottom 120px; no critical control in outer 54px
- Key light: upper left; world depth: cool purple-blue; rewards: orange-gold/blue
- Materials: warm parchment, carved dark walnut, red lacquer, brass trim
- Outline: dark brown-black, consistently thick and readable at phone size
- Text: never generated by image model; overlay locally with Microsoft YaHei review font
- Forbidden: level/chapter/wave labels, fake text, copied logos/characters/icons
- Player facing: always straight toward screen top while moving horizontally
- Projectile direction: fixed vertical parallel lines; never homing, diagonal, curved, or target-facing
```

- [ ] **Step 3: Initialize manifest headings**

```markdown
# 守桥大战完整场景效果图 V1
| ID | Scene | File | Prompt version | Size | SHA256 | QA | Notes |
|---|---|---|---|---|---|---|---|
```

- [ ] **Step 4: Verify files**

Run:

```powershell
Get-Item 'H:\ydxz\art_review\scene_concepts\v1\00_style_bible_v1.md', 'H:\ydxz\art_review\scene_concepts\v1\manifest_v1.md'
```

Expected: both files exist and are non-empty.

### Task 2: Accurate 1080×1920 review compositor

**Files:**
- Create: `H:\ydxz\tools\compose_scene_concept.py`
- Test: `H:\ydxz\art_review\scene_concepts\v1\_compositor_smoke.png`

**Interfaces:**
- Consumes: `--input`, `--output`, `--scene` where scene is `entry|rope|bridge|reward|gate|boss|victory|failure`.
- Produces: centered 9:16 crop at 1080×1920 with exact Chinese review copy.

- [ ] **Step 1: Write the compositor**

Create the file with this complete content:

```python
from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


CANVAS = (1080, 1920)
FONT_CANDIDATES = (
    Path(r"C:\Windows\Fonts\msyh.ttc"),
    Path(r"C:\Windows\Fonts\simhei.ttf"),
)
SCENE_TEXT = {
    "entry": [(540, 180, "守桥大战", 72), (300, 470, "挑战次数 12", 36), (780, 470, "通关次数 5", 36), (540, 1660, "挑战", 58)],
    "rope": [(210, 135, "攻击 10", 34), (870, 135, "射速 4.0", 34)],
    "bridge": [(210, 135, "攻击 18", 34), (870, 135, "射速 4.8", 34)],
    "reward": [(540, 410, "获得 强化弹芯", 38)],
    "gate": [(760, 610, "攻击 +18", 46)],
    "boss": [(540, 140, "终局首领", 42)],
    "victory": [(540, 690, "通关", 72), (540, 825, "通关次数 6", 38), (540, 1440, "再次挑战", 52)],
    "failure": [(540, 690, "挑战失败", 68), (540, 825, "挑战次数 13", 38), (540, 1440, "再次挑战", 52), (540, 1585, "返回", 42)],
}


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--scene", required=True, choices=sorted(SCENE_TEXT))
    return parser.parse_args()


def load_font(size: int) -> ImageFont.FreeTypeFont:
    for candidate in FONT_CANDIDATES:
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size=size)
    raise FileNotFoundError("Microsoft YaHei or SimHei was not found in C:\\Windows\\Fonts")


def aspect_fill(image: Image.Image) -> Image.Image:
    target_w, target_h = CANVAS
    scale = max(target_w / image.width, target_h / image.height)
    resized = image.resize(
        (round(image.width * scale), round(image.height * scale)),
        Image.Resampling.LANCZOS,
    )
    left = (resized.width - target_w) // 2
    top = (resized.height - target_h) // 2
    return resized.crop((left, top, left + target_w, top + target_h))


def draw_centered_text(
    draw: ImageDraw.ImageDraw,
    x: int,
    y: int,
    value: str,
    size: int,
) -> None:
    font = load_font(size)
    stroke = max(2, size // 14)
    bounds = draw.textbbox((0, 0), value, font=font, stroke_width=stroke)
    width = bounds[2] - bounds[0]
    height = bounds[3] - bounds[1]
    draw.text(
        (x - width / 2, y - height / 2 - bounds[1]),
        value,
        font=font,
        fill=(255, 244, 213, 255),
        stroke_width=stroke,
        stroke_fill=(67, 33, 20, 255),
    )


def main() -> None:
    args = parse_args()
    source = Image.open(args.input).convert("RGBA")
    canvas = aspect_fill(source)
    draw = ImageDraw.Draw(canvas)
    for x, y, value, size in SCENE_TEXT[args.scene]:
        draw_centered_text(draw, x, y, value, size)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    canvas.convert("RGB").save(args.output, format="PNG", optimize=True)
    with Image.open(args.output) as check:
        if check.size != CANVAS:
            raise RuntimeError(f"Unexpected output size: {check.size}")


if __name__ == "__main__":
    main()
```

Each tuple is centered at `(x, y)`. The script draws warm cream text with a dark-brown stroke and never adds opaque rectangles, so generated UI plates remain visible.

- [ ] **Step 2: Run a smoke test**

Run the compositor against `H:\ydxz\art_review\ui_batch_a\ui_batch_a_overview_v1.png` using scene `entry`.

Expected: `_compositor_smoke.png` is exactly 1080×1920 and contains the four exact entry strings without clipping.

- [ ] **Step 3: Inspect and remove the smoke artifact after verification**

Use `view_image` to confirm crop and text; delete only `_compositor_smoke.png` after successful verification. Preserve the compositor script.

### Task 3: Generate the bridge-combat master scene first

**Files:**
- Create source: `H:\ydxz\art_review\scene_concepts\v1\02_bridge_combat_source_v1.png`
- Create review: `H:\ydxz\art_review\scene_concepts\v1\02_bridge_combat_review_v1.png`

**Interfaces:**
- Consumes: Shared Image Prompt + gameplay/UI references.
- Produces: the only visual master allowed as Image 3 for later scenes.

- [ ] **Step 1: Generate one portrait master image**

Append this exact scene block to the Shared Image Prompt:

```text
Scene/backdrop: a monumental extra-wide suspended wooden bridge over a cool purple-blue abyss, occupying about 84% of the portrait canvas. From the hero through the lower-middle foreground it is one continuous wide road with no central divider. Around the upper edge of the marked lower-middle zone, approximately y=1040 on the 1080×1920 review canvas, the bridge begins a clear Y/median split into two spacious parallel functional branches.
Subject: one original compact hero near the bottom of the shared road, able to move horizontally while always facing straight toward the top of the screen. Every projectile must leave the weapon vertically upward in parallel straight lines; no homing, diagonal aiming, curved trajectory, target-facing rotation, or lane-angled shot. Beyond the split only, the left branch contains the entire stationary wooden-and-metal obstacle queue: every obstacle, health bar, reward prop and fragment stays fully above the fork and inside the left branch, with nothing protruding into the shared road. The right branch contains only small original cartoon undead in clear horizontal formation: exactly four small monsters per row, at least two readable rows, evenly spaced and small enough to fit without overlap. Remove every oversized elite, commander, miniboss or single large monster from this regular-combat scene. Bosses are reserved for the separate finale scene and appear one per row. Show the tradeoff clearly while preserving the shared foreground road.
UI composition: compact blank attack and fire-rate plaques at the top, circular pause button at upper right, subtle left/right touch zones at the bottom, no level or wave display.
VFX: readable yellow-orange projectile streaks, small impacts, restrained reward glow; no giant opaque beam hiding targets.
```

Use built-in `image_gen`, with the gameplay contact sheet and UI contact sheet as reference images. Make exactly one image call.

- [ ] **Step 2: Save the generated source non-destructively**

Copy the selected built-in output to `02_bridge_combat_source_v1.png`. Do not overwrite another version.

- [ ] **Step 3: Compose exact UI text**

Run:

```powershell
python 'H:\ydxz\tools\compose_scene_concept.py' --input 'H:\ydxz\art_review\scene_concepts\v1\02_bridge_combat_source_v1.png' --output 'H:\ydxz\art_review\scene_concepts\v1\02_bridge_combat_review_v1.png' --scene bridge
```

Expected: output is 1080×1920 with exact `攻击 18` and `射速 4.8` text.

- [ ] **Step 4: Visual QA**

Use `view_image`. Pass only if: portrait; bridge occupies about 84% of canvas width; lower foreground is one uninterrupted road; the divider begins only near mid-screen; upper left/right branches are spacious and readable; every obstacle/reward object stays entirely above the fork inside the left branch; the regular right branch contains exactly four small monsters per row and no oversized single monster; player at bottom; bullets originate from the player and remain vertical/parallel; no homing or diagonal shots; no fake text; no copied logo; UI does not cover gameplay. If one requirement fails, issue one targeted `image_gen` revision with a new versioned source/review filename; never overwrite an earlier version.

- [ ] **Step 5: Record checkpoint**

Run `Get-FileHash -Algorithm SHA256` on source and review images and add the review image row to `manifest_v1.md` with QA status `MASTER_REVIEW`.

### Task 4: User approval checkpoint for the visual master

**Files:**
- Review: `H:\ydxz\art_review\scene_concepts\v1\02_bridge_combat_review_v1.png`

**Interfaces:**
- Consumes: Task 3 review output.
- Produces: written user approval or a single targeted revision request.

- [ ] **Step 1: Present the master inline**

Show `02_bridge_combat_review_v1.png` to the user before generating the other seven scenes.

- [ ] **Step 2: Stop for approval**

Do not proceed to Task 5 until the user approves the bridge width, camera, character scale, palette, rendering quality and UI density. If rejected, revise only the named problems and repeat Task 3 QA.

### Task 5: Generate the dual-rope descent scene

**Files:**
- Create: `01_rope_descent_source_v1.png`
- Create: `01_rope_descent_review_v1.png`

**Interfaces:**
- Consumes: approved bridge master as Image 3.
- Produces: a visually consistent rope-stage screenshot.

- [ ] **Step 1: Generate with the approved master**

Append:

```text
Scene/backdrop: high above the same approved bridge, looking downward along two parallel heavy ropes toward a single wide bridge landing area; the left/right bridge branches begin farther ahead beyond the landing, matching the approved master geometry.
Subject: the same original hero sliding downward on one rope while mid-switching toward the other. Place three readable rows of paired positive Buff medallions along the ropes, with one collected medallion emitting a blue-gold trail. The destination bridge must match the approved master geometry.
UI composition: blank top attack/fire-rate plaques, small pause button, subtle left/right touch zones; no chapter, level, wave, enemy, or result panel.
VFX: wind streaks and rope friction sparks kept clear of Buff silhouettes.
```

Use the bridge master plus original gameplay/UI references. Make one `image_gen` call, save source, compose with scene `rope`, inspect, version on revision, hash and record.

### Task 6: Generate the left-lane obstacle reward scene

**Files:**
- Create: `03_left_reward_source_v1.png`
- Create: `03_left_reward_review_v1.png`

**Interfaces:**
- Consumes: approved bridge master.
- Produces: obstacle destruction, item flight and queue movement keyframe.

- [ ] **Step 1: Generate the reward-action keyframe**

Append:

```text
Scene/backdrop: the approved bridge and camera, same two-lane geometry.
Subject: the same hero currently in the left lane. The front left obstacle is visibly breaking into controlled wooden-and-metal fragments; a bright original upgrade item arcs from the broken obstacle toward the hero; the next obstacle behind is sliding forward into the front slot. The right lane remains visible with distant pressure but no dominant gate.
UI composition: same HUD frames and pause control as master. Include a clean blank reward toast plate near the upper middle without covering targets.
VFX: gold-blue reward trail, compact impact burst, readable fragments, no screen-filling explosion.
```

Generate once, save source, compose with scene `reward`, inspect, version on revision, hash and record.

### Task 7: Generate the blocking Buff-gate scene

**Files:**
- Create: `04_buff_gate_source_v1.png`
- Create: `04_buff_gate_review_v1.png`

**Interfaces:**
- Consumes: approved bridge master.
- Produces: the exact approved GatePending → GateCharging visual rule.

- [ ] **Step 1: Generate the gate keyframe**

Append:

```text
Scene/backdrop: the approved bridge and camera. The right lane has been naturally cleared of monsters and no new monsters are spawning.
Subject: the same hero stands in the right lane and fires directly into one substantial blue-and-gold Buff gate moving toward the player. Every projectile visibly terminates on the gate surface with small count-up impacts; absolutely no projectile passes through. Keep the space behind the gate empty to communicate the safe reward window. The gate has one large blank numeric plate suitable for the exact overlay.
UI composition: same gameplay HUD and pause control; no level or wave display.
VFX: multiple compact blue-gold impact ticks and a growing aura proportional to charge; gate remains solid, readable and not damaged.
```

Generate once, save source, compose with scene `gate`, inspect specifically for no enemies and no penetrating projectile, version on revision, hash and record.

### Task 8: Generate the terminal Boss scene

**Files:**
- Create: `05_final_boss_source_v1.png`
- Create: `05_final_boss_review_v1.png`

**Interfaces:**
- Consumes: approved bridge master.
- Produces: terminal event screenshot with no level semantics.

- [ ] **Step 1: Generate the Boss keyframe**

Append:

```text
Scene/backdrop: the approved bridge at its most dramatic atmospheric depth, with the same geometry and camera.
Subject: one original large bridge-corrupted guardian Boss occupying the upper bridge, visually 18% to 24% of canvas height, moving toward the same hero. The Boss formation is exactly one Boss in its row, centered and never duplicated; show a single wide blank Boss health frame at the top and upgraded projectile streams from the hero. No normal monster should share or overlap the Boss row.
UI composition: same attack/fire-rate plaques and pause control; one blank terminal-boss title plate, no stage or level number.
VFX: stronger orange-gold projectiles, blue reward remnants from acquired Buffs, controlled red danger glow near the Boss path.
```

Generate once, save source, compose with scene `boss`, inspect, version on revision, hash and record.

### Task 9: Generate the entry screen

**Files:**
- Create: `00_entry_source_v1.png`
- Create: `00_entry_review_v1.png`

**Interfaces:**
- Consumes: approved bridge master for world palette plus entry/UI references.
- Produces: the only game entry; no chapter selector.

- [ ] **Step 1: Generate the entry keyframe**

Append:

```text
Scene/backdrop: a softly blurred view of the approved suspended bridge world, preserving its purple-blue depth and warm wooden materials.
Subject: one large warm-parchment main panel framed by original carved dark wood and brass, one compact bridge preview window, two balanced record plaques, one large orange-gold primary action button, and small reward icons. The hierarchy must clearly communicate a single repeatable game mode.
UI composition: blank title ribbon, blank challenge-count and clear-count plaques, blank challenge button. Absolutely no chapter arrows, level number, stage selector, daily-attempt countdown, bottom navigation, or secondary game-mode tab.
```

Generate once, save source, compose with scene `entry`, inspect exact single-mode hierarchy, version on revision, hash and record.

### Task 10: Generate victory and failure result scenes

**Files:**
- Create: `06_victory_source_v1.png`
- Create: `06_victory_review_v1.png`
- Create: `07_failure_source_v1.png`
- Create: `07_failure_review_v1.png`

**Interfaces:**
- Consumes: approved bridge master and modal reference.
- Produces: two result variants sharing identical panel geometry.

- [ ] **Step 1: Generate victory**

Append:

```text
Scene/backdrop: the approved bridge world after battle with warm sunrise-gold light and restrained celebratory particles.
Subject: the same hero in a clear victory pose behind one large centered parchment-and-wood result panel. Include one reward row, one record plaque and one large orange-gold replay button. Keep panel geometry reusable for the failure variant.
UI composition: all text areas blank; no next-level button, chapter number, stars, or stage progression map.
```

Generate once and compose with scene `victory`.

- [ ] **Step 2: Generate failure using the victory panel as geometry reference**

Append:

```text
Scene/backdrop: the same approved bridge world with cooler desaturated lighting and a restrained red danger haze.
Subject: the same hero defeated but not graphic, behind the same-sized parchment-and-wood result panel. Include one record plaque, one red-orange replay button and one smaller return button. Preserve the victory panel geometry and overall visual identity.
UI composition: all text areas blank; no level number, stage loss, countdown, or unrelated navigation.
```

Generate in a separate `image_gen` call and compose with scene `failure`.

- [ ] **Step 3: QA both variants**

Inspect that panel geometry matches, text is exact after composition, victory/failure moods differ without becoming different art styles, and no next-level language appears. Hash and record both.

### Task 11: Contact sheet and final review package

**Files:**
- Create: `H:\ydxz\art_review\scene_concepts\v1\scene_concepts_contact_sheet_v1.png`
- Modify: `H:\ydxz\art_review\scene_concepts\v1\manifest_v1.md`

**Interfaces:**
- Consumes: all eight approved/review-version PNGs.
- Produces: one inventory view and complete audit trail before any asset decomposition.

- [ ] **Step 1: Validate deliverable count and dimensions**

Expected review files:

```text
00_entry_review_v1.png
01_rope_descent_review_v1.png
02_bridge_combat_review_v1.png
03_left_reward_review_v1.png
04_buff_gate_review_v1.png
05_final_boss_review_v1.png
06_victory_review_v1.png
07_failure_review_v1.png
```

All must be 1080×1920 RGB/RGBA PNG and contain no fake text.

- [ ] **Step 2: Create a labeled 4×2 contact sheet**

Use only the eight review images, fit each into an equal portrait cell without distortion, label cells outside the screenshot bounds with `ENTRY/ROPE/BRIDGE/REWARD/GATE/BOSS/VICTORY/FAILURE`, and save as `scene_concepts_contact_sheet_v1.png`.

- [ ] **Step 3: Complete manifest**

For each scene record the selected filename, exact prompt version, dimensions, SHA256, visual QA result and known limitations. Include the built-in `image_gen` mode and every reference path used.

- [ ] **Step 4: Stop before decomposition**

Present individual images and contact sheet to the user. Do not start transparent cutouts, UI slices, sprites, Unity import or Prefab work until the user explicitly approves or revises each scene.
