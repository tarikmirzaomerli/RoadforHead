using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using RoadforHead.Core;
using RoadforHead.Cutscene;
using RoadforHead.Player;
using RoadforHead.World;

namespace RoadforHead.EditorTools
{
    /// <summary>
    /// PRO-GAMER VERIFIED SHOVEL KNIGHT + DEAD CELLS 15-ROOM CAMPAIGN BUILDER (V3):
    /// - EVERY spatial bug, platform clip, ceiling crash, off-screen water, boss skip & heal cheese FIXED!
    /// - Rolling Shovel Knight hills (+2.0..2.5u snappy jumps), Pogo Crystal chains, Echo Phantom Platforms,
    ///   Treasure Chests, Smashable Waystone Checkpoints, Bouncing Gold Gems, Combo HUD & Stage Title Cards!
    /// - Dedicated VisualRoot child on EVERY enemy (unlocking pure-white hit-stop rattle & squash/stretch!)
    /// - Distinct Stage Biome Art: Buried Sunken Bells (Stage 1), Rotating Clockwork Gears (Stage 2),
    ///   Shattered Headless Citadel Statues (Stage 3)!
    /// </summary>
    public static class ShovelCampaignBuilder
    {
        private const int LayerGround = 9;
        private const int LayerResonance = 10;
        private const int LayerEnemy = 11;
        private const int LayerHazard = 12;

        private const int SummitFloorY = 34;
        // Clean 24-room V9 AAA Overhaul shift anchors (ZERO overlap, ZERO gaps, X = -13 .. 800!):
        private const int S1  = 36;  // After Tutorial Room 0.3 (X=43..78)
        private const int S1A = 72;  // After NEW Room 1.2b Sunken Catacombs (+36u)
        private const int S1B = 106; // After Room 1.3b Flooded Bell-Cloister (+34u)
        private const int S2  = 106; // Stage 2 starts after Boss 1 Bronze Bell-Foundry
        private const int S2A = 142; // After NEW Room 2.2b Smelting Foundry (+36u)
        private const int S2B = 178; // After Room 2.3b Furnace Gearworks (+36u)
        private const int S3  = 216; // After Boss 2 Grand Clockwork Horologium (+38u)
        private const int S3B = 288; // After Room 3.1b (+36u) + NEW Room 3.1c Crimson Nave (+36u)
        private const int S3C = 320; // After Room 3.2b Penitent's Spire (+32u)

        // 3 Unmistakably Distinct Biome Color Identities (Crisp 0.68-0.82 visibility + rich atmosphere!)
        private static readonly Color CourtyardLight = new Color(0.84f, 0.88f, 0.96f, 1f); // Golden Twilight Dawn
        private static readonly Color PlainsLight    = new Color(0.70f, 0.92f, 0.86f, 1f); // Lush Emerald Sunken Ruins
        private static readonly Color CryptLight     = new Color(0.62f, 0.72f, 0.90f, 1f); // Cold Sapphire Ossuary
        private static readonly Color BelfryLight    = new Color(0.96f, 0.74f, 0.56f, 1f); // Blazing Molten Copper Forge
        private static readonly Color CitadelLight   = new Color(0.84f, 0.60f, 0.76f, 1f); // Crimson-Indigo Eclipse Citadel
        private static readonly Color SanctuaryLight = new Color(0.98f, 0.88f, 0.70f, 1f); // Sacred Golden Sanctuary
        private static readonly Color EclipseLight   = new Color(0.86f, 0.58f, 0.82f, 1f); // Astral Blood-Eclipse Summit

        public struct CampaignContext
        {
            public Tilemap groundMap;
            public Tilemap decorMap;
            public Tilemap bgWallMap;
            public Transform roomsRoot;
            public Transform atmoRoot;
            public Material litMat;
            public Material unlitMat;
            public Dictionary<string, Sprite> bellSprites;
            public Dictionary<string, Sprite> beetleSprites;
            public Dictionary<string, Sprite> mothSprites;
            public Dictionary<string, Sprite> gateSprites;
            public Dictionary<string, Sprite> grassSprites;
            public Dictionary<string, Sprite> bannerSprites;
            public Dictionary<string, Sprite> hintSprites;
            public Dictionary<string, Sprite> fxSprites;
            public Dictionary<string, Sprite> bgProps;
            public Dictionary<string, Sprite> fgEnvSprites;
            public Dictionary<string, Sprite> phase4Sprites;
            public Dictionary<string, Sprite> phase5Sprites;
            public Dictionary<string, Sprite> enemiesAnimSprites;
            public Dictionary<string, Sprite> enemiesV2Sprites;
            public Dictionary<string, Sprite> v7Sprites;
            public Dictionary<string, Sprite> v8FxSprites;
            public Dictionary<string, Sprite> bossAnimSprites;
            public Dictionary<string, Sprite> replacedProps;
            public Sprite godRaySpr;
            public Sprite statueHead;
            public AudioClip sfxBell;
            public AudioClip sfxGate;
            public AudioClip sfxShrine;
            public AudioClip sfxCrack;
            public AudioClip sfxDeflect;
            public AudioClip sfxCrystal;
            public AudioClip sfxBossRoar;
            public AudioClip sfxBossDefeat;
            public AudioClip sfxPhantom;
            public PlayerController player;
            public CameraFollow cameraFollow;
            public Light2D globalLight;
            public SpriteRenderer statueRenderer;
            public Sprite statueIntactSprite;
            public SpriteRenderer statueAuraRenderer;
            public Light2D statueAuraLight;
            public ParticleSystem statueMysticDust;
            public AmbientTorch[] villageCensers;
            public SpriteRenderer elderRenderer;
            public Sprite elderNormalSprite;
            public SpriteRenderer youngVillagerRenderer;
            public Sprite youngNormalSprite;
        }

        public static void BuildBrandNewCampaign(CampaignContext ctx)
        {
            GameObject root = new GameObject("ShovelKnight_CampaignRoot");

            PaintAllStagesTilemap(ctx.groundMap, ctx.decorMap, ctx.bgWallMap, ctx);

            BuildStage0_Courtyard(root.transform, ctx);
            BuildStage1_SunkenPlains(root.transform, ctx);
            BuildStage2_ClockworkBelfry(root.transform, ctx);
            BuildStage3_CitadelAndBoss(root.transform, ctx);
            DecorateCuratedAtmosphere(ctx);
            AttachDevTeleportHotkeys(root.transform, ctx);

            Debug.Log("[ShovelCampaignBuilder] Built Pro-Gamer Verified V3 Shovel Knight + Dead Cells Campaign!");
        }

        // =========================================================================
        // TILEMAP GEOMETRY (WALKABLE SURFACE-Y CONVENTION, ZERO CLIPPING OR BLOCKS!)
        // =========================================================================
        private static void PaintAllStagesTilemap(Tilemap ground, Tilemap decor, Tilemap bgWall, CampaignContext ctx)
        {
            Tile grassMid = LoadTile("tile_grass_mid");
            Tile grassVar1 = LoadTile("tile_grass_flowers");
            Tile grassVar2 = LoadTile("tile_grass_mushrooms");
            Tile grassLeft = LoadTile("tile_grass_left");
            Tile grassRight = LoadTile("tile_grass_right");
            Tile dirtStone = LoadTile("tile_dirt_stone");
            Tile dirtCracked = LoadTile("tile_dirt_cracked");
            Tile ruinWall = LoadTile("tile_ruin_wall");
            Tile ruinWallMoss = LoadTile("tile_ruin_wall_moss");
            Tile runeWall = LoadTile("tile_rune_wall");
            Tile pillar = LoadTile("tile_ruin_pillar");
            Tile capital = LoadTile("tile_column_capital");
            Tile hangingVines = LoadTile("tile_hanging_vines");
            Tile bgBrick = LoadTile("tile_bg_wall");
            Tile bgBrickMoss = LoadTile("tile_bg_wall_moss");
            Tile bgCryptSlate = LoadTile("tile_bg_crypt_slate");
            Tile bgForgeCopper = LoadTile("tile_bg_forge_copper");
            Tile bgCitadelCrimson = LoadTile("tile_bg_citadel_crimson");
            Tile bgRuinsArch = LoadTile("tile_bg_ruins_arch");
            Tile stoneFloorSolid = LoadTile("tile_stone_floor_solid");
            Tile bridgeMid = LoadTile("tile_bridge_mid");
            Tile bridgeLeft = LoadTile("tile_bridge_left");
            Tile bridgeRight = LoadTile("tile_bridge_right");
            Tile slab = LoadTile("tile_stone_slab");
            Tile archTop = LoadTile("tile_arch_top");
            Tile pedestal = LoadTile("tile_pedestal");
            Tile waterTop = LoadTile("tile_water_top");
            Tile waterDeep = LoadTile("tile_water_deep");

            void FillFloor(int xMin, int xMax, int surfaceY, int depth = 14, bool stoneOnly = false)
            {
                int yTop = surfaceY - 1;
                int yBot = yTop - depth;
                Tile solidCap = stoneFloorSolid != null ? stoneFloorSolid : (slab != null ? slab : ruinWall);
                for (int x = xMin; x <= xMax; x++)
                {
                    Tile top = stoneOnly
                        ? solidCap
                        : ((x == xMin) ? grassLeft
                            : (x == xMax ? grassRight
                            : ((Mathf.Abs(x) % 5 == 0) ? grassVar1
                            : (Mathf.Abs(x) % 7 == 0 ? grassVar2 : grassMid))));
                    ground.SetTile(new Vector3Int(x, yTop, 0), top);
                    for (int y = yTop - 1; y >= yBot; y--)
                    {
                        ground.SetTile(new Vector3Int(x, y, 0), stoneOnly
                            ? (((x + y) % 3 == 0) ? ruinWallMoss : ruinWall)
                            : (((x + y) % 4 == 0) ? dirtCracked : dirtStone));
                    }
                }
            }

            void FillWall(int xMin, int xMax, int yMin, int yMax, bool runic = false)
            {
                for (int x = xMin; x <= xMax; x++)
                    for (int y = yMin; y <= yMax; y++)
                        ground.SetTile(new Vector3Int(x, y, 0), runic && (y % 4 == 0)
                            ? runeWall
                            : (((x + y) % 3 == 0) ? ruinWallMoss : ruinWall));
            }

            // 4 Distinct Biome Background Wall Architectures + Recessed Gothic Blind-Arch Colonnades!
            // style: 0 = Mossy Limestone Ruins, 1 = Cold Sapphire Slate Crypt, 2 = Riveted Bronze Forge, 3 = Crimson-Obsidian Citadel
            void FillBg(int xMin, int xMax, int yMin, int yMax, int style = 0)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    for (int y = yMin; y <= yMax; y++)
                    {
                        Tile chosen;
                        if (style == 1 && bgCryptSlate != null)
                            chosen = (Mathf.Abs(x) % 6 == 0 && (y - yMin) >= 3 && (y - yMin) % 5 == 0 && bgRuinsArch != null) ? bgRuinsArch : bgCryptSlate;
                        else if (style == 2 && bgForgeCopper != null)
                            chosen = ((x + y) % 9 == 0) ? bgBrick : bgForgeCopper;
                        else if (style == 3 && bgCitadelCrimson != null)
                            chosen = (Mathf.Abs(x) % 6 == 0 && (y - yMin) >= 3 && (y - yMin) % 5 == 0 && bgRuinsArch != null) ? bgRuinsArch : bgCitadelCrimson;
                        else
                            chosen = (Mathf.Abs(x) % 6 == 0 && (y - yMin) >= 3 && (y - yMin) % 5 == 0 && bgRuinsArch != null)
                                ? bgRuinsArch
                                : (((x + y) % 5 == 0) ? bgBrickMoss : bgBrick);

                        bgWall.SetTile(new Vector3Int(x, y, 0), chosen);
                    }
                }
            }

            void PaintBridge(int xMin, int xMax, int surfaceY, bool addVault = true)
            {
                int yTile = surfaceY - 1;
                for (int x = xMin; x <= xMax; x++)
                {
                    Tile t = (x == xMin) ? bridgeLeft : (x == xMax ? bridgeRight : bridgeMid);
                    ground.SetTile(new Vector3Int(x, yTile, 0), t);
                }
                if (addVault && ctx.fgEnvSprites != null && ctx.fgEnvSprites.TryGetValue("env_underbridge_vault", out Sprite vaultSpr))
                {
                    float cx = (xMin + xMax + 1) * 0.5f;
                    float span = xMax - xMin + 1;
                    GameObject vObj = new GameObject($"BridgeVault_{xMin}_{surfaceY}");
                    vObj.transform.SetParent(ctx.atmoRoot);
                    vObj.transform.position = new Vector3(cx, yTile - 0.1f, 0f);
                    vObj.transform.localScale = new Vector3(Mathf.Clamp(span / 4.2f, 0.7f, 2.5f), 0.9f, 1f);
                    SpriteRenderer sr = vObj.AddComponent<SpriteRenderer>();
                    sr.sprite = vaultSpr; sr.material = ctx.litMat; sr.sortingOrder = -2;
                }
            }

            void PaintArchway(int xLeft, int xRight, int floorY, int height = 5)
            {
                for (int y = floorY; y < floorY + height; y++)
                {
                    decor.SetTile(new Vector3Int(xLeft, y, 0), pillar);
                    decor.SetTile(new Vector3Int(xRight, y, 0), pillar);
                }
                decor.SetTile(new Vector3Int(xLeft, floorY + height - 1, 0), capital);
                decor.SetTile(new Vector3Int(xRight, floorY + height - 1, 0), capital);
                for (int x = xLeft; x <= xRight; x++)
                    decor.SetTile(new Vector3Int(x, floorY + height, 0), archTop);
                if (xRight - xLeft >= 2)
                    decor.SetTile(new Vector3Int(xLeft + 1, floorY + height - 1, 0), hangingVines);
            }

            void PaintWater(int xMin, int xMax, int ySurface, int yBot)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    decor.SetTile(new Vector3Int(x, ySurface, 0), waterTop);
                    for (int y = ySurface - 1; y >= yBot; y--)
                        decor.SetTile(new Vector3Int(x, y, 0), waterDeep);
                }
            }

            // Left boundary fortress wall — wide solid bastion extending far left (fixes Screenshot 1 sky leak!)
            FillWall(-28, -14, -14, 18);

            // =================================================================
            // STAGE 0: STREAMLINED INTERACTIVE TUTORIAL (ROOMS 0.1 – 0.3, X=-13..78)
            // =================================================================
            FillFloor(-13, 19, 0, 14);
            for (int x = -3; x <= 3; x++) ground.SetTile(new Vector3Int(x, -1, 0), pedestal);
            PaintArchway(11, 14, 0, 5);

            // Room 0.2: Rolling Hills Courtyard (X=15..42)
            FillFloor(19, 20, 1, 14);
            FillFloor(21, 25, 2, 14);
            FillFloor(26, 33, 0, 14);
            FillFloor(34, 42, 2, 14);
            FillBg(34, 43, 0, 12, style: 0);
            PaintArchway(39, 42, 2, 5);

            // Room 0.3: Trial of Resonance (X=43..78, Y=2) — Teaches Parry, Cloudstep Air-Jump Reset, Tether, Dive-Slam & [Q]!
            FillFloor(43, 52, 2, 14, stoneOnly: true);
            PaintWater(53, 59, 0, -8);
            FillFloor(55, 57, 2, 14, stoneOnly: true); // Mid stepping pier for forgiving Cloudstep/Tether practice!
            FillFloor(60, 63, 2, 14, stoneOnly: true);
            FillFloor(64, 67, -2, 10, stoneOnly: true);
            FillFloor(68, 69, 0, 12, stoneOnly: true);
            FillFloor(70, 78, 2, 14, stoneOnly: true);
            FillBg(43, 78, -2, 13, style: 0);
            PaintArchway(74, 77, 2, 5);

            // =================================================================
            // STAGE 1: EMERALD SUNKEN RUINS & BRONZE BELL-FOUNDRY (7 ROOMS + BOSS 1!)
            // =================================================================
            // Room 1.1: Sunken Causeway (43+S1 .. 78+S1) — Clean arched relic balcony (NO ugly L-box or yellow crystals!)
            FillFloor(43 + S1, 50 + S1, 2, 14);
            PaintWater(51 + S1, 66 + S1, 0, -8);
            FillFloor(57 + S1, 61 + S1, 2, 14);
            FillFloor(64 + S1, 65 + S1, 2, 14); // Crisp mossy stepping pier (replaces removed yellow PogoCrystals!)
            FillFloor(67 + S1, 78 + S1, 2, 14);
            PaintBridge(70 + S1, 76 + S1, 6, false);
            PaintArchway(69 + S1, 77 + S1, 2, 8); // Clean stone arcade framing the balcony (fixes Screenshot 3!)
            FillBg(70 + S1, 78 + S1, 2, 11, style: 0);

            // Room 1.2: Bastion Bridge (79+S1 .. 110+S1)
            FillFloor(79 + S1, 84 + S1, 2, 14, stoneOnly: true);
            FillFloor(85 + S1, 95 + S1, 1, 14, stoneOnly: true);
            PaintBridge(87 + S1, 95 + S1, 5, false);
            FillFloor(96 + S1, 110 + S1, 3, 14, stoneOnly: true);
            FillBg(78 + S1, 111 + S1, 0, 14, style: 0);
            PaintArchway(80 + S1, 83 + S1, 2, 5);
            PaintArchway(106 + S1, 109 + S1, 3, 5);

            // NEW Room 1.2b: Sunken Catacombs (111+S1 .. 146+S1, Y=3 — Cold Sapphire Slate Ossuary Expansion!)
            FillFloor(111 + S1, 121 + S1, 3, 14, stoneOnly: true);
            PaintWater(122 + S1, 134 + S1, 0, -8);
            FillFloor(126 + S1, 129 + S1, 3, 14, stoneOnly: true);
            FillFloor(135 + S1, 146 + S1, 3, 14, stoneOnly: true);
            PaintBridge(114 + S1, 120 + S1, 7, false); // Elevated ossuary gallery (3 full tiles clearance!)
            PaintBridge(136 + S1, 142 + S1, 7, false);
            FillBg(110 + S1, 147 + S1, -2, 15, style: 1);
            PaintArchway(112 + S1, 115 + S1, 3, 5);
            PaintArchway(143 + S1, 146 + S1, 3, 5);

            // Room 1.3: Bell-Chain Ravine (111+S1A .. 146+S1A)
            FillFloor(111 + S1A, 117 + S1A, 3, 14);
            PaintWater(118 + S1A, 137 + S1A, 0, -8);
            FillFloor(126 + S1A, 129 + S1A, 3, 14);
            FillFloor(132 + S1A, 133 + S1A, 3, 14); // Stepping pier replaces removed PogoCrystal!
            FillFloor(138 + S1A, 146 + S1A, 4, 14);

            // Room 1.3b: The Flooded Bell-Cloister (147+S1A .. 180+S1A, Y=4 — Fixed Bridge/Archway alignment!)
            FillFloor(147 + S1A, 155 + S1A, 4, 14, stoneOnly: true);
            PaintWater(156 + S1A, 169 + S1A, 1, -8);
            FillFloor(158 + S1A, 159 + S1A, 4, 14, stoneOnly: true); // Left aqueduct pier
            FillFloor(162 + S1A, 165 + S1A, 4, 14, stoneOnly: true); // Central aqueduct pier
            FillFloor(170 + S1A, 180 + S1A, 4, 14, stoneOnly: true);
            PaintBridge(169 + S1A, 174 + S1A, 8, false);             // Cleanly separated from Archway at X=176..179 (fixes Screenshot 5!)
            FillBg(146 + S1A, 181 + S1A, 0, 15, style: 0);
            PaintArchway(148 + S1A, 151 + S1A, 4, 5);
            PaintArchway(176 + S1A, 179 + S1A, 4, 5);

            // Room 1.4: The Cracked Crypt (147+S1B .. 178+S1B) — Cold Slate Ossuary Masonry!
            FillFloor(147 + S1B, 157 + S1B, 4, 2, stoneOnly: true);
            FillFloor(162 + S1B, 168 + S1B, 4, 2, stoneOnly: true);
            FillFloor(173 + S1B, 178 + S1B, 4, 14, stoneOnly: true);
            FillFloor(149 + S1B, 172 + S1B, -4, 10, stoneOnly: true);
            FillWall(147 + S1B, 149 + S1B, -4, 2);
            FillWall(147 + S1B, 149 + S1B, -12, -4);
            FillBg(146 + S1B, 179 + S1B, -6, 15, style: 1);

            // Room 1.5: DEDICATED BOSS 1 CHAMBER — THE SUNKEN BRONZE BELL-FOUNDRY (179+S1B .. 214+S1B)
            // Left Antechamber (179..183) -> Heavy Partition Wall + Boss Door (184..185) -> Isolated Sanctum (186..208) -> Exit Vault (209..214)
            FillFloor(179 + S1B, 214 + S1B, 4, 14, stoneOnly: true);
            FillBg(178 + S1B, 215 + S1B, 2, 17, style: 2);
            FillWall(179 + S1B, 214 + S1B, 16, 17);
            FillWall(184 + S1B, 185 + S1B, 9, 16); // Thick partition header above Boss Chamber Door!
            FillWall(209 + S1B, 211 + S1B, 9, 16); // Thick right sanctum bastion header above Exit Gate!
            PaintArchway(180 + S1B, 183 + S1B, 4, 5);
            PaintArchway(190 + S1B, 194 + S1B, 9, 5);
            PaintArchway(198 + S1B, 202 + S1B, 9, 5);
            PaintArchway(208 + S1B, 211 + S1B, 4, 5);

            // =================================================================
            // STAGE 2: MOLTEN CLOCKWORK BELFRY (7 ROOMS + BOSS 2!)
            // =================================================================
            // Room 2.1: Cloister of Echoes (215+S2 .. 248+S2)
            FillFloor(215 + S2, 234 + S2, 4, 14, stoneOnly: true);
            FillFloor(235 + S2, 248 + S2, 6, 14, stoneOnly: true);
            FillBg(214 + S2, 249 + S2, 2, 16, style: 2);

            // Room 2.2: Pendulum Shaft Vertical Climb (249+S2 .. 278+S2, Y=4 -> 18)
            FillFloor(249 + S2, 278 + S2, 4, 14, stoneOnly: true);
            FillBg(248 + S2, 279 + S2, 2, 29, style: 2);
            FillWall(248 + S2, 249 + S2, 15, 29);
            PaintBridge(242 + S2, 249 + S2, 11, false);
            FillWall(240 + S2, 241 + S2, 10, 16);
            FillWall(240 + S2, 249 + S2, 15, 16);
            FillBg(240 + S2, 250 + S2, 9, 16, style: 2);
            FillWall(278 + S2, 279 + S2, 4, 17);
            FillFloor(266 + S2, 269 + S2, 6, 4, stoneOnly: true);
            FillFloor(270 + S2, 277 + S2, 7, 5, stoneOnly: true);
            PaintBridge(250 + S2, 258 + S2, 11, false);
            PaintBridge(260 + S2, 264 + S2, 13, false);
            PaintBridge(271 + S2, 279 + S2, 18, false);

            // NEW Room 2.2b: Smelting Foundry (279+S2 .. 314+S2, Y=18 — Molten Forging Hall Expansion!)
            FillFloor(279 + S2, 288 + S2, 18, 14, stoneOnly: true);
            FillFloor(295 + S2, 298 + S2, 18, 14, stoneOnly: true); // Central anvil pier over forge pit
            FillFloor(305 + S2, 314 + S2, 18, 14, stoneOnly: true);
            PaintBridge(306 + S2, 312 + S2, 22, false);             // Elevated Priest gallery (3 full tiles clearance!)
            FillBg(278 + S2, 315 + S2, 12, 31, style: 2);
            FillWall(279 + S2, 314 + S2, 29, 30);
            PaintArchway(280 + S2, 283 + S2, 18, 5);
            PaintArchway(311 + S2, 314 + S2, 18, 5);

            // Room 2.3: Executioner's Hall (279+S2A .. 314+S2A, Y=18)
            FillFloor(279 + S2A, 305 + S2A, 18, 14, stoneOnly: true);
            FillFloor(306 + S2A, 314 + S2A, 20, 16, stoneOnly: true);
            FillBg(278 + S2A, 315 + S2A, 16, 31, style: 2);
            FillWall(279 + S2A, 314 + S2A, 29, 30);
            PaintArchway(280 + S2A, 283 + S2A, 18, 5);

            // Room 2.3b: The Furnace Gearworks (315+S2A .. 350+S2A, Y=18)
            FillFloor(315 + S2A, 323 + S2A, 18, 14, stoneOnly: true);
            FillFloor(331 + S2A, 336 + S2A, 18, 14, stoneOnly: true);
            FillFloor(343 + S2A, 350 + S2A, 18, 14, stoneOnly: true);
            PaintBridge(329 + S2A, 338 + S2A, 23, false);
            FillBg(314 + S2A, 351 + S2A, 14, 31, style: 2);
            FillWall(315 + S2A, 350 + S2A, 29, 30);
            PaintArchway(316 + S2A, 319 + S2A, 18, 5);
            PaintArchway(346 + S2A, 349 + S2A, 18, 5);

            // Room 2.4: Gale Parapet (315+S2B .. 354+S2B, Outdoor Sky Bridge!)
            FillFloor(315 + S2B, 321 + S2B, 18, 14);
            FillFloor(331 + S2B, 337 + S2B, 18, 14);
            PaintBridge(331 + S2B, 337 + S2B, 23, false);
            FillFloor(348 + S2B, 354 + S2B, 18, 14);

            // Room 2.5: DEDICATED BOSS 2 CHAMBER — THE GRAND CLOCKWORK HOROLOGIUM (355+S2B .. 392+S2B, Y=18, Ceiling Y=30!)
            FillFloor(355 + S2B, 392 + S2B, 18, 14, stoneOnly: true);
            FillBg(354 + S2B, 393 + S2B, 16, 32, style: 2);
            FillWall(361 + S2B, 362 + S2B, 23, 30); // Heavy Horologium header above Boss Chamber Door!
            FillWall(387 + S2B, 389 + S2B, 23, 30); // Heavy Horologium header above Exit Gate!
            FillWall(355 + S2B, 392 + S2B, 30, 31);
            PaintArchway(356 + S2B, 359 + S2B, 18, 5);
            PaintArchway(387 + S2B, 390 + S2B, 18, 5);

            // =================================================================
            // STAGE 3: CRIMSON ECLIPSE CITADEL & ASTRAL SUMMIT (7 ROOMS + FINAL BOSS 3!)
            // =================================================================
            // Room 3.1: Hall of Iron Bells (355+S3 .. 394+S3, Y=18)
            FillFloor(355 + S3, 370 + S3, 18, 14, stoneOnly: true);
            FillFloor(371 + S3, 380 + S3, 15, 11, stoneOnly: true);
            FillFloor(381 + S3, 394 + S3, 18, 14, stoneOnly: true);
            FillBg(354 + S3, 395 + S3, 14, 30, style: 3);
            PaintArchway(356 + S3, 359 + S3, 18, 5);

            // Room 3.1b: The Astral Bridge of Echoes (395+S3 .. 430+S3, Y=18 — Open Eclipse Sky Bridge!)
            FillFloor(395 + S3, 403 + S3, 18, 14, stoneOnly: true);
            FillFloor(412 + S3, 417 + S3, 18, 14, stoneOnly: true);
            FillFloor(423 + S3, 430 + S3, 18, 14, stoneOnly: true);
            PaintBridge(412 + S3, 417 + S3, 23, false);

            // NEW Room 3.1c: The Crimson Nave (431+S3 .. 466+S3, Y=18 — Grand Citadel Cathedral Hall Expansion!)
            FillFloor(431 + S3, 466 + S3, 18, 14, stoneOnly: true);
            PaintBridge(437 + S3, 443 + S3, 23, false); // Left choir balcony (4 full tiles clearance!)
            PaintBridge(453 + S3, 459 + S3, 23, false); // Right choir balcony
            FillBg(430 + S3, 467 + S3, 14, 32, style: 3);
            FillWall(431 + S3, 466 + S3, 30, 31);
            PaintArchway(432 + S3, 435 + S3, 18, 5);
            PaintArchway(462 + S3, 465 + S3, 18, 5);

            // Room 3.2: Bell-Tower Ascent (395+S3B .. 424+S3B, Y=18 -> 34) — Sealed lower-right foundation (fixes Screenshot 7!)
            FillFloor(395 + S3B, 424 + S3B, 18, 14, stoneOnly: true);
            FillBg(394 + S3B, 434 + S3B, 4, 43, style: 3);
            FillWall(394 + S3B, 395 + S3B, 23, 42);
            FillWall(424 + S3B, 434 + S3B, 4, 33); // Completely seals the bottom-right tower cutout!
            FillWall(395 + S3B, 424 + S3B, 41, 42);
            FillFloor(416 + S3B, 423 + S3B, 20, 4, stoneOnly: true);
            PaintBridge(396 + S3B, 404 + S3B, 25, false);
            PaintBridge(408 + S3B, 412 + S3B, 28, false);
            PaintBridge(414 + S3B, 423 + S3B, 29, false);
            PaintBridge(412 + S3B, 424 + S3B, SummitFloorY, false);

            // Room 3.2b: The Penitent's Spire (425+S3B .. 456+S3B, Y=34)
            FillFloor(425 + S3B, 456 + S3B, SummitFloorY, 14, stoneOnly: true);
            PaintBridge(438 + S3B, 444 + S3B, SummitFloorY + 4, false);
            FillBg(424 + S3B, 457 + S3B, SummitFloorY - 2, SummitFloorY + 12, style: 3);
            PaintArchway(426 + S3B, 429 + S3B, SummitFloorY, 5);
            PaintArchway(452 + S3B, 455 + S3B, SummitFloorY, 5);

            // Room 3.3: Sanctuary Preparation Altar (425+S3C .. 442+S3C, Y=34)
            FillFloor(425 + S3C, 442 + S3C, SummitFloorY, 14, stoneOnly: true);
            FillBg(424 + S3C, 443 + S3C, SummitFloorY - 2, SummitFloorY + 12, style: 3);
            FillWall(442 + S3C, 443 + S3C, SummitFloorY + 5, SummitFloorY + 12);
            PaintArchway(439 + S3C, 442 + S3C, SummitFloorY, 5);

            // Room 3.4: DEDICATED BOSS 3 CHAMBER — THE ASTRAL ECLIPSE SANCTUM (443+S3C .. 480+S3C, Y=34)
            FillFloor(443 + S3C, 480 + S3C, SummitFloorY, 14, stoneOnly: true);
            FillWall(448 + S3C, 449 + S3C, SummitFloorY + 5, SummitFloorY + 14, runic: true); // Eclipse portal header above Boss Door!
            FillWall(477 + S3C, 488 + S3C, SummitFloorY - 12, SummitFloorY + 20, runic: true);
            FillBg(443 + S3C, 477 + S3C, SummitFloorY - 2, SummitFloorY + 4, style: 3);
        }

        // =========================================================================
        // STAGE 0 — BELLKEEPER'S COURTYARD (INSTANT ACTION IN 3 SECONDS!)
        // =========================================================================
        private static void BuildStage0_Courtyard(Transform parent, CampaignContext ctx)
        {
            GameObject s0 = new GameObject("Stage0_BellkeepersCourtyard");
            s0.transform.SetParent(parent);

            SpawnRoomBounds(ctx.roomsRoot, "Room0_1_VillagePlaza", new Vector3(0.5f, 4.5f, 0f), new Vector2(28f, 15f),
                new Vector2(-3.0f, 3.0f), new Vector2(4.5f, 4.4f), new Vector3(-5.5f, 0.1f, 0f),
                CourtyardLight, 0.76f, ctx, updateCheckpoint: false, placeWaystone: false);

            SpawnBreakableProp(s0.transform, "Village_Urn_1", new Vector3(4.8f, 0f, 0f), BreakablePropKind.Urn, false, ctx);
            SpawnBreakableProp(s0.transform, "Village_Crate_1", new Vector3(6.2f, 0f, 0f), BreakablePropKind.Crate, false, ctx);
            SpawnTutorialPrompt(s0.transform, "Tut_MoveJump", new Vector3(4.5f, 3.0f, 0f), new Vector2(14f, 10f), "[A / D]  &  [SPACE]", "Hareket Et, Zıpla  •  [SOL TIK] ile Engelleri Kır");

            // Room 0.2: Open Rolling Hills Courtyard — Teaches Heavy Combo, Charged Wave & Dodge Roll!
            SpawnRoomBounds(ctx.roomsRoot, "Room0_2_FirstStrikeCourtyard", new Vector3(28.5f, 4.5f, 0f), new Vector2(28f, 15f),
                new Vector2(24.5f, 3.3f), new Vector2(33.5f, 4.8f), new Vector3(16.0f, 0.1f, 0f),
                CourtyardLight, 0.78f, ctx);

            SpawnStageTitle(s0.transform, "Title_Stage0", new Vector3(16.5f, 2f, 0f), "BAŞLANGIÇ", "EĞİTİM AVLUSU");
            SpawnTutorialPrompt(s0.transform, "Tut_HeavyCombo", new Vector3(22.0f, 4.0f, 0f), new Vector2(9.5f, 10f), "[SOL TIK / J]", "3'lü Saldırı Kombosu  •  Basılı Tut: Yüklü Yankı Dalgası");
            SpawnTutorialPrompt(s0.transform, "Tut_Roll", new Vector3(31.8f, 4.0f, 0f), new Vector2(10.0f, 10f), "[SHIFT / C]", "Yerde: Yuvarlanma (Saldırılardan Hasarsız Geç!)  •  Havada: Hızlı Atılma");

            SpawnTreasureChest(s0.transform, "Courtyard_HillChest", new Vector3(23.2f, 2.0f, 0f), 150, true, ctx);
            SpawnBreakableProp(s0.transform, "Courtyard_HillUrn", new Vector3(21.4f, 2.0f, 0f), BreakablePropKind.Urn, false, ctx);
            SpawnAshKnight(s0.transform, "Courtyard_AshKnight", new Vector3(29.5f, -0.06f, 0f), 26.2f, 33.0f, ctx);
            SpawnIronHound(s0.transform, "Courtyard_IronHound", new Vector3(38.0f, 1.94f, 0f), 34.8f, 41.2f, ctx);

            // Room 0.3: Trial of Resonance (X=43..78, Y=2) — Clean V9 Tutorial (Parry, Cloudstep Air-Jump, Tether, Dive-Slam, [Q]!)
            SpawnRoomBounds(ctx.roomsRoot, "Room0_3_TrialOfResonance", new Vector3(60.5f, 5.0f, 0f), new Vector2(36f, 16f),
                new Vector2(53.0f, 4.0f), new Vector2(68.5f, 5.6f), new Vector3(44.5f, 2.1f, 0f),
                CourtyardLight, 0.78f, ctx);

            // 1. Parry & Orb Deflection Station
            SpawnTutorialPrompt(s0.transform, "Tut_Parry", new Vector3(47.5f, 4.8f, 0f), new Vector2(8.0f, 10f), "[E / F]", "Kalkan Karşılama — Saldırıları & Küreleri Geri Yansıt!");
            SpawnStonePriest(s0.transform, "Tut_PracticePriest", new Vector3(51.2f, 1.94f, 0f), ctx);
            // 2. Cloudstep Hit-to-Reset Air Jump + Tether Bell Station (NO yellow crystals!)
            SpawnTutorialPrompt(s0.transform, "Tut_CloudstepTether", new Vector3(56.0f, 5.5f, 0f), new Vector2(9.0f, 10f), "[SAĞ TIK / K] Çana Git  •  HAVADA [SOL TIK] + [SPACE]", "Çana Sağ Tıkla Tutun & Fırlatıl  •  Havada Vurunca Tekrar Zıpla!");
            SpawnBell(s0.transform, "Tut_TetherBell", new Vector3(56.2f, 7.2f, 0f), ctx, 12f);
            SpawnBellWraith(s0.transform, "Tut_CloudstepWraith", new Vector3(56.2f, 4.4f, 0f), ctx);
            SpawnHazard(s0.transform, "Hazard_Tut_Canal", new Vector3(56.0f, -2.2f, 0f), new Vector2(8f, 1.6f));
            // 3. Dive-Slam Station (CORRECT keybind: S + SPACE while airborne!)
            SpawnTutorialPrompt(s0.transform, "Tut_DiveSlam", new Vector3(65.5f, 5.0f, 0f), new Vector2(7.5f, 10f), "[HAVADA S + SPACE]", "Yere Çakılma — Çatlak Taş Zemini Parçala!");
            SpawnBreakableProp(s0.transform, "Tut_DiveSlam_L", new Vector3(65.0f, 1.65f, 0f), BreakablePropKind.DiveSlamFloor, false, ctx);
            SpawnBreakableProp(s0.transform, "Tut_DiveSlam_R", new Vector3(67.0f, 1.65f, 0f), BreakablePropKind.DiveSlamFloor, false, ctx);
            SpawnTreasureChest(s0.transform, "Tut_VaultChest", new Vector3(65.5f, -2.0f, 0f), 120, true, ctx);
            // 4. Signature Ability [Q] ÇAN YANKISI / YANKI HÜCUMU Station!
            SpawnTutorialPrompt(s0.transform, "Tut_EchoStrike", new Vector3(73.5f, 4.8f, 0f), new Vector2(9.0f, 10f), "[Q] ÇAN YANKISI", "Sol Üst Sarı Bar %75 Dolunca [Q]: Kalkan Kırar & Hücum!  •  [V] Basılı Tut: Can Yenile");
            SpawnBreakableProp(s0.transform, "Tut_ResonanceUrn", new Vector3(70.8f, 2.0f, 0f), BreakablePropKind.Urn, false, ctx);
            SpawnShieldSentinel(s0.transform, "Tut_ShieldPractice", new Vector3(74.8f, 1.94f, 0f), 71.5f, 76.8f, ctx);
        }

        // =========================================================================
        // STAGE 1 — EMERALD SUNKEN RUINS & BRONZE BELL-FOUNDRY (7 ROOMS + BOSS 1)
        // =========================================================================
        private static void BuildStage1_SunkenPlains(Transform parent, CampaignContext ctx)
        {
            GameObject s1 = new GameObject("Stage1_EmeraldSunkenRuins");
            s1.transform.SetParent(parent);

            // Room 1.1: Sunken Causeway (43+S1 .. 78+S1) — ZERO PogoCrystals!
            SpawnRoomBounds(ctx.roomsRoot, "Room1_1_SunkenCauseway", new Vector3(60.5f + S1, 5.5f, 0f), new Vector2(36f, 15f),
                new Vector2(53.0f + S1, 4.2f), new Vector2(68.5f + S1, 5.6f), new Vector3(45.0f + S1, 2.1f, 0f),
                PlainsLight, 0.76f, ctx);

            SpawnStageTitle(s1.transform, "Title_Stage1", new Vector3(45.5f + S1, 4f, 0f), "AŞAMA I", "ZÜMRÜT BATIK HARABELER");
            SpawnBreakableProp(s1.transform, "R1_1_Urn_Entry", new Vector3(47.5f + S1, 2f, 0f), BreakablePropKind.Urn, false, ctx);
            SpawnMovingPlatform(s1.transform, "R1_1_MoatPlat", new Vector3(53.0f + S1, 1.85f, 0f), new Vector3(2.4f, 0f, 0f), 1.30f, 0f, ctx);
            SpawnBeetle(s1.transform, "R1_1_Beetle", new Vector3(59.0f + S1, 1.86f, 0f), 57.4f + S1, 61.2f + S1, ctx);
            SpawnBell(s1.transform, "R1_1_MoatBell", new Vector3(64.5f + S1, 6.8f, 0f), ctx, 12f);
            SpawnAshKnight(s1.transform, "R1_1_AshKnight", new Vector3(72.0f + S1, 1.94f, 0f), 68.0f + S1, 76.8f + S1, ctx);
            SpawnHazard(s1.transform, "Hazard_R1_1_Moat", new Vector3(59.0f + S1, -2.2f, 0f), new Vector2(18f, 1.8f));
            SpawnBreakableProp(s1.transform, "R1_1_SecretWall", new Vector3(70.5f + S1, 6.0f, 0f), BreakablePropKind.SecretWall, false, ctx);
            SpawnTreasureChest(s1.transform, "R1_1_SecretChest", new Vector3(74.2f + S1, 6.0f, 0f), 150, true, ctx);

            // Room 1.2: Bastion Bridge (79+S1 .. 110+S1)
            SpawnRoomBounds(ctx.roomsRoot, "Room1_2_BastionBridge", new Vector3(94.5f + S1, 5.5f, 0f), new Vector2(32f, 14f),
                new Vector2(89.0f + S1, 4.6f), new Vector2(100.5f + S1, 5.8f), new Vector3(81.0f + S1, 2.1f, 0f),
                PlainsLight, 0.74f, ctx);

            SpawnShieldSentinel(s1.transform, "R1_2_ShieldSentinel", new Vector3(90.5f + S1, 0.94f, 0f), 85.8f + S1, 94.8f + S1, ctx);
            SpawnTreasureChest(s1.transform, "R1_2_CatwalkChest", new Vector3(91.5f + S1, 5.0f, 0f), 120, false, ctx);
            SpawnBreakableProp(s1.transform, "R1_2_CatwalkUrn", new Vector3(89.0f + S1, 5.0f, 0f), BreakablePropKind.Urn, false, ctx);
            SpawnCenserAcolyte(s1.transform, "R1_2_CenserAcolyte", new Vector3(103.5f + S1, 2.94f, 0f), 97.5f + S1, 108.5f + S1, ctx);

            // NEW Room 1.2b: Sunken Catacombs (111+S1 .. 146+S1 — Sapphire Slate Ossuary Expansion!)
            SpawnRoomBounds(ctx.roomsRoot, "Room1_2b_SunkenCatacombs", new Vector3(128.5f + S1, 6.5f, 0f), new Vector2(36f, 15f),
                new Vector2(121.0f + S1, 5.4f), new Vector2(136.5f + S1, 7.2f), new Vector3(113.0f + S1, 3.1f, 0f),
                CryptLight, 0.72f, ctx);

            SpawnAshKnight(s1.transform, "R1_2b_EntryKnight", new Vector3(117.5f + S1, 2.94f, 0f), 112.5f + S1, 120.5f + S1, ctx);
            SpawnTreasureChest(s1.transform, "R1_2b_GalleryChest", new Vector3(117.0f + S1, 7.0f, 0f), 150, true, ctx);
            SpawnSwingingBell(s1.transform, "R1_2b_CanalBell", new Vector3(128.0f + S1, 8.8f, 0f), ctx, 14f);
            SpawnCenserAcolyte(s1.transform, "R1_2b_PierAcolyte", new Vector3(127.5f + S1, 2.94f, 0f), 126.3f + S1, 128.8f + S1, ctx);
            SpawnGargoyleStalker(s1.transform, "R1_2b_GalleryGargoyle", new Vector3(139.0f + S1, 6.94f, 0f), ctx);
            SpawnShieldSentinel(s1.transform, "R1_2b_ExitSentinel", new Vector3(140.0f + S1, 2.94f, 0f), 136.0f + S1, 145.0f + S1, ctx);
            SpawnHazard(s1.transform, "Hazard_R1_2b_Canal", new Vector3(128.0f + S1, -2.0f, 0f), new Vector2(15f, 1.8f));

            // Room 1.3: Bell-Chain Ravine (111+S1A .. 146+S1A)
            SpawnRoomBounds(ctx.roomsRoot, "Room1_3_BellChainRavine", new Vector3(128.5f + S1A, 6.0f, 0f), new Vector2(36f, 15f),
                new Vector2(121.0f + S1A, 4.4f), new Vector2(136.5f + S1A, 6.8f), new Vector3(113.0f + S1A, 3.1f, 0f),
                PlainsLight, 0.76f, ctx);

            SpawnMovingPlatform(s1.transform, "R1_3_HorizPlat", new Vector3(120.2f + S1A, 2.8f, 0f), new Vector3(3.8f, 0f, 0f), 1.20f, 0f, ctx);
            SpawnBell(s1.transform, "R1_3_RavineBell", new Vector3(128.0f + S1A, 7.6f, 0f), ctx, 14f);
            SpawnBellWraith(s1.transform, "R1_3_BellWraith", new Vector3(129.0f + S1A, 5.8f, 0f), ctx);
            SpawnMovingPlatform(s1.transform, "R1_3_VertPlat", new Vector3(135.4f + S1A, 2.4f, 0f), new Vector3(0f, 2.0f, 0f), 1.35f, 1.1f, ctx);
            SpawnBreakableProp(s1.transform, "R1_3_ExitUrn1", new Vector3(141.0f + S1A, 4.0f, 0f), BreakablePropKind.Urn, false, ctx);
            SpawnBreakableProp(s1.transform, "R1_3_ExitCrate", new Vector3(142.8f + S1A, 4.0f, 0f), BreakablePropKind.Crate, true, ctx);
            SpawnHazard(s1.transform, "Hazard_R1_3_Ravine", new Vector3(128.0f + S1A, -2.4f, 0f), new Vector2(24f, 1.8f));

            // Room 1.3b: The Flooded Bell-Cloister (147+S1A .. 180+S1A, Y=4 — Fixed Balcony & ZERO PogoCrystals!)
            SpawnRoomBounds(ctx.roomsRoot, "Room1_3b_FloodedCloister", new Vector3(163.5f + S1A, 7.5f, 0f), new Vector2(34f, 15f),
                new Vector2(157.0f + S1A, 6.2f), new Vector2(170.5f + S1A, 8.0f), new Vector3(149.0f + S1A, 4.1f, 0f),
                PlainsLight, 0.74f, ctx);

            SpawnCenserAcolyte(s1.transform, "R1_3b_EntryAcolyte", new Vector3(152.5f + S1A, 3.94f, 0f), 148.5f + S1A, 154.5f + S1A, ctx);
            SpawnShieldSentinel(s1.transform, "R1_3b_PierSentinel", new Vector3(163.5f + S1A, 3.94f, 0f), 162.3f + S1A, 164.8f + S1A, ctx);
            SpawnBell(s1.transform, "R1_3b_AqueductBell", new Vector3(167.0f + S1A, 9.2f, 0f), ctx, 13f);
            SpawnMovingPlatform(s1.transform, "R1_3b_CanalPlat", new Vector3(167.5f + S1A, 3.8f, 0f), new Vector3(0.6f, 0f, 0f), 1.30f, 0f, ctx);
            SpawnIronHound(s1.transform, "R1_3b_ExitHound", new Vector3(175.0f + S1A, 3.94f, 0f), 170.8f + S1A, 179.0f + S1A, ctx);
            SpawnTreasureChest(s1.transform, "R1_3b_BalconyChest", new Vector3(172.0f + S1A, 8.0f, 0f), 160, true, ctx);
            SpawnHazard(s1.transform, "Hazard_R1_3b_Canal", new Vector3(163.0f + S1A, -1.6f, 0f), new Vector2(16f, 1.8f));

            // Room 1.4: The Cracked Crypt (147+S1B .. 178+S1B)
            SpawnRoomBounds(ctx.roomsRoot, "Room1_4_CrackedCrypt", new Vector3(162.5f + S1B, 3.0f, 0f), new Vector2(32f, 20f),
                new Vector2(157.0f + S1B, 0.2f), new Vector2(168.5f + S1B, 6.2f), new Vector3(149.0f + S1B, 4.1f, 0f),
                CryptLight, 0.68f, ctx);

            SpawnBreakableProp(s1.transform, "R1_4_DiveSlamFloor_L", new Vector3(159.0f + S1B, 3.65f, 0f), BreakablePropKind.DiveSlamFloor, false, ctx);
            SpawnBreakableProp(s1.transform, "R1_4_DiveSlamFloor_R", new Vector3(161.0f + S1B, 3.65f, 0f), BreakablePropKind.DiveSlamFloor, false, ctx);
            SpawnBreakableProp(s1.transform, "R1_4_CryptInnerWall", new Vector3(167.0f + S1B, -4.0f, 0f), BreakablePropKind.SecretWall, false, ctx);
            SpawnShieldSentinel(s1.transform, "R1_4_UpperSentinel", new Vector3(154.0f + S1B, 3.94f, 0f), 150.5f + S1B, 157.0f + S1B, ctx);
            SpawnIronHound(s1.transform, "R1_4_UpperHound", new Vector3(175.0f + S1B, 3.94f, 0f), 173.2f + S1B, 177.2f + S1B, ctx);
            SpawnEchoShrine(s1.transform, "R1_4_SecretMaxHpShrine", new Vector3(152.2f + S1B, -4.0f, 0f), EchoShrineUpgrade.UpgradeKind.MaxHealthHeart, ctx);
            SpawnTreasureChest(s1.transform, "R1_4_CryptChest", new Vector3(155.5f + S1B, -4.0f, 0f), 150, true, ctx);
            SpawnCenserAcolyte(s1.transform, "R1_4_CryptAcolyte", new Vector3(161.5f + S1B, -4.06f, 0f), 156.5f + S1B, 165.8f + S1B, ctx);
            SpawnMovingPlatform(s1.transform, "R1_4_CryptLift", new Vector3(171.0f + S1B, -3.5f, 0f), new Vector3(0f, 7.6f, 0f), 1.05f, 0f, ctx);

            // Room 1.5: DEDICATED BOSS 1 CHAMBER — INTERACTIVE BOSS DOOR + ISOLATED CHAMBER CAMERA + SHOW INTRO!
            SpawnRoomBounds(ctx.roomsRoot, "Room1_5_BronzeBellFoundry", new Vector3(196.5f + S1B, 8.5f, 0f), new Vector2(36f, 16f),
                new Vector2(188.5f + S1B, 8.4f), new Vector2(204.5f + S1B, 8.8f), new Vector3(181.2f + S1B, 4.1f, 0f),
                new Color(0.94f, 0.78f, 0.58f, 1f), 0.76f, ctx, lockToArenaCenter: false);

            SpawnBreakableProp(s1.transform, "R1_5_PreBossUrn", new Vector3(182.6f + S1B, 4.0f, 0f), BreakablePropKind.Urn, true, ctx);
            ResonanceGate stage1Gate = SpawnGate(s1.transform, "R1_5_CloisterGate", new Vector3(209.5f + S1B, 4.0f, 0f), ctx);
            stage1Gate.lockedByBoss = true;
            SpawnBell(s1.transform, "R1_5_ArenaBell_L", new Vector3(191.5f + S1B, 9.8f, 0f), ctx, 18f);
            SpawnBell(s1.transform, "R1_5_ArenaBell_R", new Vector3(202.5f + S1B, 9.8f, 0f), ctx, 18f);
            GameObject boss1Obj = SpawnBronzeBellwardenBoss(s1.transform, "Boss1_BronzeBellwarden",
                new Vector3(202.5f + S1B, 3.92f, 0f), 187.5f + S1B, 207.2f + S1B, 188.5f + S1B, stage1Gate, ctx);
            SpawnBossChamberDoor(s1.transform, "Boss1_ChamberDoor", "TUNÇ ÇAN MUHAFIZI",
                new Vector3(184.5f + S1B, 4.0f, 0f),
                new Vector3(188.2f + S1B, 4.0f, 0f),
                new Vector2(197.0f + S1B, 9.2f), 1.12f,
                new Color(1.00f, 0.74f, 0.26f, 1f), boss1Obj, ctx);
        }

        // =========================================================================
        // STAGE 2 — MOLTEN CLOCKWORK BELFRY (7 ROOMS + BESPOKE BOSS 2 HOROLOGIUM)
        // =========================================================================
        private static void BuildStage2_ClockworkBelfry(Transform parent, CampaignContext ctx)
        {
            GameObject s2 = new GameObject("Stage2_MoltenClockworkBelfry");
            s2.transform.SetParent(parent);

            // Room 2.1: Cloister of Echoes (215+S2 .. 248+S2) — Seamless X=[320.5..354.5] & full jump headroom!
            SpawnRoomBounds(ctx.roomsRoot, "Room2_1_CloisterOfEchoes", new Vector3(231.5f + S2, 8.5f, 0f), new Vector2(34f, 14.0f),
                new Vector2(225.0f + S2, 7.0f), new Vector2(238.5f + S2, 8.4f), new Vector3(217.0f + S2, 4.1f, 0f),
                BelfryLight, 0.74f, ctx);

            SpawnStageTitle(s2.transform, "Title_Stage2", new Vector3(217.5f + S2, 6f, 0f), "AŞAMA II", "ERİMİŞ SAAT KULESİ");
            SpawnAshKnight(s2.transform, "R2_1_AshKnight", new Vector3(225.0f + S2, 3.94f, 0f), 220.0f + S2, 229.5f + S2, ctx);
            CrystalBarrier r21Barrier = SpawnCrystalBarrier(s2.transform, "R2_1_CrystalBarrier", new Vector3(231.5f + S2, 4.0f, 0f), ctx);
            StonePriest r21Priest = SpawnStonePriest(s2.transform, "R2_1_StonePriest", new Vector3(238.0f + S2, 5.94f, 0f), ctx);
            r21Priest.shatterBarrierOnDefeat = r21Barrier;
            SpawnBell(s2.transform, "R2_1_PhantomBell", new Vector3(224.0f + S2, 9.0f, 0f), ctx, 15f);
            SpawnPhantomPlatform(s2.transform, "R2_1_Phantom_1", new Vector3(228.0f + S2, 7.4f, 0f), ctx);
            SpawnPhantomPlatform(s2.transform, "R2_1_Phantom_2", new Vector3(234.0f + S2, 8.6f, 0f), ctx);
            SpawnBreakableProp(s2.transform, "R2_1_Crate", new Vector3(243.5f + S2, 6.0f, 0f), BreakablePropKind.Crate, true, ctx);

            // Room 2.2: Pendulum Shaft Vertical Climb (249+S2 .. 278+S2) — Covers secret alcove & right exit cleanly!
            SpawnRoomBounds(ctx.roomsRoot, "Room2_2_PendulumShaft", new Vector3(260.5f + S2, 14.0f, 0f), new Vector2(39f, 26f),
                new Vector2(252.5f + S2, 7.8f), new Vector2(270.0f + S2, 19.2f), new Vector3(251.0f + S2, 4.1f, 0f),
                BelfryLight, 0.72f, ctx);

            SpawnIronHound(s2.transform, "R2_2_GroundHound", new Vector3(261.0f + S2, 3.94f, 0f), 253.0f + S2, 270.0f + S2, ctx);
            SpawnMovingPlatform(s2.transform, "R2_2_MidPlat", new Vector3(266.0f + S2, 9.0f, 0f), new Vector3(-6.2f, 0f, 0f), 1.25f, 0f, ctx);
            SpawnSwingingBell(s2.transform, "R2_2_SwingBell_1", new Vector3(263.0f + S2, 15.6f, 0f), ctx, 12f);
            SpawnGargoyleStalker(s2.transform, "R2_2_BalconyGargoyle", new Vector3(256.8f + S2, 10.94f, 0f), ctx);
            SpawnShieldSentinel(s2.transform, "R2_2_BalconySentinel", new Vector3(254.0f + S2, 10.94f, 0f), 251.2f + S2, 256.0f + S2, ctx);
            SpawnBreakableProp(s2.transform, "R2_2_SecretWall", new Vector3(249.6f + S2, 11.0f, 0f), BreakablePropKind.SecretWall, false, ctx);
            SpawnEchoShrine(s2.transform, "R2_2_SecretTetherShrine", new Vector3(244.8f + S2, 11.0f, 0f), EchoShrineUpgrade.UpgradeKind.TetherRangeBoost, ctx);
            SpawnTreasureChest(s2.transform, "R2_2_SecretChest", new Vector3(247.2f + S2, 11.0f, 0f), 150, false, ctx);
            SpawnSwingingBell(s2.transform, "R2_2_SwingBell_2", new Vector3(264.5f + S2, 19.2f, 0f), ctx, 12f);
            SpawnMovingPlatform(s2.transform, "R2_2_TopPlat", new Vector3(265.2f + S2, 15.6f, 0f), new Vector3(3.4f, 0f, 0f), 1.30f, 1.4f, ctx);

            // NEW Room 2.2b: Smelting Foundry (279+S2 .. 314+S2, Y=18 — Molten Bronze Forge Hall Expansion!)
            SpawnRoomBounds(ctx.roomsRoot, "Room2_2b_SmeltingFoundry", new Vector3(296.5f + S2, 22.5f, 0f), new Vector2(36f, 15f),
                new Vector2(289.5f + S2, 21.4f), new Vector2(304.0f + S2, 23.0f), new Vector3(281.5f + S2, 18.1f, 0f),
                BelfryLight, 0.75f, ctx);

            SpawnShieldSentinel(s2.transform, "R2_2b_EntrySentinel", new Vector3(285.0f + S2, 17.94f, 0f), 280.5f + S2, 287.5f + S2, ctx);
            SpawnMovingPlatform(s2.transform, "R2_2b_SmeltPlat_L", new Vector3(290.5f + S2, 17.8f, 0f), new Vector3(2.4f, 0f, 0f), 1.25f, 0f, ctx);
            SpawnCenserAcolyte(s2.transform, "R2_2b_AnvilAcolyte", new Vector3(296.5f + S2, 17.94f, 0f), 295.3f + S2, 297.7f + S2, ctx);
            SpawnMovingPlatform(s2.transform, "R2_2b_SmeltPlat_R", new Vector3(300.5f + S2, 17.8f, 0f), new Vector3(2.4f, 0f, 0f), 1.25f, 1.5f, ctx);
            SpawnBell(s2.transform, "R2_2b_FoundryBell", new Vector3(296.5f + S2, 24.0f, 0f), ctx, 14f);
            SpawnStonePriest(s2.transform, "R2_2b_GalleryPriest", new Vector3(309.5f + S2, 21.94f, 0f), ctx);
            SpawnTreasureChest(s2.transform, "R2_2b_FoundryChest", new Vector3(307.5f + S2, 22.0f, 0f), 170, true, ctx);
            SpawnBelfryBrute(s2.transform, "R2_2b_ExitBrute", new Vector3(309.5f + S2, 17.94f, 0f), 305.8f + S2, 313.5f + S2, ctx);
            SpawnHazard(s2.transform, "Hazard_R2_2b_SlagPit", new Vector3(296.5f + S2, 12.2f, 0f), new Vector2(20f, 1.8f));

            // Room 2.3: Executioner's Hall (279+S2A .. 314+S2A)
            SpawnRoomBounds(ctx.roomsRoot, "Room2_3_ExecutionersHall", new Vector3(296.5f + S2A, 22.5f, 0f), new Vector2(36f, 15f),
                new Vector2(289.5f + S2A, 21.4f), new Vector2(304.0f + S2A, 22.8f), new Vector3(281.5f + S2A, 18.1f, 0f),
                BelfryLight, 0.74f, ctx);

            SpawnBreakableProp(s2.transform, "R2_3_Urn1", new Vector3(284.0f + S2A, 18.0f, 0f), BreakablePropKind.Urn, false, ctx);
            SpawnBreakableProp(s2.transform, "R2_3_Urn2", new Vector3(285.5f + S2A, 18.0f, 0f), BreakablePropKind.Urn, true, ctx);
            SpawnCenserAcolyte(s2.transform, "R2_3_HallAcolyte", new Vector3(289.5f + S2A, 17.94f, 0f), 285.0f + S2A, 294.0f + S2A, ctx);
            SpawnBelfryBrute(s2.transform, "R2_3_BelfryBrute", new Vector3(297.5f + S2A, 17.94f, 0f), 291.0f + S2A, 304.0f + S2A, ctx);
            SpawnStonePriest(s2.transform, "R2_3_BalconyPriest", new Vector3(309.5f + S2A, 19.94f, 0f), ctx);
            SpawnBell(s2.transform, "R2_3_DiveSlamBell", new Vector3(296.5f + S2A, 23.8f, 0f), ctx, 15f);

            // Room 2.3b: The Furnace Gearworks (315+S2A .. 350+S2A, Y=18)
            SpawnRoomBounds(ctx.roomsRoot, "Room2_3b_FurnaceGearworks", new Vector3(332.5f + S2A, 22.5f, 0f), new Vector2(36f, 15f),
                new Vector2(325.5f + S2A, 21.4f), new Vector2(340.0f + S2A, 23.0f), new Vector3(317.5f + S2A, 18.1f, 0f),
                BelfryLight, 0.76f, ctx);

            SpawnMovingPlatform(s2.transform, "R2_3b_ForgePlat_L", new Vector3(325.5f + S2A, 17.8f, 0f), new Vector3(3.6f, 0f, 0f), 1.25f, 0f, ctx);
            SpawnCenserAcolyte(s2.transform, "R2_3b_AnvilAcolyte", new Vector3(333.5f + S2A, 17.94f, 0f), 331.4f + S2A, 335.6f + S2A, ctx);
            SpawnGargoyleStalker(s2.transform, "R2_3b_FoundryGargoyle", new Vector3(335.5f + S2A, 22.94f, 0f), ctx);
            SpawnTreasureChest(s2.transform, "R2_3b_ForgeChest", new Vector3(331.5f + S2A, 23.0f, 0f), 170, true, ctx);
            SpawnSwingingBell(s2.transform, "R2_3b_ForgeBell", new Vector3(339.5f + S2A, 23.5f, 0f), ctx, 14f);
            SpawnMovingPlatform(s2.transform, "R2_3b_ForgePlat_R", new Vector3(338.6f + S2A, 17.8f, 0f), new Vector3(2.8f, 0f, 0f), 1.30f, 1.4f, ctx);
            SpawnAshKnight(s2.transform, "R2_3b_ExitKnight", new Vector3(346.5f + S2A, 17.94f, 0f), 343.5f + S2A, 349.0f + S2A, ctx);
            SpawnHazard(s2.transform, "Hazard_R2_3b_ForgePit", new Vector3(332.5f + S2A, 12.2f, 0f), new Vector2(24f, 1.8f));

            // Room 2.4: Gale Parapet (315+S2B .. 354+S2B)
            SpawnRoomBounds(ctx.roomsRoot, "Room2_4_GaleParapet", new Vector3(334.5f + S2B, 22.0f, 0f), new Vector2(40f, 16f),
                new Vector2(325.0f + S2B, 20.8f), new Vector2(344.5f + S2B, 23.2f), new Vector3(317.0f + S2B, 18.1f, 0f),
                BelfryLight, 0.76f, ctx);

            SpawnCrumblingBridge(s2.transform, "R2_4_Crumble_1", new Vector3(324.2f + S2B, 17.7f, 0f), ctx);
            SpawnWindZone(s2.transform, "R2_4_Updraft", new Vector3(328.5f + S2B, 21.2f, 0f), new Vector2(3.8f, 9.0f), new Vector2(1.4f, 8.5f));
            SpawnShieldSentinel(s2.transform, "R2_4_IslandSentinel", new Vector3(334.5f + S2B, 17.94f, 0f), 331.6f + S2B, 336.8f + S2B, ctx);
            SpawnGargoyleStalker(s2.transform, "R2_4_SkyGargoyle", new Vector3(334.5f + S2B, 22.94f, 0f), ctx);
            SpawnEchoShrine(s2.transform, "R2_4_SecretMaxHpShrine", new Vector3(332.4f + S2B, 23.0f, 0f), EchoShrineUpgrade.UpgradeKind.MaxHealthHeart, ctx);
            SpawnTreasureChest(s2.transform, "R2_4_SkyChest", new Vector3(336.2f + S2B, 23.0f, 0f), 160, true, ctx);
            SpawnMovingPlatform(s2.transform, "R2_4_ExitPlat", new Vector3(339.8f + S2B, 17.8f, 0f), new Vector3(2.2f, 0f, 0f), 1.35f, 0.5f, ctx);
            SpawnCrumblingBridge(s2.transform, "R2_4_Crumble_2", new Vector3(345.5f + S2B, 17.7f, 0f), ctx);
            SpawnHazard(s2.transform, "Hazard_R2_4_Gorge", new Vector3(334.0f + S2B, 11.0f, 0f), new Vector2(30f, 1.8f));

            // Room 2.5: DEDICATED BOSS 2 CHAMBER — INTERACTIVE BOSS DOOR + ISOLATED CHAMBER CAMERA + SHOW INTRO!
            SpawnRoomBounds(ctx.roomsRoot, "Room2_5_GrandClockworkHorologium", new Vector3(373.5f + S2B, 23.5f, 0f), new Vector2(38f, 17f),
                new Vector2(364.5f + S2B, 23.6f), new Vector2(382.5f + S2B, 24.4f), new Vector3(357.5f + S2B, 18.1f, 0f),
                new Color(0.96f, 0.80f, 0.56f, 1f), 0.76f, ctx, lockToArenaCenter: false);

            SpawnBreakableProp(s2.transform, "R2_5_PreBossUrn", new Vector3(359.2f + S2B, 18.0f, 0f), BreakablePropKind.Urn, true, ctx);
            ResonanceGate stage2Gate = SpawnGate(s2.transform, "R2_5_ClockworkExitGate", new Vector3(387.5f + S2B, 18.0f, 0f), ctx);
            stage2Gate.lockedByBoss = true;
            GameObject boss2Obj = SpawnClockworkPendulumBoss(s2.transform, "Boss2_ChronoPendulumSentinel",
                new Vector3(380.0f + S2B, 17.92f, 0f), 364.5f + S2B, 384.5f + S2B, 365.5f + S2B, stage2Gate, ctx);
            SpawnBossChamberDoor(s2.transform, "Boss2_ChamberDoor", "SAATLİ SARKAÇ NÖBETÇİSİ",
                new Vector3(361.5f + S2B, 18.0f, 0f),
                new Vector3(365.2f + S2B, 18.0f, 0f),
                new Vector2(374.5f + S2B, 23.6f), 1.12f,
                new Color(1.00f, 0.82f, 0.30f, 1f), boss2Obj, ctx);
        }

        // =========================================================================
        // STAGE 3 — CRIMSON ECLIPSE CITADEL & ASTRAL SUMMIT (7 ROOMS + FINAL BOSS 3)
        // =========================================================================
        private static void BuildStage3_CitadelAndBoss(Transform parent, CampaignContext ctx)
        {
            GameObject s3 = new GameObject("Stage3_CrimsonEclipseCitadel");
            s3.transform.SetParent(parent);

            // Room 3.1: Hall of Iron Bells (355+S3 .. 394+S3) — ZERO PogoCrystals!
            SpawnRoomBounds(ctx.roomsRoot, "Room3_1_HallOfIronBells", new Vector3(374.5f + S3, 22.0f, 0f), new Vector2(40f, 15f),
                new Vector2(365.0f + S3, 21.0f), new Vector2(384.5f + S3, 22.8f), new Vector3(357.0f + S3, 18.1f, 0f),
                CitadelLight, 0.72f, ctx);

            SpawnStageTitle(s3.transform, "Title_Stage3", new Vector3(357.5f + S3, 20f, 0f), "AŞAMA III", "KIZIL TUTULMA KALESİ");
            SpawnBreakableProp(s3.transform, "R3_1_EntryUrn", new Vector3(359.0f + S3, 18.0f, 0f), BreakablePropKind.Urn, true, ctx);
            SpawnCenserAcolyte(s3.transform, "R3_1_Acolyte", new Vector3(364.5f + S3, 17.94f, 0f), 360.5f + S3, 369.5f + S3, ctx);
            SpawnAshKnight(s3.transform, "R3_1_AshKnight", new Vector3(368.0f + S3, 17.94f, 0f), 361.5f + S3, 369.5f + S3, ctx);
            SpawnSpikes(s3.transform, "R3_1_PitSpikes", new Vector3(376.0f + S3, 15.0f, 0f), 10, ctx.litMat);
            SpawnMovingPlatform(s3.transform, "R3_1_PitPlat", new Vector3(372.5f + S3, 17.8f, 0f), new Vector3(3.2f, 0f, 0f), 1.30f, 0f, ctx);
            SpawnSwingingBell(s3.transform, "R3_1_SwingBell", new Vector3(376.0f + S3, 23.4f, 0f), ctx, 14f);
            SpawnPhantomPlatform(s3.transform, "R3_1_PhantomPlat", new Vector3(378.8f + S3, 18.4f, 0f), ctx);
            SpawnShieldSentinel(s3.transform, "R3_1_Sentinel", new Vector3(384.5f + S3, 17.94f, 0f), 382.0f + S3, 388.5f + S3, ctx);
            SpawnBelfryBrute(s3.transform, "R3_1_Brute", new Vector3(389.5f + S3, 17.94f, 0f), 383.5f + S3, 392.8f + S3, ctx);

            // Room 3.1b: The Astral Bridge of Echoes (395+S3 .. 430+S3, Y=18 — ZERO PogoCrystals!)
            SpawnRoomBounds(ctx.roomsRoot, "Room3_1b_AstralBridge", new Vector3(412.5f + S3, 22.0f, 0f), new Vector2(36f, 16f),
                new Vector2(405.0f + S3, 21.0f), new Vector2(420.5f + S3, 23.2f), new Vector3(397.0f + S3, 18.1f, 0f),
                EclipseLight, 0.74f, ctx);

            SpawnBell(s3.transform, "R3_1b_BridgeBell_L", new Vector3(407.5f + S3, 23.5f, 0f), ctx, 14f);
            SpawnPhantomPlatform(s3.transform, "R3_1b_Phantom_L", new Vector3(407.5f + S3, 18.4f, 0f), ctx);
            SpawnAshKnight(s3.transform, "R3_1b_PierKnight", new Vector3(414.5f + S3, 17.94f, 0f), 412.4f + S3, 416.8f + S3, ctx);
            SpawnGargoyleStalker(s3.transform, "R3_1b_SkyGargoyle", new Vector3(415.5f + S3, 22.94f, 0f), ctx);
            SpawnTreasureChest(s3.transform, "R3_1b_AstralChest", new Vector3(413.2f + S3, 23.0f, 0f), 190, true, ctx);
            SpawnMovingPlatform(s3.transform, "R3_1b_BridgePlat_R", new Vector3(419.8f + S3, 17.8f, 0f), new Vector3(1.6f, 0f, 0f), 1.30f, 0.5f, ctx);
            SpawnBelfryBrute(s3.transform, "R3_1b_ExitBrute", new Vector3(426.5f + S3, 17.94f, 0f), 423.5f + S3, 429.2f + S3, ctx);
            SpawnHazard(s3.transform, "Hazard_R3_1b_Abyss", new Vector3(412.5f + S3, 11.5f, 0f), new Vector2(28f, 1.8f));

            // NEW Room 3.1c: The Crimson Nave (431+S3 .. 466+S3, Y=18 — Grand Citadel Cathedral Gauntlet!)
            SpawnRoomBounds(ctx.roomsRoot, "Room3_1c_CrimsonNave", new Vector3(448.5f + S3, 22.5f, 0f), new Vector2(36f, 16f),
                new Vector2(441.0f + S3, 21.4f), new Vector2(456.5f + S3, 23.2f), new Vector3(433.0f + S3, 18.1f, 0f),
                CitadelLight, 0.72f, ctx);

            SpawnShieldSentinel(s3.transform, "R3_1c_NaveSentinel", new Vector3(439.5f + S3, 17.94f, 0f), 435.5f + S3, 444.5f + S3, ctx);
            SpawnGargoyleStalker(s3.transform, "R3_1c_ChoirGargoyle", new Vector3(440.5f + S3, 22.94f, 0f), ctx);
            SpawnCenserAcolyte(s3.transform, "R3_1c_NaveAcolyte", new Vector3(448.5f + S3, 17.94f, 0f), 444.5f + S3, 453.0f + S3, ctx);
            SpawnStonePriest(s3.transform, "R3_1c_ChoirPriest", new Vector3(456.5f + S3, 22.94f, 0f), ctx);
            SpawnTreasureChest(s3.transform, "R3_1c_ChoirChest", new Vector3(454.5f + S3, 23.0f, 0f), 200, true, ctx);
            SpawnBelfryBrute(s3.transform, "R3_1c_ExitBrute", new Vector3(459.0f + S3, 17.94f, 0f), 453.5f + S3, 464.5f + S3, ctx);

            // Room 3.2: Bell-Tower Ascent (395+S3B .. 424+S3B)
            SpawnRoomBounds(ctx.roomsRoot, "Room3_2_BellTowerAscent", new Vector3(409.5f + S3B, 28.5f, 0f), new Vector2(30f, 26f),
                new Vector2(405.0f + S3B, 22.0f), new Vector2(414.5f + S3B, 36.2f), new Vector3(398.0f + S3B, 18.1f, 0f),
                CitadelLight, 0.72f, ctx);

            SpawnMovingPlatform(s3.transform, "R3_2_AscentPlat_1", new Vector3(411.5f + S3B, 22.0f, 0f), new Vector3(-4.5f, 2.2f, 0f), 1.15f, 0f, ctx);
            SpawnStonePriest(s3.transform, "R3_2_TowerPriest", new Vector3(399.5f + S3B, 24.94f, 0f), ctx);
            SpawnGargoyleStalker(s3.transform, "R3_2_TowerGargoyle", new Vector3(417.0f + S3B, 28.94f, 0f), ctx);
            SpawnSwingingBell(s3.transform, "R3_2_AscentBell", new Vector3(408.5f + S3B, 30.2f, 0f), ctx, 12f);
            SpawnTreasureChest(s3.transform, "R3_2_LedgeChest", new Vector3(420.0f + S3B, 29.0f, 0f), 180, true, ctx);
            SpawnMovingPlatform(s3.transform, "R3_2_AscentPlat_2", new Vector3(409.5f + S3B, 31.0f, 0f), new Vector3(-3.2f, 2.4f, 0f), 1.18f, 1.4f, ctx);
            SpawnBell(s3.transform, "R3_2_TopExitBell", new Vector3(409.0f + S3B, 36.8f, 0f), ctx, 10f);

            // Room 3.2b: The Penitent's Spire (425+S3B .. 456+S3B, Y=34)
            SpawnRoomBounds(ctx.roomsRoot, "Room3_2b_PenitentsSpire", new Vector3(440.5f + S3B, 38.0f, 0f), new Vector2(32f, 14f),
                new Vector2(435.0f + S3B, 37.2f), new Vector2(446.5f + S3B, 38.6f), new Vector3(427.5f + S3B, SummitFloorY + 0.1f, 0f),
                CitadelLight, 0.72f, ctx);

            SpawnCenserAcolyte(s3.transform, "R3_2b_SpireAcolyte", new Vector3(433.5f + S3B, SummitFloorY - 0.06f, 0f), 429.0f + S3B, 439.0f + S3B, ctx);
            SpawnStonePriest(s3.transform, "R3_2b_GalleryPriest", new Vector3(442.5f + S3B, SummitFloorY + 3.94f, 0f), ctx);
            SpawnTreasureChest(s3.transform, "R3_2b_GalleryChest", new Vector3(439.5f + S3B, SummitFloorY + 4.0f, 0f), 200, true, ctx);
            SpawnShieldSentinel(s3.transform, "R3_2b_SpireSentinel", new Vector3(448.5f + S3B, SummitFloorY - 0.06f, 0f), 442.0f + S3B, 454.0f + S3B, ctx);
            SpawnBreakableProp(s3.transform, "R3_2b_ExitUrn", new Vector3(454.0f + S3B, SummitFloorY, 0f), BreakablePropKind.Urn, true, ctx);

            // Room 3.3: Sanctuary Preparation Altar (425+S3C .. 442+S3C, Y=34)
            SpawnRoomBounds(ctx.roomsRoot, "Room3_3_SanctuaryPrepAltar", new Vector3(433.5f + S3C, 38.0f, 0f), new Vector2(18f, 14f),
                new Vector2(432.0f + S3C, 37.2f), new Vector2(435.5f + S3C, 38.4f), new Vector3(428.0f + S3C, SummitFloorY + 0.1f, 0f),
                SanctuaryLight, 0.82f, ctx);

            SpawnEchoShrine(s3.transform, "R3_3_FullRestAltar", new Vector3(433.5f + S3C, SummitFloorY, 0f), EchoShrineUpgrade.UpgradeKind.FullRestAltar, ctx);
            SpawnBreakableProp(s3.transform, "R3_3_PrepUrn_1", new Vector3(430.0f + S3C, SummitFloorY, 0f), BreakablePropKind.Urn, false, ctx);
            SpawnBreakableProp(s3.transform, "R3_3_PrepUrn_2", new Vector3(437.0f + S3C, SummitFloorY, 0f), BreakablePropKind.Urn, true, ctx);

            // Room 3.4: BESPOKE BOSS 3 ARENA — THE ASTRAL ECLIPSE SANCTUM (FULL-ARENA SMOOTH CAMERA!)
            SpawnRoomBounds(ctx.roomsRoot, "Room3_4_AstralEclipseSanctum", new Vector3(461.5f + S3C, 40.0f, 0f), new Vector2(38f, 18f),
                new Vector2(452.5f + S3C, 39.2f), new Vector2(470.5f + S3C, 39.8f), new Vector3(429.0f + S3C, SummitFloorY + 0.1f, 0f),
                EclipseLight, 0.74f, ctx, updateCheckpoint: false, placeWaystone: false, lockToArenaCenter: false);

            BuildFinalBossAndEnding(s3.transform, ctx);
        }

        private static void BuildFinalBossAndEnding(Transform parent, CampaignContext ctx)
        {
            GameObject bossRoot = new GameObject("FinalBossArena_AstralEclipseSanctum");
            bossRoot.transform.SetParent(parent);

            SpawnBell(bossRoot.transform, "BossArena_Bell_Left", new Vector3(450.5f + S3C, SummitFloorY + 6.2f, 0f), ctx, 24f);
            SpawnBell(bossRoot.transform, "BossArena_Bell_Right", new Vector3(471.5f + S3C, SummitFloorY + 6.2f, 0f), ctx, 24f);

            GameObject endingObj = new GameObject("EndingCutsceneManager");
            AudioSource endAudio = endingObj.AddComponent<AudioSource>();
            endAudio.playOnAwake = false; endAudio.spatialBlend = 0f;
            EndingCutsceneManager ecm = endingObj.AddComponent<EndingCutsceneManager>();
            ecm.player = ctx.player;
            ecm.cameraFollow = ctx.cameraFollow;
            ecm.globalLight = ctx.globalLight;
            ecm.statueRenderer = ctx.statueRenderer;
            ecm.statueIntactSprite = ctx.statueIntactSprite;
            ecm.statueAuraRenderer = ctx.statueAuraRenderer;
            ecm.statueAuraLight = ctx.statueAuraLight;
            ecm.statueMysticDust = ctx.statueMysticDust;
            ecm.villageCensers = ctx.villageCensers;
            ecm.elderRenderer = ctx.elderRenderer;
            ecm.elderNormalSprite = ctx.elderNormalSprite;
            ecm.youngVillagerRenderer = ctx.youngVillagerRenderer;
            ecm.youngNormalSprite = ctx.youngNormalSprite;
            ecm.statueHeadSprite = ctx.statueHead;
            ecm.audioSource = endAudio;
            ecm.bellChimeSfx = ctx.sfxBell;
            ecm.shrineSfx = ctx.sfxShrine;

            GameObject bossObj = SpawnMessengerEclipseBoss(bossRoot.transform, "Boss3_EclipseUsurper",
                new Vector3(469.5f + S3C, SummitFloorY - 0.08f, 0f), 451.5f + S3C, 474.5f + S3C, 452.5f + S3C, ecm, ctx);

            SpawnBossChamberDoor(bossRoot.transform, "Boss3_ChamberDoor", "TUTULMA GASPÇISI",
                new Vector3(448.5f + S3C, SummitFloorY, 0f),
                new Vector3(452.2f + S3C, SummitFloorY, 0f),
                new Vector2(463.0f + S3C, SummitFloorY + 5.8f), 1.16f,
                new Color(0.86f, 0.42f, 1.00f, 1f), bossObj, ctx);
        }

        private static void AttachDevTeleportHotkeys(Transform parent, CampaignContext ctx)
        {
            GameObject devObj = new GameObject("DevTeleportHotkeys_F1_F4");
            devObj.transform.SetParent(parent);
            DevTeleportHotkeys dth = devObj.AddComponent<DevTeleportHotkeys>();
            dth.player = ctx.player;
            dth.cameraFollow = ctx.cameraFollow;
            dth.act1Pos = new Vector3(181.2f + S1B, 4.2f, 0f); // F1 -> Right outside Boss 1 Chamber Door!
            dth.act1CamMin = new Vector2(188.5f + S1B, 8.4f); dth.act1CamMax = new Vector2(204.5f + S1B, 8.8f);
            dth.act2Pos = new Vector3(357.5f + S2B, 18.2f, 0f); // F2 -> Right outside Boss 2 Chamber Door!
            dth.act2CamMin = new Vector2(364.5f + S2B, 23.6f); dth.act2CamMax = new Vector2(382.5f + S2B, 24.4f);
            dth.act3Pos = new Vector3(357.0f + S3, 18.2f, 0f);  // F3 -> Stage 3 Crimson Eclipse Citadel!
            dth.act3CamMin = new Vector2(365.0f + S3, 21.0f); dth.act3CamMax = new Vector2(384.5f + S3, 22.8f);
            dth.bossPrepPos = new Vector3(445.0f + S3C, SummitFloorY + 0.2f, 0f); // F4 -> Right outside Boss 3 Eclipse Door!
            dth.bossCamMin = new Vector2(452.5f + S3C, 39.2f); dth.bossCamMax = new Vector2(470.5f + S3C, 39.8f);
        }

        // =========================================================================
        // DISTINCT STAGE BIOME ARCHITECTURE (BURIED BELLS, CLOCKWORK GEARS, HEADLESS STATUES!)
        // =========================================================================
        private static void DecorateCuratedAtmosphere(CampaignContext ctx)
        {
            void PlaceSpr(Dictionary<string, Sprite> map, string name, string key, Vector3 pos, int order, Material mat, float scale = 1f, bool flipX = false)
            {
                if (map == null || !map.TryGetValue(key, out Sprite spr) || spr == null) return;
                GameObject go = new GameObject(name);
                go.transform.SetParent(ctx.atmoRoot);
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * scale;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = spr; sr.material = mat; sr.sortingOrder = order; sr.flipX = flipX;
            }

            void PlaceGear(string name, Vector3 pos, float scale, float rotSpeed)
            {
                Sprite gSpr = GetV2Sprite(ctx, "bg_clockwork_gear");
                if (gSpr == null) return;
                GameObject go = new GameObject(name);
                go.transform.SetParent(ctx.atmoRoot);
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * scale;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = gSpr; sr.material = ctx.litMat; sr.sortingOrder = -5;
                sr.color = new Color(0.85f, 0.72f, 0.56f, 0.90f);
                go.AddComponent<RotatingClockworkGear>().degreesPerSecond = rotSpeed;
            }

            void PlaceSconce(string name, Vector3 pos)
            {
                PlaceSpr(ctx.fgEnvSprites, name, "env_wall_sconce_lit", pos, 1, ctx.litMat, 0.95f);
                AddLight(ctx.atmoRoot, $"{name}_Light", pos + Vector3.up * 0.35f, new Color(1f, 0.74f, 0.36f), 1.35f, 0.3f, 5.0f);
            }

            void PlaceCenser(string name, Vector3 pos)
            {
                GameObject cObj = new GameObject(name);
                cObj.transform.SetParent(ctx.atmoRoot);
                cObj.transform.position = pos + new Vector3(0f, -0.12f, 0f);
                SpriteRenderer sr = cObj.AddComponent<SpriteRenderer>();
                sr.sprite = ctx.fxSprites["censer_lit_0"]; sr.material = ctx.litMat; sr.sortingOrder = 2;
                // Dramatic warm amber chiaroscuro fire pool!
                Light2D l = AddLight(cObj.transform, "CenserLight", new Vector3(0f, 1.25f, 0f), new Color(1f, 0.64f, 0.24f), 2.35f, 0.65f, 7.2f);
                AmbientTorch t = cObj.AddComponent<AmbientTorch>();
                t.frame0 = ctx.fxSprites["censer_lit_0"]; t.frame1 = ctx.fxSprites["censer_lit_1"]; t.unlitSprite = ctx.fxSprites["censer_unlit"];
                t.spriteRenderer = sr; t.flameLight = l; t.baseIntensity = 2.35f;
            }

            void PlaceGodRayBeam(string name, Vector3 pos, Color lightCol, float intensity = 1.95f, float radius = 8.5f)
            {
                if (ctx.godRaySpr != null)
                {
                    GameObject ray = new GameObject(name);
                    ray.transform.SetParent(ctx.atmoRoot);
                    ray.transform.position = pos;
                    ray.transform.localScale = new Vector3(1.5f, 1.4f, 1f);
                    SpriteRenderer rsr = ray.AddComponent<SpriteRenderer>();
                    rsr.sprite = ctx.godRaySpr; rsr.material = ctx.unlitMat; rsr.sortingOrder = 14;
                    rsr.color = new Color(lightCol.r, lightCol.g, lightCol.b, 0.22f);
                }
                AddLight(ctx.atmoRoot, $"{name}_Light", pos + Vector3.down * 2.5f, lightCol, intensity, 1.4f, radius);
            }

            void PlaceMoodLight(string name, Vector3 pos, Color col, float intensity, float radius)
            {
                AddLight(ctx.atmoRoot, name, pos, col, intensity, radius * 0.22f, radius);
            }

            void PlaceMist(string name, Vector3 pos, float sx = 3.2f, float sy = 1.2f)
            {
                if (ctx.fgEnvSprites == null || !ctx.fgEnvSprites.TryGetValue("env_fg_mist_band", out Sprite mSpr)) return;
                GameObject go = new GameObject(name);
                go.transform.SetParent(ctx.atmoRoot);
                go.transform.position = pos;
                go.transform.localScale = new Vector3(sx, sy, 1f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = mSpr; sr.material = ctx.unlitMat; sr.sortingOrder = 15;
            }

            // Crimson Ritual Banners (24-room V9 expansion!)
            Sprite[] bannerFrames = LoadPrefixArray(ctx.bannerSprites, "banner", 8);
            Vector3[] bannerPos =
            {
                new Vector3(12.5f, 5.0f, 0f), new Vector3(45.5f, 7.0f, 0f),
                new Vector3(81.5f + S1, 7.0f, 0f), new Vector3(107.5f + S1, 8.0f, 0f),
                new Vector3(113.5f + S1, 8.0f, 0f), new Vector3(144.5f + S1, 8.0f, 0f),
                new Vector3(181.5f + S1B, 9.0f, 0f), new Vector3(192.0f + S1B, 14.0f, 0f),
                new Vector3(199.0f + S1B, 14.0f, 0f), new Vector3(208.5f + S1B, 9.0f, 0f),
                new Vector3(281.5f + S2, 23.0f, 0f), new Vector3(281.5f + S2A, 23.0f, 0f),
                new Vector3(361.5f + S2B, 23.0f, 0f), new Vector3(388.5f + S2B, 23.0f, 0f),
                new Vector3(433.5f + S3, 23.0f, 0f), new Vector3(463.5f + S3, 23.0f, 0f),
                new Vector3(440.5f + S3C, SummitFloorY + 5.0f, 0f)
            };
            if (bannerFrames.Length > 0)
            {
                for (int i = 0; i < bannerPos.Length; i++)
                {
                    GameObject bObj = new GameObject($"RitualBanner_{i}");
                    bObj.transform.SetParent(ctx.atmoRoot);
                    bObj.transform.position = bannerPos[i];
                    SpriteRenderer sr = bObj.AddComponent<SpriteRenderer>();
                    sr.sprite = bannerFrames[0]; sr.material = ctx.litMat; sr.sortingOrder = 1;
                    SwayingBanner sb = bObj.AddComponent<SwayingBanner>();
                    sb.frames = bannerFrames; sb.spriteRenderer = sr; sb.frameRate = 7.5f;
                }
            }

            // STAGE 0 TUTORIAL COURTYARD & TRIAL OF RESONANCE
            PlaceCenser("Censer_Courtyard_L", new Vector3(17.2f, 0f, 0f));
            PlaceCenser("Censer_Courtyard_R", new Vector3(34.8f, 2f, 0f));
            PlaceCenser("Censer_Tut03_L", new Vector3(45.0f, 2f, 0f));
            PlaceCenser("Censer_Tut03_R", new Vector3(71.5f, 2f, 0f));
            PlaceGodRayBeam("GodRay_CourtyardHill", new Vector3(23.0f, 8.5f, 0f), new Color(1f, 0.88f, 0.62f), 1.9f, 8.2f);
            PlaceGodRayBeam("GodRay_Tut03_Bell", new Vector3(56.2f, 9.5f, 0f), new Color(1f, 0.90f, 0.56f), 1.9f, 8.5f);

            // STAGE 1 — EMERALD SUNKEN RUINS (Lush Emerald-Teal Water Glows, Hanging Ivy & Buried Bronze Bells!)
            PlaceGodRayBeam("GodRay_R1_1_Island", new Vector3(59.5f + S1, 9.5f, 0f), new Color(0.76f, 0.98f, 0.80f), 1.9f, 8.8f);
            PlaceMoodLight("WaterGlow_R1_1", new Vector3(59.0f + S1, 0.4f, 0f), new Color(0.18f, 0.92f, 0.72f), 2.1f, 8.5f);
            PlaceCenser("Censer_R1_2_L", new Vector3(82.5f + S1, 2f, 0f));
            PlaceCenser("Censer_R1_2_R", new Vector3(99.5f + S1, 3f, 0f));
            PlaceSpr(ctx.fgEnvSprites, "Ivy_R1_2_A", "env_hanging_ivy_curtain", new Vector3(86.0f + S1, 10.0f, 0f), 2, ctx.litMat, 1.1f);
            PlaceSpr(ctx.fgEnvSprites, "Ivy_R1_2_B", "env_hanging_ivy_curtain", new Vector3(102.0f + S1, 10.5f, 0f), 2, ctx.litMat, 1.15f, true);
            // NEW Room 1.2b Sunken Catacombs decor
            PlaceMoodLight("WaterGlow_R1_2b", new Vector3(128.0f + S1, 0.8f, 0f), new Color(0.22f, 0.72f, 0.96f), 2.1f, 9.0f);
            PlaceSconce("Sconce_R1_2b_L", new Vector3(117.0f + S1, 10.5f, 0f));
            PlaceSconce("Sconce_R1_2b_R", new Vector3(139.0f + S1, 10.5f, 0f));
            PlaceCenser("Censer_R1_2b_L", new Vector3(114.5f + S1, 3.0f, 0f));
            PlaceCenser("Censer_R1_2b_R", new Vector3(142.5f + S1, 3.0f, 0f));

            PlaceMoodLight("WaterGlow_R1_3", new Vector3(128.0f + S1A, 0.4f, 0f), new Color(0.18f, 0.92f, 0.72f), 2.1f, 9.0f);
            // Room 1.3b Flooded Bell-Cloister lush aqueduct decor
            PlaceMoodLight("WaterGlow_R1_3b", new Vector3(162.5f + S1A, 1.2f, 0f), new Color(0.20f, 0.94f, 0.74f), 2.15f, 9.2f);
            PlaceMist("Mist_R1_3b_Canal", new Vector3(162.5f + S1A, 1.8f, 0f), 4.2f, 1.0f);
            PlaceSpr(ctx.fgEnvSprites, "Ivy_R1_3b_1", "env_hanging_ivy_curtain", new Vector3(154.0f + S1A, 11.8f, 0f), 2, ctx.litMat, 1.2f);
            PlaceSpr(ctx.fgEnvSprites, "Ivy_R1_3b_2", "env_hanging_ivy_curtain", new Vector3(172.0f + S1A, 12.2f, 0f), 2, ctx.litMat, 1.2f, true);
            PlaceCenser("Censer_R1_3b_L", new Vector3(150.5f + S1A, 4.0f, 0f));
            PlaceCenser("Censer_R1_3b_R", new Vector3(177.5f + S1A, 4.0f, 0f));

            PlaceSpr(ctx.enemiesV2Sprites, "BG_S1_BuriedBell_1", "bg_buried_bell", new Vector3(46.5f + S1, 1.88f, 0f), -4, ctx.litMat, 1.25f);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S1_BuriedBell_2", "bg_buried_bell", new Vector3(74.5f + S1, 1.88f, 0f), -4, ctx.litMat, 1.40f, true);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S1_BuriedBell_3", "bg_buried_bell", new Vector3(114.5f + S1A, 2.88f, 0f), -4, ctx.litMat, 1.30f);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S1_BuriedBell_4", "bg_buried_bell", new Vector3(143.0f + S1A, 3.88f, 0f), -4, ctx.litMat, 1.25f, true);
            PlaceMist("Mist_R1_1_Moat", new Vector3(59.0f + S1, 0.8f, 0f), 4.0f, 1.0f);
            PlaceMist("Mist_R1_3_Ravine", new Vector3(128.0f + S1A, 0.8f, 0f), 4.5f, 1.1f);
            PlaceSconce("Sconce_R1_4_CryptL", new Vector3(153.0f + S1B, -1.2f, 0f));
            PlaceSconce("Sconce_R1_4_CryptR", new Vector3(165.5f + S1B, -1.2f, 0f));

            // BESPOKE BOSS 1 ARENA — RICH UPPER CATHEDRAL WINDOWS, BUTTRESSES & SCONCES (fixes Screenshot 6!)
            PlaceSpr(ctx.bgProps, "Boss1_FoundryWindow", "bg_gothic_window", new Vector3(195.5f + S1B, 3.88f, 0f), -5, ctx.litMat, 1.45f);
            PlaceSpr(ctx.bgProps, "Boss1_UpperWinL", "bg_gothic_window", new Vector3(187.5f + S1B, 9.6f, 0f), -6, ctx.litMat, 1.05f);
            PlaceSpr(ctx.bgProps, "Boss1_UpperWinR", "bg_gothic_window", new Vector3(203.5f + S1B, 9.6f, 0f), -6, ctx.litMat, 1.05f, true);
            PlaceSconce("Boss1_UpperSconceL", new Vector3(184.5f + S1B, 11.4f, 0f));
            PlaceSconce("Boss1_UpperSconceM", new Vector3(195.5f + S1B, 12.6f, 0f));
            PlaceSconce("Boss1_UpperSconceR", new Vector3(206.5f + S1B, 11.4f, 0f));
            PlaceSpr(ctx.bgProps, "Boss1_FoundryButL", "bg_buttress", new Vector3(185.5f + S1B, 3.88f, 0f), -5, ctx.litMat, 1.28f);
            PlaceSpr(ctx.bgProps, "Boss1_FoundryButR", "bg_buttress", new Vector3(205.5f + S1B, 3.88f, 0f), -5, ctx.litMat, 1.28f, true);
            PlaceSpr(ctx.enemiesV2Sprites, "Boss1_FoundryRelicBellL", "bg_buried_bell", new Vector3(187.8f + S1B, 3.88f, 0f), -4, ctx.litMat, 1.35f);
            PlaceSpr(ctx.enemiesV2Sprites, "Boss1_FoundryRelicBellR", "bg_buried_bell", new Vector3(203.2f + S1B, 3.88f, 0f), -4, ctx.litMat, 1.35f, true);
            PlaceSpr(ctx.fgEnvSprites, "Boss1_FgArchL", "env_fg_arch_silhouette", new Vector3(183.0f + S1B, 3.88f, 0f), 13, ctx.litMat, 1.15f);
            PlaceSpr(ctx.fgEnvSprites, "Boss1_FgArchR", "env_fg_arch_silhouette", new Vector3(208.0f + S1B, 3.88f, 0f), 13, ctx.litMat, 1.15f, true);
            PlaceGodRayBeam("Boss1_FoundryRay", new Vector3(195.5f + S1B, 13.5f, 0f), new Color(1f, 0.80f, 0.42f), 2.3f, 11.0f);
            PlaceMoodLight("Boss1_MoltenForgeL", new Vector3(190.5f + S1B, 4.8f, 0f), new Color(1f, 0.50f, 0.16f), 2.0f, 7.5f);
            PlaceMoodLight("Boss1_MoltenForgeR", new Vector3(200.5f + S1B, 4.8f, 0f), new Color(1f, 0.50f, 0.16f), 2.0f, 7.5f);
            PlaceCenser("Censer_R1_5_L", new Vector3(186.5f + S1B, 4.0f, 0f));
            PlaceCenser("Censer_R1_5_R", new Vector3(204.5f + S1B, 4.0f, 0f));

            // STAGE 2 — MOLTEN CLOCKWORK BELFRY (Copper-Orange Furnace Glows & Spinning Cathedral Gears!)
            PlaceMoodLight("ForgeGlow_R2_1", new Vector3(226.0f + S2, 8.5f, 0f), new Color(1f, 0.48f, 0.16f), 2.3f, 9.2f);
            PlaceMoodLight("ForgeGlow_R2_2", new Vector3(264.0f + S2, 12.5f, 0f), new Color(1f, 0.46f, 0.14f), 2.4f, 10.5f);
            // NEW Room 2.2b Smelting Foundry decor
            PlaceMoodLight("ForgeGlow_R2_2b_L", new Vector3(290.0f + S2, 20.5f, 0f), new Color(1f, 0.42f, 0.12f), 2.4f, 9.5f);
            PlaceMoodLight("ForgeGlow_R2_2b_R", new Vector3(304.0f + S2, 20.5f, 0f), new Color(1f, 0.42f, 0.12f), 2.4f, 9.5f);
            PlaceGear("Gear_R2_2b_A", new Vector3(291.0f + S2, 24.5f, 0f), 2.35f, 12f);
            PlaceGear("Gear_R2_2b_B", new Vector3(298.5f + S2, 25.8f, 0f), 1.75f, -18f);
            PlaceCenser("Censer_R2_2b_L", new Vector3(283.0f + S2, 18.0f, 0f));
            PlaceCenser("Censer_R2_2b_R", new Vector3(312.0f + S2, 18.0f, 0f));

            PlaceMoodLight("ForgeGlow_R2_3", new Vector3(296.5f + S2A, 22.5f, 0f), new Color(1f, 0.44f, 0.14f), 2.4f, 10.0f);
            PlaceMoodLight("ForgeGlow_R2_3b_L", new Vector3(325.0f + S2A, 20.5f, 0f), new Color(1f, 0.42f, 0.12f), 2.45f, 9.5f);
            PlaceMoodLight("ForgeGlow_R2_3b_R", new Vector3(341.0f + S2A, 20.5f, 0f), new Color(1f, 0.42f, 0.12f), 2.45f, 9.5f);
            PlaceGear("Gear_R2_3b_A", new Vector3(326.0f + S2A, 24.5f, 0f), 2.30f, 13f);
            PlaceGear("Gear_R2_3b_B", new Vector3(334.0f + S2A, 26.2f, 0f), 1.75f, -19f);
            PlaceGear("Gear_R2_3b_C", new Vector3(342.5f + S2A, 24.2f, 0f), 2.15f, 12f);
            PlaceCenser("Censer_R2_3b_L", new Vector3(319.0f + S2A, 18.0f, 0f));
            PlaceCenser("Censer_R2_3b_R", new Vector3(347.5f + S2A, 18.0f, 0f));

            PlaceGodRayBeam("GodRay_R2_4_Sky", new Vector3(334.0f + S2B, 29.0f, 0f), new Color(1f, 0.76f, 0.44f), 2.1f, 9.4f);
            PlaceGear("Gear_R2_1_A", new Vector3(223.5f + S2, 9.5f, 0f), 1.65f, 14f);
            PlaceGear("Gear_R2_1_B", new Vector3(227.2f + S2, 11.2f, 0f), 1.10f, -22f);
            PlaceGear("Gear_R2_2_A", new Vector3(263.5f + S2, 11.5f, 0f), 2.10f, 11f);
            PlaceGear("Gear_R2_2_B", new Vector3(268.2f + S2, 14.8f, 0f), 1.35f, -18f);
            PlaceGear("Gear_R2_3_A", new Vector3(296.5f + S2A, 24.5f, 0f), 2.25f, 10f);
            PlaceGear("Gear_R2_3_B", new Vector3(301.8f + S2A, 22.8f, 0f), 1.30f, -17f);
            PlaceSconce("Sconce_R2_2_1", new Vector3(252.5f + S2, 7.0f, 0f));
            PlaceSconce("Sconce_R2_2_2", new Vector3(274.5f + S2, 12.0f, 0f));
            PlaceCenser("Censer_R2_3_L", new Vector3(286.5f + S2A, 18.0f, 0f));
            PlaceCenser("Censer_R2_3_R", new Vector3(304.5f + S2A, 18.0f, 0f));
            PlaceMist("Mist_R2_4_Gorge", new Vector3(334.0f + S2B, 13.8f, 0f), 5.0f, 1.4f);

            // BESPOKE BOSS 2 ARENA — THE GRAND CLOCKWORK HOROLOGIUM (5 Interlocking Gears + Amber Clock-Face Beam!)
            PlaceGear("Boss2_Horologium_Core",   new Vector3(374.0f + S2B, 25.0f, 0f), 3.60f, 8f);
            PlaceGear("Boss2_Horologium_Left",   new Vector3(364.2f + S2B, 23.6f, 0f), 2.35f, -14f);
            PlaceGear("Boss2_Horologium_Right",  new Vector3(383.8f + S2B, 23.6f, 0f), 2.35f, -14f);
            PlaceGear("Boss2_Horologium_TopL",   new Vector3(368.5f + S2B, 28.4f, 0f), 1.55f, 22f);
            PlaceGear("Boss2_Horologium_TopR",   new Vector3(379.5f + S2B, 28.4f, 0f), 1.55f, 22f);
            PlaceSpr(ctx.fgEnvSprites, "Boss2_FgArchL", "env_fg_arch_silhouette", new Vector3(360.5f + S2B, 17.88f, 0f), 13, ctx.litMat, 1.25f);
            PlaceSpr(ctx.fgEnvSprites, "Boss2_FgArchR", "env_fg_arch_silhouette", new Vector3(387.5f + S2B, 17.88f, 0f), 13, ctx.litMat, 1.25f, true);
            PlaceGodRayBeam("Boss2_ClockFaceBeam", new Vector3(374.0f + S2B, 29.8f, 0f), new Color(1f, 0.82f, 0.38f), 2.5f, 12.0f);
            PlaceMoodLight("Boss2_BrassFloorL", new Vector3(367.0f + S2B, 18.8f, 0f), new Color(1f, 0.56f, 0.18f), 2.0f, 7.8f);
            PlaceMoodLight("Boss2_BrassFloorR", new Vector3(381.0f + S2B, 18.8f, 0f), new Color(1f, 0.56f, 0.18f), 2.0f, 7.8f);
            PlaceCenser("Censer_R2_5_L", new Vector3(362.0f + S2B, 18.0f, 0f));
            PlaceCenser("Censer_R2_5_R", new Vector3(386.0f + S2B, 18.0f, 0f));

            // STAGE 3 — CRIMSON ECLIPSE CITADEL (Blood-Moon Crimson & Astral Indigo!)
            PlaceMoodLight("EclipseGlow_S3_1", new Vector3(362.0f + S3, 20.5f, 0f), new Color(0.84f, 0.24f, 0.62f), 2.25f, 8.8f);
            PlaceMoodLight("EclipseGlow_S3_2", new Vector3(387.0f + S3, 20.5f, 0f), new Color(0.84f, 0.24f, 0.62f), 2.25f, 8.8f);
            PlaceGodRayBeam("GodRay_R3_1b_Bridge", new Vector3(414.5f + S3, 29.5f, 0f), new Color(0.95f, 0.42f, 0.68f), 2.1f, 10.0f);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S3_1b_Statue", "bg_headless_statue", new Vector3(414.5f + S3, 17.88f, 0f), -4, ctx.litMat, 1.35f);
            // NEW Room 3.1c Crimson Nave gothic cathedral decor
            PlaceMoodLight("EclipseGlow_R3_1c_L", new Vector3(440.5f + S3, 21.5f, 0f), new Color(0.88f, 0.24f, 0.56f), 2.3f, 9.5f);
            PlaceMoodLight("EclipseGlow_R3_1c_R", new Vector3(456.5f + S3, 21.5f, 0f), new Color(0.88f, 0.24f, 0.56f), 2.3f, 9.5f);
            PlaceSpr(ctx.bgProps, "BG_R3_1c_Win", "bg_gothic_window", new Vector3(448.5f + S3, 17.88f, 0f), -5, ctx.litMat, 1.45f);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S3_1c_StatueL", "bg_headless_statue", new Vector3(436.0f + S3, 17.88f, 0f), -4, ctx.litMat, 1.30f);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S3_1c_StatueR", "bg_headless_statue", new Vector3(461.0f + S3, 17.88f, 0f), -4, ctx.litMat, 1.30f, true);
            PlaceCenser("Censer_R3_1c_L", new Vector3(435.0f + S3, 18.0f, 0f));
            PlaceCenser("Censer_R3_1c_R", new Vector3(462.0f + S3, 18.0f, 0f));
            PlaceMoodLight("EclipseGlow_S3_Shaft", new Vector3(409.0f + S3B, 28.0f, 0f), new Color(0.76f, 0.26f, 0.88f), 2.2f, 10.0f);
            PlaceMoodLight("EclipseGlow_R3_2b", new Vector3(440.5f + S3B, SummitFloorY + 4.5f, 0f), new Color(0.86f, 0.28f, 0.66f), 2.25f, 10.5f);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S3_Headless_1", "bg_headless_statue", new Vector3(362.0f + S3, 17.88f, 0f), -4, ctx.litMat, 1.30f);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S3_Headless_2", "bg_headless_statue", new Vector3(387.0f + S3, 17.88f, 0f), -4, ctx.litMat, 1.30f, true);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S3_Headless_2b", "bg_headless_statue", new Vector3(441.0f + S3B, SummitFloorY - 0.12f, 0f), -4, ctx.litMat, 1.35f);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S3_Headless_3", "bg_headless_statue", new Vector3(431.0f + S3C, SummitFloorY - 0.12f, 0f), -4, ctx.litMat, 1.35f);
            PlaceSpr(ctx.enemiesV2Sprites, "BG_S3_Headless_4", "bg_headless_statue", new Vector3(436.0f + S3C, SummitFloorY - 0.12f, 0f), -4, ctx.litMat, 1.35f, true);
            PlaceSconce("Sconce_R3_2_1", new Vector3(398.5f + S3B, 21.5f, 0f));
            PlaceSconce("Sconce_R3_2_2", new Vector3(421.0f + S3B, 26.5f, 0f));
            PlaceSconce("Sconce_R3_2_3", new Vector3(398.5f + S3B, 32.0f, 0f));
            PlaceCenser("Censer_R3_2b_L", new Vector3(430.0f + S3B, SummitFloorY, 0f));
            PlaceCenser("Censer_R3_2b_R", new Vector3(451.0f + S3B, SummitFloorY, 0f));
            PlaceCenser("Censer_Prep_L", new Vector3(431.2f + S3C, SummitFloorY, 0f));
            PlaceCenser("Censer_Prep_R", new Vector3(435.8f + S3C, SummitFloorY, 0f));

            // BESPOKE BOSS 3 ARENA — THE ASTRAL ECLIPSE SANCTUM (Monumental Blazing Solar Eclipse Sun + Shattered Spires!)
            PlaceSpr(ctx.v8FxSprites, "Boss3_SolarEclipseSun", "v8_eclipse_sun", new Vector3(461.5f + S3C, SummitFloorY + 9.4f, 0f), -9, ctx.unlitMat, 2.75f);
            PlaceMoodLight("Boss3_EclipseCoronaLight", new Vector3(461.5f + S3C, SummitFloorY + 8.8f, 0f), new Color(1f, 0.52f, 0.34f), 2.8f, 15.5f);
            PlaceGodRayBeam("GodRay_Summit_L", new Vector3(452.0f + S3C, SummitFloorY + 9.2f, 0f), new Color(0.92f, 0.44f, 0.88f), 2.3f, 11.0f);
            PlaceGodRayBeam("GodRay_Summit_R", new Vector3(471.0f + S3C, SummitFloorY + 9.2f, 0f), new Color(0.92f, 0.44f, 0.88f), 2.3f, 11.0f);
            PlaceSpr(ctx.bgProps, "BG_Boss_Win", "bg_gothic_window", new Vector3(461.5f + S3C, SummitFloorY - 0.14f, 0f), -7, ctx.litMat, 1.48f);
            PlaceSpr(ctx.bgProps, "BG_Boss_ButL", "bg_buttress", new Vector3(448.0f + S3C, SummitFloorY - 0.14f, 0f), -7, ctx.litMat, 1.32f);
            PlaceSpr(ctx.bgProps, "BG_Boss_ButR", "bg_buttress", new Vector3(475.0f + S3C, SummitFloorY - 0.14f, 0f), -7, ctx.litMat, 1.32f, true);
            PlaceSpr(ctx.enemiesV2Sprites, "Boss3_MartyrL", "bg_headless_statue", new Vector3(451.0f + S3C, SummitFloorY - 0.12f, 0f), -4, ctx.litMat, 1.45f);
            PlaceSpr(ctx.enemiesV2Sprites, "Boss3_MartyrR", "bg_headless_statue", new Vector3(472.0f + S3C, SummitFloorY - 0.12f, 0f), -4, ctx.litMat, 1.45f, true);
            PlaceSpr(ctx.fgEnvSprites, "Boss3_FgSpireL", "env_fg_arch_silhouette", new Vector3(445.5f + S3C, SummitFloorY - 0.14f, 0f), 13, ctx.litMat, 1.30f);
            PlaceSpr(ctx.fgEnvSprites, "Boss3_FgSpireR", "env_fg_arch_silhouette", new Vector3(477.5f + S3C, SummitFloorY - 0.14f, 0f), 13, ctx.litMat, 1.30f, true);
            PlaceCenser("Censer_Boss_L", new Vector3(452.0f + S3C, SummitFloorY, 0f));
            PlaceCenser("Censer_Boss_R", new Vector3(473.5f + S3C, SummitFloorY, 0f));

            // =================================================================
            // REPLACED-TIER 2.5D CINEMATIC DEPTH: ANGLED VOLUMETRIC LIGHT SHAFTS
            // & WET-STONE GROUND REFLECTIONS!
            // =================================================================
            void PlaceVolumetricShaft(string name, Vector3 topPos, Color col, float angleDeg, float sx, float sy, float alpha = 0.24f)
            {
                if (ctx.replacedProps == null || !ctx.replacedProps.TryGetValue("volumetric_beam", out Sprite spr) || spr == null) return;
                GameObject go = new GameObject(name);
                go.transform.SetParent(ctx.atmoRoot);
                go.transform.position = topPos;
                go.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                go.transform.localScale = new Vector3(sx, sy, 1f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.material = ctx.unlitMat;
                sr.sortingOrder = 16;
                sr.color = new Color(col.r, col.g, col.b, alpha);
                VolumetricBeamPulse bp = go.AddComponent<VolumetricBeamPulse>();
                bp.spriteRenderer = sr;
                bp.baseAlpha = alpha;
            }

            void PlaceWetSheen(string name, Vector3 pos, float sx, Color col)
            {
                if (ctx.replacedProps == null || !ctx.replacedProps.TryGetValue("wet_floor_sheen", out Sprite spr) || spr == null) return;
                GameObject go = new GameObject(name);
                go.transform.SetParent(ctx.atmoRoot);
                go.transform.position = pos;
                go.transform.localScale = new Vector3(sx, 0.55f, 1f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.material = ctx.unlitMat;
                sr.sortingOrder = 2;
                sr.color = new Color(col.r, col.g, col.b, 0.30f);
                VolumetricBeamPulse bp = go.AddComponent<VolumetricBeamPulse>();
                bp.spriteRenderer = sr;
                bp.baseAlpha = 0.28f;
                bp.pulseAmplitude = 0.08f;
                bp.pulseSpeed = 1.9f;
                bp.swayDegrees = 0f;
            }

            // Stage 0 — Twilight Dawn Volumetric Shafts, Wet Cobbles & Foreground Silhouettes
            PlaceVolumetricShaft("VolShaft_Village", new Vector3(-2.0f, 11.5f, 0f), new Color(1.00f, 0.86f, 0.58f), -22f, 2.2f, 2.2f, 0.24f);
            PlaceVolumetricShaft("VolShaft_Courtyard", new Vector3(24.5f, 12.0f, 0f), new Color(1.00f, 0.84f, 0.54f), -25f, 2.4f, 2.2f, 0.22f);
            PlaceVolumetricShaft("VolShaft_Trial", new Vector3(58.0f, 13.0f, 0f), new Color(0.95f, 0.86f, 0.62f), -24f, 2.2f, 2.3f, 0.20f);
            PlaceWetSheen("WetSheen_Village", new Vector3(0.0f, 0.08f, 0f), 2.4f, new Color(1.00f, 0.86f, 0.62f));
            PlaceWetSheen("WetSheen_Trial", new Vector3(48.0f, 2.08f, 0f), 1.8f, new Color(0.76f, 0.88f, 1.00f));

            // Stage 1 — Emerald Sunken Ruins & Sunken Catacombs (Moonlit Rain + Wet Reflections + Foreground Depth!)
            PlaceVolumetricShaft("VolShaft_S1_Causeway", new Vector3(58.0f + S1, 13.0f, 0f), new Color(0.68f, 0.96f, 0.86f), -26f, 2.6f, 2.4f, 0.22f);
            PlaceVolumetricShaft("VolShaft_S1_Bastion", new Vector3(92.0f + S1, 13.0f, 0f), new Color(0.76f, 0.94f, 0.88f), -24f, 2.2f, 2.2f, 0.20f);
            PlaceVolumetricShaft("VolShaft_S1_Catacombs", new Vector3(124.0f + S1, 14.0f, 0f), new Color(0.56f, 0.78f, 1.00f), -22f, 2.4f, 2.4f, 0.22f);
            PlaceVolumetricShaft("VolShaft_S1_Ravine", new Vector3(126.0f + S1A, 13.5f, 0f), new Color(0.68f, 0.96f, 0.84f), -27f, 2.8f, 2.5f, 0.22f);
            PlaceVolumetricShaft("VolShaft_S1_Cloister", new Vector3(161.0f + S1A, 14.5f, 0f), new Color(0.72f, 0.96f, 0.86f), -25f, 2.6f, 2.4f, 0.22f);
            PlaceVolumetricShaft("VolShaft_Boss1_L", new Vector3(193.0f + S1B, 16.0f, 0f), new Color(1.00f, 0.78f, 0.40f), -18f, 2.4f, 2.4f, 0.26f);
            PlaceVolumetricShaft("VolShaft_Boss1_R", new Vector3(201.5f + S1B, 16.0f, 0f), new Color(1.00f, 0.74f, 0.34f), 18f, 2.4f, 2.4f, 0.24f);
            PlaceWetSheen("WetSheen_S1_1", new Vector3(72.0f + S1, 2.08f, 0f), 2.1f, new Color(0.54f, 0.92f, 0.84f));
            PlaceWetSheen("WetSheen_S1_2b", new Vector3(117.0f + S1, 3.08f, 0f), 2.2f, new Color(0.56f, 0.78f, 1.00f));
            PlaceWetSheen("WetSheen_Boss1", new Vector3(197.0f + S1B, 4.08f, 0f), 3.4f, new Color(1.00f, 0.74f, 0.34f));

            // Stage 2 — Molten Clockwork Belfry (Warm Furnace Shafts + Heavy Foreground Chains & Ironwork!)
            PlaceVolumetricShaft("VolShaft_S2_Cloister", new Vector3(228.0f + S2, 15.5f, 0f), new Color(1.00f, 0.68f, 0.32f), -22f, 2.4f, 2.3f, 0.24f);
            PlaceVolumetricShaft("VolShaft_S2_Smelt", new Vector3(294.0f + S2, 29.5f, 0f), new Color(1.00f, 0.60f, 0.24f), -24f, 2.6f, 2.4f, 0.25f);
            PlaceVolumetricShaft("VolShaft_S2_Exec", new Vector3(296.0f + S2A, 29.5f, 0f), new Color(1.00f, 0.64f, 0.28f), -20f, 2.6f, 2.4f, 0.24f);
            PlaceVolumetricShaft("VolShaft_S2_Gearworks", new Vector3(332.0f + S2A, 29.5f, 0f), new Color(1.00f, 0.58f, 0.22f), -22f, 2.6f, 2.4f, 0.24f);
            PlaceVolumetricShaft("VolShaft_Boss2_C", new Vector3(374.5f + S2B, 30.2f, 0f), new Color(1.00f, 0.78f, 0.36f), -12f, 3.0f, 2.5f, 0.26f);
            PlaceWetSheen("WetSheen_Boss2", new Vector3(374.5f + S2B, 18.08f, 0f), 3.4f, new Color(1.00f, 0.72f, 0.30f));

            // Stage 3 — Crimson Eclipse Citadel & Astral Sanctum (Blood-Violet Beams + Gothic Foreground Spires!)
            PlaceVolumetricShaft("VolShaft_S3_Hall", new Vector3(372.0f + S3, 29.5f, 0f), new Color(0.95f, 0.38f, 0.68f), -24f, 2.6f, 2.4f, 0.24f);
            PlaceVolumetricShaft("VolShaft_S3_Bridge", new Vector3(414.0f + S3, 30.0f, 0f), new Color(0.92f, 0.42f, 0.78f), -26f, 2.8f, 2.4f, 0.24f);
            PlaceVolumetricShaft("VolShaft_S3_Nave", new Vector3(448.0f + S3, 30.2f, 0f), new Color(0.96f, 0.36f, 0.62f), -18f, 2.8f, 2.5f, 0.26f);
            PlaceVolumetricShaft("VolShaft_S3_Spire", new Vector3(440.0f + S3B, SummitFloorY + 11.5f, 0f), new Color(0.94f, 0.40f, 0.72f), -22f, 2.6f, 2.3f, 0.24f);
            PlaceVolumetricShaft("VolShaft_Boss3_L", new Vector3(456.0f + S3C, SummitFloorY + 12.5f, 0f), new Color(0.94f, 0.48f, 0.92f), -16f, 2.8f, 2.6f, 0.26f);
            PlaceVolumetricShaft("VolShaft_Boss3_R", new Vector3(470.0f + S3C, SummitFloorY + 12.5f, 0f), new Color(1.00f, 0.68f, 0.38f), 16f, 2.8f, 2.6f, 0.24f);
            PlaceWetSheen("WetSheen_S3_Nave", new Vector3(448.5f + S3, 18.08f, 0f), 3.2f, new Color(0.94f, 0.38f, 0.68f));
            PlaceWetSheen("WetSheen_Boss3", new Vector3(463.0f + S3C, SummitFloorY + 0.08f, 0f), 3.6f, new Color(0.94f, 0.52f, 0.92f));
        }

        // =========================================================================
        // ENTITY SPAWN FACTORIES (VISUALROOT CHILD ON EVERY ENEMY + FIXED KEYS!)
        // =========================================================================
        private static SpriteRenderer CreateEnemyVisualChild(Transform parent, Sprite initialSprite, Material mat, int sortingOrder)
        {
            GameObject vis = new GameObject("VisualRoot");
            vis.layer = LayerEnemy;
            vis.transform.SetParent(parent, false);
            SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = initialSprite;
            sr.material = mat;
            sr.sortingOrder = sortingOrder;
            vis.AddComponent<EntityFluidAnimator>();
            return sr;
        }

        private static Sprite[] LoadPrefixArray(Dictionary<string, Sprite> map, string prefix, int maxCount)
        {
            var list = new List<Sprite>();
            if (map == null) return list.ToArray();
            for (int i = 0; i < maxCount; i++)
            {
                if (map.TryGetValue($"{prefix}_{i}", out Sprite spr) && spr != null) list.Add(spr);
                else break;
            }
            return list.ToArray();
        }

        private static Sprite GetV2Sprite(CampaignContext ctx, string key)
        {
            if (ctx.enemiesV2Sprites != null && ctx.enemiesV2Sprites.TryGetValue(key, out Sprite spr)) return spr;
            return null;
        }

        private static void SpawnShieldSentinel(Transform parent, string name, Vector3 pos, float minX, float maxX, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;

            Sprite[] walk = LoadPrefixArray(ctx.enemiesV2Sprites, "shield_walk", 4);
            Sprite[] guard = LoadPrefixArray(ctx.enemiesV2Sprites, "shield_guard", 2);
            Sprite[] tel = LoadPrefixArray(ctx.enemiesV2Sprites, "shield_tel", 3);
            Sprite[] bash = LoadPrefixArray(ctx.enemiesV2Sprites, "shield_bash", 3);
            Sprite[] stag = LoadPrefixArray(ctx.enemiesV2Sprites, "shield_stagger", 2);

            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, walk.Length > 0 ? walk[0] : ctx.phase4Sprites["stone_priest_idle"], ctx.litMat, 10);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.45f, 2.35f); col.offset = new Vector2(0f, 1.18f);

            Light2D lt = AddLight(go.transform, "SentinelVisorLight", new Vector3(0f, 1.85f, 0f), new Color(1f, 0.72f, 0.28f), 0.90f, 0.2f, 3.2f);
            EnemyCombatCore core = go.AddComponent<EnemyCombatCore>();
            core.groundLayer = 1 << LayerGround;
            core.spriteRenderer = sr;

            ShieldSentinelEnemy ss = go.AddComponent<ShieldSentinelEnemy>();
            ss.walkFrames = walk; ss.guardFrames = guard; ss.telFrames = tel; ss.bashFrames = bash; ss.staggerFrames = stag;
            ss.spriteRenderer = sr; ss.sentinelLight = lt;
            ss.patrolLeftX = minX; ss.patrolRightX = maxX;
        }

        private static void SpawnIronHound(Transform parent, string name, Vector3 pos, float minX, float maxX, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;

            Sprite[] idle = LoadPrefixArray(ctx.enemiesV2Sprites, "hound_idle", 2);
            Sprite[] run = LoadPrefixArray(ctx.enemiesV2Sprites, "hound_run", 4);
            Sprite[] tel = LoadPrefixArray(ctx.enemiesV2Sprites, "hound_tel", 2);
            Sprite[] leap = LoadPrefixArray(ctx.enemiesV2Sprites, "hound_leap", 2);
            Sprite[] hurt = LoadPrefixArray(ctx.enemiesV2Sprites, "hound_hurt", 2);

            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, run.Length > 0 ? run[0] : ctx.beetleSprites["beetle_walk_0"], ctx.litMat, 10);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.40f, 1.20f); col.offset = new Vector2(0f, 0.60f);

            Light2D lt = AddLight(go.transform, "HoundEyeLight", new Vector3(0f, 0.85f, 0f), new Color(1f, 0.35f, 0.24f), 0.85f, 0.15f, 2.8f);
            EnemyCombatCore core = go.AddComponent<EnemyCombatCore>();
            core.groundLayer = 1 << LayerGround;
            core.spriteRenderer = sr;

            IronHoundEnemy ih = go.AddComponent<IronHoundEnemy>();
            ih.idleFrames = idle; ih.runFrames = run; ih.telFrames = tel; ih.leapFrames = leap; ih.hurtFrames = hurt;
            ih.spriteRenderer = sr; ih.houndLight = lt;
            ih.patrolLeftX = minX; ih.patrolRightX = maxX;
        }

        private static void SpawnBelfryBrute(Transform parent, string name, Vector3 pos, float minX, float maxX, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;

            Sprite[] walk = LoadPrefixArray(ctx.enemiesV2Sprites, "brute_walk", 4);
            Sprite[] tel = LoadPrefixArray(ctx.enemiesV2Sprites, "brute_tel", 3);
            Sprite[] slam = LoadPrefixArray(ctx.enemiesV2Sprites, "brute_slam", 3);
            Sprite[] stag = LoadPrefixArray(ctx.enemiesV2Sprites, "brute_stagger", 2);

            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, walk.Length > 0 ? walk[0] : ctx.phase5Sprites["guardian_idle"], ctx.litMat, 10);
            sr.transform.localScale = new Vector3(1.22f, 1.22f, 1f); // Imposing taller Juggernaut silhouette!

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.85f, 2.95f); col.offset = new Vector2(0f, 1.48f);

            Light2D lt = AddLight(go.transform, "BruteBellLight", new Vector3(0f, 2.2f, 0f), new Color(1f, 0.56f, 0.22f), 1.15f, 0.25f, 4.2f);
            EnemyCombatCore core = go.AddComponent<EnemyCombatCore>();
            core.groundLayer = 1 << LayerGround;
            core.spriteRenderer = sr;

            BelfryBruteEnemy bb = go.AddComponent<BelfryBruteEnemy>();
            bb.walkFrames = walk; bb.telFrames = tel; bb.slamFrames = slam; bb.staggerFrames = stag;
            bb.shockwaveSprite = GetV8Sprite(ctx, "v8_bronze_shockwave") ?? ctx.phase4Sprites["boss_shockwave"];
            bb.spriteRenderer = sr; bb.bruteLight = lt;
            bb.patrolLeftX = minX; bb.patrolRightX = maxX;
        }

        private static void SpawnAshKnight(Transform parent, string name, Vector3 pos, float minX, float maxX, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;

            Sprite[] walk = LoadPrefixArray(ctx.enemiesAnimSprites, "knight_walk", 6);
            Sprite[] tel = LoadPrefixArray(ctx.enemiesAnimSprites, "knight_tel", 3);
            Sprite[] atk = LoadPrefixArray(ctx.enemiesAnimSprites, "knight_atk", 3);

            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, walk.Length > 0 ? walk[0] : ctx.phase4Sprites["stone_priest_idle"], ctx.litMat, 10);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.25f, 2.25f); col.offset = new Vector2(0f, 1.12f);

            Light2D lt = AddLight(go.transform, "KnightVisorLight", new Vector3(0f, 1.75f, 0f), new Color(0.95f, 0.34f, 0.24f), 0.85f, 0.2f, 3.2f);
            EnemyCombatCore core = go.AddComponent<EnemyCombatCore>();
            core.groundLayer = 1 << LayerGround;
            core.spriteRenderer = sr;

            AshKnightEnemy ak = go.AddComponent<AshKnightEnemy>();
            ak.walkFrames = walk; ak.telegraphFrames = tel; ak.attackFrames = atk;
            ak.spriteRenderer = sr; ak.knightLight = lt;
            ak.patrolLeftX = minX; ak.patrolRightX = maxX;
        }

        private static void SpawnBellWraith(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;

            // FIXED: exact sprite keys matching enemies_animated_hd64.slices.txt ("wraith_float", "wraith_dive")!
            Sprite[] flt = LoadPrefixArray(ctx.enemiesAnimSprites, "wraith_float", 4);
            Sprite[] tel = LoadPrefixArray(ctx.enemiesAnimSprites, "wraith_tel", 2);
            Sprite[] dive = LoadPrefixArray(ctx.enemiesAnimSprites, "wraith_dive", 2);

            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, flt.Length > 0 ? flt[0] : ctx.mothSprites["moth_flap_0"], ctx.litMat, 10);

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = 0.82f;

            Light2D lt = AddLight(go.transform, "WraithAuraLight", Vector3.zero, new Color(0.42f, 0.88f, 1f), 1.35f, 0.25f, 3.8f);
            EnemyCombatCore core = go.AddComponent<EnemyCombatCore>();
            core.usesGroundedWallSplat = false;
            core.groundLayer = 1 << LayerGround;
            core.spriteRenderer = sr;

            BellWraithEnemy bw = go.AddComponent<BellWraithEnemy>();
            bw.floatFrames = flt; bw.telegraphFrames = tel; bw.diveFrames = dive;
            bw.spriteRenderer = sr; bw.wraithLight = lt;
        }

        private static StonePriest SpawnStonePriest(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;

            Sprite[] pIdle = LoadPrefixArray(ctx.enemiesAnimSprites, "priest_idle", 4);
            Sprite[] pChant = LoadPrefixArray(ctx.enemiesAnimSprites, "priest_chant", 3);
            Sprite[] pCast = LoadPrefixArray(ctx.enemiesAnimSprites, "priest_cast", 2);
            Sprite pHurt = null;
            if (ctx.enemiesAnimSprites != null) ctx.enemiesAnimSprites.TryGetValue("priest_hurt_0", out pHurt);

            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, pIdle.Length > 0 ? pIdle[0] : ctx.phase4Sprites["stone_priest_idle"], ctx.litMat, 9);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.1f, 2.1f); col.offset = new Vector2(0f, 1.05f);

            Light2D lt = AddLight(go.transform, "PriestStaffLight", new Vector3(0f, 1.8f, 0f), new Color(0.75f, 0.36f, 1f), 1.2f, 0.2f, 3.2f);
            EnemyCombatCore core = go.AddComponent<EnemyCombatCore>();
            core.groundLayer = 1 << LayerGround;
            core.spriteRenderer = sr;

            StonePriest sp = go.AddComponent<StonePriest>();
            sp.idleFrames = pIdle; sp.chantFrames = pChant; sp.castFrames = pCast;
            sp.idleSprite = ctx.phase4Sprites["stone_priest_idle"];
            sp.castSprite = ctx.phase4Sprites["stone_priest_cast"];
            sp.hurtSprite = pHurt != null ? pHurt : ctx.phase4Sprites["stone_priest_hurt"];
            sp.orbShadow0 = ctx.phase4Sprites["orb_shadow_0"]; sp.orbShadow1 = ctx.phase4Sprites["orb_shadow_1"];
            sp.orbGold0 = ctx.phase4Sprites["orb_gold_0"]; sp.orbGold1 = ctx.phase4Sprites["orb_gold_1"];
            sp.deflectSfx = ctx.sfxDeflect; sp.spriteRenderer = sr; sp.staffLight = lt;
            return sp;
        }

        private static void SpawnTreasureChest(Transform parent, string name, Vector3 pos, int gold, bool dropsHeal, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            // Seat flat-bottomed orthographic chest flush onto grass/stone visual edge (-0.12f)!
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos + new Vector3(0f, -0.12f, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetV2Sprite(ctx, "prop_chest_closed");
            sr.material = ctx.litMat; sr.sortingOrder = 6;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.35f, 1.25f); col.offset = new Vector2(0f, 0.62f);

            Light2D lt = AddLight(go.transform, "ChestGlow", new Vector3(0f, 0.8f, 0f), new Color(1f, 0.84f, 0.36f), 1.1f, 0.2f, 3.2f);

            TreasureChest tc = go.AddComponent<TreasureChest>();
            tc.closedSprite = GetV2Sprite(ctx, "prop_chest_closed");
            tc.openSprite = GetV2Sprite(ctx, "prop_chest_open");
            tc.healChaliceSprite = GetV2Sprite(ctx, "prop_heal_chalice");
            tc.goldReward = gold;
            tc.dropsHealChalice = dropsHeal;
            tc.spriteRenderer = sr; tc.chestLight = lt;
        }

        private static void SpawnPogoCrystal(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerResonance; go.transform.SetParent(parent); go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.fxSprites.TryGetValue("pogo_crystal", out Sprite pcSpr) ? pcSpr : GetV2Sprite(ctx, "gem_sapphire");
            sr.material = ctx.unlitMat; sr.sortingOrder = 8;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = 0.72f;

            Light2D lt = AddLight(go.transform, "PogoCrystalLight", Vector3.zero, new Color(0.68f, 0.92f, 1f), 1.35f, 0.2f, 3.2f);
            PogoCrystal pc = go.AddComponent<PogoCrystal>();
            pc.crystalLight = lt;
        }

        private static void SpawnPhantomPlatform(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerGround; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase4Sprites["phantom_platform_ghost"]; sr.material = ctx.litMat; sr.sortingOrder = 3;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.size = new Vector2(2.95f, 0.56f); col.offset = new Vector2(0f, 0.18f);
            AudioSource aud = go.AddComponent<AudioSource>(); aud.playOnAwake = false; aud.spatialBlend = 0f;
            Light2D lt = AddLight(go.transform, "PhantomLight", Vector3.zero, new Color(0.56f, 0.76f, 0.96f), 0.25f, 0.2f, 2.8f);
            EchoPhantomPlatform plat = go.AddComponent<EchoPhantomPlatform>();
            plat.ghostSprite = ctx.phase4Sprites["phantom_platform_ghost"]; plat.solidSprite = ctx.phase4Sprites["phantom_platform_solid"];
            plat.spriteRenderer = sr; plat.platformLight = lt; plat.solidifySfx = ctx.sfxPhantom;
        }

        private static void SpawnBossChamberDoor(Transform parent, string name, string bossTitle, Vector3 pos,
            Vector3 playerEnterPos, Vector2 chamberCenter, float chamberZoom, Color sealColor, GameObject bossObj, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerGround;
            go.transform.SetParent(parent);
            go.transform.position = pos + new Vector3(0f, -0.06f, 0f);

            Sprite closedSpr = (ctx.replacedProps != null && ctx.replacedProps.TryGetValue("boss_door_closed", out Sprite cs)) ? cs : ctx.gateSprites["gate_locked"];
            Sprite openSpr = (ctx.replacedProps != null && ctx.replacedProps.TryGetValue("boss_door_open", out Sprite os)) ? os : ctx.gateSprites["gate_unlocked"];

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = closedSpr;
            sr.material = ctx.litMat;
            sr.sortingOrder = 6;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(1.45f, 5.2f);
            col.offset = new Vector2(0f, 2.6f);

            Light2D lt = AddLight(go.transform, "BossPortalSealLight", new Vector3(0f, 2.4f, 0f), sealColor, 1.85f, 0.5f, 5.4f);

            BossChamberDoor door = go.AddComponent<BossChamberDoor>();
            door.bossDisplayName = bossTitle;
            door.closedSprite = closedSpr;
            door.openSprite = openSpr;
            door.spriteRenderer = sr;
            door.portalLight = lt;
            door.doorOpenSfx = ctx.sfxGate;
            door.sealColor = sealColor;
            door.playerEnterTargetPos = playerEnterPos;
            door.isolatedChamberCenter = chamberCenter;
            door.isolatedChamberZoom = chamberZoom;
            door.bossObject = bossObj;
        }

        private static void SpawnBossArenaLockGate(Transform parent, string name, Vector3 pos, float triggerX, float minY, GameObject bossObj, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerGround; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.gateSprites["gate_locked"]; sr.material = ctx.litMat; sr.sortingOrder = 6;
            sr.color = new Color(0.82f, 0.64f, 0.95f, 1f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.size = new Vector2(1.4f, 5.2f); col.offset = new Vector2(0f, 2.6f);
            Light2D lt = AddLight(go.transform, "BossSealLight", new Vector3(0f, 2.2f, 0f), new Color(0.82f, 0.34f, 1f), 1.6f, 0.3f, 4.2f);
            BossArenaLockGate gate = go.AddComponent<BossArenaLockGate>();
            gate.triggerPlayerX = triggerX;
            gate.triggerMinY = minY;
            gate.spriteRenderer = sr;
            gate.sealLight = lt;
            gate.bossObjectToWatch = bossObj;
        }

        private static void SpawnStageTitle(Transform parent, string name, Vector3 pos, string title, string subtitle)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(3.5f, 9f);
            StageTitleTrigger st = go.AddComponent<StageTitleTrigger>();
            st.stageTitle = title; st.stageSubtitle = subtitle;
        }

        private static void SpawnBreakableProp(Transform parent, string name, Vector3 pos, BreakablePropKind kind, bool dropsHeal, CampaignContext ctx, float heightScale = 1.35f)
        {
            GameObject go = new GameObject(name);
            bool isSolidBarrier = kind == BreakablePropKind.SecretWall || kind == BreakablePropKind.DiveSlamFloor;
            go.layer = isSolidBarrier ? LayerGround : LayerEnemy;
            go.transform.SetParent(parent);
            // Reviewer Gate #1: Apply -0.12f floor-seating ONLY to Urn & Crate (NEVER DiveSlamFloor or SecretWall!)
            float seatY = (kind == BreakablePropKind.Urn || kind == BreakablePropKind.Crate) ? -0.12f : 0f;
            go.transform.position = pos + new Vector3(0f, seatY, 0f);

            string sprKey = kind switch
            {
                BreakablePropKind.Urn => "prop_urn_intact",
                BreakablePropKind.Crate => "prop_crate_intact",
                BreakablePropKind.SecretWall => "prop_cracked_wall",
                BreakablePropKind.DiveSlamFloor => "prop_cracked_floor",
                _ => "prop_urn_intact"
            };

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetV2Sprite(ctx, sprKey);
            sr.material = ctx.litMat;
            sr.sortingOrder = isSolidBarrier ? 4 : 6;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = !isSolidBarrier;
            if (kind == BreakablePropKind.SecretWall)
            {
                col.size = new Vector2(1.12f, 2.95f);
                col.offset = new Vector2(0f, 1.48f);
                go.transform.localScale = new Vector3(1.0f, heightScale, 1f);
            }
            else if (kind == BreakablePropKind.DiveSlamFloor)
            {
                col.size = new Vector2(2.05f, 0.72f);
                col.offset = new Vector2(0f, 0f);
            }
            else
            {
                col.size = new Vector2(1.05f, 1.15f);
                col.offset = new Vector2(0f, 0.58f);
            }

            if (isSolidBarrier)
            {
                GameObject hitChild = new GameObject("MeleeHitSensor");
                hitChild.layer = LayerEnemy;
                hitChild.transform.SetParent(go.transform, false);
                BoxCollider2D hCol = hitChild.AddComponent<BoxCollider2D>();
                hCol.isTrigger = true;
                hCol.size = col.size + new Vector2(0.28f, 0.28f);
                hCol.offset = col.offset;
            }

            BreakableProp bp = go.AddComponent<BreakableProp>();
            bp.kind = kind;
            bp.maxHp = (kind == BreakablePropKind.SecretWall || kind == BreakablePropKind.DiveSlamFloor) ? 2 : 1;
            bp.dropsHealChalice = dropsHeal;
            bp.healChaliceSprite = GetV2Sprite(ctx, "prop_heal_chalice");
            bp.spriteRenderer = sr;
        }

        private static void SpawnMovingPlatform(Transform parent, string name, Vector3 pos, Vector3 moveOffset, float speed, float phase, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerGround;
            go.transform.SetParent(parent);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetV2Sprite(ctx, "prop_moving_plat") ?? ctx.phase4Sprites["phantom_platform_solid"];
            sr.material = ctx.litMat;
            sr.sortingOrder = 3;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.85f, 0.64f);
            col.offset = new Vector2(0f, 0.04f);

            AddLight(go.transform, "PlatRuneLight", Vector3.zero, new Color(1f, 0.80f, 0.36f), 0.75f, 0.2f, 2.8f);

            MovingPlatform mp = go.AddComponent<MovingPlatform>();
            mp.moveOffset = moveOffset;
            mp.cycleSpeed = speed;
            mp.phaseOffset = phase;
        }

        private static void SpawnBeetle(Transform parent, string name, Vector3 pos, float minX, float maxX, CampaignContext ctx)
        {
            Sprite[] walk = { ctx.beetleSprites["beetle_walk_0"], ctx.beetleSprites["beetle_walk_1"], ctx.beetleSprites["beetle_walk_2"], ctx.beetleSprites["beetle_walk_3"] };
            Sprite[] react = { ctx.beetleSprites["beetle_react_0"], ctx.beetleSprites["beetle_react_1"] };
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>(); sr.sprite = walk[0]; sr.material = ctx.litMat; sr.sortingOrder = 8;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(1.25f, 1.05f); col.offset = new Vector2(0f, 0.52f);
            BeetleEnemy b = go.AddComponent<BeetleEnemy>();
            b.patrolMinX = minX; b.patrolMaxX = maxX; b.moveSpeed = 2.0f;
            b.walkFrames = walk; b.shellReactFrames = react; b.spriteRenderer = sr; b.playerLayer = 1 << 8; b.groundLayer = 1 << LayerGround;
        }

        private static GameObject SpawnMoth(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            Sprite[] wingFrames = new Sprite[8];
            for (int i = 0; i < 8; i++) wingFrames[i] = ctx.mothSprites[$"moth_flap_{i}"];
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>(); sr.sprite = wingFrames[0]; sr.material = ctx.litMat; sr.sortingOrder = 9;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.78f;
            Light2D lt = AddLight(go.transform, "MothLight", new Vector3(0f, -0.25f, 0f), new Color(1f, 0.85f, 0.40f), 1.4f, 0.25f, 3.2f);
            LanternMoth m = go.AddComponent<LanternMoth>(); m.wingFrames = wingFrames; m.spriteRenderer = sr; m.lanternLight = lt;
            return go;
        }

        private static GameObject SpawnMossyGuardian(Transform parent, string name, Vector3 pos, ResonanceGate gate, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase5Sprites["guardian_idle"]; sr.material = ctx.litMat; sr.sortingOrder = 10;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(2.3f, 3.6f); col.offset = new Vector2(0f, 1.8f);
            Light2D lt = AddLight(go.transform, "GuardianLight", new Vector3(0f, 2.0f, 0f), new Color(0.68f, 0.94f, 0.62f), 1.5f, 0.35f, 5.0f);
            MossyStoneGuardian g = go.AddComponent<MossyStoneGuardian>();
            g.idleSprite = ctx.phase5Sprites["guardian_idle"]; g.slashSprite = ctx.phase5Sprites["guardian_slash"]; g.kneelSprite = ctx.phase5Sprites["guardian_kneel"];
            g.shockwaveSprite = ctx.phase4Sprites["boss_shockwave"];
            g.orbShadow0 = ctx.phase4Sprites["orb_shadow_0"]; g.orbShadow1 = ctx.phase4Sprites["orb_shadow_1"];
            g.orbGold0 = ctx.phase4Sprites["orb_gold_0"]; g.orbGold1 = ctx.phase4Sprites["orb_gold_1"];
            g.spriteRenderer = sr; g.guardianLight = lt; g.unlockGateOnDefeat = gate;
            g.roarSfx = ctx.sfxBossRoar; g.deflectSfx = ctx.sfxDeflect; g.defeatSfx = ctx.sfxGate;
            return go;
        }

        private static ResonanceBell SpawnBell(Transform parent, string name, Vector3 pos, CampaignContext ctx, float radius)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerResonance; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.bellSprites["bell_center"]; sr.material = ctx.litMat; sr.sortingOrder = 7;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = 0.95f; col.offset = new Vector2(0f, -0.55f);
            AudioSource aud = go.AddComponent<AudioSource>(); aud.playOnAwake = false; aud.spatialBlend = 0f;
            Light2D lt = AddLight(go.transform, "BellLight", new Vector3(0f, -0.55f, 0f), new Color(1f, 0.84f, 0.36f), 1.5f, 0.3f, 4.2f);
            ResonanceBell bell = go.AddComponent<ResonanceBell>();
            bell.frameCenter = ctx.bellSprites["bell_center"]; bell.frameLeft = ctx.bellSprites["bell_left"]; bell.frameRight = ctx.bellSprites["bell_right"];
            bell.spriteRenderer = sr; bell.bellLight = lt; bell.audioSource = aud; bell.bellChimeSfx = ctx.sfxBell;
            bell.resonanceRadius = radius; bell.anchorOffset = new Vector3(0f, -0.55f, 0f);
            return bell;
        }

        private static SwingingBell SpawnSwingingBell(Transform parent, string name, Vector3 pos, CampaignContext ctx, float radius)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerResonance; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase5Sprites["swinging_bell"]; sr.material = ctx.litMat; sr.sortingOrder = 7;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = 1.15f; col.offset = new Vector2(0f, -0.65f);
            AudioSource aud = go.AddComponent<AudioSource>(); aud.playOnAwake = false; aud.spatialBlend = 0f;
            Light2D lt = AddLight(go.transform, "SwingBellLight", new Vector3(0f, -0.65f, 0f), new Color(1f, 0.88f, 0.42f), 1.75f, 0.35f, 4.8f);
            SwingingBell bell = go.AddComponent<SwingingBell>();
            bell.frameCenter = ctx.phase5Sprites["swinging_bell"];
            bell.spriteRenderer = sr; bell.bellLight = lt; bell.audioSource = aud; bell.bellChimeSfx = ctx.sfxBell;
            bell.resonanceRadius = radius; bell.anchorOffset = new Vector3(0f, -0.65f, 0f);
            return bell;
        }

        private static FragileResonanceBell SpawnFragileBell(Transform parent, string name, Vector3 pos, CampaignContext ctx, float radius)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerResonance; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase4Sprites["fragile_bell_center"]; sr.material = ctx.litMat; sr.sortingOrder = 7;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = 0.95f; col.offset = new Vector2(0f, -0.55f);
            AudioSource aud = go.AddComponent<AudioSource>(); aud.playOnAwake = false; aud.spatialBlend = 0f;
            Light2D lt = AddLight(go.transform, "FragileBellLight", new Vector3(0f, -0.55f, 0f), new Color(0.56f, 0.94f, 0.86f), 1.45f, 0.25f, 4.0f);
            FragileResonanceBell bell = go.AddComponent<FragileResonanceBell>();
            bell.frameCenter = ctx.phase4Sprites["fragile_bell_center"]; bell.frameLeft = ctx.phase4Sprites["fragile_bell_left"]; bell.frameRight = ctx.phase4Sprites["fragile_bell_right"];
            bell.crackedSprite = ctx.phase4Sprites["fragile_bell_cracked"];
            bell.spriteRenderer = sr; bell.bellLight = lt; bell.audioSource = aud; bell.bellChimeSfx = ctx.sfxBell; bell.crackSfx = ctx.sfxCrack;
            bell.resonanceRadius = radius; bell.anchorOffset = new Vector3(0f, -0.55f, 0f);
            return bell;
        }

        private static CrystalBarrier SpawnCrystalBarrier(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerGround; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase4Sprites["crystal_barrier_intact"]; sr.material = ctx.litMat; sr.sortingOrder = 6;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.size = new Vector2(1.25f, 3.9f); col.offset = new Vector2(0f, 1.95f);
            Light2D lt = AddLight(go.transform, "RelicSealLight", new Vector3(0f, 2.0f, 0f), new Color(0.76f, 0.48f, 0.96f), 1.35f, 0.25f, 3.6f);
            CrystalBarrier cb = go.AddComponent<CrystalBarrier>();
            cb.intactSprite = ctx.phase4Sprites["crystal_barrier_intact"]; cb.crackedSprite = ctx.phase4Sprites["crystal_barrier_cracked"];
            cb.spriteRenderer = sr; cb.crystalLight = lt; cb.shatterSfx = ctx.sfxCrystal;
            return cb;
        }

        private static ResonanceGate SpawnGate(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerGround; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.gateSprites["gate_locked"]; sr.material = ctx.litMat; sr.sortingOrder = 5;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.size = new Vector2(1.9f, 4.0f); col.offset = new Vector2(0f, 2.0f);
            AudioSource aud = go.AddComponent<AudioSource>(); aud.playOnAwake = false; aud.spatialBlend = 0f;
            Light2D lt = AddLight(go.transform, "GateGlyphLight", new Vector3(0f, 2.0f, 0f), new Color(1f, 0.78f, 0.36f), 0.7f, 0.2f, 3.2f);
            ResonanceGate gate = go.AddComponent<ResonanceGate>();
            gate.lockedSprite = ctx.gateSprites["gate_locked"]; gate.unlockedSprite = ctx.gateSprites["gate_unlocked"];
            gate.spriteRenderer = sr; gate.emblemLight = lt; gate.audioSource = aud; gate.gateOpenSfx = ctx.sfxGate; gate.lowerDistance = 4.1f;
            return gate;
        }

        private static void SpawnCrumblingBridge(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerGround; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase5Sprites["crumbling_bridge_0"]; sr.material = ctx.litMat; sr.sortingOrder = 2;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.95f, 0.65f); col.offset = new Vector2(0f, 0.14f);
            CrumblingBridge cb = go.AddComponent<CrumblingBridge>();
            cb.intactSprite = ctx.phase5Sprites["crumbling_bridge_0"];
            cb.crackedSprite = ctx.phase5Sprites["crumbling_bridge_1"];
            cb.spriteRenderer = sr; cb.crackSfx = ctx.sfxCrack;
        }

        private static void SpawnEchoShrine(Transform parent, string name, Vector3 pos, EchoShrineUpgrade.UpgradeKind kind, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.position = pos + new Vector3(0f, -0.12f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase5Sprites["echo_shrine_0"]; sr.material = ctx.litMat; sr.sortingOrder = 4;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.8f, 2.8f); col.offset = new Vector2(0f, 1.4f);
            Light2D lt = AddLight(go.transform, "ShrineLight", new Vector3(0f, 2.2f, 0f), new Color(1f, 0.88f, 0.44f), 1.55f, 0.3f, 4.6f);
            EchoShrineUpgrade sh = go.AddComponent<EchoShrineUpgrade>();
            sh.upgradeKind = kind; sh.dormantSprite = ctx.phase5Sprites["echo_shrine_0"]; sh.awakenedSprite = ctx.phase5Sprites["echo_shrine_1"];
            sh.spriteRenderer = sr; sh.shrineLight = lt; sh.upgradeSfx = ctx.sfxShrine;
        }

        private static void SpawnWindZone(Transform parent, string name, Vector3 center, Vector2 size, Vector2 windVel)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.position = center;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = size;
            go.AddComponent<WindCurrentZone>().windVelocity = windVel;
        }

        private static GameObject SpawnSpikes(Transform parent, string name, Vector3 centerPos, int widthTiles, Material mat)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerHazard; go.transform.SetParent(parent); go.transform.position = centerPos;
            Tile spikeTile = LoadTile("tile_thorns");
            Sprite spikeSpr = spikeTile != null ? spikeTile.sprite : null;
            float startX = -(widthTiles - 1) * 0.5f;
            for (int i = 0; i < widthTiles; i++)
            {
                GameObject seg = new GameObject($"Thorn_{i}");
                seg.transform.SetParent(go.transform); seg.transform.localPosition = new Vector3(startX + i, 0.35f, 0f);
                SpriteRenderer sr = seg.AddComponent<SpriteRenderer>(); sr.sprite = spikeSpr; sr.material = mat; sr.sortingOrder = 6;
            }
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(widthTiles, 0.65f); col.offset = new Vector2(0f, 0.32f);
            go.AddComponent<SpikyHazard>();
            return go;
        }

        private static void SpawnHazard(Transform parent, string name, Vector3 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerHazard; go.transform.SetParent(parent); go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = size;
            go.AddComponent<HazardZone>();
        }

        private static void SpawnStoneHint(Transform parent, string name, Vector3 pos, string hintKey, CampaignContext ctx)
        {
            if (ctx.hintSprites == null || !ctx.hintSprites.TryGetValue(hintKey, out Sprite spr) || spr == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr; sr.material = ctx.unlitMat; sr.sortingOrder = 2;
            DiegeticStoneHint hint = go.AddComponent<DiegeticStoneHint>();
            hint.spriteRenderer = sr; hint.revealRadius = 6.0f;
        }

        private static void SpawnRoomBounds(Transform parent, string name, Vector3 center, Vector2 size,
            Vector2 minCam, Vector2 maxCam, Vector3 spawnPoint, Color biomeColor, float biomeIntensity,
            CampaignContext ctx, bool updateCheckpoint = true, bool placeWaystone = true, bool lockToArenaCenter = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.position = center;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = size;
            CameraRoomBounds room = go.AddComponent<CameraRoomBounds>();
            room.roomName = name;
            room.minCameraBounds = minCam;
            room.maxCameraBounds = maxCam;
            room.boundsBlendSpeed = 7.5f;
            room.lockToArenaCenter = lockToArenaCenter;
            room.updateCheckpointOnEnter = updateCheckpoint;
            room.roomSpawnPoint = spawnPoint;
            room.overrideBiomeLight = true;
            room.biomeLightColor = biomeColor;
            room.biomeLightIntensity = biomeIntensity;

            // Interactive SMASHABLE Shovel Knight Waystone Checkpoint!
            if (placeWaystone && ctx.fgEnvSprites != null && ctx.fgEnvSprites.TryGetValue("env_stone_lantern_post", out Sprite postSpr))
            {
                GameObject lp = new GameObject($"{name}_WaystoneCheckpoint");
                lp.layer = LayerEnemy; // So player can SMASH it for Shovel Knight 150-gold jackpot!
                lp.transform.SetParent(ctx.atmoRoot);
                lp.transform.position = spawnPoint + new Vector3(0f, -0.20f, 0f);
                SpriteRenderer sr = lp.AddComponent<SpriteRenderer>();
                sr.sprite = postSpr; sr.material = ctx.litMat; sr.sortingOrder = 2;
                BoxCollider2D lCol = lp.AddComponent<BoxCollider2D>();
                lCol.isTrigger = true; lCol.size = new Vector2(1.1f, 2.5f); lCol.offset = new Vector2(0f, 1.25f);
                Light2D lt = AddLight(lp.transform, "WaystoneGlow", new Vector3(0f, 2.3f, 0f), new Color(1f, 0.84f, 0.42f), 0.55f, 0.25f, 4.6f);
                SmashableCheckpoint cp = lp.AddComponent<SmashableCheckpoint>();
                cp.spriteRenderer = sr; cp.flameLight = lt;
            }
        }

        private static Sprite GetV7Sprite(CampaignContext ctx, string key)
        {
            if (ctx.v7Sprites != null && ctx.v7Sprites.TryGetValue(key, out Sprite s)) return s;
            return GetV2Sprite(ctx, "shield_walk_0");
        }

        private static Sprite[] LoadV7PrefixArray(CampaignContext ctx, string prefix, int count)
        {
            var list = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
                if (ctx.v7Sprites != null && ctx.v7Sprites.TryGetValue($"{prefix}_{i}", out Sprite s) && s != null)
                    list.Add(s);
            return list.ToArray();
        }

        private static void SpawnCenserAcolyte(Transform parent, string name, Vector3 pos, float minX, float maxX, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, GetV7Sprite(ctx, "ca_idle_0"), ctx.litMat, 8);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.15f, 2.25f); col.offset = new Vector2(0f, 1.12f);
            Light2D lt = AddLight(go.transform, "CenserEmberLight", new Vector3(1.0f, 1.15f, 0f), new Color(1f, 0.56f, 0.20f), 1.3f, 0.2f, 3.4f);
            EnemyCombatCore core = go.AddComponent<EnemyCombatCore>();
            core.spriteRenderer = sr; core.groundLayer = 1 << LayerGround;
            CenserAcolyteEnemy ca = go.AddComponent<CenserAcolyteEnemy>();
            ca.idleFrames = LoadV7PrefixArray(ctx, "ca_idle", 2);
            ca.walkFrames = LoadV7PrefixArray(ctx, "ca_walk", 2);
            ca.windupFrames = LoadV7PrefixArray(ctx, "ca_windup", 2);
            ca.swingFrames = LoadV7PrefixArray(ctx, "ca_swing", 3);
            ca.hurtSprite = GetV7Sprite(ctx, "ca_hurt");
            ca.spriteRenderer = sr; ca.censerLight = lt;
            ca.patrolLeftX = minX; ca.patrolRightX = maxX;
        }

        private static void SpawnGargoyleStalker(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, GetV7Sprite(ctx, "gs_perch"), ctx.litMat, 8);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.45f, 1.85f); col.offset = new Vector2(0f, 0.92f);
            Light2D lt = AddLight(go.transform, "GargoyleEyeLight", new Vector3(-0.35f, 1.15f, 0f), new Color(1f, 0.20f, 0.16f), 0.35f, 0.15f, 2.6f);
            EnemyCombatCore core = go.AddComponent<EnemyCombatCore>();
            core.spriteRenderer = sr; core.groundLayer = 1 << LayerGround;
            GargoyleStalkerEnemy gs = go.AddComponent<GargoyleStalkerEnemy>();
            gs.perchSprite = GetV7Sprite(ctx, "gs_perch");
            gs.wakeFrames = LoadV7PrefixArray(ctx, "gs_wake", 2);
            gs.lockSprite = GetV7Sprite(ctx, "gs_lock");
            gs.diveFrames = LoadV7PrefixArray(ctx, "gs_dive", 2);
            gs.stuckSprite = GetV7Sprite(ctx, "gs_stuck");
            gs.hurtSprite = GetV7Sprite(ctx, "gs_hurt");
            gs.spriteRenderer = sr; gs.eyeLight = lt;
        }

        private static Sprite GetV8Sprite(CampaignContext ctx, string key)
        {
            if (ctx.v8FxSprites != null && ctx.v8FxSprites.TryGetValue(key, out Sprite s)) return s;
            return null;
        }

        private static void SpawnTutorialPrompt(Transform parent, string name, Vector3 center, Vector2 size, string keyBadge, string promptText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.position = center;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = size;
            TutorialPromptTrigger tp = go.AddComponent<TutorialPromptTrigger>();
            tp.keyBadge = keyBadge; tp.promptText = promptText;
        }

        private static GameObject SpawnBronzeBellwardenBoss(Transform parent, string name, Vector3 pos, float minX, float maxX, float actX, ResonanceGate exitGate, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, GetV7Sprite(ctx, "bw_idle_0"), ctx.litMat, 10);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(2.35f, 3.20f); col.offset = new Vector2(0f, 1.60f);
            Light2D lt = AddLight(go.transform, "BellwardenGlow", new Vector3(0f, 2.0f, 0f), new Color(1f, 0.74f, 0.26f), 1.8f, 0.4f, 5.8f);
            BronzeBellwardenBoss b = go.AddComponent<BronzeBellwardenBoss>();
            b.idleFrames = LoadV7PrefixArray(ctx, "bw_idle", 2);
            b.walkFrames = LoadV7PrefixArray(ctx, "bw_walk", 2);
            b.telFrames = LoadV7PrefixArray(ctx, "bw_tel", 2);
            b.leapFrames = LoadV7PrefixArray(ctx, "bw_leap", 2);
            b.slamSprite = GetV7Sprite(ctx, "bw_slam");
            b.staggerSprite = GetV7Sprite(ctx, "bw_stagger");
            b.chimeOrbSprite = GetV7Sprite(ctx, "v7_chime_orb");
            // 100% Molten Bronze-Gold Shockwave Sprite (ZERO purple!)
            b.shockwaveSprite = GetV8Sprite(ctx, "v8_bronze_shockwave") ?? ctx.phase4Sprites["boss_shockwave"];
            b.spriteRenderer = sr; b.bossLight = lt;
            b.arenaMinX = minX; b.arenaMaxX = maxX; b.arenaFloorY = 3.92f; b.activationPlayerX = actX;
            b.exitGate = exitGate;
            return go;
        }

        private static GameObject SpawnClockworkPendulumBoss(Transform parent, string name, Vector3 pos, float minX, float maxX, float actX, ResonanceGate exitGate, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, GetV7Sprite(ctx, "cp_idle_0"), ctx.litMat, 10);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(2.35f, 3.40f); col.offset = new Vector2(0f, 1.70f);
            Light2D lt = AddLight(go.transform, "ClockworkGlow", new Vector3(0f, 2.2f, 0f), new Color(1f, 0.80f, 0.30f), 1.9f, 0.4f, 6.0f);
            ClockworkPendulumBoss b = go.AddComponent<ClockworkPendulumBoss>();
            b.idleFrames = LoadV7PrefixArray(ctx, "cp_idle", 2);
            b.pendulumFrames = LoadV7PrefixArray(ctx, "cp_pendulum", 2);
            b.telFrames = LoadV7PrefixArray(ctx, "cp_tel", 2);
            b.slashFrames = LoadV7PrefixArray(ctx, "cp_slash", 2);
            b.castSprite = GetV7Sprite(ctx, "cp_cast");
            b.staggerSprite = GetV7Sprite(ctx, "cp_stagger");
            b.sawGearSprite = GetV7Sprite(ctx, "v7_saw_gear");
            b.lanternOrbSprite = GetV7Sprite(ctx, "v7_chime_orb");
            b.spriteRenderer = sr; b.bossLight = lt;
            b.arenaMinX = minX; b.arenaMaxX = maxX; b.arenaFloorY = 17.92f; b.ceilingAnchorY = 29.5f; b.activationPlayerX = actX;
            b.exitGate = exitGate;
            return go;
        }

        private static GameObject SpawnMessengerEclipseBoss(Transform parent, string name, Vector3 pos, float minX, float maxX, float actX, EndingCutsceneManager ecm, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = CreateEnemyVisualChild(go.transform, GetV7Sprite(ctx, "eu_idle_0"), ctx.litMat, 11);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(2.45f, 3.55f); col.offset = new Vector2(0f, 1.78f);
            Light2D lt = AddLight(go.transform, "EclipseBossGlow", new Vector3(0f, 2.2f, 0f), new Color(0.78f, 0.36f, 1f), 2.1f, 0.5f, 6.8f);
            MessengerEclipseBoss b = go.AddComponent<MessengerEclipseBoss>();
            b.idleFrames = LoadV7PrefixArray(ctx, "eu_idle", 2);
            b.dashFrames = LoadV7PrefixArray(ctx, "eu_dash", 2);
            b.skyFrames = LoadV7PrefixArray(ctx, "eu_sky", 2);
            b.diveFrames = LoadV7PrefixArray(ctx, "eu_dive", 2);
            b.staggerFrames = LoadV7PrefixArray(ctx, "eu_stagger", 2);
            b.skyAnchorSprite = GetV7Sprite(ctx, "v7_chime_orb");
            b.shockwaveSprite = ctx.phase4Sprites["boss_shockwave"];
            b.orbShadow0 = ctx.phase4Sprites["orb_shadow_0"];
            b.orbShadow1 = ctx.phase4Sprites["orb_shadow_1"];
            b.orbGold0 = ctx.phase4Sprites["orb_gold_0"];
            b.orbGold1 = ctx.phase4Sprites["orb_gold_1"];
            b.deflectSfx = ctx.sfxDeflect;
            b.bossRoarSfx = ctx.sfxBossRoar;
            b.bossDefeatSfx = ctx.sfxBossDefeat;
            b.spriteRenderer = sr; b.bossLight = lt;
            b.arenaMinX = minX; b.arenaMaxX = maxX; b.arenaFloorY = SummitFloorY - 0.08f; b.activationPlayerX = actX;
            b.endingCutscene = ecm;
            return go;
        }

        private static Light2D AddLight(Transform parent, string name, Vector3 localPos, Color col, float intensity, float inner, float outer)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.localPosition = localPos;
            Light2D l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point; l.color = col; l.intensity = intensity;
            l.pointLightInnerRadius = inner; l.pointLightOuterRadius = outer; l.falloffIntensity = 0.62f;
            return l;
        }

        private static Tile LoadTile(string tileName) => AssetDatabase.LoadAssetAtPath<Tile>($"{PixelArtGenerator.ArtTilesRoot}/{tileName}.asset");
    }
}
