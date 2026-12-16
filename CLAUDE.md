# Road for Head — Claude Code Project Guide

## Project Overview
- **Engine:** Unity `6000.6.5f1` (Unity 6), URP 2D (`Assets/Settings/Renderer2D.asset`), New Input System (`Assets/Settings/InputSystem_Actions.inputactions`).
- **Genre:** 2D gothic action-platformer vertical slice (24 rooms, 3 acts, 4 multi-phase bosses).
- **Art Standard:** `64 PPU` pixel art (`FilterMode.Point`, `Uncompressed`, `4096` max size, `y=0` foot pivot) + companion `*_normal.png` maps for URP 2D lighting.

## Repository Map
- `Assets/_Project/Scripts/Core/` — Game loop, camera, audio, input, VFX, combat helpers (19 scripts).
- `Assets/_Project/Scripts/Player/` — Player locomotion, combat, visuals, polish (5 scripts).
- `Assets/_Project/Scripts/World/` — Enemies, 4 bosses, hazards, bells/gates, checkpoints, props (53 scripts).
- `Assets/_Project/Scripts/Cutscene/` — Cutscene scripts (2 scripts).
- `Assets/_Project/Scripts/Editor/` — **Primary builders & importers:**
  - `PixelArtGenerator.cs` — Manifest-driven `.slices.txt` sprite importer + 88-frame / 15-state `PlayerAnimator` builder.
  - `MainSceneBuilder.cs` → calls `ShovelCampaignBuilder.cs` to construct the campaign scene.
  - `BuildScript.cs` — Build automation.
- `Assets/_Project/Art/Sprites/` — Sprite sheets (`.png`), matching `.slices.txt` manifests, and `*_normal.png` normal maps.
- `Assets/_Project/Art/Tiles/` — `ground_tiles.png` + `ground_tiles_normal.png`.

## Key Rules (Do Not Violate)
1. **Plan First:** For any non-trivial task touching >2 files, present a concise plan and wait for confirmation before editing.
2. **Never Edit `.meta` Files Manually:** Let Unity regenerate/preserve GUIDs; never delete or hand-edit `.meta` unless explicitly instructed.
3. **Manifest-Driven Sprites:** All animated sheets are sliced via `*.slices.txt` + `PixelArtGenerator.cs`. Never hardcode ad-hoc slicing without updating the manifest and keeping normal maps (`*_normal.png`) pixel-aligned.
4. **Editor-Only Dev Tools:** Any debug/teleport/cheat hotkeys MUST stay guarded inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
5. **No Blind Unity Scene Edits:** Prefer editing C# builders (`MainSceneBuilder.cs`, `ShovelCampaignBuilder.cs`) and scripts over hand-editing raw `.unity` YAML.
6. **Handoff Workflow:** When a root `HANDOFF.md` exists and the user references it, follow its exact file paths, pixel specs, and acceptance criteria.

## Verification Checklist Before Finishing a Task
- Ensure zero C# syntax/type errors and no unused dead code or stray `Debug.Log` spam.
- Keep `git diff` minimal and scoped strictly to the task.
- Summarize exact modified files and the Unity MenuItem (if any) the user needs to click (e.g., `RoadforHead/1b. Rebuild Player Sprites & Animator Only`).
