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
    /// Phase 6 Soul-Overhaul Master Linear Campaign Builder (29 Hand-Crafted Rooms):
    /// - ZERO blind for-loop floating props: every sconce, window, arch, buttress, censer, and mist band
    ///   is placed purposefully on real stone architecture, cliff edges, or chasm depths!
    /// - Distinct Biome Ambient Lighting per Act via CameraRoomBounds (Mossy Abbey -> Amber Gorge ->
    ///   Indigo Cathedral Tower -> Warm Candle Prep Altar -> Crimson-Violet Eclipse Summit)!
    /// - Richly Animated Bestiary throughout all 3 Acts: AshKnightEnemy (12f), BellWraithEnemy (8f),
    ///   StonePriest (10f), BeetleEnemy (6f), LanternMoth (8f), MossyStoneGuardian Mini-Boss,
    ///   and the completely redesigned 24-Frame Kinetic Final Boss "Başsızların Gölgesi"!
    /// - Verified natural jump & EchoTether (10.4u) spacing + F1–F4 Developer Teleport Hotkeys!
    /// </summary>
    public static class FullCampaignBuilder
    {
        private const int LayerGround = 9;
        private const int LayerResonance = 10;
        private const int LayerEnemy = 11;
        private const int LayerHazard = 12;

        private const float BossFloorY = 112f;

        // Distinct Atmospheric Biome Moods (smoothly interpolated by CameraFollow)
        private static readonly Color Act1LightColor = new Color(0.85f, 0.81f, 0.74f, 1f); // Mossy Twilight Abbey
        private const float Act1LightIntensity = 0.91f;

        private static readonly Color Act2LightColor = new Color(0.89f, 0.74f, 0.68f, 1f); // Amber-Crimson Storm Canyon
        private const float Act2LightIntensity = 0.92f;

        private static readonly Color Act3LightColor = new Color(0.76f, 0.71f, 0.88f, 1f); // Indigo Gothic Cathedral
        private const float Act3LightIntensity = 0.87f;

        private static readonly Color PrepAltarLightColor = new Color(0.96f, 0.84f, 0.68f, 1f); // Warm Candle Sanctuary
        private const float PrepAltarLightIntensity = 0.95f;

        private static readonly Color BossLightColor = new Color(0.83f, 0.67f, 0.84f, 1f); // Crimson-Violet Eclipse Summit
        private const float BossLightIntensity = 0.94f;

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
            public Dictionary<string, Sprite> fxSprites;
            public Dictionary<string, Sprite> bgProps;
            public Dictionary<string, Sprite> fgEnvSprites;
            public Dictionary<string, Sprite> bannerSprites;
            public Dictionary<string, Sprite> phase4Sprites;
            public Dictionary<string, Sprite> phase5Sprites;
            public Dictionary<string, Sprite> enemiesAnimSprites;
            public Dictionary<string, Sprite> bossAnimSprites;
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
            // Ending Cutscene links back to Room 0 Village Plaza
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

        public static void BuildActs1To3AndFinalBoss(CampaignContext ctx)
        {
            GameObject campaignRoot = new GameObject("Phase6_Soulful29RoomCampaign");

            Paint29RoomCampaignTiles(ctx.groundMap, ctx.decorMap, ctx.bgWallMap, ctx);

            BuildAct1_8Rooms_AndMiniBoss(campaignRoot.transform, ctx);
            BuildAct2_9Rooms_AndStormArena(campaignRoot.transform, ctx);
            BuildAct3_7VerticalRooms(campaignRoot.transform, ctx);
            BuildFinalBossAndEnding(campaignRoot.transform, ctx);
            DecorateCuratedGothicArchitecture(ctx);
            AttachDevTeleportHotkeys(campaignRoot.transform, ctx);

            Debug.Log("[FullCampaignBuilder] Built Phase 6 Soulful Campaign (Animated Bestiary, 24-Frame Kinetic Boss, Biome Lighting & Zero-Clutter Curated Architecture)!");
        }

        // =========================================================================
        // TILEMAP GEOMETRY FOR ALL 24 POST-TUTORIAL ROOMS (VERIFIED NATURAL PHYSICS!)
        // =========================================================================
        private static void Paint29RoomCampaignTiles(Tilemap ground, Tilemap decor, Tilemap bgWall, CampaignContext ctx)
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
            Tile bridgeMid = LoadTile("tile_bridge_mid");
            Tile bridgeLeft = LoadTile("tile_bridge_left");
            Tile bridgeRight = LoadTile("tile_bridge_right");
            Tile archTop = LoadTile("tile_arch_top");
            Tile pedestal = LoadTile("tile_pedestal");
            Tile waterTop = LoadTile("tile_water_top");
            Tile waterDeep = LoadTile("tile_water_deep");

            void FillGround(int xMin, int xMax, int yTop, int depth = 11)
            {
                int yBot = yTop - depth;
                for (int x = xMin; x <= xMax; x++)
                {
                    Tile top = (x == xMin) ? grassLeft : (x == xMax ? grassRight : ((Mathf.Abs(x) % 5 == 0) ? grassVar1 : (Mathf.Abs(x) % 7 == 0 ? grassVar2 : grassMid)));
                    ground.SetTile(new Vector3Int(x, yTop, 0), top);
                    for (int y = yTop - 1; y >= yBot; y--)
                        ground.SetTile(new Vector3Int(x, y, 0), ((x + y) % 4 == 0) ? dirtCracked : dirtStone);
                }
            }

            void FillWall(int xMin, int xMax, int yMin, int yMax)
            {
                for (int x = xMin; x <= xMax; x++)
                    for (int y = yMin; y <= yMax; y++)
                        ground.SetTile(new Vector3Int(x, y, 0), ((x + y) % 3 == 0) ? ruinWallMoss : ruinWall);
            }

            void FillBg(int xMin, int xMax, int yMin, int yMax)
            {
                for (int x = xMin; x <= xMax; x++)
                    for (int y = yMin; y <= yMax; y++)
                        bgWall.SetTile(new Vector3Int(x, y, 0), ((x + y) % 5 == 0) ? bgBrickMoss : bgBrick);
            }

            void Bridge(int xMin, int xMax, int y, bool addVault = true)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    Tile t = (x == xMin) ? bridgeLeft : (x == xMax ? bridgeRight : bridgeMid);
                    ground.SetTile(new Vector3Int(x, y, 0), t);
                }
                if (addVault && ctx.fgEnvSprites != null && ctx.fgEnvSprites.TryGetValue("env_underbridge_vault", out Sprite vaultSpr))
                {
                    float cx = (xMin + xMax + 1) * 0.5f;
                    float span = (xMax - xMin + 1);
                    GameObject vObj = new GameObject($"BridgeVault_{xMin}_{y}");
                    vObj.transform.SetParent(ctx.atmoRoot);
                    vObj.transform.position = new Vector3(cx, y + 0.08f, 0f);
                    vObj.transform.localScale = new Vector3(Mathf.Clamp(span / 3.0f, 0.85f, 2.5f), 0.92f, 1f);
                    SpriteRenderer sr = vObj.AddComponent<SpriteRenderer>();
                    sr.sprite = vaultSpr; sr.material = ctx.litMat; sr.sortingOrder = -2;
                }
            }

            // =================================================================
            // ACT 1: SÖNEN KÖKLER VE YIKIK MANASTIR (8 ICONIC CHAMBERS, X = 135..390)
            // =================================================================
            // 1.1 Crumbling Abbey Bridge & First Ash Knight Duel (X=135..166, Y=10)
            FillGround(135, 141, 9);
            for (int x = 142; x <= 159; x++) { decor.SetTile(new Vector3Int(x, 6, 0), waterTop); for (int y = 3; y <= 5; y++) decor.SetTile(new Vector3Int(x, y, 0), waterDeep); }
            Bridge(148, 154, 13); // High gothic arch path
            FillGround(159, 166, 9); // Wide bridgehead for Ash Knight duel!

            // 1.2 Sunken Cloister & Secret Echo Shrine #1 (X=167..198, Y=10)
            FillGround(167, 172, 9);
            Bridge(176, 184, 14); // High Secret Shrine #1 Balcony (+1 Max Heart! Guarded by Bell Wraith!)
            FillGround(191, 198, 9);

            // 1.3 Multi-Tiered Monastery Courtyard (X=199..230, Y=10 -> 12)
            FillGround(199, 214, 9);
            FillGround(215, 222, 10);
            FillGround(223, 230, 11);
            Bridge(203, 209, 13); // Upper Gallery 1
            Bridge(216, 222, 14); // Upper Gallery 2 (Stone Priest!)
            FillBg(201, 211, 10, 14);

            // 1.4 The Sealed Reliquary (X=231..262, Y=12)
            FillGround(231, 262, 11);
            FillWall(245, 248, 16, 21);
            FillBg(234, 260, 12, 16);
            for (int x = 234; x <= 260; x += 6) { for (int y = 12; y <= 15; y++) decor.SetTile(new Vector3Int(x, y, 0), pillar); decor.SetTile(new Vector3Int(x, 16, 0), capital); }

            // 1.5 Root Cavern & Vigilant Vault (X=263..294, Y=12)
            FillGround(263, 270, 11);
            FillGround(271, 286, 10); // Sunken thorn pit
            FillGround(287, 294, 11);
            Bridge(277, 281, 14);

            // 1.6 Belfry Chain Chasm (X=295..326, Y=12)
            FillGround(295, 299, 11);
            FillGround(321, 326, 11);
            for (int x = 299; x <= 321; x++) decor.SetTile(new Vector3Int(x, 19, 0), archTop);
            decor.SetTile(new Vector3Int(303, 18, 0), hangingVines);
            decor.SetTile(new Vector3Int(311, 18, 0), hangingVines);
            decor.SetTile(new Vector3Int(319, 18, 0), hangingVines);

            // 1.7 Monastery Overlook + Secret Shrine #2 (X=327..358, Y=12 -> 14)
            FillGround(327, 336, 11);
            Bridge(338, 345, 16); // Secret Shrine #2 (+20% Tether Range!)
            FillGround(343, 358, 13);

            // 1.8 ACT 1 MINI-BOSS ARENA: "YOSUNLU TAŞ MUHAFIZ" (X=359..390, Y=14)
            FillGround(359, 390, 13);
            for (int x = 365; x <= 383; x++) ground.SetTile(new Vector3Int(x, 13, 0), pedestal);
            FillBg(364, 384, 14, 18);
            FillWall(386, 389, 18, 23); // Header above Canyon ResonanceGate at X=387.5
            FillBg(386, 389, 14, 17);

            // =================================================================
            // ACT 2: FIRTINALI KANYON VE ASILI ÇAN KULELERİ (9 CHAMBERS, X = 391..684)
            // =================================================================
            // 2.1 Fragile Bell Terrace (X=391..422, Y=14)
            FillGround(391, 422, 13);
            Bridge(401, 407, 16);
            Bridge(411, 416, 16);

            // 2.2 Echo Phantom Viaduct (X=423..455, Y=14)
            FillGround(423, 430, 13);
            FillGround(449, 455, 13);

            // 2.3 Fragile Chime Sprint (X=456..488, Y=14)
            FillGround(456, 461, 13);
            FillGround(482, 488, 13);

            // 2.4 Swinging Pendulum Gorge (Verified natural 10.4u tether distance!)
            FillGround(489, 496, 13);
            FillGround(514, 522, 13);

            // 2.5 Gale & Twin Pendulum Canyon + Secret Shrine #3 (X=523..556, Y=14)
            FillGround(523, 529, 13);
            Bridge(537, 543, 20); // Secret Shrine #3 (+1 Max Heart!)
            FillGround(550, 556, 13);

            // 2.6 Storm Spire Crossing (X=557..588, Y=14)
            FillGround(557, 562, 13);
            FillGround(582, 588, 13);

            // 2.7 Storm Temple Gatehouse (X=589..620, Y=14)
            FillGround(589, 597, 13);
            FillGround(610, 620, 13);
            FillWall(614, 617, 18, 22);
            FillBg(614, 617, 14, 17);

            // 2.8 STORM SANCTUM 3-WAVE COLOSSEUM ARENA (X=621..654, Y=14)
            FillGround(621, 654, 13);
            for (int x = 626; x <= 648; x++) ground.SetTile(new Vector3Int(x, 13, 0), pedestal);
            FillBg(626, 648, 14, 18);
            Bridge(626, 631, 17);
            Bridge(643, 648, 17);
            FillWall(650, 653, 18, 23); // Header above Arena Exit Gate
            FillBg(650, 653, 14, 17);

            // 2.9 Cathedral Tower Approach (X=655..684, Y=14 -> 12)
            FillGround(655, 662, 13);
            Bridge(666, 672, 14);
            FillGround(678, 684, 11);

            // =================================================================
            // ACT 3: KADİM KULE VE TUTULMA ZİRVESİ (7 VERTICAL CHAMBERS, X=685..736, Y=12..112)
            // =================================================================
            FillGround(685, 723, 11);
            FillBg(688, 720, 12, 114);

            // Outer Cathedral Tower Walls
            FillWall(685, 687, 17, 124);
            FillWall(721, 723, 12, 111);
            FillWall(721, 723, 119, 124);

            // 3.1 Bell Chimney Base (Y=12 -> 26)
            Bridge(688, 695, 13);
            Bridge(699, 706, 16);
            Bridge(712, 720, 18);
            Bridge(700, 707, 21);
            Bridge(710, 717, 23);
            Bridge(688, 698, 25); // Room 3.2 Checkpoint Landing -> Y=26

            // 3.2 Priest & Wraith Cloister (Y=26 -> 40)
            Bridge(701, 707, 27);
            Bridge(711, 720, 30);
            Bridge(699, 706, 32);
            Bridge(688, 696, 35);
            Bridge(700, 707, 37);
            Bridge(711, 720, 39); // Room 3.3 Checkpoint Landing -> Y=40

            // 3.3 Pendulum Belfry + Secret Shrine #4 (Y=40 -> 54)
            Bridge(688, 695, 46);
            Bridge(688, 694, 49); // Secret Shrine #4 Alcove
            Bridge(711, 720, 49);
            Bridge(688, 698, 53); // Room 3.4 Checkpoint Landing -> Y=54

            // 3.4 Wind Spire (Y=54 -> 68)
            Bridge(711, 720, 58);
            Bridge(688, 695, 62);
            Bridge(711, 720, 65);
            Bridge(688, 698, 67); // Room 3.5 Rising Shadow Start Altar -> Y=68

            // 3.5 Rising Shadow Escape Part I (Y=68 -> 90)
            Bridge(702, 709, 69);
            Bridge(712, 720, 72);
            Bridge(690, 698, 76);
            Bridge(706, 714, 79);
            Bridge(692, 700, 83);
            Bridge(709, 717, 86);
            Bridge(688, 699, 89); // Room 3.6 Mid-Climb Checkpoint -> Y=90

            // 3.6 Rising Shadow Escape Part II (Y=90 -> 112)
            Bridge(703, 711, 92);
            Bridge(712, 720, 95);
            Bridge(690, 698, 99);
            Bridge(706, 714, 102);
            Bridge(691, 699, 106);
            Bridge(708, 716, 109);
            for (int x = 717; x <= 723; x++) ground.SetTile(new Vector3Int(x, 111, 0), pedestal);

            // 3.7 CANDLE-LIT SUMMIT PREP ALTAR (X=724..736, Y=112)
            FillGround(724, 736, 111, 14);
            for (int x = 726; x <= 734; x++) ground.SetTile(new Vector3Int(x, 111, 0), pedestal);

            // =================================================================
            // FINAL BOSS ARENA: OPEN-AIR TWILIGHT SUMMIT (X = 737..776, Y = 112)
            // =================================================================
            FillGround(737, 776, 111, 14);
            for (int x = 744; x <= 769; x++) ground.SetTile(new Vector3Int(x, 111, 0), pedestal);
            for (int x = 739; x <= 774; x++)
            {
                decor.SetTile(new Vector3Int(x, 122, 0), archTop);
                if (x == 743 || x == 756 || x == 771) decor.SetTile(new Vector3Int(x, 121, 0), hangingVines);
            }
            for (int y = 112; y <= 121; y++)
            {
                decor.SetTile(new Vector3Int(738, y, 0), pillar);
                decor.SetTile(new Vector3Int(775, y, 0), pillar);
            }
            FillWall(777, 780, 96, 130);
            ground.SetTile(new Vector3Int(722, 119, 0), runeWall);
        }

        // =========================================================================
        // ACT 1: 8 ICONIC CHAMBERS + ASH KNIGHTS + BELL WRAITHS + MOSSY GUARDIAN
        // =========================================================================
        private static void BuildAct1_8Rooms_AndMiniBoss(Transform parent, CampaignContext ctx)
        {
            GameObject act1 = new GameObject("Act1_WhisperingRoots_8Rooms");
            act1.transform.SetParent(parent);

            Sprite[] bWalk = { ctx.beetleSprites["beetle_walk_0"], ctx.beetleSprites["beetle_walk_1"], ctx.beetleSprites["beetle_walk_2"], ctx.beetleSprites["beetle_walk_3"] };
            Sprite[] bReact = { ctx.beetleSprites["beetle_react_0"], ctx.beetleSprites["beetle_react_1"] };
            Sprite[] moths = GetMothFrames(ctx);

            // 1.1 Crumbling Abbey Bridge + First Ash Knight Duel!
            SpawnRoomWithLantern(ctx, "Act1_1_1_CrumblingValley", new Vector3(150.5f, 13f, 0f), new Vector2(32f, 16f),
                new Vector2(143f, 12.2f), new Vector2(159f, 14.5f), new Vector3(137f, 10.0f, 0f), Act1LightColor, Act1LightIntensity);
            SpawnCrumblingBridge(act1.transform, "A1_1_CB1", new Vector3(144.5f, 9.75f, 0f), ctx);
            SpawnCrumblingBridge(act1.transform, "A1_1_CB2", new Vector3(150.5f, 9.75f, 0f), ctx);
            SpawnCrumblingBridge(act1.transform, "A1_1_CB3", new Vector3(156.2f, 9.75f, 0f), ctx);
            SpawnMoth(act1.transform, "A1_1_Moth1", new Vector3(147.8f, 12.6f, 0f), moths, ctx.litMat);
            SpawnMoth(act1.transform, "A1_1_Moth2", new Vector3(154.5f, 13.0f, 0f), moths, ctx.litMat);
            SpawnAshKnight(act1.transform, "A1_1_AshKnightBridgehead", new Vector3(163.0f, 9.88f, 0f), 160.2f, 165.5f, ctx);
            SpawnHazard(act1.transform, "A1_1_Moat", new Vector3(150.5f, 5.2f, 0f), new Vector2(20f, 1.8f));

            // 1.2 Sunken Cloister + Bell Wraith + Secret Echo Shrine #1 (+1 Max Heart!)
            SpawnRoomWithLantern(ctx, "Act1_1_2_SecretShrineValley", new Vector3(182.5f, 13.5f, 0f), new Vector2(32f, 18f),
                new Vector2(175f, 12.2f), new Vector2(190f, 16.5f), new Vector3(169f, 10.0f, 0f), Act1LightColor, Act1LightIntensity);
            SpawnCrumblingBridge(act1.transform, "A1_2_CB1", new Vector3(175.5f, 9.75f, 0f), ctx);
            SpawnCrumblingBridge(act1.transform, "A1_2_CB2", new Vector3(181.8f, 9.75f, 0f), ctx);
            SpawnCrumblingBridge(act1.transform, "A1_2_CB3", new Vector3(188.0f, 9.75f, 0f), ctx);
            SpawnMoth(act1.transform, "A1_2_MothLow", new Vector3(173.8f, 12.4f, 0f), moths, ctx.litMat);
            SpawnBellWraith(act1.transform, "A1_2_ShrineWraith", new Vector3(185.5f, 15.8f, 0f), ctx);
            SpawnEchoShrine(act1.transform, "SecretShrine_1_Heart", new Vector3(180.5f, 14.9f, 0f), EchoShrineUpgrade.UpgradeKind.MaxHealthHeart, ctx);
            SpawnHazard(act1.transform, "A1_2_Pit", new Vector3(181.5f, 4.5f, 0f), new Vector2(20f, 2f));

            // 1.3 Multi-Tiered Monastery Courtyard (Ash Knight Duelist + Animated Stone Priest!)
            SpawnRoomWithLantern(ctx, "Act1_1_3_MonasteryCourtyard", new Vector3(214.5f, 14f, 0f), new Vector2(32f, 18f),
                new Vector2(207f, 12.4f), new Vector2(222f, 15.8f), new Vector3(201f, 10.0f, 0f), Act1LightColor, Act1LightIntensity);
            SpawnAshKnight(act1.transform, "A1_3_AshKnightCourtyard", new Vector3(209.0f, 9.88f, 0f), 203.0f, 213.5f, ctx);
            SpawnBeetle(act1.transform, "A1_3_Beetle", new Vector3(218f, 10.86f, 0f), 215.5f, 221.5f, bWalk, bReact, ctx.litMat);
            SpawnStonePriest(act1.transform, "A1_3_PriestGallery", new Vector3(219.5f, 14.86f, 0f), ctx);
            SpawnBell(act1.transform, "A1_3_Bell", new Vector3(213.0f, 17.5f, 0f), ctx, 14f);

            // 1.4 The Sealed Reliquary (Wordless Deflect OR Charged Wave -> Shatter Obsidian Seal!)
            SpawnRoomWithLantern(ctx, "Act1_1_4_SealedReliquary", new Vector3(246.5f, 14.5f, 0f), new Vector2(32f, 16f),
                new Vector2(239f, 13.8f), new Vector2(254f, 15.4f), new Vector3(233f, 12.0f, 0f), Act1LightColor, Act1LightIntensity);
            CrystalBarrier cb14 = SpawnCrystalBarrier(act1.transform, "A1_4_RelicBarrier", new Vector3(246.5f, 12.0f, 0f), ctx);
            StonePriest sp14 = SpawnStonePriest(act1.transform, "A1_4_StonePriest", new Vector3(254.0f, 11.86f, 0f), ctx);
            sp14.shatterBarrierOnDefeat = cb14;

            // 1.5 Root Cavern & Vigilant Vault
            SpawnRoomWithLantern(ctx, "Act1_1_5_RootCavern", new Vector3(278.5f, 14.5f, 0f), new Vector2(32f, 16f),
                new Vector2(271f, 13.8f), new Vector2(286f, 15.6f), new Vector3(265f, 12.0f, 0f), Act1LightColor, Act1LightIntensity);
            SpawnSpikes(act1.transform, "A1_5_Spikes", new Vector3(278.5f, 11.0f, 0f), 15, ctx.litMat);
            SpawnCrumblingBridge(act1.transform, "A1_5_CB1", new Vector3(273.5f, 12.2f, 0f), ctx);
            SpawnCrumblingBridge(act1.transform, "A1_5_CB2", new Vector3(283.5f, 12.2f, 0f), ctx);
            SpawnBellWraith(act1.transform, "A1_5_VaultWraith", new Vector3(279.0f, 16.0f, 0f), ctx);
            SpawnTrapTotem(act1.transform, "A1_5_Totem", new Vector3(289.5f, 11.88f, 0f), Vector2.left, ctx);
            SpawnBell(act1.transform, "A1_5_Bell", new Vector3(278.5f, 17.6f, 0f), ctx, 14f);

            // 1.6 Belfry Chain Chasm (Silky 3-Bell + 2-Moth Natural Aerial Rhythm!)
            SpawnRoomWithLantern(ctx, "Act1_1_6_BellMothChain", new Vector3(310.5f, 15f, 0f), new Vector2(32f, 18f),
                new Vector2(303f, 14.0f), new Vector2(318f, 16.5f), new Vector3(297f, 12.0f, 0f), Act1LightColor, Act1LightIntensity);
            SpawnBell(act1.transform, "A1_6_Bell1", new Vector3(303.5f, 16.2f, 0f), ctx, 12f);
            SpawnMoth(act1.transform, "A1_6_Moth1", new Vector3(307.5f, 14.2f, 0f), moths, ctx.litMat);
            SpawnBell(act1.transform, "A1_6_Bell2", new Vector3(311.5f, 16.6f, 0f), ctx, 12f);
            SpawnMoth(act1.transform, "A1_6_Moth2", new Vector3(315.5f, 14.4f, 0f), moths, ctx.litMat);
            SpawnBell(act1.transform, "A1_6_Bell3", new Vector3(319.0f, 16.2f, 0f), ctx, 12f);
            SpawnHazard(act1.transform, "A1_6_Abyss", new Vector3(310.5f, 4.5f, 0f), new Vector2(24f, 2f));

            // 1.7 Monastery Overlook + Secret Shrine #2 (+20% Tether Range!)
            SpawnRoomWithLantern(ctx, "Act1_1_7_MonasteryOverlook", new Vector3(342.5f, 15.5f, 0f), new Vector2(32f, 18f),
                new Vector2(335f, 14.2f), new Vector2(350f, 17.5f), new Vector3(329f, 12.0f, 0f), Act1LightColor, Act1LightIntensity);
            SpawnMoth(act1.transform, "A1_7_Moth", new Vector3(336.5f, 14.5f, 0f), moths, ctx.litMat);
            SpawnBell(act1.transform, "A1_7_Bell", new Vector3(341.5f, 19.6f, 0f), ctx, 14f);
            SpawnEchoShrine(act1.transform, "SecretShrine_2_Range", new Vector3(341.8f, 16.9f, 0f), EchoShrineUpgrade.UpgradeKind.TetherRangeBoost, ctx);
            SpawnAshKnight(act1.transform, "A1_7_OverlookKnight", new Vector3(351.0f, 13.88f, 0f), 346.0f, 356.5f, ctx);
            SpawnHazard(act1.transform, "A1_7_Gap", new Vector3(339.5f, 5.5f, 0f), new Vector2(9f, 2f));

            // 1.8 ACT 1 MINI-BOSS: "YOSUNLU TAŞ MUHAFIZ"
            SpawnRoomWithLantern(ctx, "Act1_1_8_MiniBossGuardian", new Vector3(374.5f, 16.5f, 0f), new Vector2(32f, 18f),
                new Vector2(368f, 15.8f), new Vector2(381f, 17.4f), new Vector3(361.5f, 14.0f, 0f), Act1LightColor, Act1LightIntensity);
            ResonanceGate canyonGate = SpawnGate(act1.transform, "A1_8_CanyonGate", new Vector3(387.5f, 14.0f, 0f), ctx);
            SpawnBell(act1.transform, "A1_8_ArenaBellL", new Vector3(369.5f, 19.6f, 0f), ctx, 20f);
            SpawnBell(act1.transform, "A1_8_ArenaBellR", new Vector3(381.0f, 19.6f, 0f), ctx, 20f);
            SpawnMossyGuardian(act1.transform, "Act1_MiniBoss_MossyStoneGuardian", new Vector3(378.5f, 13.88f, 0f), canyonGate, ctx);
        }

        // =========================================================================
        // ACT 2: 9 ICONIC CHAMBERS + SWINGING BELLS + 3-WAVE COLOSSEUM ARENA
        // =========================================================================
        private static void BuildAct2_9Rooms_AndStormArena(Transform parent, CampaignContext ctx)
        {
            GameObject act2 = new GameObject("Act2_StormyCanyon_9Rooms");
            act2.transform.SetParent(parent);

            Sprite[] moths = GetMothFrames(ctx);

            // 2.1 Fragile Bell Terrace + Ash Knight Sentinel
            SpawnRoomWithLantern(ctx, "Act2_2_1_FragileTerrace", new Vector3(406.5f, 16.5f, 0f), new Vector2(32f, 18f),
                new Vector2(400f, 15.8f), new Vector2(414f, 17.6f), new Vector3(394f, 14.0f, 0f), Act2LightColor, Act2LightIntensity);
            SpawnFragileBell(act2.transform, "A2_1_FB1", new Vector3(399.0f, 18.2f, 0f), ctx, 14f);
            SpawnFragileBell(act2.transform, "A2_1_FB2", new Vector3(409.5f, 18.8f, 0f), ctx, 14f);
            SpawnAshKnight(act2.transform, "A2_1_TerraceKnight", new Vector3(416.5f, 13.88f, 0f), 410.0f, 420.5f, ctx);

            // 2.2 Echo Phantom Viaduct
            SpawnRoomWithLantern(ctx, "Act2_2_2_PhantomBridge", new Vector3(439f, 16.5f, 0f), new Vector2(33f, 18f),
                new Vector2(432f, 15.6f), new Vector2(446f, 17.2f), new Vector3(425.5f, 14.0f, 0f), Act2LightColor, Act2LightIntensity);
            SpawnBell(act2.transform, "A2_2_Bell", new Vector3(428.8f, 18.0f, 0f), ctx, 26f);
            SpawnPhantomPlatform(act2.transform, "A2_2_P1", new Vector3(434.2f, 13.9f, 0f), ctx);
            SpawnPhantomPlatform(act2.transform, "A2_2_P2", new Vector3(439.8f, 14.4f, 0f), ctx);
            SpawnPhantomPlatform(act2.transform, "A2_2_P3", new Vector3(445.4f, 13.9f, 0f), ctx);
            SpawnHazard(act2.transform, "A2_2_Abyss", new Vector3(439.5f, 6.5f, 0f), new Vector2(24f, 2f));

            // 2.3 Fragile Chime Sprint + Patrolling Bell Wraith
            SpawnRoomWithLantern(ctx, "Act2_2_3_FragileSprint", new Vector3(472f, 16.5f, 0f), new Vector2(33f, 18f),
                new Vector2(465f, 15.6f), new Vector2(479f, 17.2f), new Vector3(458f, 14.0f, 0f), Act2LightColor, Act2LightIntensity);
            SpawnFragileBell(act2.transform, "A2_3_FB1", new Vector3(464.5f, 18.0f, 0f), ctx, 18f);
            SpawnPhantomPlatform(act2.transform, "A2_3_P1", new Vector3(469.8f, 14.1f, 0f), ctx);
            SpawnFragileBell(act2.transform, "A2_3_FB2", new Vector3(475.5f, 18.4f, 0f), ctx, 18f);
            SpawnPhantomPlatform(act2.transform, "A2_3_P2", new Vector3(479.8f, 14.1f, 0f), ctx);
            SpawnBellWraith(act2.transform, "A2_3_SprintWraith", new Vector3(472.5f, 17.2f, 0f), ctx);
            SpawnHazard(act2.transform, "A2_3_Abyss", new Vector3(472f, 6.5f, 0f), new Vector2(26f, 2f));

            // 2.4 Swinging Pendulum Gorge (Natural Tether Reach!)
            SpawnRoomWithLantern(ctx, "Act2_2_4_PendulumGorge", new Vector3(505.5f, 17.5f, 0f), new Vector2(34f, 18f),
                new Vector2(498f, 16.2f), new Vector2(513f, 18.8f), new Vector3(491.5f, 14.0f, 0f), Act2LightColor, Act2LightIntensity);
            SpawnSwingingBell(act2.transform, "A2_4_SwingingBell", new Vector3(505.0f, 17.8f, 0f), ctx, 16f);
            SpawnHazard(act2.transform, "A2_4_Abyss", new Vector3(505.0f, 6.5f, 0f), new Vector2(24f, 2f));

            // 2.5 Gale & Twin Pendulum Canyon + Secret Shrine #3 (+1 Max Heart!)
            SpawnRoomWithLantern(ctx, "Act2_2_5_GalePendulum", new Vector3(539.5f, 18f, 0f), new Vector2(34f, 20f),
                new Vector2(532f, 16.0f), new Vector2(547f, 21.0f), new Vector3(525f, 14.0f, 0f), Act2LightColor, Act2LightIntensity);
            SpawnWindZone(act2.transform, "A2_5_Wind", new Vector3(539.5f, 17.5f, 0f), new Vector2(21f, 10f), new Vector2(-4.4f, 0f));
            SpawnSwingingBell(act2.transform, "A2_5_Swing1", new Vector3(535.2f, 18.0f, 0f), ctx, 14f);
            SpawnSwingingBell(act2.transform, "A2_5_Swing2", new Vector3(544.4f, 18.4f, 0f), ctx, 14f);
            SpawnEchoShrine(act2.transform, "SecretShrine_3_Heart", new Vector3(540.0f, 20.9f, 0f), EchoShrineUpgrade.UpgradeKind.MaxHealthHeart, ctx);
            SpawnHazard(act2.transform, "A2_5_Abyss", new Vector3(539.5f, 6.5f, 0f), new Vector2(26f, 2f));

            // 2.6 Storm Spire Crossing (Fragile Bells + Aerial Wraith Pogo!)
            SpawnRoomWithLantern(ctx, "Act2_2_6_TripleStormChain", new Vector3(572.5f, 16.8f, 0f), new Vector2(32f, 18f),
                new Vector2(565f, 15.8f), new Vector2(580f, 17.8f), new Vector3(559f, 14.0f, 0f), Act2LightColor, Act2LightIntensity);
            SpawnWindZone(act2.transform, "A2_6_Wind", new Vector3(572.5f, 17.5f, 0f), new Vector2(19f, 9f), new Vector2(-3.4f, 0f));
            SpawnFragileBell(act2.transform, "A2_6_FB1", new Vector3(566.5f, 17.8f, 0f), ctx, 12f);
            SpawnMoth(act2.transform, "A2_6_Moth", new Vector3(572.2f, 15.8f, 0f), moths, ctx.litMat);
            SpawnBellWraith(act2.transform, "A2_6_StormWraith", new Vector3(574.5f, 18.6f, 0f), ctx);
            SpawnFragileBell(act2.transform, "A2_6_FB2", new Vector3(577.8f, 18.0f, 0f), ctx, 12f);
            SpawnHazard(act2.transform, "A2_6_Abyss", new Vector3(572.5f, 6.5f, 0f), new Vector2(24f, 2f));

            // 2.7 Storm Temple Gatehouse (Crumbling Bridge + Seal + Totem + Ash Knight!)
            SpawnRoomWithLantern(ctx, "Act2_2_7_StormApproach", new Vector3(604.5f, 16.5f, 0f), new Vector2(32f, 18f),
                new Vector2(597f, 15.6f), new Vector2(612f, 17.4f), new Vector3(591.5f, 14.0f, 0f), Act2LightColor, Act2LightIntensity);
            SpawnCrumblingBridge(act2.transform, "A2_7_CB1", new Vector3(600.5f, 13.75f, 0f), ctx);
            SpawnCrumblingBridge(act2.transform, "A2_7_CB2", new Vector3(606.5f, 13.75f, 0f), ctx);
            SpawnCrystalBarrier(act2.transform, "A2_7_RelicBarrier", new Vector3(615.5f, 14.0f, 0f), ctx);
            SpawnTrapTotem(act2.transform, "A2_7_Totem", new Vector3(618.5f, 13.88f, 0f), Vector2.left, ctx);
            SpawnAshKnight(act2.transform, "A2_7_GateKnight", new Vector3(612.2f, 13.88f, 0f), 610.5f, 614.2f, ctx);
            SpawnHazard(act2.transform, "A2_7_Abyss", new Vector3(603.5f, 6.5f, 0f), new Vector2(14f, 2f));

            // 2.8 STORM SANCTUM 3-WAVE COLOSSEUM ARENA (Mixed Animated Bestiary!)
            SpawnRoomWithLantern(ctx, "Act2_2_8_StormArena", new Vector3(637.5f, 17f, 0f), new Vector2(34f, 18f),
                new Vector2(630f, 16.0f), new Vector2(645f, 18.5f), new Vector3(623.5f, 14.0f, 0f), Act2LightColor, Act2LightIntensity);
            ResonanceGate arenaGate = SpawnGate(act2.transform, "A2_8_ArenaExitGate", new Vector3(651.5f, 14.0f, 0f), ctx);
            SpawnBell(act2.transform, "A2_8_ArenaBellL", new Vector3(632.0f, 19.6f, 0f), ctx, 18f);
            SpawnBell(act2.transform, "A2_8_ArenaBellR", new Vector3(643.0f, 19.6f, 0f), ctx, 18f);
            SpawnMoth(act2.transform, "A2_8_ArenaMoth", new Vector3(637.5f, 17.5f, 0f), moths, ctx.litMat);

            // Wave 1: Ash Knight + Bell Wraith
            GameObject w1a = SpawnAshKnight(act2.transform, "Arena_W1_Knight", new Vector3(642.0f, 13.88f, 0f), 627.5f, 647.5f, ctx).gameObject;
            GameObject w1b = SpawnBellWraith(act2.transform, "Arena_W1_Wraith", new Vector3(634.0f, 18.4f, 0f), ctx).gameObject;
            // Wave 2: 2 Animated Stone Priests on balconies + Ash Knight below
            GameObject w2a = SpawnStonePriest(act2.transform, "Arena_W2_PriestL", new Vector3(628.5f, 17.86f, 0f), ctx).gameObject;
            GameObject w2b = SpawnStonePriest(act2.transform, "Arena_W2_PriestR", new Vector3(645.5f, 17.86f, 0f), ctx).gameObject;
            GameObject w2c = SpawnAshKnight(act2.transform, "Arena_W2_Knight", new Vector3(637.5f, 13.88f, 0f), 627.5f, 647.5f, ctx).gameObject;
            // Wave 3: Full Trial — Ash Knight + 2 Bell Wraiths + Stone Priest!
            GameObject w3a = SpawnAshKnight(act2.transform, "Arena_W3_Knight", new Vector3(643.0f, 13.88f, 0f), 627.5f, 647.5f, ctx).gameObject;
            GameObject w3b = SpawnBellWraith(act2.transform, "Arena_W3_WraithL", new Vector3(631.0f, 18.6f, 0f), ctx).gameObject;
            GameObject w3c = SpawnBellWraith(act2.transform, "Arena_W3_WraithR", new Vector3(644.0f, 18.6f, 0f), ctx).gameObject;
            GameObject w3d = SpawnStonePriest(act2.transform, "Arena_W3_Priest", new Vector3(628.5f, 17.86f, 0f), ctx).gameObject;

            GameObject encObj = new GameObject("StormTemple_3WaveEncounter");
            encObj.transform.SetParent(act2.transform);
            encObj.transform.position = new Vector3(637.5f, 16.5f, 0f);
            encObj.AddComponent<BoxCollider2D>().size = new Vector2(18f, 10f);
            ArenaWaveEncounter enc = encObj.AddComponent<ArenaWaveEncounter>();
            enc.wave1Enemies = new[] { w1a, w1b };
            enc.wave2Enemies = new[] { w2a, w2b, w2c };
            enc.wave3Enemies = new[] { w3a, w3b, w3c, w3d };
            enc.exitGate = arenaGate;

            // 2.9 Cathedral Tower Approach
            SpawnRoomWithLantern(ctx, "Act2_2_9_TowerGate", new Vector3(669.5f, 16f, 0f), new Vector2(30f, 18f),
                new Vector2(663f, 14.8f), new Vector2(676f, 17.0f), new Vector3(657.5f, 14.0f, 0f), Act2LightColor, Act2LightIntensity);
            SpawnWindZone(act2.transform, "A2_9_Updraft", new Vector3(669.5f, 16f, 0f), new Vector2(14f, 10f), new Vector2(0f, 3.8f));
            SpawnFragileBell(act2.transform, "A2_9_Bell1", new Vector3(664.0f, 18.0f, 0f), ctx, 12f);
            SpawnFragileBell(act2.transform, "A2_9_Bell2", new Vector3(674.5f, 17.6f, 0f), ctx, 12f);
            SpawnHazard(act2.transform, "A2_9_Abyss", new Vector3(669.5f, 5.5f, 0f), new Vector2(20f, 2f));
        }

        // =========================================================================
        // ACT 3: 7 VERTICAL CATHEDRAL CHAMBERS (Y = 12 -> 112) + PREP ALTAR
        // =========================================================================
        private static void BuildAct3_7VerticalRooms(Transform parent, CampaignContext ctx)
        {
            GameObject act3 = new GameObject("Act3_AncientTower_7Rooms");
            act3.transform.SetParent(parent);

            Sprite[] moths = GetMothFrames(ctx);
            Vector2 tCamMin = new Vector2(697f, 16.0f);
            Vector2 tCamMax = new Vector2(711f, 117.5f);

            // 3.1 Bell Chimney Base (Y=12 -> 26)
            SpawnRoomWithLantern(ctx, "Act3_3_1_BellChimneyBase", new Vector3(704f, 19f, 0f), new Vector2(34f, 13f),
                tCamMin, tCamMax, new Vector3(690f, 12.0f, 0f), Act3LightColor, Act3LightIntensity);
            SpawnSpikes(act3.transform, "A3_1_Spikes", new Vector3(705f, 12.0f, 0f), 6, ctx.litMat);
            SpawnAshKnight(act3.transform, "A3_1_TowerKnight", new Vector3(715.5f, 18.88f, 0f), 712.5f, 719.2f, ctx);
            SpawnBell(act3.transform, "A3_1_Bell", new Vector3(704.0f, 25.0f, 0f), ctx, 14f);

            // 3.2 Priest & Wraith Cloister (Y=26 -> 40)
            SpawnRoomWithLantern(ctx, "Act3_3_2_TotemCloister", new Vector3(704f, 33f, 0f), new Vector2(34f, 13f),
                tCamMin, tCamMax, new Vector3(691f, 26.0f, 0f), Act3LightColor, Act3LightIntensity);
            SpawnStonePriest(act3.transform, "A3_2_Priest1", new Vector3(716.0f, 30.86f, 0f), ctx);
            SpawnBellWraith(act3.transform, "A3_2_CloisterWraith", new Vector3(703.5f, 35.5f, 0f), ctx);
            SpawnStonePriest(act3.transform, "A3_2_Priest2", new Vector3(691.5f, 35.86f, 0f), ctx);
            SpawnTrapTotem(act3.transform, "A3_2_Totem", new Vector3(718.5f, 39.88f, 0f), Vector2.left, ctx);
            SpawnBell(act3.transform, "A3_2_Bell1", new Vector3(704.0f, 32.0f, 0f), ctx, 14f);
            SpawnBell(act3.transform, "A3_2_Bell2", new Vector3(704.0f, 38.2f, 0f), ctx, 14f);

            // 3.3 Pendulum Belfry + Secret Shrine #4 (Y=40 -> 54)
            SpawnRoomWithLantern(ctx, "Act3_3_3_PendulumBelfry", new Vector3(704f, 47f, 0f), new Vector2(34f, 13f),
                tCamMin, tCamMax, new Vector3(715f, 40.0f, 0f), Act3LightColor, Act3LightIntensity);
            SpawnSwingingBell(act3.transform, "A3_3_SwingBell", new Vector3(704.0f, 45.5f, 0f), ctx, 20f);
            SpawnPhantomPlatform(act3.transform, "A3_3_P1", new Vector3(698.0f, 43.2f, 0f), ctx);
            SpawnPhantomPlatform(act3.transform, "A3_3_P2", new Vector3(707.0f, 46.2f, 0f), ctx);
            SpawnFragileBell(act3.transform, "A3_3_FB", new Vector3(704.0f, 52.2f, 0f), ctx, 16f);
            SpawnEchoShrine(act3.transform, "SecretShrine_4_Range", new Vector3(690.5f, 49.9f, 0f), EchoShrineUpgrade.UpgradeKind.TetherRangeBoost, ctx);

            // 3.4 Wind Spire (Y=54 -> 68)
            SpawnRoomWithLantern(ctx, "Act3_3_4_WindSpire", new Vector3(704f, 61f, 0f), new Vector2(34f, 13f),
                tCamMin, tCamMax, new Vector3(691f, 54.0f, 0f), Act3LightColor, Act3LightIntensity);
            SpawnWindZone(act3.transform, "A3_4_Updraft", new Vector3(704f, 61f, 0f), new Vector2(15f, 14f), new Vector2(0f, 5.8f));
            SpawnMoth(act3.transform, "A3_4_Moth1", new Vector3(702.0f, 58.2f, 0f), moths, ctx.litMat);
            SpawnBellWraith(act3.transform, "A3_4_SpireWraith", new Vector3(706.5f, 63.2f, 0f), ctx);
            SpawnBell(act3.transform, "A3_4_Bell", new Vector3(704.0f, 67.2f, 0f), ctx, 14f);

            // 3.5 Rising Shadow Escape Part I (Y=68 -> 90)
            SpawnRoomWithLantern(ctx, "Act3_3_5_ShadowEscape1", new Vector3(704f, 79f, 0f), new Vector2(34f, 21f),
                tCamMin, tCamMax, new Vector3(691f, 68.0f, 0f), Act3LightColor, Act3LightIntensity);
            SpawnMoth(act3.transform, "A3_5_Moth1", new Vector3(705.5f, 75.5f, 0f), moths, ctx.litMat);
            SpawnFragileBell(act3.transform, "A3_5_FB1", new Vector3(704.0f, 81.5f, 0f), ctx, 14f);
            SpawnBell(act3.transform, "A3_5_TopBell", new Vector3(702.0f, 89.0f, 0f), ctx, 14f);
            SpawnRisingShadow(act3.transform, "Act3_RisingShadow_Part1", 704f, 64.5f, 89.4f, 69.8f, 685f, 723f, 2.10f, ctx.unlitMat);

            // 3.6 Rising Shadow Escape Part II (Y=90 -> 112)
            SpawnRoomWithLantern(ctx, "Act3_3_6_ShadowEscape2", new Vector3(704f, 101f, 0f), new Vector2(34f, 21f),
                tCamMin, tCamMax, new Vector3(691f, 90.0f, 0f), Act3LightColor, Act3LightIntensity);
            SpawnMoth(act3.transform, "A3_6_Moth1", new Vector3(705.5f, 98.5f, 0f), moths, ctx.litMat);
            SpawnSwingingBell(act3.transform, "A3_6_SwingBell", new Vector3(704.0f, 104.0f, 0f), ctx, 16f);
            SpawnBell(act3.transform, "A3_6_SummitBell", new Vector3(715.0f, 112.5f, 0f), ctx, 14f);
            SpawnRisingShadow(act3.transform, "Act3_RisingShadow_Part2", 704f, 86.5f, 111.2f, 91.8f, 685f, 723f, 2.20f, ctx.unlitMat);

            // 3.7 CANDLE-LIT SUMMIT PREPARATION ALTAR (Warm sanctuary right before Final Boss!)
            SpawnRoomWithLantern(ctx, "Act3_3_7_SummitPrepAltar", new Vector3(730f, BossFloorY + 5f, 0f), new Vector2(14f, 16f),
                new Vector2(728f, BossFloorY + 3.5f), new Vector2(734f, BossFloorY + 5.5f), new Vector3(726f, BossFloorY, 0f),
                PrepAltarLightColor, PrepAltarLightIntensity);
            SpawnEchoShrine(act3.transform, "SummitPrep_FullRestAltar", new Vector3(730.5f, BossFloorY - 0.12f, 0f), EchoShrineUpgrade.UpgradeKind.FullRestAltar, ctx);
        }

        // =========================================================================
        // REDESIGNED 24-FRAME KINETIC FINAL BOSS ARENA + ENDING CUTSCENE
        // =========================================================================
        private static void BuildFinalBossAndEnding(Transform parent, CampaignContext ctx)
        {
            GameObject bossRoot = new GameObject("FinalBossArena_SummitSanctuary");
            bossRoot.transform.SetParent(parent);

            SpawnRoomWithLantern(ctx, "FinalBoss_SummitArena", new Vector3(756.5f, BossFloorY + 5f, 0f), new Vector2(40f, 16f),
                new Vector2(749f, BossFloorY + 3.5f), new Vector2(764f, BossFloorY + 5.8f), new Vector3(740f, BossFloorY, 0f),
                BossLightColor, BossLightIntensity);

            ResonanceBell leftBell = SpawnBell(bossRoot.transform, "BossArena_Bell_Left", new Vector3(747.5f, BossFloorY + 6.2f, 0f), ctx, 24f);
            FragileResonanceBell rightBell = SpawnFragileBell(bossRoot.transform, "BossArena_Bell_Right", new Vector3(766.5f, BossFloorY + 6.2f, 0f), ctx, 24f);
            rightBell.fragileActive = false;
            rightBell.respawnDelay = 5.0f;
            rightBell.frameCenter = ctx.bellSprites["bell_center"];
            rightBell.frameLeft = ctx.bellSprites["bell_left"];
            rightBell.frameRight = ctx.bellSprites["bell_right"];
            rightBell.GetComponent<SpriteRenderer>().sprite = ctx.bellSprites["bell_center"];

            GameObject spikesL = SpawnSpikes(bossRoot.transform, "BossArena_Phase3_SpikesL", new Vector3(741.5f, BossFloorY, 0f), 6, ctx.litMat);
            GameObject spikesR = SpawnSpikes(bossRoot.transform, "BossArena_Phase3_SpikesR", new Vector3(771.5f, BossFloorY, 0f), 6, ctx.litMat);

            Sprite[] moths = GetMothFrames(ctx);
            GameObject mothL = SpawnMoth(bossRoot.transform, "BossArena_Phase3_MothL", new Vector3(751.0f, BossFloorY + 4.2f, 0f), moths, ctx.litMat);
            GameObject mothR = SpawnMoth(bossRoot.transform, "BossArena_Phase3_MothR", new Vector3(763.0f, BossFloorY + 4.2f, 0f), moths, ctx.litMat);

            BossHealthBarUI bossBar = BuildBossHealthBarUI();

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

            GameObject bossObj = new GameObject("FinalBoss_BassizlarinGolgesi");
            bossObj.layer = LayerEnemy;
            bossObj.transform.SetParent(bossRoot.transform);
            bossObj.transform.position = new Vector3(762.5f, BossFloorY - 0.12f, 0f);

            SpriteRenderer bSr = bossObj.AddComponent<SpriteRenderer>();
            Sprite[] bIdle = LoadPrefixArray(ctx.bossAnimSprites, "boss_idle", 6);
            Sprite[] bTel = LoadPrefixArray(ctx.bossAnimSprites, "boss_tel", 3);
            Sprite[] bDash = LoadPrefixArray(ctx.bossAnimSprites, "boss_dash", 4);
            Sprite[] bLeap = LoadPrefixArray(ctx.bossAnimSprites, "boss_leap", 2);
            Sprite[] bPlunge = LoadPrefixArray(ctx.bossAnimSprites, "boss_plunge", 3);
            Sprite[] bCast = LoadPrefixArray(ctx.bossAnimSprites, "boss_cast", 4);
            Sprite[] bStagger = LoadPrefixArray(ctx.bossAnimSprites, "boss_stagger", 2);

            bSr.sprite = (bIdle.Length > 0) ? bIdle[0] : ctx.phase4Sprites["boss_idle"];
            bSr.material = ctx.litMat;
            bSr.sortingOrder = 11;

            BoxCollider2D bCol = bossObj.AddComponent<BoxCollider2D>();
            bCol.isTrigger = true;
            bCol.size = new Vector2(2.7f, 4.2f);
            bCol.offset = new Vector2(0f, 2.1f);

            AudioSource bAudio = bossObj.AddComponent<AudioSource>();
            bAudio.playOnAwake = false; bAudio.spatialBlend = 0f;

            Light2D bLight = AddLight(bossObj.transform, "BossShadowLight", new Vector3(0f, 2.4f, 0f), new Color(0.72f, 0.28f, 1f), 2.0f, 0.5f, 6.6f);

            ShadowThiefBoss boss = bossObj.AddComponent<ShadowThiefBoss>();
            boss.idleFrames = bIdle;
            boss.telFrames = bTel;
            boss.dashFrames = bDash;
            boss.leapFrames = bLeap;
            boss.plungeFrames = bPlunge;
            boss.castFrames = bCast;
            boss.staggerFrames = bStagger;
            boss.idleSprite = ctx.phase4Sprites["boss_idle"];
            boss.slashSprite = ctx.phase4Sprites["boss_slash"];
            boss.castSprite = ctx.phase4Sprites["boss_cast"];
            boss.kneelSprite = ctx.phase4Sprites["boss_kneel"];
            boss.floatSprite = ctx.phase4Sprites["boss_float"];
            boss.shockwaveSprite = ctx.phase4Sprites["boss_shockwave"];
            boss.orbShadow0 = ctx.phase4Sprites["orb_shadow_0"];
            boss.orbShadow1 = ctx.phase4Sprites["orb_shadow_1"];
            boss.orbGold0 = ctx.phase4Sprites["orb_gold_0"];
            boss.orbGold1 = ctx.phase4Sprites["orb_gold_1"];
            boss.spriteRenderer = bSr;
            boss.bossLight = bLight;
            boss.arenaMinX = 739f;
            boss.arenaMaxX = 774f;
            boss.arenaFloorY = BossFloorY - 0.12f;
            boss.leftBell = leftBell;
            boss.rightCorruptibleBell = rightBell;
            boss.phase3SideSpikes = new[] { spikesL, spikesR };
            boss.phase3LanternMoths = new[] { mothL, mothR };
            boss.bossHealthBar = bossBar;
            boss.endingCutscene = ecm;
            boss.audioSource = bAudio;
            boss.roarSfx = ctx.sfxBossRoar;
            boss.defeatSfx = ctx.sfxBossDefeat;
            boss.deflectSfx = ctx.sfxDeflect;
        }

        private static void AttachDevTeleportHotkeys(Transform parent, CampaignContext ctx)
        {
            GameObject devObj = new GameObject("DevTeleportHotkeys_F1_F4");
            devObj.transform.SetParent(parent);
            DevTeleportHotkeys dth = devObj.AddComponent<DevTeleportHotkeys>();
            dth.player = ctx.player;
            dth.cameraFollow = ctx.cameraFollow;
            dth.act1Pos = new Vector3(137f, 10.2f, 0f);
            dth.act1CamMin = new Vector2(143f, 12.2f); dth.act1CamMax = new Vector2(159f, 14.5f);
            dth.act2Pos = new Vector3(394f, 14.2f, 0f);
            dth.act2CamMin = new Vector2(400f, 15.8f); dth.act2CamMax = new Vector2(414f, 17.6f);
            dth.act3Pos = new Vector3(690f, 12.2f, 0f);
            dth.act3CamMin = new Vector2(697f, 16.0f); dth.act3CamMax = new Vector2(711f, 117.5f);
            dth.bossPrepPos = new Vector3(726f, BossFloorY + 0.2f, 0f);
            dth.bossCamMin = new Vector2(728f, BossFloorY + 3.5f); dth.bossCamMax = new Vector2(734f, BossFloorY + 5.5f);
        }

        private static BossHealthBarUI BuildBossHealthBarUI()
        {
            GameObject canvasObj = new GameObject("BossHealthBar_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            CanvasGroup cg = canvasObj.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.interactable = false; cg.blocksRaycasts = false;

            GameObject frameObj = new GameObject("BossBarFrame");
            frameObj.transform.SetParent(canvasObj.transform, false);
            RectTransform fRt = frameObj.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.5f, 1f); fRt.anchorMax = new Vector2(0.5f, 1f); fRt.pivot = new Vector2(0.5f, 1f);
            fRt.anchoredPosition = new Vector2(0f, -24f);
            fRt.sizeDelta = new Vector2(560f, 20f);
            frameObj.AddComponent<Image>().color = new Color(0.11f, 0.08f, 0.13f, 0.92f);

            GameObject fillObj = new GameObject("BossBarFill");
            fillObj.transform.SetParent(frameObj.transform, false);
            RectTransform flRt = fillObj.AddComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero; flRt.anchorMax = Vector2.one;
            flRt.offsetMin = new Vector2(4f, 4f); flRt.offsetMax = new Vector2(-4f, -4f);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;
            fillImg.color = new Color(0.68f, 0.14f, 0.24f, 1f);

            GameObject trimObj = new GameObject("BossBarGoldTrim");
            trimObj.transform.SetParent(frameObj.transform, false);
            RectTransform trRt = trimObj.AddComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 0f); trRt.anchorMax = new Vector2(1f, 0f);
            trRt.sizeDelta = new Vector2(0f, 2f);
            trimObj.AddComponent<Image>().color = new Color(0.88f, 0.72f, 0.34f, 0.9f);

            BossHealthBarUI ui = canvasObj.AddComponent<BossHealthBarUI>();
            ui.canvasGroup = cg;
            ui.fillImage = fillImg;
            return ui;
        }

        // =========================================================================
        // ZERO-CLUTTER CURATED GOTHIC ARCHITECTURE (ONLY ON REAL MASONRY & LANDMARKS!)
        // =========================================================================
        private static void DecorateCuratedGothicArchitecture(CampaignContext ctx)
        {
            void PlaceSpr(Dictionary<string, Sprite> map, string name, string key, Vector3 pos, int order, Material mat, float scale = 1f, bool flipX = false, Color? tint = null)
            {
                if (map == null || !map.TryGetValue(key, out Sprite spr) || spr == null) return;
                GameObject go = new GameObject(name);
                go.transform.SetParent(ctx.atmoRoot);
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * scale;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = spr; sr.material = mat; sr.sortingOrder = order; sr.flipX = flipX;
                if (tint.HasValue) sr.color = tint.Value;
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
                cObj.transform.position = pos;
                SpriteRenderer sr = cObj.AddComponent<SpriteRenderer>();
                sr.sprite = ctx.fxSprites["censer_lit_0"]; sr.material = ctx.litMat; sr.sortingOrder = 2;
                Light2D l = AddLight(cObj.transform, "CenserLight", new Vector3(0f, 1.15f, 0f), new Color(1f, 0.68f, 0.30f), 1.50f, 0.25f, 4.4f);
                AmbientTorch t = cObj.AddComponent<AmbientTorch>();
                t.frame0 = ctx.fxSprites["censer_lit_0"]; t.frame1 = ctx.fxSprites["censer_lit_1"]; t.unlitSprite = ctx.fxSprites["censer_unlit"];
                t.spriteRenderer = sr; t.flameLight = l; t.baseIntensity = 1.50f;
            }

            void PlaceMist(string name, Vector3 pos, float sx = 2.6f, float sy = 1.2f)
            {
                if (ctx.fgEnvSprites == null || !ctx.fgEnvSprites.TryGetValue("env_fg_mist_band", out Sprite mSpr)) return;
                GameObject go = new GameObject(name);
                go.transform.SetParent(ctx.atmoRoot);
                go.transform.position = pos;
                go.transform.localScale = new Vector3(sx, sy, 1f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = mSpr; sr.material = ctx.unlitMat; sr.sortingOrder = 15;
            }

            // 1. ACT 1 LANDMARKS — Placed ONLY on actual cliff walls, abbey courtyards & vaulted ceilings!
            PlaceSpr(ctx.bgProps, "BG_A1_1_ColL", "bg_colonnade", new Vector3(138.0f, 9.85f, 0f), -8, ctx.litMat, 1.08f);
            PlaceSpr(ctx.bgProps, "BG_A1_1_ButR", "bg_buttress", new Vector3(163.0f, 9.85f, 0f), -8, ctx.litMat, 1.08f, true);
            PlaceMist("Mist_A1_Moat", new Vector3(150.5f, 6.2f, 0f), 3.4f, 1.1f);

            PlaceSpr(ctx.bgProps, "BG_A1_3_Win", "bg_gothic_window", new Vector3(206.0f, 9.85f, 0f), -7, ctx.litMat, 1.05f);
            PlaceSconce("Sconce_A1_3_L", new Vector3(202.5f, 12.2f, 0f));
            PlaceSconce("Sconce_A1_3_R", new Vector3(209.5f, 12.2f, 0f));

            // Room 1.4 Sealed Reliquary — indoor stone sanctuary with sconces actually mounted on real bg walls!
            PlaceSpr(ctx.bgProps, "BG_A1_4_WinL", "bg_gothic_window", new Vector3(238.5f, 11.85f, 0f), -7, ctx.litMat, 1.08f);
            PlaceSpr(ctx.bgProps, "BG_A1_4_WinR", "bg_gothic_window", new Vector3(254.5f, 11.85f, 0f), -7, ctx.litMat, 1.08f);
            PlaceSconce("Sconce_A1_4_L", new Vector3(235.5f, 14.5f, 0f));
            PlaceSconce("Sconce_A1_4_R", new Vector3(257.5f, 14.5f, 0f));

            // Room 1.6 Belfry Chain — hanging chains attached directly to the real ceiling arch at Y=19!
            PlaceSpr(ctx.bgProps, "BG_A1_6_Chain1", "bg_chains", new Vector3(303.5f, 18.9f, 0f), -5, ctx.litMat, 0.90f);
            PlaceSpr(ctx.bgProps, "BG_A1_6_Chain2", "bg_chains", new Vector3(311.5f, 18.9f, 0f), -5, ctx.litMat, 0.90f, true);
            PlaceSpr(ctx.bgProps, "BG_A1_6_Chain3", "bg_chains", new Vector3(319.0f, 18.9f, 0f), -5, ctx.litMat, 0.90f);
            PlaceMist("Mist_A1_6_Abyss", new Vector3(310.5f, 7.6f, 0f), 3.6f, 1.3f);

            // Room 1.8 Mini-Boss Guardian Arena — framed symmetrically with buttresses & lit censers!
            PlaceSpr(ctx.bgProps, "BG_A1_8_Win", "bg_gothic_window", new Vector3(374.5f, 13.85f, 0f), -7, ctx.litMat, 1.25f);
            PlaceSpr(ctx.bgProps, "BG_A1_8_ButL", "bg_buttress", new Vector3(365.0f, 13.85f, 0f), -8, ctx.litMat, 1.15f);
            PlaceSpr(ctx.bgProps, "BG_A1_8_ButR", "bg_buttress", new Vector3(384.0f, 13.85f, 0f), -8, ctx.litMat, 1.15f, true);
            PlaceCenser("Censer_A1_8_L", new Vector3(366.5f, 13.88f, 0f));
            PlaceCenser("Censer_A1_8_R", new Vector3(383.0f, 13.88f, 0f));

            // 2. ACT 2 LANDMARKS — Grounded monoliths & buttresses strictly on solid cliff edges + gorge mist below!
            PlaceSpr(ctx.bgProps, "BG_A2_1_Mon", "bg_monolith", new Vector3(397.5f, 13.85f, 0f), -8, ctx.litMat, 1.02f);
            PlaceSpr(ctx.bgProps, "BG_A2_4_ButL", "bg_buttress", new Vector3(493.5f, 13.85f, 0f), -8, ctx.litMat, 1.12f);
            PlaceSpr(ctx.bgProps, "BG_A2_4_ButR", "bg_buttress", new Vector3(517.0f, 13.85f, 0f), -8, ctx.litMat, 1.12f, true);
            PlaceMist("Mist_A2_2_Gorge", new Vector3(439.5f, 8.8f, 0f), 3.4f, 1.2f);
            PlaceMist("Mist_A2_4_Gorge", new Vector3(505.0f, 8.8f, 0f), 3.4f, 1.2f);
            PlaceMist("Mist_A2_5_Gorge", new Vector3(539.5f, 8.8f, 0f), 3.4f, 1.2f);

            // Room 2.8 Storm Sanctum Colosseum Arena — grand cathedral arena with real mounted sconces & censers!
            PlaceSpr(ctx.bgProps, "BG_A2_8_Win", "bg_gothic_window", new Vector3(637.5f, 13.85f, 0f), -7, ctx.litMat, 1.25f);
            PlaceSconce("Sconce_A2_8_L", new Vector3(629.0f, 16.5f, 0f));
            PlaceSconce("Sconce_A2_8_R", new Vector3(646.0f, 16.5f, 0f));
            PlaceCenser("Censer_A2_8_L", new Vector3(626.5f, 13.88f, 0f));
            PlaceCenser("Censer_A2_8_R", new Vector3(648.5f, 13.88f, 0f));

            // Grand Tower Entrance Arch at X=682.5 (grounded on solid floor Y=12!)
            PlaceSpr(ctx.fgEnvSprites, "Act2_TowerEntranceArch", "env_gothic_arch_frame", new Vector3(682.5f, 11.85f, 0f), -1, ctx.litMat, 1.28f);

            // 3. ACT 3 VERTICAL CATHEDRAL TOWER — Real indoor walls on BOTH sides (X=688..720, Y=12..112)!
            for (int y = 16; y <= 104; y += 16)
            {
                PlaceSpr(ctx.bgProps, $"BG_A3_Win_{y}", "bg_gothic_window", new Vector3(704f, y, 0f), -5, ctx.litMat, 1.15f);
                PlaceSconce($"TowerSconceL_{y}", new Vector3(688.6f, y + 2.5f, 0f));
                PlaceSconce($"TowerSconceR_{y}", new Vector3(719.4f, y + 6.0f, 0f));
            }

            // 4. SUMMIT PREP ALTAR & FINAL BOSS ARENA — Reverent Gothic Cathedral Summit!
            PlaceSpr(ctx.bgProps, "BG_Boss_Win", "bg_gothic_window", new Vector3(756.5f, BossFloorY - 0.15f, 0f), -7, ctx.litMat, 1.38f);
            PlaceSpr(ctx.bgProps, "BG_Boss_ButL", "bg_buttress", new Vector3(744f, BossFloorY - 0.15f, 0f), -8, ctx.litMat, 1.25f);
            PlaceSpr(ctx.bgProps, "BG_Boss_ButR", "bg_buttress", new Vector3(769f, BossFloorY - 0.15f, 0f), -8, ctx.litMat, 1.25f, true);

            Vector3[] summitCensers =
            {
                new Vector3(727.5f, BossFloorY - 0.12f, 0f), new Vector3(733.5f, BossFloorY - 0.12f, 0f),
                new Vector3(742.0f, BossFloorY - 0.12f, 0f), new Vector3(752.5f, BossFloorY - 0.12f, 0f),
                new Vector3(761.5f, BossFloorY - 0.12f, 0f), new Vector3(772.0f, BossFloorY - 0.12f, 0f)
            };
            for (int i = 0; i < summitCensers.Length; i++)
                PlaceCenser($"BossSanctuaryCenser_{i}", summitCensers[i]);
        }

        // =========================================================================
        // ENTITY SPAWN FACTORIES (ANIMATED BESTIARY + MECHANICS)
        // =========================================================================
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

        private static Sprite[] GetMothFrames(CampaignContext ctx)
        {
            Sprite[] arr = new Sprite[8];
            for (int i = 0; i < 8; i++) arr[i] = ctx.mothSprites[$"moth_flap_{i}"];
            return arr;
        }

        private static AshKnightEnemy SpawnAshKnight(Transform parent, string name, Vector3 pos, float minX, float maxX, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;

            Sprite[] walk = LoadPrefixArray(ctx.enemiesAnimSprites, "knight_walk", 6);
            Sprite[] tel = LoadPrefixArray(ctx.enemiesAnimSprites, "knight_tel", 3);
            Sprite[] atk = LoadPrefixArray(ctx.enemiesAnimSprites, "knight_atk", 3);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = walk.Length > 0 ? walk[0] : ctx.phase4Sprites["stone_priest_idle"];
            sr.material = ctx.litMat;
            sr.sortingOrder = 10;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.25f, 2.25f);
            col.offset = new Vector2(0f, 1.12f);

            Light2D lt = AddLight(go.transform, "KnightVisorLight", new Vector3(0f, 1.75f, 0f), new Color(0.95f, 0.34f, 0.24f), 0.85f, 0.2f, 3.2f);

            AshKnightEnemy ak = go.AddComponent<AshKnightEnemy>();
            ak.walkFrames = walk;
            ak.telegraphFrames = tel;
            ak.attackFrames = atk;
            ak.spriteRenderer = sr;
            ak.knightLight = lt;
            ak.patrolLeftX = minX;
            ak.patrolRightX = maxX;
            return ak;
        }

        private static BellWraithEnemy SpawnBellWraith(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;

            Sprite[] flt = LoadPrefixArray(ctx.enemiesAnimSprites, "wraith_float", 4);
            Sprite[] tel = LoadPrefixArray(ctx.enemiesAnimSprites, "wraith_tel", 2);
            Sprite[] div = LoadPrefixArray(ctx.enemiesAnimSprites, "wraith_dive", 2);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = flt.Length > 0 ? flt[0] : ctx.mothSprites["moth_flap_0"];
            sr.material = ctx.litMat;
            sr.sortingOrder = 10;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;

            Light2D lt = AddLight(go.transform, "WraithAuraLight", Vector3.zero, new Color(0.38f, 0.86f, 0.96f), 1.15f, 0.2f, 3.6f);

            BellWraithEnemy bw = go.AddComponent<BellWraithEnemy>();
            bw.floatFrames = flt;
            bw.telegraphFrames = tel;
            bw.diveFrames = div;
            bw.spriteRenderer = sr;
            bw.wraithLight = lt;
            return bw;
        }

        private static void SpawnRoomWithLantern(CampaignContext ctx, string name, Vector3 center, Vector2 size,
            Vector2 minCam, Vector2 maxCam, Vector3 spawnPoint, Color biomeColor, float biomeIntensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(ctx.roomsRoot);
            go.transform.position = center;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = size;
            CameraRoomBounds room = go.AddComponent<CameraRoomBounds>();
            room.roomName = name;
            room.minCameraBounds = minCam;
            room.maxCameraBounds = maxCam;
            room.boundsBlendSpeed = 7.5f;
            room.updateCheckpointOnEnter = true;
            room.roomSpawnPoint = spawnPoint + new Vector3(0f, 0.1f, 0f);
            room.overrideBiomeLight = true;
            room.biomeLightColor = biomeColor;
            room.biomeLightIntensity = biomeIntensity;

            if (ctx.fgEnvSprites != null && ctx.fgEnvSprites.TryGetValue("env_stone_lantern_post", out Sprite postSpr))
            {
                GameObject lp = new GameObject($"{name}_WaystoneLantern");
                lp.transform.SetParent(ctx.atmoRoot);
                lp.transform.position = spawnPoint + new Vector3(0f, -0.14f, 0f);
                SpriteRenderer sr = lp.AddComponent<SpriteRenderer>();
                sr.sprite = postSpr; sr.material = ctx.litMat; sr.sortingOrder = 1;
                AddLight(lp.transform, "WaystoneGlow", new Vector3(0f, 2.3f, 0f), new Color(1f, 0.84f, 0.42f), 1.35f, 0.25f, 4.6f);
            }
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

        private static void SpawnTrapTotem(Transform parent, string name, Vector3 pos, Vector2 fireDir, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase5Sprites["trap_totem_idle"]; sr.material = ctx.litMat; sr.sortingOrder = 5;
            Light2D lt = AddLight(go.transform, "TotemLight", new Vector3(0f, 1.55f, 0f), new Color(0.75f, 0.34f, 1f), 0.9f, 0.2f, 3.4f);
            TrapTotem tt = go.AddComponent<TrapTotem>();
            tt.idleSprite = ctx.phase5Sprites["trap_totem_idle"]; tt.chargedSprite = ctx.phase5Sprites["trap_totem_charge"];
            tt.spriteRenderer = sr; tt.totemLight = lt; tt.fireDirection = fireDir;
            tt.orbShadow0 = ctx.phase4Sprites["orb_shadow_0"]; tt.orbShadow1 = ctx.phase4Sprites["orb_shadow_1"];
            tt.orbGold0 = ctx.phase4Sprites["orb_gold_0"]; tt.orbGold1 = ctx.phase4Sprites["orb_gold_1"];
            tt.deflectSfx = ctx.sfxDeflect;
        }

        private static void SpawnEchoShrine(Transform parent, string name, Vector3 pos, EchoShrineUpgrade.UpgradeKind kind, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase5Sprites["echo_shrine_0"]; sr.material = ctx.litMat; sr.sortingOrder = 4;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.8f, 2.8f); col.offset = new Vector2(0f, 1.4f);
            Light2D lt = AddLight(go.transform, "ShrineLight", new Vector3(0f, 2.2f, 0f), new Color(1f, 0.88f, 0.44f), 1.55f, 0.3f, 4.6f);
            EchoShrineUpgrade sh = go.AddComponent<EchoShrineUpgrade>();
            sh.upgradeKind = kind; sh.dormantSprite = ctx.phase5Sprites["echo_shrine_0"]; sh.awakenedSprite = ctx.phase5Sprites["echo_shrine_1"];
            sh.spriteRenderer = sr; sh.shrineLight = lt; sh.upgradeSfx = ctx.sfxShrine;
        }

        private static void SpawnMossyGuardian(Transform parent, string name, Vector3 pos, ResonanceGate gate, CampaignContext ctx)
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
        }

        private static void SpawnRisingShadow(Transform parent, string name, float centerX, float startY, float stopY, float trigY, float minX, float maxX, float speed, Material unlitMat)
        {
            GameObject sw = new GameObject(name);
            sw.layer = LayerHazard; sw.transform.SetParent(parent); sw.transform.position = new Vector3(centerX, startY, 0f);
            BoxCollider2D col = sw.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(34f, 3.0f);
            SpriteRenderer sr = sw.AddComponent<SpriteRenderer>();
            sr.sprite = PixelVFX.GetSmokeSprite(); sr.material = unlitMat; sr.color = new Color(0.18f, 0.06f, 0.30f, 0.90f); sr.sortingOrder = 19;
            sw.transform.localScale = new Vector3(68f, 7f, 1f);
            RisingShadowHazard rsh = sw.AddComponent<RisingShadowHazard>();
            rsh.startY = startY; rsh.stopY = stopY; rsh.triggerPlayerY = trigY; rsh.triggerMinX = minX; rsh.triggerMaxX = maxX; rsh.riseSpeed = speed;
        }

        private static void SpawnPhantomPlatform(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerGround; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ctx.phase4Sprites["phantom_platform_ghost"]; sr.material = ctx.litMat; sr.sortingOrder = 3;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.size = new Vector2(2.95f, 0.56f); col.offset = new Vector2(0f, 0.18f);
            AudioSource aud = go.AddComponent<AudioSource>(); aud.playOnAwake = false; aud.spatialBlend = 0f;
            Light2D lt = AddLight(go.transform, "PhantomLight", Vector3.zero, new Color(0.56f, 0.76f, 0.96f), 0.22f, 0.2f, 2.8f);
            EchoPhantomPlatform plat = go.AddComponent<EchoPhantomPlatform>();
            plat.ghostSprite = ctx.phase4Sprites["phantom_platform_ghost"]; plat.solidSprite = ctx.phase4Sprites["phantom_platform_solid"];
            plat.spriteRenderer = sr; plat.platformLight = lt; plat.solidifySfx = ctx.sfxPhantom;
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

        private static StonePriest SpawnStonePriest(Transform parent, string name, Vector3 pos, CampaignContext ctx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;

            Sprite[] pIdle = LoadPrefixArray(ctx.enemiesAnimSprites, "priest_idle", 4);
            Sprite[] pChant = LoadPrefixArray(ctx.enemiesAnimSprites, "priest_chant", 3);
            Sprite[] pCast = LoadPrefixArray(ctx.enemiesAnimSprites, "priest_cast", 2);
            Sprite pHurt = null;
            if (ctx.enemiesAnimSprites != null) ctx.enemiesAnimSprites.TryGetValue("priest_hurt_0", out pHurt);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = pIdle.Length > 0 ? pIdle[0] : ctx.phase4Sprites["stone_priest_idle"];
            sr.material = ctx.litMat; sr.sortingOrder = 9;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(1.1f, 2.1f); col.offset = new Vector2(0f, 1.05f);
            Light2D lt = AddLight(go.transform, "PriestStaffLight", new Vector3(0f, 1.8f, 0f), new Color(0.75f, 0.36f, 1f), 1.2f, 0.2f, 3.2f);
            StonePriest sp = go.AddComponent<StonePriest>();
            sp.idleFrames = pIdle;
            sp.chantFrames = pChant;
            sp.castFrames = pCast;
            sp.idleSprite = ctx.phase4Sprites["stone_priest_idle"];
            sp.castSprite = ctx.phase4Sprites["stone_priest_cast"];
            sp.hurtSprite = pHurt != null ? pHurt : ctx.phase4Sprites["stone_priest_hurt"];
            sp.orbShadow0 = ctx.phase4Sprites["orb_shadow_0"]; sp.orbShadow1 = ctx.phase4Sprites["orb_shadow_1"];
            sp.orbGold0 = ctx.phase4Sprites["orb_gold_0"]; sp.orbGold1 = ctx.phase4Sprites["orb_gold_1"];
            sp.deflectSfx = ctx.sfxDeflect; sp.spriteRenderer = sr; sp.staffLight = lt;
            return sp;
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

        private static void SpawnWindZone(Transform parent, string name, Vector3 center, Vector2 size, Vector2 windVel)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.position = center;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = size;
            go.AddComponent<WindCurrentZone>().windVelocity = windVel;
        }

        private static void SpawnBeetle(Transform parent, string name, Vector3 pos, float minX, float maxX, Sprite[] walk, Sprite[] react, Material mat)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>(); sr.sprite = walk[0]; sr.material = mat; sr.sortingOrder = 8;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(1.25f, 1.05f); col.offset = new Vector2(0f, 0.52f);
            BeetleEnemy b = go.AddComponent<BeetleEnemy>();
            b.patrolMinX = minX; b.patrolMaxX = maxX; b.moveSpeed = 2.0f;
            b.walkFrames = walk; b.shellReactFrames = react; b.spriteRenderer = sr; b.playerLayer = 1 << 8; b.groundLayer = 1 << LayerGround;
        }

        private static GameObject SpawnMoth(Transform parent, string name, Vector3 pos, Sprite[] wingFrames, Material mat)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy; go.transform.SetParent(parent); go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>(); sr.sprite = wingFrames[0]; sr.material = mat; sr.sortingOrder = 9;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.78f;
            Light2D lt = AddLight(go.transform, "MothLight", new Vector3(0f, -0.25f, 0f), new Color(1f, 0.85f, 0.40f), 1.4f, 0.25f, 3.2f);
            LanternMoth m = go.AddComponent<LanternMoth>(); m.wingFrames = wingFrames; m.spriteRenderer = sr; m.lanternLight = lt;
            return go;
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

        private static Light2D AddLight(Transform parent, string name, Vector3 localPos, Color col, float intensity, float inner, float outer)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent); go.transform.localPosition = localPos;
            Light2D l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point; l.color = col; l.intensity = intensity;
            l.pointLightInnerRadius = inner; l.pointLightOuterRadius = outer; l.falloffIntensity = 0.6f;
            return l;
        }

        private static Tile LoadTile(string tileName) => AssetDatabase.LoadAssetAtPath<Tile>($"{PixelArtGenerator.ArtTilesRoot}/{tileName}.asset");
    }
}
