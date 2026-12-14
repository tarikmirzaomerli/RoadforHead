# Road for Head

A 2D dark-gothic action-platformer vertical-slice prototype built with **Unity 6 (URP 2D)** and **C#**, inspired by *Blasphemous*, *Shovel Knight*, and *Dead Cells*.

> **Project Status:** Playable vertical-slice prototype developed as a technical study in responsive 2D platformer feel, combat feedback, procedural level assembly, and 2D normal-mapped lighting.

---

## Core Gameplay & Technical Highlights

### Movement & Game Feel
* **Responsive Platforming ([`PlayerController.cs`](Assets/_Project/Scripts/Player/PlayerController.cs)):** Coyote time, jump buffering, variable jump height, apex hang-time gravity modulation, ledge corner correction, wall-slide, and wall-jump.
* **Defensive & Mobility Kit:** I-frame dodge roll/dash, timed parry window, dive slam, and Echo Tether grappling/traversal ([`EchoTether.cs`](Assets/_Project/Scripts/Player/EchoTether.cs)).
* **Combat Feedback ([`MeleeAndPogo.cs`](Assets/_Project/Scripts/Player/MeleeAndPogo.cs), [`HitStopManager.cs`](Assets/_Project/Scripts/Core/HitStopManager.cs), [`CombatFeel.cs`](Assets/_Project/Scripts/Core/CombatFeel.cs)):** 3-hit melee combo, downward aerial pogo bounce, charged slash wave, Echo Strike, hit-stop freeze frames, pure-white hit flash shader (`SpriteHitFlash2D.shader`), camera shake, and diegetic HUD feedback.

### World, Encounters & Audio
* **3-Act Campaign (24 Rooms):** Procedurally assembled campaign scene (`ShovelCampaignBuilder.cs`) featuring distinct biome lighting palettes (Courtyard, Sunken Catacombs, Clockwork Foundry, Crimson Eclipse Citadel), checkpoints, treasure chests, and opening/ending cutscenes.
* **4 Boss Encounters:**
  1. `BronzeBellwardenBoss` (Act 1)
  2. `ClockworkPendulumBoss` (Act 2)
  3. `ShadowThiefBoss`
  4. `MessengerEclipseBoss` (Act 3 Finale)
* **2D Normal-Mapped Pixel Art & URP 2D Lighting:** Sprite normal maps (`*_normal.png`) paired with URP 2D global/point lighting volumes.
* **Procedural Audio:** Runtime-generated retro SFX and gothic ambience (`RetroAudioGenerator.cs`, `GothicMusicManager.cs`) plus dual-backend input support (`GameInput.cs` supporting both Legacy Input Manager and Unity's new Input System).

---

## Controls

| Action | Keys / Mouse |
| :--- | :--- |
| **Move** | `A` / `D` or `Left` / `Right` Arrow |
| **Aim Up / Down (Pogo)** | `W` / `S` or `Up` / `Down` Arrow |
| **Jump / Wall Jump** | `Space` |
| **Attack / Hold to Charge** | `J`, `Z`, or `Left Click` |
| **Echo Tether** | `K`, `X`, or `Right Click` |
| **Dash / Dodge Roll** | `Left Shift` or `C` |
| **Parry** | `E` or `F` |
| **Interact** | `E`, `F`, `W`, or `Up` Arrow |
| **Echo Strike / Focus Heal** | `Q` (tap for Echo Strike, hold `Q` / `V` for Focus Heal) |
| **Skip Cutscene** | `Esc` or `Enter` |
| **Dev Act Teleport (Editor / Dev Builds only)** | `F1`–`F4` |

---

## Project Structure

```text
Assets/
├── Settings/                     # URP 2D renderer & lighting pipeline assets
└── _Project/
    ├── Art/                      # Sprites, 2D normal maps, shaders, animations
    ├── Audio/                    # Audio clips & assets
    ├── Scenes/
    │   └── MainScene.unity       # Main playable campaign scene
    └── Scripts/
        ├── Core/                 # Input, camera, hit-stop, VFX, audio, HUD, dev hotkeys
        ├── Cutscene/             # Opening & ending cutscene controllers
        ├── Editor/               # Campaign scene builders, art importer, Windows build script
        ├── Player/               # Movement, melee/pogo combat, Echo Tether
        └── World/                # Bosses, enemies, hazards, checkpoints, room transitions
```

---

## Getting Started (Unity Editor)

1. **Requirements:** Unity `6000.6.5f1` (Unity 6 with 2D URP).
2. Clone the repository and open the root folder in **Unity Hub**.
3. Open `Assets/_Project/Scenes/MainScene.unity` and press **Play**.
4. Optional Editor tooling under the top menu bar **`RoadforHead/`**:
   * `RoadforHead/2. Rebuild MainScene Only` — regenerates the campaign scene from code (`ShovelCampaignBuilder.cs`).
   * `RoadforHead/Build Windows (.exe)` — builds a standalone Windows executable into `Builds/Windows/`.

---

## Known Prototype Limitations

This repository is preserved honestly as an active prototype / learning milestone:
* **Visual Art Polish:** Some attack frames in `player_sheet.png` contain minor sprite-cell bleed, `boss_animated_hd64.png` has a visual style mismatch on its energy weapon, and `parallax_bg.png` mixes resolutions across layers.
* **Architecture Refactoring Backlog:** `PlayerController.cs` (~1,260 LOC) and `ShovelCampaignBuilder.cs` (~2,000 LOC) grew monotonically during rapid prototyping, and earlier scene builder iterations (`FullCampaignBuilder.cs`, `MainSceneBuilder.cs`) remain in `Scripts/Editor/` for reference. Splitting player states into a dedicated state machine and moving room definitions to ScriptableObjects would be the first architectural step before scaling further.

---

## License

MIT License — feel free to inspect the movement, combat feel, and URP 2D lighting scripts for learning purposes.
