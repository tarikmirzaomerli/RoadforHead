---
name: unity-sprite-pipeline
description: Use when importing, slicing, cleaning, replacing, or animating 2D pixel-art sprite sheets and URP 2D normal maps in Road for Head (Unity 6, 64 PPU, .slices.txt manifests).
---

# Unity Sprite & Animation Pipeline (Road for Head)

Follow this exact pipeline whenever updating, cleaning, or integrating 2D sprite sheets or animations in `D:\UnityGames\RoadforHead`.

## 1. Core Asset Standards
- **Pixels Per Unit (PPU):** `64` (`PixelArtGenerator.PPU = 64`).
- **Filtering:** `FilterMode.Point` for all characters, enemies, bosses, tiles, and solid props. Use `FilterMode.Bilinear` **only** for soft glow/VFX (`vfx_*`, `statue_aura`, `god_ray`).
- **Compression & Size:** `Uncompressed`, `MaxTextureSize = 4096`, RGBA32, zero semi-transparent halo pixels around crisp pixel edges.
- **Foot Grounding / Pivot:** Grounded characters and statues use bottom-center pivot `(0.5, 0.0)` with exact `y=0` foot alignment inside each slice cell so sprites never bob vertically between frames.

## 2. Manifest-Driven Slicing (`.slices.txt`)
- Every multi-frame sheet in `Assets/_Project/Art/Sprites/` has a matching `<sheet_name>.slices.txt` imported by `PixelArtGenerator.ImportFromManifest(...)`.
- Before modifying or replacing any PNG sheet:
  1. Read its corresponding `.slices.txt` to verify exact image dimensions, cell rects, sprite names, and pivots.
  2. Never rename sprite keys referenced by `ShovelCampaignBuilder.cs`, `MainSceneBuilder.cs`, or boss/enemy scripts (`AshKnightEnemy`, `BellWraithEnemy`, `ShadowThiefBoss`, `BronzeBellwardenBoss`, `ClockworkPendulumBoss`, `MessengerEclipseBoss`) without updating every C# reference.

## 3. Normal Map Synchronization (URP 2D Lighting)
- If a sprite sheet has a companion `*_normal.png` (e.g., `player_sheet_normal.png`, `enemies_animated_hd64_normal.png`, `v7_bosses_and_enemies_hd64_normal.png`, `bg_props_normal.png`, `ground_tiles_normal.png`):
  - The normal map MUST match the diffuse PNG's **exact pixel resolution and alpha mask** (transparent diffuse pixel → neutral/transparent normal pixel; no stray frame bleed).
  - Verify alignment programmatically with Python (`PIL` / `numpy`) whenever generating or editing frames.

## 4. Python Preprocessing & QA Checklist (Before Unity Import)
When writing or running a Python sprite processing script (e.g., cleaning AI/raw frames into a sheet):
1. **No Frame Bleed:** Verify 0 non-transparent pixels cross into neighboring slice cells.
2. **Consistent Pixel Grid:** Downscale using `Image.NEAREST` (never bilinear/bicubic) to avoid "mixels" (inconsistent pixel sizes).
3. **Alpha Cleanup:** Strip near-zero alpha halo pixels (`alpha < threshold -> 0`) on hard pixel edges.
4. **Visual Contact Sheet:** Save a quick verification preview image (outside `Assets/`, e.g., in `Temp/` or ignored folder) when altering animation frames so changes can be sanity-checked.

## 5. Required Unity Editor Refresh Step
After updating sheets, manifests, or `PixelArtGenerator.cs`, always tell the user which menu item to run in Unity:
- Player sheet / clips only: `RoadforHead/1b. Rebuild Player Sprites & Animator Only`
- All sheets / tiles / animator: `RoadforHead/1. Import All Studio Blasphemous Art & Rebuild Animator`
