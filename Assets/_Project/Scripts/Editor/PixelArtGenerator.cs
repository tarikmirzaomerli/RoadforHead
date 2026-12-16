using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;
using RoadforHead.Core;

namespace RoadforHead.EditorTools
{
    /// <summary>
    /// Phase 4.5 Studio Blasphemous HD Art Importer & Fluid Animator Builder (64 PPU).
    /// Imports and slices all hand-crafted 64-PPU zero-halo Blasphemous PNG sprite sheets via .slices.txt manifests
    /// (preserving exact y=0 foot grounding, 4096 max texture size, Uncompressed quality), imports painterly VFX textures
    /// & audio WAVs, builds 64x64 Tile assets, and compiles the silky-smooth 88-frame 15-state PlayerAnimator.
    /// </summary>
    public static class PixelArtGenerator
    {
        public const int PPU = 64;
        public const string ArtSpritesRoot = "Assets/_Project/Art/Sprites";
        public const string ArtTilesRoot = "Assets/_Project/Art/Tiles";
        public const string AudioRoot = "Assets/_Project/Audio";
        public const string AnimRoot = "Assets/_Project/Art/Sprites/Animations";

        [MenuItem("RoadforHead/1. Import All Studio Blasphemous Art & Rebuild Animator")]
        public static void GenerateAllAssets()
        {
            EnsureDirectories();

            // 1. Import all hand-crafted Blasphemous PNGs at 64 PPU with 4096 max size & Uncompressed quality!
            ImportFromManifest($"{ArtSpritesRoot}/player_sheet.png", $"{ArtSpritesRoot}/player_sheet.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/resonance_bell.png", $"{ArtSpritesRoot}/resonance_bell.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/resonance_gate.png", $"{ArtSpritesRoot}/resonance_gate.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/banners.png", $"{ArtSpritesRoot}/banners.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/training_dummy.png", $"{ArtSpritesRoot}/training_dummy.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/villager_sheet.png", $"{ArtSpritesRoot}/villager_sheet.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/shadow_thief.png", $"{ArtSpritesRoot}/shadow_thief.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/beetle_enemy.png", $"{ArtSpritesRoot}/beetle_enemy.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/lantern_moth.png", $"{ArtSpritesRoot}/lantern_moth.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/fx_and_props.png", $"{ArtSpritesRoot}/fx_and_props.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/bg_props.png", $"{ArtSpritesRoot}/bg_props.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/phase4_entities.png", $"{ArtSpritesRoot}/phase4_entities.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/phase5_entities.png", $"{ArtSpritesRoot}/phase5_entities.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/fg_environment_hd64.png", $"{ArtSpritesRoot}/fg_environment_hd64.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/enemies_animated_hd64.png", $"{ArtSpritesRoot}/enemies_animated_hd64.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/enemies_v2_hd64.png", $"{ArtSpritesRoot}/enemies_v2_hd64.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/boss_animated_hd64.png", $"{ArtSpritesRoot}/boss_animated_hd64.slices.txt");
            ImportFromManifest($"{ArtSpritesRoot}/replaced_props_v10.png", $"{ArtSpritesRoot}/replaced_props_v10.slices.txt");

            ConfigureSingleSpriteImporter($"{ArtSpritesRoot}/giant_statue_intact.png", new Vector2(0.5f, 0f), FilterMode.Point);
            ConfigureSingleSpriteImporter($"{ArtSpritesRoot}/giant_statue_headless.png", new Vector2(0.5f, 0f), FilterMode.Point);
            ConfigureSingleSpriteImporter($"{ArtSpritesRoot}/statue_head.png", new Vector2(0.5f, 0.5f), FilterMode.Point);
            ConfigureSingleSpriteImporter($"{ArtSpritesRoot}/statue_aura.png", new Vector2(0.5f, 0.5f), FilterMode.Bilinear);
            ConfigureSingleSpriteImporter($"{ArtSpritesRoot}/god_ray.png", new Vector2(0.5f, 1f), FilterMode.Bilinear);

            // Painterly 64-PPU Blasphemous VFX textures (smooth bilinear for glowing embers, wisps & shockwaves!)
            ConfigureSingleSpriteImporter($"{ArtSpritesRoot}/vfx_spark.png", new Vector2(0.5f, 0.5f), FilterMode.Bilinear);
            ConfigureSingleSpriteImporter($"{ArtSpritesRoot}/vfx_smoke.png", new Vector2(0.5f, 0.5f), FilterMode.Bilinear);
            ConfigureSingleSpriteImporter($"{ArtSpritesRoot}/vfx_ring.png", new Vector2(0.5f, 0.5f), FilterMode.Bilinear);
            ConfigureSingleSpriteImporter($"{ArtSpritesRoot}/vfx_vignette.png", new Vector2(0.5f, 0.5f), FilterMode.Bilinear);

            ImportGroundTiles64x64();
            ImportParallaxHD();
            ImportGrassAndHints();

            GenerateProceduralAudioAssets();

            AssetDatabase.Refresh();

            BuildTileAssets();
            BuildPlayerAnimatorController15();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PixelArtGenerator] All studio Blasphemous 64-PPU HD zero-halo sprites, 88-frame fluid animations, VFX & tiles imported cleanly!");
        }

        [MenuItem("RoadforHead/1b. Rebuild Player Sprites & Animator Only")]
        public static void ImportPlayerAndRebuildAnimator()
        {
            EnsureDirectories();
            ImportFromManifest($"{ArtSpritesRoot}/player_sheet.png", $"{ArtSpritesRoot}/player_sheet.slices.txt");
            AssetDatabase.Refresh();
            BuildPlayerAnimatorController15();
            AssetDatabase.SaveAssets();
            Debug.Log("[PixelArtGenerator] Studio hero player_sheet.png + 26 clips + PlayerAnimator rebuilt cleanly!");
        }

        public static void EnsureDirectories()
        {
            string[] folders =
            {
                "Assets/_Project", "Assets/_Project/Scripts",
                "Assets/_Project/Scripts/Core", "Assets/_Project/Scripts/Player",
                "Assets/_Project/Scripts/World", "Assets/_Project/Scripts/Cutscene",
                "Assets/_Project/Scripts/Editor", "Assets/_Project/Art",
                ArtSpritesRoot, AnimRoot, ArtTilesRoot, AudioRoot, "Assets/_Project/Scenes"
            };
            foreach (string folder in folders)
            {
                string abs = ToAbsolutePath(folder);
                if (!Directory.Exists(abs)) Directory.CreateDirectory(abs);
            }
        }

        private static void ImportFromManifest(string pngAssetPath, string manifestAssetPath)
        {
            string manifestAbs = ToAbsolutePath(manifestAssetPath);
            if (!File.Exists(manifestAbs))
            {
                Debug.LogWarning($"[PixelArtGenerator] Manifest not found: {manifestAssetPath}");
                return;
            }

            var rects = new List<SpriteRect>();
            foreach (string rawLine in File.ReadAllLines(manifestAbs))
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;
                string[] p = line.Split(',');
                if (p.Length < 7) continue;

                string name = p[0].Trim();
                float x = float.Parse(p[1], CultureInfo.InvariantCulture);
                float y = float.Parse(p[2], CultureInfo.InvariantCulture);
                float w = float.Parse(p[3], CultureInfo.InvariantCulture);
                float h = float.Parse(p[4], CultureInfo.InvariantCulture);
                float px = float.Parse(p[5], CultureInfo.InvariantCulture);
                float py = float.Parse(p[6], CultureInfo.InvariantCulture);

                rects.Add(MakeRect(name, new Rect(x, y, w, h), new Vector2(px, py)));
            }

            if (rects.Count > 0)
            {
                ConfigureMultiSpriteImporter(pngAssetPath, rects.ToArray());
            }
        }

        private static void ImportGroundTiles64x64()
        {
            const int t = 64;
            string[] names =
            {
                "tile_grass_mid", "tile_grass_left", "tile_grass_right", "tile_dirt_stone",
                "tile_ruin_wall", "tile_ruin_pillar", "tile_stair_right", "tile_stair_left",
                "tile_bridge_mid", "tile_bridge_left", "tile_bridge_right", "tile_column_capital",
                "tile_stone_slab", "tile_thorns", "tile_arch_top", "tile_pedestal",
                "tile_grass_flowers", "tile_grass_mushrooms", "tile_dirt_cracked", "tile_ruin_wall_moss",
                "tile_ruin_pillar_broken", "tile_hanging_vines", "tile_bg_wall", "tile_bg_wall_moss",
                "tile_rune_wall", "tile_water_top", "tile_water_deep", "tile_stone_floor_solid",
                "tile_bg_crypt_slate", "tile_bg_forge_copper", "tile_bg_citadel_crimson", "tile_bg_ruins_arch"
            };
            var rects = new SpriteRect[32];
            for (int i = 0; i < 32; i++)
            {
                int col = i % 8;
                int row = 3 - (i / 8);
                rects[i] = MakeRect(names[i], new Rect(col * t, row * t, t, t), new Vector2(0.5f, 0.5f));
            }
            ConfigureMultiSpriteImporter($"{ArtTilesRoot}/ground_tiles.png", rects);
        }

        private static void ImportParallaxHD()
        {
            string manifest = $"{ArtSpritesRoot}/parallax_bg.slices.txt";
            if (File.Exists(ToAbsolutePath(manifest)))
            {
                ImportFromManifest($"{ArtSpritesRoot}/parallax_bg.png", manifest);
                return;
            }
            const int w = 1280, h = 720;
            SpriteRect[] rects =
            {
                MakeRect("parallax_sky", new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f)),
                MakeRect("parallax_mountains", new Rect(w, 0, w, h), new Vector2(0.5f, 0.5f)),
                MakeRect("parallax_ruins", new Rect(0, h, w, h), new Vector2(0.5f, 0.5f)),
                MakeRect("parallax_trees", new Rect(w, h, w, h), new Vector2(0.5f, 0.5f))
            };
            ConfigureMultiSpriteImporter($"{ArtSpritesRoot}/parallax_bg.png", rects);
        }

        private static void ImportGrassAndHints()
        {
            string grassPath = $"{ArtSpritesRoot}/grass_tufts.png";
            if (File.Exists(ToAbsolutePath(grassPath)))
            {
                SpriteRect[] gRects =
                {
                    MakeRect("grass_upright", new Rect(0, 0, 64, 64), new Vector2(0.5f, 0f)),
                    MakeRect("grass_left", new Rect(64, 0, 64, 64), new Vector2(0.5f, 0f)),
                    MakeRect("grass_right", new Rect(128, 0, 64, 64), new Vector2(0.5f, 0f))
                };
                ConfigureMultiSpriteImporter(grassPath, gRects);
            }

            string hintsPath = $"{ArtSpritesRoot}/stone_hints.png";
            if (File.Exists(ToAbsolutePath(hintsPath)))
            {
                SpriteRect[] hRects =
                {
                    MakeRect("hint_space", new Rect(0, 0, 256, 96), new Vector2(0.5f, 0.5f)),
                    MakeRect("hint_shift", new Rect(256, 0, 256, 96), new Vector2(0.5f, 0.5f)),
                    MakeRect("hint_pogo", new Rect(512, 0, 256, 96), new Vector2(0.5f, 0.5f)),
                    MakeRect("hint_tether", new Rect(768, 0, 256, 96), new Vector2(0.5f, 0.5f))
                };
                ConfigureMultiSpriteImporter(hintsPath, hRects);
            }
        }

        private static void GenerateProceduralAudioAssets()
        {
            SaveAudioWav("sfx_jump.wav", RetroAudioGenerator.GenerateJumpSamples());
            SaveAudioWav("sfx_dash.wav", RetroAudioGenerator.GenerateDashSamples());
            SaveAudioWav("sfx_attack.wav", RetroAudioGenerator.GenerateAttackSamples());
            SaveAudioWav("sfx_pogo.wav", RetroAudioGenerator.GeneratePogoSamples());
            SaveAudioWav("sfx_bell.wav", RetroAudioGenerator.GenerateBellSamples());
            SaveAudioWav("sfx_tether.wav", RetroAudioGenerator.GenerateTetherSamples());
            SaveAudioWav("sfx_hurt.wav", RetroAudioGenerator.GenerateHurtSamples());
            SaveAudioWav("sfx_thief_steal.wav", RetroAudioGenerator.GenerateThiefStealSamples());
            SaveAudioWav("sfx_shrine.wav", RetroAudioGenerator.GenerateShrineSamples());
            SaveAudioWav("sfx_gate_open.wav", RetroAudioGenerator.GenerateGateOpenSamples());
            SaveAudioWav("sfx_bell_crack.wav", RetroAudioGenerator.GenerateBellCrackSamples());
            SaveAudioWav("sfx_deflect.wav", RetroAudioGenerator.GenerateDeflectSamples());
            SaveAudioWav("sfx_crystal_shatter.wav", RetroAudioGenerator.GenerateCrystalShatterSamples());
            SaveAudioWav("sfx_boss_roar.wav", RetroAudioGenerator.GenerateBossRoarSamples());
            SaveAudioWav("sfx_boss_defeat.wav", RetroAudioGenerator.GenerateBossDefeatSamples());
            SaveAudioWav("sfx_phantom_solid.wav", RetroAudioGenerator.GeneratePhantomSolidifySamples());
            SaveAudioWav("sfx_hit_light.wav", RetroAudioGenerator.GenerateHitLightSamples());
            SaveAudioWav("sfx_hit_heavy.wav", RetroAudioGenerator.GenerateHitHeavySamples());
            SaveAudioWav("sfx_hit_crit.wav", RetroAudioGenerator.GenerateHitCritSamples());
            SaveAudioWav("sfx_shield_clang.wav", RetroAudioGenerator.GenerateShieldClangSamples());
            SaveAudioWav("sfx_parry_perfect.wav", RetroAudioGenerator.GenerateParrySamples());
            SaveAudioWav("sfx_dive_slam.wav", RetroAudioGenerator.GenerateDiveSlamSamples());
            SaveAudioWav("sfx_enemy_telegraph.wav", RetroAudioGenerator.GenerateTelegraphSamples());
            SaveAudioWav("sfx_enemy_death.wav", RetroAudioGenerator.GenerateEnemyDeathSamples());
            SaveAudioWav("sfx_prop_break.wav", RetroAudioGenerator.GeneratePropBreakSamples());
        }

        private static void SaveAudioWav(string fileName, float[] samples)
        {
            RetroAudioGenerator.WriteWavFile(ToAbsolutePath($"{AudioRoot}/{fileName}"), samples, RetroAudioGenerator.SampleRate);
        }

        private static void BuildTileAssets()
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath($"{ArtTilesRoot}/ground_tiles.png").OfType<Sprite>().ToArray();
            foreach (Sprite spr in sprites)
            {
                string tilePath = $"{ArtTilesRoot}/{spr.name}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, tilePath); }
                tile.sprite = spr;
                tile.color = Color.white;
                bool noCol = spr.name == "tile_thorns" || spr.name == "tile_column_capital" ||
                             spr.name == "tile_hanging_vines" || spr.name.StartsWith("tile_bg_") ||
                             spr.name.StartsWith("tile_water");
                tile.colliderType = noCol ? Tile.ColliderType.None : Tile.ColliderType.Grid;
                EditorUtility.SetDirty(tile);
            }
        }

        private static void BuildPlayerAnimatorController15()
        {
            var map = new Dictionary<string, Sprite>();
            foreach (var spr in AssetDatabase.LoadAllAssetsAtPath($"{ArtSpritesRoot}/player_sheet.png").OfType<Sprite>())
                map[spr.name] = spr;

            if (map.Count == 0)
            {
                Debug.LogError("[PixelArtGenerator] No sliced sprites found in player_sheet.png!");
                return;
            }

            Sprite[] PrefixFrames(string prefix)
            {
                var list = new List<Sprite>();
                for (int i = 0; i < 32; i++)
                {
                    if (map.TryGetValue($"{prefix}_{i}", out Sprite s)) list.Add(s);
                    else break;
                }
                return list.ToArray();
            }

            // Clean up legacy unused broken clips if still present
            string legacyAtk = $"{AnimRoot}/Player_Attack.anim";
            if (File.Exists(ToAbsolutePath(legacyAtk))) AssetDatabase.DeleteAsset(legacyAtk);
            string legacyJump = $"{AnimRoot}/Player_Jump.anim";
            if (File.Exists(ToAbsolutePath(legacyJump))) AssetDatabase.DeleteAsset(legacyJump);

            AnimationClip cIdle = CreateWeightedSpriteClip("Player_Idle", PrefixFrames("player_idle"), new[] { 0.24f, 0.16f, 0.24f, 0.16f }, true);
            AnimationClip cRunStart = CreateSpriteClip("Player_RunStart", PrefixFrames("player_runstart"), 14f, false);
            AnimationClip cRun = CreateWeightedSpriteClip("Player_Run", PrefixFrames("player_run"), new[] { 0.085f, 0.075f, 0.095f, 0.085f, 0.075f, 0.095f }, true);
            AnimationClip cTurnSkid = CreateSpriteClip("Player_TurnSkid", PrefixFrames("player_turnskid"), 18f, false);
            AnimationClip cJumpStart = CreateWeightedSpriteClip("Player_JumpStart", PrefixFrames("player_jumpstart"), new[] { 0.055f, 0.040f, 0.050f }, false);
            AnimationClip cJumpRise = CreateSpriteClip("Player_JumpRise", PrefixFrames("player_jumprise"), 10f, true);
            AnimationClip cJumpApex = CreateSpriteClip("Player_JumpApex", PrefixFrames("player_jumpapex"), 9f, true);
            AnimationClip cFall = CreateSpriteClip("Player_Fall", PrefixFrames("player_fall"), 10f, true);
            AnimationClip cLand = CreateWeightedSpriteClip("Player_Land", PrefixFrames("player_land"), new[] { 0.065f, 0.055f }, false);
            AnimationClip cHardLand = CreateWeightedSpriteClip("Player_HardLand", PrefixFrames("player_hardland"), new[] { 0.085f, 0.075f, 0.065f, 0.055f }, false);
            AnimationClip cWall = CreateSpriteClip("Player_WallSlide", PrefixFrames("player_wallslide"), 10f, true);
            AnimationClip cDash = CreateSpriteClip("Player_Dash", PrefixFrames("player_dash"), 18f, true);
            AnimationClip cRoll = CreateSpriteClip("Player_DodgeRoll", PrefixFrames("player_roll"), 18f, false);
            AnimationClip cAtk1 = CreateWeightedSpriteClip("Player_AttackHorizontal", PrefixFrames("player_atk_h"), new[] { 0.075f, 0.040f, 0.045f, 0.065f, 0.085f }, false);
            AnimationClip cAtk2 = CreateWeightedSpriteClip("Player_AttackCombo2", PrefixFrames("player_atk_c2"), new[] { 0.070f, 0.040f, 0.045f, 0.065f, 0.085f }, false);
            AnimationClip cAtk3 = CreateWeightedSpriteClip("Player_AttackCombo3", PrefixFrames("player_atk_c3"), new[] { 0.090f, 0.075f, 0.040f, 0.045f, 0.075f, 0.105f }, false);
            AnimationClip cAtkDash = CreateWeightedSpriteClip("Player_AttackDashThrust", PrefixFrames("player_atk_dash"), new[] { 0.060f, 0.035f, 0.045f, 0.065f, 0.085f }, false);
            AnimationClip cAtkAir = CreateWeightedSpriteClip("Player_AttackAir", PrefixFrames("player_atk_air"), new[] { 0.065f, 0.040f, 0.055f, 0.075f }, false);
            AnimationClip cAtkU = CreateWeightedSpriteClip("Player_AttackUp", PrefixFrames("player_atk_u"), new[] { 0.065f, 0.040f, 0.055f, 0.075f }, false);
            AnimationClip cAtkD = CreateWeightedSpriteClip("Player_AttackDown_Pogo", PrefixFrames("player_atk_d"), new[] { 0.065f, 0.040f, 0.055f, 0.075f }, false);
            AnimationClip cDive = CreateSpriteClip("Player_DiveSlam", PrefixFrames("player_diveslam"), 16f, true);
            AnimationClip cParry = CreateWeightedSpriteClip("Player_ParryStance", PrefixFrames("player_parry"), new[] { 0.045f, 0.060f, 0.085f, 0.070f }, false);
            AnimationClip cCharge = CreateSpriteClip("Player_ChargeHold", PrefixFrames("player_charge"), 10f, true);
            AnimationClip cTether = CreateSpriteClip("Player_TetherCast", PrefixFrames("player_tether"), 14f, true);
            AnimationClip cHurt = CreateSpriteClip("Player_Hurt", PrefixFrames("player_hurt"), 14f, false);
            AnimationClip cRaise = CreateSpriteClip("Player_Cutscene_RaiseStaff", PrefixFrames("player_raise"), 9f, false);

            // The scene references this controller by GUID: build it aside and overwrite the existing file in place.
            string controllerPath = $"{AnimRoot}/PlayerAnimator.controller";
            string tempFolder = $"{AnimRoot}/__ControllerRebuild";
            if (AssetDatabase.IsValidFolder(tempFolder)) AssetDatabase.DeleteAsset(tempFolder);
            AssetDatabase.CreateFolder(AnimRoot, "__ControllerRebuild");
            string buildPath = $"{tempFolder}/PlayerAnimator.controller";

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(buildPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsApex", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsWallSliding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsDashing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsRolling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsDiveSlamming", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsCharging", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsTethering", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsHurt", AnimatorControllerParameterType.Bool);
            controller.AddParameter("JumpStart", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Land", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("HardLand", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("TurnSkid", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackHoriz", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackCombo2", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackCombo3", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackDashThrust", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackAir", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackUp", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackDown", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Parry", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("RaiseStaff", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState sIdle = sm.AddState("Idle"); sIdle.motion = cIdle;
            AnimatorState sRunStart = sm.AddState("RunStart"); sRunStart.motion = cRunStart;
            AnimatorState sRun = sm.AddState("Run"); sRun.motion = cRun;
            AnimatorState sTurnSkid = sm.AddState("TurnSkid"); sTurnSkid.motion = cTurnSkid;
            AnimatorState sJumpStart = sm.AddState("JumpStart"); sJumpStart.motion = cJumpStart;
            AnimatorState sJumpRise = sm.AddState("JumpRise"); sJumpRise.motion = cJumpRise;
            AnimatorState sJumpApex = sm.AddState("JumpApex"); sJumpApex.motion = cJumpApex;
            AnimatorState sFall = sm.AddState("Fall"); sFall.motion = cFall;
            AnimatorState sLand = sm.AddState("Land"); sLand.motion = cLand;
            AnimatorState sHardLand = sm.AddState("HardLand"); sHardLand.motion = cHardLand;
            AnimatorState sWall = sm.AddState("WallSlide"); sWall.motion = cWall;
            AnimatorState sDash = sm.AddState("Dash"); sDash.motion = cDash;
            AnimatorState sRoll = sm.AddState("DodgeRoll"); sRoll.motion = cRoll;
            AnimatorState sAtk1 = sm.AddState("AttackHorizontal"); sAtk1.motion = cAtk1;
            AnimatorState sAtk2 = sm.AddState("AttackCombo2"); sAtk2.motion = cAtk2;
            AnimatorState sAtk3 = sm.AddState("AttackCombo3"); sAtk3.motion = cAtk3;
            AnimatorState sAtkDash = sm.AddState("AttackDashThrust"); sAtkDash.motion = cAtkDash;
            AnimatorState sAtkAir = sm.AddState("AttackAir"); sAtkAir.motion = cAtkAir;
            AnimatorState sAtkU = sm.AddState("AttackUp"); sAtkU.motion = cAtkU;
            AnimatorState sAtkD = sm.AddState("AttackDown_Pogo"); sAtkD.motion = cAtkD;
            AnimatorState sDive = sm.AddState("DiveSlam"); sDive.motion = cDive;
            AnimatorState sParry = sm.AddState("ParryStance"); sParry.motion = cParry;
            AnimatorState sCharge = sm.AddState("ChargeHold"); sCharge.motion = cCharge;
            AnimatorState sTether = sm.AddState("TetherCast"); sTether.motion = cTether;
            AnimatorState sHurt = sm.AddState("Hurt"); sHurt.motion = cHurt;
            AnimatorState sRaise = sm.AddState("Cutscene_RaiseStaff"); sRaise.motion = cRaise;
            sm.defaultState = sIdle;

            // Movement variety: Idle -> RunStart -> Run -> TurnSkid / Idle
            AddInstant(sIdle, sRunStart, ("Speed", AnimatorConditionMode.Greater, 0.25f), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sRunStart, sRun);
            AddInstant(sRunStart, sIdle, ("Speed", AnimatorConditionMode.Less, 0.15f), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sRunStart, sFall, ("IsGrounded", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Less, -0.2f));
            AddInstant(sRun, sIdle, ("Speed", AnimatorConditionMode.Less, 0.25f), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sRun, sTurnSkid, ("TurnSkid", AnimatorConditionMode.If, 0));
            AddTimedReturn(sTurnSkid, sRun, 0.85f, ("Speed", AnimatorConditionMode.Greater, 0.25f));
            AddOneShotReturn(sTurnSkid, sIdle);

            // Land & HardLand: enforce minimum exit time so squash/impact frames are ALWAYS visible!
            AddTimedReturn(sLand, sRun, 0.45f, ("Speed", AnimatorConditionMode.Greater, 0.40f));
            AddTimedReturn(sLand, sIdle, 0.88f, ("Speed", AnimatorConditionMode.Less, 0.40f));
            AddAny(sm, sHardLand, false, ("HardLand", AnimatorConditionMode.If, 0));
            AddTimedReturn(sHardLand, sRun, 0.62f, ("Speed", AnimatorConditionMode.Greater, 2.0f));
            AddOneShotReturn(sHardLand, sIdle);

            // Jump & Air transitions: JumpStart plays its snappy 3-frame launch before JumpRise!
            AddAny(sm, sJumpStart, false, ("JumpStart", AnimatorConditionMode.If, 0));
            AddTimedReturn(sJumpStart, sJumpRise, 0.82f);
            AddInstant(sJumpStart, sFall, ("VelocityY", AnimatorConditionMode.Less, -0.5f));

            AddInstant(sIdle, sJumpRise, ("IsGrounded", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Greater, 1.5f));
            AddInstant(sRun, sJumpRise, ("IsGrounded", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Greater, 1.5f));
            AddInstant(sIdle, sFall, ("IsGrounded", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Less, -0.2f));
            AddInstant(sRun, sFall, ("IsGrounded", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Less, -0.2f));

            AddInstant(sJumpRise, sJumpApex, ("IsApex", AnimatorConditionMode.If, 0));
            AddInstant(sJumpRise, sFall, ("VelocityY", AnimatorConditionMode.Less, -1.5f));
            AddInstant(sJumpApex, sFall, ("VelocityY", AnimatorConditionMode.Less, -1.5f));
            AddInstant(sJumpApex, sJumpRise, ("VelocityY", AnimatorConditionMode.Greater, 1.8f));
            AddInstant(sFall, sJumpRise, ("IsGrounded", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Greater, 1.8f));

            AddInstant(sJumpRise, sLand, ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sJumpApex, sLand, ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sFall, sLand, ("IsGrounded", AnimatorConditionMode.If, 0));

            // WallSlide
            AddAny(sm, sWall, false, ("IsWallSliding", AnimatorConditionMode.If, 0), ("IsDashing", AnimatorConditionMode.IfNot, 0), ("IsTethering", AnimatorConditionMode.IfNot, 0), ("IsDiveSlamming", AnimatorConditionMode.IfNot, 0));
            AddInstant(sWall, sLand, ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sWall, sJumpRise, ("IsWallSliding", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Greater, 0.5f));
            AddInstant(sWall, sFall, ("IsWallSliding", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Less, 0.5f));

            // Ground DodgeRoll vs Air Dash
            AddAny(sm, sRoll, false, ("IsDashing", AnimatorConditionMode.If, 0), ("IsRolling", AnimatorConditionMode.If, 0));
            AddInstant(sRoll, sIdle, ("IsDashing", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sRoll, sFall, ("IsDashing", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.IfNot, 0));

            AddAny(sm, sDash, false, ("IsDashing", AnimatorConditionMode.If, 0), ("IsRolling", AnimatorConditionMode.IfNot, 0));
            AddInstant(sDash, sIdle, ("IsDashing", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sDash, sFall, ("IsDashing", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.IfNot, 0));

            // DiveSlam
            AddAny(sm, sDive, false, ("IsDiveSlamming", AnimatorConditionMode.If, 0));
            AddInstant(sDive, sHardLand, ("IsDiveSlamming", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sDive, sFall, ("IsDiveSlamming", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.IfNot, 0));

            // ChargeHold
            AddAny(sm, sCharge, false, ("IsCharging", AnimatorConditionMode.If, 0));
            AddInstant(sCharge, sIdle, ("IsCharging", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sCharge, sFall, ("IsCharging", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.IfNot, 0));

            // Tether & Hurt
            AddAny(sm, sTether, false, ("IsTethering", AnimatorConditionMode.If, 0));
            AddInstant(sTether, sJumpRise, ("IsTethering", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Greater, 0.5f));
            AddInstant(sTether, sFall, ("IsTethering", AnimatorConditionMode.IfNot, 0), ("VelocityY", AnimatorConditionMode.Less, 0.5f));

            AddAny(sm, sHurt, false, ("IsHurt", AnimatorConditionMode.If, 0));
            AddInstant(sHurt, sIdle, ("IsHurt", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddInstant(sHurt, sFall, ("IsHurt", AnimatorConditionMode.IfNot, 0), ("IsGrounded", AnimatorConditionMode.IfNot, 0));

            // 8 Distinct Combat Animations (Combo 1/2/3, DashThrust, AirSlash, UpSlash, Pogo, Parry)
            AddAny(sm, sAtk1, true, ("AttackHoriz", AnimatorConditionMode.If, 0));
            AddAny(sm, sAtk2, true, ("AttackCombo2", AnimatorConditionMode.If, 0));
            AddAny(sm, sAtk3, true, ("AttackCombo3", AnimatorConditionMode.If, 0));
            AddAny(sm, sAtkDash, true, ("AttackDashThrust", AnimatorConditionMode.If, 0));
            AddAny(sm, sAtkAir, true, ("AttackAir", AnimatorConditionMode.If, 0));
            AddAny(sm, sAtkU, true, ("AttackUp", AnimatorConditionMode.If, 0));
            AddAny(sm, sAtkD, true, ("AttackDown", AnimatorConditionMode.If, 0));
            AddAny(sm, sParry, true, ("Parry", AnimatorConditionMode.If, 0));

            // Direct Attack -> Run transitions (zero Idle/RunStart stutter when moving out of swings!)
            AddTimedReturn(sAtk1, sRun, 0.82f, ("Speed", AnimatorConditionMode.Greater, 0.35f), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sAtk1, sIdle);
            AddTimedReturn(sAtk2, sRun, 0.82f, ("Speed", AnimatorConditionMode.Greater, 0.35f), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sAtk2, sIdle);
            AddTimedReturn(sAtk3, sRun, 0.84f, ("Speed", AnimatorConditionMode.Greater, 0.35f), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sAtk3, sIdle);
            AddTimedReturn(sAtkDash, sRun, 0.80f, ("Speed", AnimatorConditionMode.Greater, 0.35f), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sAtkDash, sIdle);
            AddTimedReturn(sAtkAir, sLand, 0.72f, ("IsGrounded", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sAtkAir, sFall);
            AddTimedReturn(sAtkU, sRun, 0.82f, ("Speed", AnimatorConditionMode.Greater, 0.35f), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sAtkU, sIdle);
            AddTimedReturn(sAtkD, sLand, 0.72f, ("IsGrounded", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sAtkD, sJumpRise);
            AddTimedReturn(sParry, sRun, 0.78f, ("Speed", AnimatorConditionMode.Greater, 0.35f), ("IsGrounded", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sParry, sIdle);

            AddAny(sm, sRaise, true, ("RaiseStaff", AnimatorConditionMode.If, 0));
            AddOneShotReturn(sRaise, sIdle);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            if (File.Exists(ToAbsolutePath(controllerPath)))
            {
                File.Copy(ToAbsolutePath(buildPath), ToAbsolutePath(controllerPath), true);
                AssetDatabase.ImportAsset(controllerPath, ImportAssetOptions.ForceUpdate);
            }
            else
            {
                string moveError = AssetDatabase.MoveAsset(buildPath, controllerPath);
                if (!string.IsNullOrEmpty(moveError)) throw new IOException(moveError);
            }
            AssetDatabase.DeleteAsset(tempFolder);
        }

        private static void AddTimedReturn(AnimatorState from, AnimatorState to, float exitTime, params (string p, AnimatorConditionMode m, float t)[] conds)
        {
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = true; tr.exitTime = exitTime; tr.duration = 0f;
            foreach (var c in conds) tr.AddCondition(c.m, c.t, c.p);
        }

        private static void AddInstant(AnimatorState from, AnimatorState to, params (string p, AnimatorConditionMode m, float t)[] conds)
        {
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = false; tr.duration = 0f;
            foreach (var c in conds) tr.AddCondition(c.m, c.t, c.p);
        }

        private static void AddAny(AnimatorStateMachine sm, AnimatorState to, bool canSelf, params (string p, AnimatorConditionMode m, float t)[] conds)
        {
            AnimatorStateTransition tr = sm.AddAnyStateTransition(to);
            tr.hasExitTime = false; tr.duration = 0f; tr.canTransitionToSelf = canSelf;
            foreach (var c in conds) tr.AddCondition(c.m, c.t, c.p);
        }

        private static void AddOneShotReturn(AnimatorState from, AnimatorState to)
        {
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = true; tr.exitTime = 0.98f; tr.duration = 0f;
        }

        private static AnimationClip CreateSpriteClip(string clipName, Sprite[] frames, float fps, bool loop)
        {
            string clipPath = $"{AnimRoot}/{clipName}.anim";
            if (File.Exists(ToAbsolutePath(clipPath))) AssetDatabase.DeleteAsset(clipPath);
            AnimationClip clip = new AnimationClip { frameRate = fps };
            EditorCurveBinding binding = new EditorCurveBinding { type = typeof(SpriteRenderer), path = "", propertyName = "m_Sprite" };
            if (frames != null && frames.Length > 0)
            {
                ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length + (loop && frames.Length > 1 ? 1 : 0)];
                for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
                if (loop && frames.Length > 1) keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[0] };
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            }
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private static AnimationClip CreateWeightedSpriteClip(
            string clipName, Sprite[] frames, float[] frameDurations, bool loop, float sampleRate = 60f)
        {
            string clipPath = $"{AnimRoot}/{clipName}.anim";
            if (File.Exists(ToAbsolutePath(clipPath))) AssetDatabase.DeleteAsset(clipPath);
            AnimationClip clip = new AnimationClip { frameRate = sampleRate };
            EditorCurveBinding binding = new EditorCurveBinding { type = typeof(SpriteRenderer), path = "", propertyName = "m_Sprite" };
            if (frames != null && frames.Length > 0)
            {
                var keys = new List<ObjectReferenceKeyframe>(frames.Length + 1);
                float time = 0f;
                for (int i = 0; i < frames.Length; i++)
                {
                    keys.Add(new ObjectReferenceKeyframe { time = time, value = frames[i] });
                    time += frameDurations[Mathf.Min(i, frameDurations.Length - 1)];
                }
                if (loop)
                    keys.Add(new ObjectReferenceKeyframe { time = time, value = frames[0] });
                else
                    // Unity ends a sprite clip one sample after its last key: hold the last frame for its full duration.
                    keys.Add(new ObjectReferenceKeyframe { time = time - 1f / sampleRate, value = frames[frames.Length - 1] });
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
            }
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private static void ConfigureSingleSpriteImporter(string assetPath, Vector2 pivot, FilterMode filterMode = FilterMode.Point)
        {
            if (!File.Exists(ToAbsolutePath(assetPath))) return;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PPU;
            importer.maxTextureSize = 4096;
            importer.filterMode = filterMode;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            // Auto-bind companion tangent-space normal map (_NormalMap) for REPLACED-caliber URP 2D dynamic rim & relief lighting!
            string normalAssetPath = assetPath.Replace(".png", "_normal.png");
            if (File.Exists(ToAbsolutePath(normalAssetPath)))
            {
                Texture2D normalTex = ConfigureNormalMapImporter(normalAssetPath);
                if (normalTex != null)
                {
                    importer.secondarySpriteTextures = new[]
                    {
                        new SecondarySpriteTexture { name = "_NormalMap", texture = normalTex }
                    };
                }
            }
            importer.SaveAndReimport();
        }

        private static void ConfigureMultiSpriteImporter(string assetPath, SpriteRect[] rects)
        {
            if (!File.Exists(ToAbsolutePath(assetPath))) return;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PPU;
            importer.maxTextureSize = 4096;
            TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
            standalone.maxTextureSize = 4096;
            standalone.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(standalone);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            // Auto-bind companion tangent-space normal map (_NormalMap) for REPLACED-caliber URP 2D dynamic rim & relief lighting!
            string normalAssetPath = assetPath.Replace(".png", "_normal.png");
            if (File.Exists(ToAbsolutePath(normalAssetPath)))
            {
                Texture2D normalTex = ConfigureNormalMapImporter(normalAssetPath);
                if (normalTex != null)
                {
                    importer.secondarySpriteTextures = new[]
                    {
                        new SecondarySpriteTexture { name = "_NormalMap", texture = normalTex }
                    };
                }
            }
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            SpriteRect[] existing = dataProvider.GetSpriteRects();
            var existingMap = new Dictionary<string, GUID>();
            if (existing != null)
                foreach (var ex in existing)
                    if (!string.IsNullOrEmpty(ex.name)) existingMap[ex.name] = ex.spriteID;

            foreach (var r in rects)
                r.spriteID = existingMap.TryGetValue(r.name, out GUID oldId) ? oldId : GUID.Generate();

            dataProvider.SetSpriteRects(rects);
            var nameProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameProvider != null)
                nameProvider.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());

            dataProvider.Apply();
            var ai = dataProvider.targetObject as AssetImporter;
            if (ai != null) ai.SaveAndReimport();

            // Re-ensure _NormalMap secondary texture persists cleanly after ISpriteEditorDataProvider.Apply()
            if (File.Exists(ToAbsolutePath(normalAssetPath)))
            {
                TextureImporter postTi = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalAssetPath);
                if (postTi != null && normalTex != null)
                {
                    postTi.secondarySpriteTextures = new[]
                    {
                        new SecondarySpriteTexture { name = "_NormalMap", texture = normalTex }
                    };
                    postTi.SaveAndReimport();
                }
            }
        }

        private static Texture2D ConfigureNormalMapImporter(string normalAssetPath)
        {
            AssetDatabase.ImportAsset(normalAssetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter ni = AssetImporter.GetAtPath(normalAssetPath) as TextureImporter;
            if (ni != null)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.convertToNormalmap = false;
                ni.maxTextureSize = 4096;
                ni.filterMode = FilterMode.Point;
                ni.textureCompression = TextureImporterCompression.Uncompressed;
                ni.mipmapEnabled = false;
                TextureImporterPlatformSettings st = ni.GetPlatformTextureSettings("Standalone");
                st.maxTextureSize = 4096;
                st.textureCompression = TextureImporterCompression.Uncompressed;
                ni.SetPlatformTextureSettings(st);
                ni.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(normalAssetPath);
        }

        public static void SliceV7BossesAndEnemiesSheet()
        {
            string path = $"{ArtSpritesRoot}/v7_bosses_and_enemies_hd64.png";
            const int CS = 256;
            string[][] rows =
            {
                new[] { "bw_idle_0", "bw_idle_1", "bw_walk_0", "bw_walk_1", "bw_tel_0", "bw_tel_1", "bw_leap_0", "bw_leap_1", "bw_slam", "bw_stagger" },
                new[] { "cp_idle_0", "cp_idle_1", "cp_pendulum_0", "cp_pendulum_1", "cp_tel_0", "cp_tel_1", "cp_slash_0", "cp_slash_1", "cp_cast", "cp_stagger" },
                new[] { "eu_idle_0", "eu_idle_1", "eu_dash_0", "eu_dash_1", "eu_sky_0", "eu_sky_1", "eu_dive_0", "eu_dive_1", "eu_stagger_0", "eu_stagger_1" },
                new[] { "ca_idle_0", "ca_idle_1", "ca_walk_0", "ca_walk_1", "ca_windup_0", "ca_windup_1", "ca_swing_0", "ca_swing_1", "ca_swing_2", "ca_hurt" },
                new[] { "gs_perch", "gs_wake_0", "gs_wake_1", "gs_lock", "gs_dive_0", "gs_dive_1", "gs_stuck", "gs_hurt", "v7_chime_orb", "v7_saw_gear" }
            };
            var rects = new List<SpriteRect>(50);
            for (int r = 0; r < rows.Length; r++)
            {
                int unityY = (4 - r) * CS;
                for (int c = 0; c < rows[r].Length; c++)
                {
                    string name = rows[r][c];
                    bool centered = name == "v7_chime_orb" || name == "v7_saw_gear" || name == "gs_lock" || name == "gs_dive_0" || name == "gs_dive_1";
                    rects.Add(MakeRect(name, new Rect(c * CS, unityY, CS, CS), centered ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f)));
                }
            }
            ConfigureMultiSpriteImporter(path, rects.ToArray());
            SliceV8DemoFxSheet();
        }

        public static void SliceV8DemoFxSheet()
        {
            string path = $"{ArtSpritesRoot}/v8_demo_fx.png";
            SpriteRect[] rects =
            {
                MakeRect("v8_bronze_shockwave", new Rect(0, 0, 192, 192), new Vector2(0.5f, 0f)),
                MakeRect("v8_eclipse_sun", new Rect(256, 0, 256, 256), new Vector2(0.5f, 0.5f))
            };
            ConfigureMultiSpriteImporter(path, rects);
        }

        private static SpriteRect MakeRect(string name, Rect rect, Vector2 pivot)
        {
            return new SpriteRect { name = name, rect = rect, alignment = SpriteAlignment.Custom, pivot = pivot, border = Vector4.zero };
        }

        private static string ToAbsolutePath(string assetPath)
        {
            return Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
        }
    }
}
