# Bridge Defense V1 Design

## Goal
Build a playable Unity 2D first version inspired by the recording's bridge-defense/running-gate mode: entry screen, one complete stage, drag control, gates, squad growth, auto combat, boss, and result screen.

## Scope
- One vertical 9:16 playable round in `E:\ydxz\engine`.
- Runtime-generated original art that references the source recording's broad visual language: cute exaggerated soldiers, wooden bridge, blue/red stat gates, green enemies, large boss, big damage numbers, parchment-like UI.
- No direct copy of the original game's names, logos, exact characters, icons, fonts, screenshots, or trademarked copy.
- Use the original recording only as style/gameplay reference.

## Player Experience
1. The player sees a parchment-style entry panel named `桥头防线`.
2. The player presses `挑战`.
3. A vertical wooden bridge stage starts.
4. The squad auto-advances visually while the player drags horizontally.
5. The squad passes positive and negative gates that adjust `人数` and `攻击`.
6. The squad fights enemy formations and a boss automatically.
7. Big damage numbers, hit flashes, and upgrade colors provide feedback.
8. The result panel appears with victory or defeat and a replay button.

## Systems
- `BridgeDefenseGame`: single runtime controller for V1. It owns state, input, procedural art, UI, level spawning, combat, and result flow.
- Procedural 2D art: textures and simple layered shapes are generated in C# at startup so the project has no external asset dependency.
- UI: uGUI canvas with entry, HUD, pause/exit overlay, floating delta banner, and result panel.
- Level data: hard-coded V1 sequence of gates, enemy packs, treasure/chest beats, and boss.

## Numeric Model
- Start: `count = 6`, `attack = 12`.
- Gates modify count and attack with additive, subtractive, and multiplicative operations.
- Visible units capped around 90 while real count can grow higher.
- Damage per tick uses visible unit samples plus attack, then presents compressed big-number text.
- Boss health uses a large value tuned for a complete 60-90 second round.

## Acceptance
- Unity compiles without errors.
- Play mode starts on entry page.
- Challenge enters the stage.
- Mouse/touch drag moves the squad left and right.
- At least 10 gates/events occur.
- Enemy packs and boss can be defeated.
- A complete round reaches a result screen.

