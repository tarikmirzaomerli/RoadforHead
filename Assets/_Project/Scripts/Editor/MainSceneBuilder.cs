using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using RoadforHead.Core;
using RoadforHead.Cutscene;
using RoadforHead.Player;
using RoadforHead.World;

namespace RoadforHead.EditorTools
{
    /// <summary>
    /// Phase 3 Autonomous Project & MainScene Builder (Blasphemous Aesthetic + 4-Room Organic Tutorial).
    /// Constructs Room 0 (Illuminated -> Cursed Village Cutscene) followed by 4 Celeste-style CameraRoomBounds
    /// tutorial rooms leading directly to the Act 1 (Whispering Roots) Grand Portal.
    /// </summary>
    [InitializeOnLoad]
    public static class MainSceneBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainScene.unity";
        private const string AutoRunMarkerPath = "Assets/_Project/Scripts/Editor/.autorun_v9_aaa_overhaul";
        private const string AutoSceneMarkerPath = "Assets/_Project/Scripts/Editor/.autorun_scene";
        private const string ResultLogPath = "Logs/AutoSetupResult.txt";

        private const int LayerPlayer = 8;
        private const int LayerGround = 9;
        private const int LayerResonance = 10;
        private const int LayerEnemy = 11;
        private const int LayerHazard = 12;

        private static double _nextMarkerCheckTime;

        static MainSceneBuilder()
        {
            EditorApplication.update += PollAutoRunMarkers;
            TryExecutePendingMarkers();
        }

        private static void PollAutoRunMarkers()
        {
            if (EditorApplication.timeSinceStartup < _nextMarkerCheckTime) return;
            _nextMarkerCheckTime = EditorApplication.timeSinceStartup + 0.8;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            TryExecutePendingMarkers();
        }

        private static void TryExecutePendingMarkers()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string markerAbs = Path.Combine(projectRoot, AutoRunMarkerPath);
            string sceneMarkerAbs = Path.Combine(projectRoot, AutoSceneMarkerPath);
            if (File.Exists(markerAbs))
            {
                File.Delete(markerAbs);
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        RunFullAutonomousSetup();
                        WriteResultLog("SUCCESS_V9_AAA_OVERHAUL", "V9 AAA Overhaul: Gothic Music/SFX, Cloudstep Air-Jump, 24-Room Campaign, 4 Biome Walls, Fixed Cameras & Cinematic Boss Intros built cleanly!");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                        WriteResultLog("ERROR_PHASE5", ex.ToString());
                    }
                };
            }
            else if (File.Exists(sceneMarkerAbs))
            {
                File.Delete(sceneMarkerAbs);
                try
                {
                    BuildMainScene();
                    AssetDatabase.SaveAssets();
                    WriteResultLog("SUCCESS_SCENE_V11_HERO", "Studio Hero player_sheet.png, PlayerAnimator & MainScene.unity rebuilt cleanly.");
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    WriteResultLog("ERROR_SCENE_V11", ex.ToString());
                }
            }
        }

        [MenuItem("RoadforHead/0. Run Full Autonomous Setup (Phase 3 Blasphemous + 4-Room Tutorial)")]
        public static void RunFullAutonomousSetup()
        {
            Debug.Log("[MainSceneBuilder] Starting Phase 3 Blasphemous full autonomous setup...");
            ConfigureLayersAndPhysics2D();
            ConfigureInputHandlerBoth();

            PixelArtGenerator.GenerateAllAssets();
            BuildMainScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MainSceneBuilder] Phase 3 setup complete! Press Play to experience the Opening Cutscene & 4-Room Tutorial.");
        }

        [MenuItem("RoadforHead/2. Rebuild MainScene Only")]
        public static void BuildMainScene()
        {
            ConfigureLayersAndPhysics2D();
            PixelArtGenerator.ImportPlayerAndRebuildAnimator();
            PixelArtGenerator.SliceV7BossesAndEnemiesSheet();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var playerSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/player_sheet.png");
            var bellSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/resonance_bell.png");
            var villagerSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/villager_sheet.png");
            var thiefSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/shadow_thief.png");
            var beetleSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/beetle_enemy.png");
            var mothSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/lantern_moth.png");
            var dummySprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/training_dummy.png");
            var gateSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/resonance_gate.png");
            var grassSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/grass_tufts.png");
            var bannerSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/banners.png");
            var hintSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/stone_hints.png");
            var parallaxSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/parallax_bg.png");
            var fxSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/fx_and_props.png");
            var bgProps = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/bg_props.png");
            var phase4Sprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/phase4_entities.png");
            var phase5Sprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/phase5_entities.png");
            var fgEnvSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/fg_environment_hd64.png");
            var enemiesAnimSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/enemies_animated_hd64.png");
            var enemiesV2Sprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/enemies_v2_hd64.png");
            var v7Sprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/v7_bosses_and_enemies_hd64.png");
            var v8FxSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/v8_demo_fx.png");
            var bossAnimSprites = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/boss_animated_hd64.png");
            var replacedProps = LoadSpriteMap($"{PixelArtGenerator.ArtSpritesRoot}/replaced_props_v10.png");
            Sprite vignetteSpr = AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtGenerator.ArtSpritesRoot}/vfx_vignette.png");

            Sprite statueIntact = AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtGenerator.ArtSpritesRoot}/giant_statue_intact.png");
            Sprite statueHeadless = AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtGenerator.ArtSpritesRoot}/giant_statue_headless.png");
            Sprite statueAuraSpr = AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtGenerator.ArtSpritesRoot}/statue_aura.png");
            Sprite statueHead = AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtGenerator.ArtSpritesRoot}/statue_head.png");
            Sprite godRaySpr = AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtGenerator.ArtSpritesRoot}/god_ray.png");
            Sprite vfxSparkSpr = AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtGenerator.ArtSpritesRoot}/vfx_spark.png");
            Sprite vfxSmokeSpr = AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtGenerator.ArtSpritesRoot}/vfx_smoke.png");
            Sprite vfxRingSpr = AssetDatabase.LoadAssetAtPath<Sprite>($"{PixelArtGenerator.ArtSpritesRoot}/vfx_ring.png");
            RuntimeAnimatorController playerAnim = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{PixelArtGenerator.AnimRoot}/PlayerAnimator.controller");

            AudioClip sfxJump = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_jump.wav");
            AudioClip sfxDash = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_dash.wav");
            AudioClip sfxAttack = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_attack.wav");
            AudioClip sfxPogo = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_pogo.wav");
            AudioClip sfxBell = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_bell.wav");
            AudioClip sfxTether = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_tether.wav");
            AudioClip sfxHurt = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_hurt.wav");
            AudioClip sfxThief = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_thief_steal.wav");
            AudioClip sfxShrine = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_shrine.wav");
            AudioClip sfxGate = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_gate_open.wav");
            AudioClip sfxCrack = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_bell_crack.wav");
            AudioClip sfxDeflect = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_deflect.wav");
            AudioClip sfxCrystal = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_crystal_shatter.wav");
            AudioClip sfxBossRoar = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_boss_roar.wav");
            AudioClip sfxBossDefeat = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_boss_defeat.wav");
            AudioClip sfxPhantom = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PixelArtGenerator.AudioRoot}/sfx_phantom_solid.wav");

            Material litMat = GetOrCreateSpriteMaterial("Assets/_Project/Art/SpriteLit2D.mat", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            Material unlitMat = GetOrCreateSpriteMaterial("Assets/_Project/Art/SpriteUnlit2D.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            Material softParticleMat = GetOrCreateSoftParticleMaterial("Assets/_Project/Art/SoftParticle2D.mat", vfxSmokeSpr != null ? vfxSmokeSpr.texture : null);
            PhysicsMaterial2D frictionlessMat = GetOrCreateFrictionlessMaterial();

            // -----------------------------------------------------------------
            // 1. CAMERA & 2D URP PIXEL PERFECT SETUP
            // -----------------------------------------------------------------
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 3.6f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#1A1421");
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            camObj.AddComponent<AudioListener>();
            UniversalAdditionalCameraData uac = camObj.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            uac.antialiasing = AntialiasingMode.None;

            PixelPerfectCamera ppc = camObj.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 64;
            ppc.refResolutionX = 1280;
            ppc.refResolutionY = 720;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;

            CameraFollow camFollow = camObj.AddComponent<CameraFollow>();
            camFollow.pixelPerfectCamera = ppc;
            camFollow.baseRefWidth = 1280;
            camFollow.baseRefHeight = 720;
            camFollow.offset = new Vector2(0f, 1.8f);
            camFollow.smoothTime = 0.14f;
            camFollow.lookAheadDistance = 1.4f;
            camFollow.useBounds = true;
            camFollow.minBounds = new Vector2(-4.5f, 3.0f);
            camFollow.maxBounds = new Vector2(4.5f, 4.4f);

            // Screen-wide biome-reactive Blasphemous atmospheric particles (drifting ash, rising sacred embers, soft mist)
            GothicAtmosphereFX atmoFx = camObj.AddComponent<GothicAtmosphereFX>();
            atmoFx.masterIntensity = 1.0f;

            GameObject hitStopObj = new GameObject("HitStopManager");
            hitStopObj.AddComponent<HitStopManager>();
            VfxAssetBinder vfxBinder = hitStopObj.AddComponent<VfxAssetBinder>();
            vfxBinder.sparkSprite = vfxSparkSpr;
            vfxBinder.smokeSprite = vfxSmokeSpr;
            vfxBinder.ringSprite = vfxRingSpr;
            if (enemiesV2Sprites.TryGetValue("vfx_exclaim_alert", out Sprite exclSpr)) vfxBinder.exclaimSprite = exclSpr;
            if (enemiesV2Sprites.TryGetValue("gem_amber", out Sprite gAmb)) vfxBinder.gemAmberSprite = gAmb;
            if (enemiesV2Sprites.TryGetValue("gem_ruby", out Sprite gRub)) vfxBinder.gemRubySprite = gRub;
            if (enemiesV2Sprites.TryGetValue("gem_sapphire", out Sprite gSap)) vfxBinder.gemSapphireSprite = gSap;
            if (enemiesV2Sprites.TryGetValue("vfx_slash_0", out Sprite sv0)) vfxBinder.slashVfx0 = sv0;
            if (enemiesV2Sprites.TryGetValue("vfx_slash_1", out Sprite sv1)) vfxBinder.slashVfx1 = sv1;
            if (enemiesV2Sprites.TryGetValue("vfx_slash_2", out Sprite sv2)) vfxBinder.slashVfx2 = sv2;
            if (enemiesV2Sprites.TryGetValue("vfx_lance_thrust", out Sprite lVfx)) vfxBinder.lanceVfx = lVfx;

            // -----------------------------------------------------------------
            // 2. 2D URP GLOBAL LIGHTING + CINEMATIC POST-PROCESSING VOLUME (BLOOM + ACES + VIGNETTE!)
            // -----------------------------------------------------------------
            GameObject globalLightObj = new GameObject("Global Light 2D");
            Light2D globalLight = globalLightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = Hex("#FFE6BA");
            globalLight.intensity = 0.94f;
            camFollow.globalLight = globalLight;

            CreateGothicPostProcessVolume();

            // -----------------------------------------------------------------
            // 3. ZERO-GAP 4-LAYER HAND-PAINTED GOTHIC PARALLAX BACKGROUND
            // -----------------------------------------------------------------
            GameObject parallaxRoot = new GameObject("ParallaxBackground_4Layers");
            CreateParallaxLayer(parallaxRoot.transform, "Parallax_0_Sky", parallaxSprites["parallax_sky"], camObj.transform,
                factorX: 0.04f, baseY: 3.6f, sortingOrder: -35, mat: unlitMat,
                lockToCameraY: true, verticalFollowWeight: 1.0f, verticalOffset: 0f, scale: 1.48f);
            CreateParallaxLayer(parallaxRoot.transform, "Parallax_1_Mountains", parallaxSprites["parallax_mountains"], camObj.transform,
                factorX: 0.14f, baseY: 3.6f, sortingOrder: -30, mat: litMat,
                lockToCameraY: false, verticalFollowWeight: 0.94f, verticalOffset: -0.35f, scale: 1.38f);
            CreateParallaxLayer(parallaxRoot.transform, "Parallax_2_CathedralRuins", parallaxSprites["parallax_ruins"], camObj.transform,
                factorX: 0.28f, baseY: 3.6f, sortingOrder: -25, mat: litMat,
                lockToCameraY: false, verticalFollowWeight: 0.88f, verticalOffset: -0.95f, scale: 1.34f);
            CreateParallaxLayer(parallaxRoot.transform, "Parallax_3_ValleyMistHills", parallaxSprites["parallax_trees"], camObj.transform,
                factorX: 0.44f, baseY: 3.6f, sortingOrder: -20, mat: litMat,
                lockToCameraY: false, verticalFollowWeight: 0.82f, verticalOffset: -1.45f, scale: 1.30f);

            // -----------------------------------------------------------------
            // 4. TILEMAPS (CALM BG WALLS + DECOR + HIGH-CONTRAST GROUND)
            // -----------------------------------------------------------------
            GameObject gridObj = new GameObject("LevelGrid");
            gridObj.AddComponent<Grid>().cellSize = Vector3.one;

            GameObject bgWallObj = new GameObject("BackgroundWallTilemap");
            bgWallObj.transform.SetParent(gridObj.transform);
            Tilemap bgWallMap = bgWallObj.AddComponent<Tilemap>();
            TilemapRenderer bgWallRend = bgWallObj.AddComponent<TilemapRenderer>();
            bgWallRend.material = litMat;
            bgWallRend.sortingOrder = -6;

            GameObject decorObj = new GameObject("DecorTilemap");
            decorObj.transform.SetParent(gridObj.transform);
            Tilemap decorMap = decorObj.AddComponent<Tilemap>();
            TilemapRenderer decorRend = decorObj.AddComponent<TilemapRenderer>();
            decorRend.material = litMat;
            decorRend.sortingOrder = -3;

            GameObject groundObj = new GameObject("GroundTilemap");
            groundObj.layer = LayerGround;
            groundObj.transform.SetParent(gridObj.transform);
            Tilemap groundMap = groundObj.AddComponent<Tilemap>();
            TilemapRenderer groundRend = groundObj.AddComponent<TilemapRenderer>();
            groundRend.material = litMat;
            groundRend.sortingOrder = 0;

            Rigidbody2D groundRb = groundObj.AddComponent<Rigidbody2D>();
            groundRb.bodyType = RigidbodyType2D.Static;
            TilemapCollider2D tileCol = groundObj.AddComponent<TilemapCollider2D>();
            tileCol.compositeOperation = Collider2D.CompositeOperation.Merge;
            CompositeCollider2D compCol = groundObj.AddComponent<CompositeCollider2D>();
            compCol.geometryType = CompositeCollider2D.GeometryType.Polygons;
            compCol.sharedMaterial = frictionlessMat;

            // Tilemap geometry for Room 0 + all 15 brand-new Shovel Knight campaign rooms is painted
            // inside ShovelCampaignBuilder.BuildBrandNewCampaign() below!

            // -----------------------------------------------------------------
            // 5. ROOM 0: VILLAGE PLAZA, 80x112 STATUE, AURA, CENSERS & CUTSCENE
            // -----------------------------------------------------------------
            GameObject villageRoot = new GameObject("Room0_VillageAndCutscene");

            CreateSimpleSprite(villageRoot.transform, "Cottage_Left", fxSprites["village_hut"], new Vector3(-11.0f, -0.14f, 0f), -4, litMat);
            CreateSimpleSprite(villageRoot.transform, "Cottage_Mid", fxSprites["village_hut"], new Vector3(-6.8f, -0.14f, 0f), -4, litMat, flipX: true);
            CreateSimpleSprite(villageRoot.transform, "Cottage_Right", fxSprites["village_hut"], new Vector3(7.6f, -0.14f, 0f), -4, litMat);

            // Monumental Ancestor Statue seated firmly on stone pedestal + Golden Protection Aura
            GameObject statueObj = new GameObject("GiantAncestorStatue");
            statueObj.transform.SetParent(villageRoot.transform);
            statueObj.transform.position = new Vector3(0f, -0.12f, 0f);
            SpriteRenderer statueSr = statueObj.AddComponent<SpriteRenderer>();
            statueSr.sprite = statueIntact;
            statueSr.material = litMat;
            statueSr.sortingOrder = -1;

            GameObject auraObj = new GameObject("StatueGoldenAura");
            auraObj.transform.SetParent(statueObj.transform);
            auraObj.transform.localPosition = new Vector3(0f, 6.2f, 0f);
            SpriteRenderer auraSr = auraObj.AddComponent<SpriteRenderer>();
            auraSr.sprite = statueAuraSpr;
            auraSr.material = unlitMat;
            auraSr.sortingOrder = -2;
            Light2D auraLight = AddPointLight(auraObj.transform, "StatueAuraLight", Vector3.zero, Hex("#FFE07A"), 2.1f, 0.8f, 9.0f);

            ParticleSystem statueDustPs = CreateStatueNeckDustParticles(statueObj.transform, new Vector3(0f, 5.45f, 0f), softParticleMat);

            // Extinguishable Village Ritual Censers (all go dark the instant the statue's head is stolen!)
            AmbientTorch[] villageCensers =
            {
                CreateCenser(villageRoot.transform, "VillageCenser_0", new Vector3(-8.4f, 0f, 0f), fxSprites, litMat),
                CreateCenser(villageRoot.transform, "VillageCenser_1", new Vector3(-3.8f, 0f, 0f), fxSprites, litMat),
                CreateCenser(villageRoot.transform, "VillageCenser_2", new Vector3(3.8f, 0f, 0f), fxSprites, litMat),
                CreateCenser(villageRoot.transform, "VillageCenser_3", new Vector3(10.5f, 0f, 0f), fxSprites, litMat)
            };

            // Villagers (Standing -> Kneeling firmly on the stone walkway!)
            GameObject elderObj = CreateSimpleSprite(villageRoot.transform, "Villager_Elder", villagerSprites["villager_elder_normal"], new Vector3(-3.0f, -0.14f, 0f), 4, litMat);
            GameObject youngObj = CreateSimpleSprite(villageRoot.transform, "Villager_Young", villagerSprites["villager_young_normal"], new Vector3(3.1f, -0.14f, 0f), 4, litMat, flipX: true);

            // Shadow Thief carrying the glowing Stolen Statue Head
            GameObject thiefObj = new GameObject("ShadowThief");
            thiefObj.transform.SetParent(villageRoot.transform);
            thiefObj.transform.position = new Vector3(11f, 9f, 0f);
            SpriteRenderer thiefSr = thiefObj.AddComponent<SpriteRenderer>();
            thiefSr.sprite = thiefSprites["shadow_thief_0"];
            thiefSr.material = unlitMat;
            thiefSr.sortingOrder = 15;
            AddPointLight(thiefObj.transform, "ThiefVoidLight", Vector3.zero, Hex("#8E4CE0"), 1.25f, 0.2f, 2.8f);

            GameObject carriedHeadObj = new GameObject("CarriedStatueHead");
            carriedHeadObj.transform.SetParent(thiefObj.transform);
            carriedHeadObj.transform.localPosition = new Vector3(-0.35f, 0.28f, 0f);
            SpriteRenderer carriedHeadSr = carriedHeadObj.AddComponent<SpriteRenderer>();
            carriedHeadSr.sprite = statueHead;
            carriedHeadSr.material = litMat;
            carriedHeadSr.sortingOrder = 16;
            carriedHeadSr.enabled = false;
            Light2D stolenHeadLight = AddPointLight(carriedHeadObj.transform, "StolenHeadGlow", Vector3.zero, Hex("#FFE07A"), 1.6f, 0.2f, 3.2f);
            stolenHeadLight.enabled = false;
            thiefObj.SetActive(false);

            // -----------------------------------------------------------------
            // 6. BLASPHEMOUS ATMOSPHERE (VILLAGE GOD RAY, CANDLES & SWAYING GRASS)
            // -----------------------------------------------------------------
            GameObject atmoRoot = new GameObject("BlasphemousAtmosphere");
            CreateGodRayWithDust(atmoRoot.transform, "GodRay_Village", new Vector3(-0.5f, 9.5f, 0f), godRaySpr, unlitMat, softParticleMat);

            Vector3[] candlePos = { new Vector3(-1.8f, 0f, 0f), new Vector3(1.8f, 0f, 0f) };
            for (int i = 0; i < candlePos.Length; i++)
            {
                GameObject cd = CreateSimpleSprite(atmoRoot.transform, $"Candles_{i}", fxSprites["candles"], candlePos[i], 3, litMat);
                AddPointLight(cd.transform, "CandleGlow", new Vector3(0f, 0.55f, 0f), Hex("#FFBF66"), 0.75f, 0.1f, 2.0f);
            }

            Vector3[] grassPos = { new Vector3(-9.5f, 0f, 0f), new Vector3(6.2f, 0f, 0f), new Vector3(16.0f, 0f, 0f) };
            for (int i = 0; i < grassPos.Length; i++)
                CreateSwayingGrass(atmoRoot.transform, $"Grass_{i}", grassPos[i], grassSprites["grass_upright"], grassSprites["grass_left"], grassSprites["grass_right"], litMat);

            // Discrete Shovel Knight / Celeste-style Room Camera Bounds root
            GameObject roomsRoot = new GameObject("CameraRooms");

            // -----------------------------------------------------------------
            // 8. BLASPHEMOUS TRAVELER (EXACT y=0 BOOT GROUNDING!)
            // -----------------------------------------------------------------
            GameObject playerObj = new GameObject("Player_Traveler");
            playerObj.tag = "Player";
            playerObj.layer = LayerPlayer;
            playerObj.transform.position = new Vector3(-5.5f, 0.0f, 0f);

            GameObject visualChild = new GameObject("Visual");
            visualChild.layer = LayerPlayer;
            visualChild.transform.SetParent(playerObj.transform);
            // Plant BOTH boots solidly ON the mossy stone walkway surface (eliminating collider contact offset & 3/4 bevel lip gap!)
            visualChild.transform.localPosition = new Vector3(0f, -0.16f, 0f);

            SpriteRenderer playerSr = visualChild.AddComponent<SpriteRenderer>();
            playerSr.sprite = playerSprites["player_idle_0"];
            playerSr.material = litMat;
            playerSr.sortingOrder = 10;

            Animator playerAnimator = visualChild.AddComponent<Animator>();
            playerAnimator.runtimeAnimatorController = playerAnim;

            Rigidbody2D playerRb = playerObj.AddComponent<Rigidbody2D>();
            playerRb.bodyType = RigidbodyType2D.Dynamic;
            playerRb.gravityScale = 3.0f;
            playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            playerRb.interpolation = RigidbodyInterpolation2D.Interpolate;
            playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;

            BoxCollider2D playerCol = playerObj.AddComponent<BoxCollider2D>();
            playerCol.size = new Vector2(0.64f, 1.95f);
            playerCol.offset = new Vector2(0f, 0.975f);
            playerCol.sharedMaterial = frictionlessMat;

            AudioSource playerAudio = playerObj.AddComponent<AudioSource>();
            playerAudio.playOnAwake = false;
            playerAudio.spatialBlend = 0f;

            // Warm golden sanctuary halo around the Pilgrim (crisp readability, ZERO volumetric whiteout!)
            Light2D staffLight = AddPointLight(playerObj.transform, "StaffBellLight", new Vector3(0.45f, 1.65f, 0f), Hex("#FFE08A"), 1.35f, 0.8f, 7.2f);

            PlayerController pc = playerObj.AddComponent<PlayerController>();
            pc.groundLayer = 1 << LayerGround;
            pc.visualRoot = visualChild.transform;
            pc.spriteRenderer = playerSr;
            pc.animator = playerAnimator;
            pc.staffLight = staffLight;
            pc.audioSource = playerAudio;
            pc.jumpSfx = sfxJump;
            pc.dashSfx = sfxDash;
            pc.hurtSfx = sfxHurt;
            pc.bellCueSfx = sfxBell;
            pc.ControlsEnabled = false;

            MeleeAndPogo melee = playerObj.AddComponent<MeleeAndPogo>();
            melee.hitLayers = (1 << LayerEnemy) | (1 << LayerResonance) | (1 << LayerHazard);
            melee.horizontalOffset = 1.52f;
            melee.upOffset = 2.15f;
            melee.downOffset = -0.35f;
            melee.pogoBounceForce = 14.2f;
            melee.pogoHitStopDuration = 0.068f;
            playerObj.AddComponent<PlayerVisualPolish>();
            melee.slashSprite0 = fxSprites["slash_arc_0"];
            melee.slashSprite1 = fxSprites["slash_arc_1"];
            melee.slashSprite2 = fxSprites["slash_arc_2"];
            if (enemiesAnimSprites.TryGetValue("charged_wave_0", out Sprite cw0)) melee.chargedWaveSprite0 = cw0;
            if (enemiesAnimSprites.TryGetValue("charged_wave_1", out Sprite cw1)) melee.chargedWaveSprite1 = cw1;
            melee.attackSfx = sfxAttack;
            melee.pogoSfx = sfxPogo;
            melee.bellFinisherSfx = sfxBell;

            EchoTether tether = playerObj.AddComponent<EchoTether>();
            tether.resonanceLayer = 1 << LayerResonance;
            tether.tetherRange = 10.4f;
            tether.reticleSprite = fxSprites["reticle"];
            tether.tetherSfx = sfxTether;

            camFollow.target = playerObj.transform;
            GothicMusicManager musicMgr = camFollow.gameObject.AddComponent<GothicMusicManager>();
            musicMgr.forgeZoneStartX = 321f;

            // -----------------------------------------------------------------
            // 9. ORNATE MINIMALIST 3-HEART HUD + CINEMATIC VIGNETTE & OPENING CUTSCENE
            // -----------------------------------------------------------------
            fgEnvSprites.TryGetValue("hud_heart_frame", out Sprite heartFrameSpr);
            BuildMinimalistHUD(fxSprites["heart_full"], fxSprites["heart_empty"], heartFrameSpr, vignetteSpr);

            GameObject cutsceneObj = new GameObject("OpeningCutsceneManager");
            AudioSource cutsceneAudio = cutsceneObj.AddComponent<AudioSource>();
            cutsceneAudio.playOnAwake = false;
            cutsceneAudio.spatialBlend = 0f;

            OpeningCutsceneManager ocm = cutsceneObj.AddComponent<OpeningCutsceneManager>();
            ocm.player = pc;
            ocm.cameraFollow = camFollow;
            ocm.globalLight = globalLight;
            ocm.statueRenderer = statueSr;
            ocm.statueIntactSprite = statueIntact;
            ocm.statueHeadlessSprite = statueHeadless;
            ocm.statueAuraRenderer = auraSr;
            ocm.statueAuraLight = auraLight;
            ocm.statueMysticDust = statueDustPs;
            ocm.villageCensers = villageCensers;
            Sprite[] thiefFrames = new Sprite[8];
            for (int i = 0; i < 8; i++) thiefFrames[i] = thiefSprites[$"shadow_thief_{i}"];
            ocm.shadowThiefTransform = thiefObj.transform;
            ocm.shadowThiefRenderer = thiefSr;
            ocm.thiefFrames = thiefFrames;
            ocm.thiefFrame0 = thiefFrames[0];
            ocm.thiefFrame1 = thiefFrames[4];
            ocm.carriedHeadRenderer = carriedHeadSr;
            ocm.stolenHeadLight = stolenHeadLight;
            ocm.elderTransform = elderObj.transform;
            ocm.elderRenderer = elderObj.GetComponent<SpriteRenderer>();
            ocm.elderNormalSprite = villagerSprites["villager_elder_normal"];
            ocm.elderKneelSprite = villagerSprites["villager_elder_kneel"];
            ocm.youngVillagerTransform = youngObj.transform;
            ocm.youngVillagerRenderer = youngObj.GetComponent<SpriteRenderer>();
            ocm.youngNormalSprite = villagerSprites["villager_young_normal"];
            ocm.youngKneelSprite = villagerSprites["villager_young_kneel"];
            ocm.audioSource = cutsceneAudio;
            ocm.thiefStealSfx = sfxThief;
            ocm.bellChimeSfx = sfxBell;

            // -----------------------------------------------------------------
            // 10. BRAND-NEW SHOVEL KNIGHT + DEAD CELLS 15-ROOM CAMPAIGN + BOSS
            // -----------------------------------------------------------------
            ShovelCampaignBuilder.BuildBrandNewCampaign(new ShovelCampaignBuilder.CampaignContext
            {
                groundMap = groundMap,
                decorMap = decorMap,
                bgWallMap = bgWallMap,
                roomsRoot = roomsRoot.transform,
                atmoRoot = atmoRoot.transform,
                litMat = litMat,
                unlitMat = unlitMat,
                bellSprites = bellSprites,
                beetleSprites = beetleSprites,
                mothSprites = mothSprites,
                gateSprites = gateSprites,
                grassSprites = grassSprites,
                bannerSprites = bannerSprites,
                hintSprites = hintSprites,
                fxSprites = fxSprites,
                bgProps = bgProps,
                fgEnvSprites = fgEnvSprites,
                phase4Sprites = phase4Sprites,
                phase5Sprites = phase5Sprites,
                enemiesAnimSprites = enemiesAnimSprites,
                enemiesV2Sprites = enemiesV2Sprites,
                v7Sprites = v7Sprites,
                v8FxSprites = v8FxSprites,
                bossAnimSprites = bossAnimSprites,
                replacedProps = replacedProps,
                godRaySpr = godRaySpr,
                statueHead = statueHead,
                sfxBell = sfxBell,
                sfxGate = sfxGate,
                sfxShrine = sfxShrine,
                sfxCrack = sfxCrack,
                sfxDeflect = sfxDeflect,
                sfxCrystal = sfxCrystal,
                sfxBossRoar = sfxBossRoar,
                sfxBossDefeat = sfxBossDefeat,
                sfxPhantom = sfxPhantom,
                player = pc,
                cameraFollow = camFollow,
                globalLight = globalLight,
                statueRenderer = statueSr,
                statueIntactSprite = statueIntact,
                statueAuraRenderer = auraSr,
                statueAuraLight = auraLight,
                statueMysticDust = statueDustPs,
                villageCensers = villageCensers,
                elderRenderer = elderObj.GetComponent<SpriteRenderer>(),
                elderNormalSprite = villagerSprites["villager_elder_normal"],
                youngVillagerRenderer = youngObj.GetComponent<SpriteRenderer>(),
                youngNormalSprite = villagerSprites["villager_young_normal"]
            });

            // Bake TilemapCollider2D + CompositeCollider2D geometry before saving so MainScene.unity
            // never serializes empty m_CompositePaths (which otherwise lets the player fall through the floor).
            groundMap.CompressBounds();
            groundMap.RefreshAllTiles();
            tileCol.ProcessTilemapChanges();
            compCol.GenerateGeometry();
            Physics2D.SyncTransforms();

            string absSceneDir = Path.GetDirectoryName(Path.Combine(Path.GetDirectoryName(Application.dataPath), MainScenePath));
            if (!Directory.Exists(absSceneDir)) Directory.CreateDirectory(absSceneDir);

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            Debug.Log($"[MainSceneBuilder] Saved Full Phase 4 23-Room Campaign (Tutorial + Acts 1-3 + 3-Phase Boss + Ending Cutscene) to {MainScenePath}");
        }

        // =========================================================================
        // 4-ROOM ORGANIC TUTORIAL TILEMAP GEOMETRY
        // =========================================================================
        private static void Paint4RoomTutorialWorld(Tilemap ground, Tilemap decor, Tilemap bgWall)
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
            Tile pillarBroken = LoadTile("tile_ruin_pillar_broken");
            Tile capital = LoadTile("tile_column_capital");
            Tile hangingVines = LoadTile("tile_hanging_vines");
            Tile bgBrick = LoadTile("tile_bg_wall");
            Tile bgBrickMoss = LoadTile("tile_bg_wall_moss");
            Tile bridgeMid = LoadTile("tile_bridge_mid");
            Tile bridgeLeft = LoadTile("tile_bridge_left");
            Tile bridgeRight = LoadTile("tile_bridge_right");
            Tile slab = LoadTile("tile_stone_slab");
            Tile archTop = LoadTile("tile_arch_top");
            Tile pedestal = LoadTile("tile_pedestal");
            Tile waterTop = LoadTile("tile_water_top");
            Tile waterDeep = LoadTile("tile_water_deep");

            void FillStoneGround(int xMin, int xMax, int yTop, int yBottom = -6)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    Tile top = (x == xMin) ? grassLeft : (x == xMax ? grassRight : ((Mathf.Abs(x) % 5 == 0) ? grassVar1 : (Mathf.Abs(x) % 7 == 0 ? grassVar2 : grassMid)));
                    ground.SetTile(new Vector3Int(x, yTop, 0), top);
                    for (int y = yTop - 1; y >= yBottom; y--)
                        ground.SetTile(new Vector3Int(x, y, 0), ((x + y) % 4 == 0) ? dirtCracked : dirtStone);
                }
            }

            void FillBgMasonry(int xMin, int xMax, int yMin, int yMax)
            {
                for (int x = xMin; x <= xMax; x++)
                    for (int y = yMin; y <= yMax; y++)
                        bgWall.SetTile(new Vector3Int(x, y, 0), ((x + y) % 5 == 0) ? bgBrickMoss : bgBrick);
            }

            // Left boundary fortress wall
            for (int x = -16; x <= -14; x++)
                for (int y = -6; y <= 12; y++)
                    ground.SetTile(new Vector3Int(x, y, 0), (y % 3 == 0) ? ruinWallMoss : ruinWall);

            // =================================================================
            // ROOM 0: VILLAGE PLAZA (X = -13..18, surface Y = 0)
            // =================================================================
            FillStoneGround(-13, 18, -1);
            for (int x = -3; x <= 3; x++) ground.SetTile(new Vector3Int(x, -1, 0), pedestal);
            // Eastern Village Exit Archway (X = 12..15)
            for (int y = 0; y <= 4; y++) { decor.SetTile(new Vector3Int(12, y, 0), pillar); decor.SetTile(new Vector3Int(15, y, 0), pillar); }
            decor.SetTile(new Vector3Int(12, 4, 0), capital); decor.SetTile(new Vector3Int(15, 4, 0), capital);
            for (int x = 12; x <= 15; x++) decor.SetTile(new Vector3Int(x, 5, 0), archTop);
            decor.SetTile(new Vector3Int(13, 4, 0), hangingVines);

            // =================================================================
            // TUTORIAL ROOM 1: BROKEN STONE BRIDGES (X = 19..43)
            // =================================================================
            // Subtle calm background wall behind hint plaque at X = 16..18
            FillBgMasonry(16, 18, 0, 4);

            // Misty moat water beneath broken bridge gaps
            for (int x = 19; x <= 36; x++)
            {
                decor.SetTile(new Vector3Int(x, -4, 0), waterTop);
                for (int y = -6; y <= -5; y++) decor.SetTile(new Vector3Int(x, y, 0), waterDeep);
            }

            // Gap 1 (X=19..20, 2 tiles) -> Bridge Pier 1 (X=21..24, surface Y=0)
            ground.SetTile(new Vector3Int(21, -1, 0), bridgeLeft);
            ground.SetTile(new Vector3Int(22, -1, 0), bridgeMid);
            ground.SetTile(new Vector3Int(23, -1, 0), bridgeMid);
            ground.SetTile(new Vector3Int(24, -1, 0), bridgeRight);
            for (int y = -6; y <= -2; y++) { decor.SetTile(new Vector3Int(21, y, 0), pillar); decor.SetTile(new Vector3Int(24, y, 0), pillar); }

            // Gap 2 (X=25..27, 3 tiles) -> Elevated Bridge Pier 2 (X=28..32, surface Y=2 -> row Y=1)
            ground.SetTile(new Vector3Int(28, 1, 0), bridgeLeft);
            for (int x = 29; x <= 31; x++) ground.SetTile(new Vector3Int(x, 1, 0), bridgeMid);
            ground.SetTile(new Vector3Int(32, 1, 0), bridgeRight);
            for (int y = -6; y <= 0; y++) { decor.SetTile(new Vector3Int(28, y, 0), pillar); decor.SetTile(new Vector3Int(32, y, 0), pillar); }
            decor.SetTile(new Vector3Int(30, 2, 0), pillarBroken);

            // Gap 3 (X=33..36, 4 tiles Coyote Jump!) -> Temple Courtyard (X=37..45, surface Y=2)
            FillStoneGround(37, 45, 1);
            for (int y = 2; y <= 5; y++) decor.SetTile(new Vector3Int(38, y, 0), pillar);
            decor.SetTile(new Vector3Int(38, 6, 0), archTop); decor.SetTile(new Vector3Int(39, 6, 0), archTop);

            // =================================================================
            // TUTORIAL ROOM 2: HIGH TEMPLE BASTION (WALL JUMP CHIMNEY + DASH CHASM)
            // =================================================================
            // Floor under chimney (X=46..51, surface Y=2)
            FillStoneGround(46, 51, 1);
            // Calm background masonry inside the twin-wall bastion chimney
            FillBgMasonry(46, 51, 2, 11);

            // Left Bastion Wall (X=44..45, Y=5..13 -> leaves 3-tile entrance doorway at Y=2..4!)
            for (int x = 44; x <= 45; x++)
                for (int y = 5; y <= 13; y++)
                    ground.SetTile(new Vector3Int(x, y, 0), (y % 3 == 0) ? ruinWallMoss : ruinWall);

            // Right Bastion Wall & Summit Rampart (X=51..56, Y=2..8 -> surface Y=9!)
            for (int x = 51; x <= 56; x++)
                for (int y = -6; y <= 8; y++)
                    ground.SetTile(new Vector3Int(x, y, 0), (y == 8) ? (x == 51 ? grassLeft : (x == 56 ? grassRight : grassMid)) : ((x + y) % 4 == 0 ? ruinWallMoss : ruinWall));
            FillBgMasonry(52, 56, 9, 13);
            for (int x = 52; x <= 56; x++) decor.SetTile(new Vector3Int(x, 14, 0), archTop);

            // Wide 7-tile Dash Chasm (X=57..63) -> Landing Bastion (X=64..70, surface Y=9)
            FillStoneGround(64, 70, 8, -2);
            decor.SetTile(new Vector3Int(65, 9, 0), pillar); decor.SetTile(new Vector3Int(65, 10, 0), pillarBroken);

            // =================================================================
            // TUTORIAL ROOM 3: TRIAL OF THE BELL-DUMMIES (SPIKED PIT + POGO CHAIN)
            // =================================================================
            // Departure Ledge (X=71..75, surface Y=9)
            FillStoneGround(71, 75, 8, -2);
            FillBgMasonry(71, 75, 9, 13);
            for (int x = 71; x <= 75; x++) decor.SetTile(new Vector3Int(x, 14, 0), archTop);

            // Sunken Spiked Ritual Pit Floor (X=76..90, surface Y=8 -> row Y=7)
            FillStoneGround(76, 90, 7, -2);
            // Gothic ceiling beam supporting the hanging Training Bell-Dummies at Y=14
            for (int x = 76; x <= 90; x++)
            {
                decor.SetTile(new Vector3Int(x, 14, 0), archTop);
                if (x == 78 || x == 85 || x == 89) decor.SetTile(new Vector3Int(x, 13, 0), hangingVines);
            }

            // Far Monastery Landing (X=91..98, surface Y=9)
            FillStoneGround(91, 98, 8, -2);
            FillBgMasonry(93, 97, 9, 13);
            for (int x = 93; x <= 97; x++) decor.SetTile(new Vector3Int(x, 14, 0), archTop);

            // =================================================================
            // TUTORIAL ROOM 4: ECHO TETHER, RESONANCE GATE & ACT 1 GRAND PORTAL
            // =================================================================
            // Departure Cliff (X=99..103, surface Y=9)
            FillStoneGround(99, 103, 8, -2);
            FillBgMasonry(99, 103, 9, 13);

            // Deep 12-tile Abyss (X=104..115) with overhead vaulted arch holding Resonance Bell at (109.5, 13.8)
            for (int x = 107; x <= 112; x++) decor.SetTile(new Vector3Int(x, 14, 0), archTop);
            for (int y = 15; y <= 18; y++) decor.SetTile(new Vector3Int(109, y, 0), pillar);
            decor.SetTile(new Vector3Int(107, 13, 0), hangingVines);
            decor.SetTile(new Vector3Int(112, 13, 0), hangingVines);

            // Far Sanctuary Cliff & Sealed Resonance Gatehouse (X=116..134, surface Y=10 -> row Y=9)
            FillStoneGround(116, 134, 9, -2);
            // Solid Temple Gatehouse Roof above ResonanceGate (X=116..119, Y=14..18) so player MUST open the gate!
            for (int x = 116; x <= 119; x++)
                for (int y = 14; y <= 18; y++)
                    ground.SetTile(new Vector3Int(x, y, 0), (y == 14 && x == 117) ? runeWall : ((x + y) % 3 == 0 ? ruinWallMoss : ruinWall));
            FillBgMasonry(116, 119, 10, 13);

            // Act 1 Grand Sanctuary Courtyard (X=120..134) — opens seamlessly into Act 1 Room 1.1!
            for (int x = 124; x <= 129; x++) ground.SetTile(new Vector3Int(x, 9, 0), pedestal);
            for (int x = 121; x <= 132; x++) decor.SetTile(new Vector3Int(x, 15, 0), archTop);
            for (int y = 10; y <= 14; y++) { decor.SetTile(new Vector3Int(121, y, 0), pillar); decor.SetTile(new Vector3Int(132, y, 0), pillar); }
        }

        // =========================================================================
        // OBJECT FACTORIES
        // =========================================================================
        private static void CreateParallaxLayer(Transform parent, string name, Sprite sprite, Transform camTf,
            float factorX, float baseY, int sortingOrder, Material mat,
            bool lockToCameraY, float verticalFollowWeight, float verticalOffset, float scale)
        {
            GameObject layerObj = new GameObject(name);
            layerObj.transform.SetParent(parent);
            layerObj.transform.position = new Vector3(0f, baseY + verticalOffset, 0f);

            // Slight 0.06-unit overlap between adjacent tiles eliminates any 1px sub-pixel seam!
            float scaledTileWidth = 20f * scale - 0.06f;

            ParallaxLayer pl = layerObj.AddComponent<ParallaxLayer>();
            pl.cameraTransform = camTf;
            pl.parallaxFactorX = factorX;
            pl.tileWidth = scaledTileWidth;
            pl.baseY = baseY;
            pl.lockToCameraY = lockToCameraY;
            pl.verticalFollowWeight = verticalFollowWeight;
            pl.verticalOffsetFromCamera = verticalOffset;

            // 5 horizontal seamless tiles (-2..+2) -> ZERO black gap even during max zoom-out or screen shake!
            for (int i = -2; i <= 2; i++)
            {
                GameObject tile = new GameObject($"{name}_{i + 2}");
                tile.transform.SetParent(layerObj.transform);
                tile.transform.localPosition = new Vector3(i * scaledTileWidth, 0f, 0f);
                tile.transform.localScale = Vector3.one * scale;
                SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.material = mat;
                sr.sortingOrder = sortingOrder;
            }
        }

        private static void PopulateDiverseGothicBackdrops(Transform parent, Dictionary<string, Sprite> bgProps, Material litMat)
        {
            if (bgProps == null || bgProps.Count == 0) return;

            void PlaceBg(string label, string key, Vector3 pos, int order, float scale = 1f, bool flipX = false)
            {
                if (!bgProps.TryGetValue(key, out Sprite spr) || spr == null) return;
                GameObject go = CreateSimpleSprite(parent, label, spr, pos, order, litMat, flipX);
                go.transform.localScale = Vector3.one * scale;
            }

            // ROOM 0 (Village Plaza): Monastery colonnades, ancient monoliths & eastern gatehouse buttress
            PlaceBg("BG_R0_Colonnade_L", "bg_colonnade", new Vector3(-12.5f, -0.18f, 0f), -8, 1.05f);
            PlaceBg("BG_R0_Monolith_L", "bg_monolith", new Vector3(-8.8f, -0.16f, 0f), -7, 0.92f);
            PlaceBg("BG_R0_Monolith_R", "bg_monolith", new Vector3(5.3f, -0.16f, 0f), -7, 0.95f, true);
            PlaceBg("BG_R0_Colonnade_R", "bg_colonnade", new Vector3(10.8f, -0.18f, 0f), -8, 1.05f, true);
            PlaceBg("BG_R0_Buttress_Exit", "bg_buttress", new Vector3(16.6f, -0.18f, 0f), -7, 1.05f);

            // ROOM 1 (Broken Stone Bridges): Ruined viaduct colonnades rising from the misty moat & carved monoliths
            PlaceBg("BG_R1_Colonnade_Moat1", "bg_colonnade", new Vector3(20.2f, -3.6f, 0f), -9, 1.15f);
            PlaceBg("BG_R1_Monolith_Pier1", "bg_monolith", new Vector3(22.4f, -0.15f, 0f), -6, 0.85f);
            PlaceBg("BG_R1_Buttress_Moat2", "bg_buttress", new Vector3(26.4f, -3.2f, 0f), -9, 1.18f);
            PlaceBg("BG_R1_Colonnade_Pier2", "bg_colonnade", new Vector3(30.2f, 1.85f, 0f), -8, 0.95f, true);
            PlaceBg("BG_R1_Colonnade_Moat3", "bg_colonnade", new Vector3(34.8f, -3.2f, 0f), -9, 1.15f);
            PlaceBg("BG_R1_GothicWin_Court", "bg_gothic_window", new Vector3(41.2f, 1.85f, 0f), -8, 1.02f);
            PlaceBg("BG_R1_Chains_Arch", "bg_chains", new Vector3(38.8f, 6.2f, 0f), -5, 0.85f);

            // ROOM 2 (High Temple Bastion Climb & Dash Chasm): Tall cathedral windows, hanging chains & summit colonnade
            PlaceBg("BG_R2_GothicWin_Low", "bg_gothic_window", new Vector3(48.2f, 2.0f, 0f), -7, 1.08f);
            PlaceBg("BG_R2_GothicWin_High", "bg_gothic_window", new Vector3(48.2f, 6.6f, 0f), -7, 1.08f);
            PlaceBg("BG_R2_Chains_Shaft", "bg_chains", new Vector3(47.4f, 12.2f, 0f), -5, 0.95f);
            PlaceBg("BG_R2_Chains_Summit", "bg_chains", new Vector3(54.2f, 14.2f, 0f), -5, 0.88f, true);
            PlaceBg("BG_R2_Colonnade_Chasm", "bg_colonnade", new Vector3(60.0f, 4.4f, 0f), -9, 1.25f);
            PlaceBg("BG_R2_Buttress_Landing", "bg_buttress", new Vector3(67.8f, 8.85f, 0f), -8, 1.05f);
            PlaceBg("BG_R2_Monolith_Landing", "bg_monolith", new Vector3(70.0f, 8.85f, 0f), -7, 0.88f, true);

            // ROOM 3 (Trial of the Bell-Dummies): Full cathedral cloister arcade behind the entire spiked pit!
            PlaceBg("BG_R3_GothicWin_Start", "bg_gothic_window", new Vector3(73.2f, 8.85f, 0f), -7, 1.02f);
            PlaceBg("BG_R3_Colonnade_1", "bg_colonnade", new Vector3(78.2f, 7.85f, 0f), -8, 1.12f);
            PlaceBg("BG_R3_GothicWin_Mid", "bg_gothic_window", new Vector3(83.2f, 7.85f, 0f), -8, 1.14f);
            PlaceBg("BG_R3_Colonnade_2", "bg_colonnade", new Vector3(88.2f, 7.85f, 0f), -8, 1.12f, true);
            PlaceBg("BG_R3_Chains_1", "bg_chains", new Vector3(76.8f, 14.1f, 0f), -5, 0.90f);
            PlaceBg("BG_R3_Chains_2", "bg_chains", new Vector3(81.2f, 14.1f, 0f), -5, 0.85f, true);
            PlaceBg("BG_R3_Chains_3", "bg_chains", new Vector3(85.8f, 14.1f, 0f), -5, 0.92f);
            PlaceBg("BG_R3_Chains_4", "bg_chains", new Vector3(89.6f, 14.1f, 0f), -5, 0.82f, true);
            PlaceBg("BG_R3_Buttress_End", "bg_buttress", new Vector3(95.0f, 8.85f, 0f), -7, 1.05f);

            // ROOM 4 (Echo Tether Abyss, Sealed Gatehouse & Act 1 Grand Sanctuary!)
            PlaceBg("BG_R4_Monolith_Cliff", "bg_monolith", new Vector3(101.0f, 8.85f, 0f), -7, 0.95f);
            PlaceBg("BG_R4_Colonnade_AbyssL", "bg_colonnade", new Vector3(106.5f, 5.2f, 0f), -9, 1.25f);
            PlaceBg("BG_R4_Colonnade_AbyssR", "bg_colonnade", new Vector3(112.5f, 5.2f, 0f), -9, 1.25f, true);
            PlaceBg("BG_R4_Chains_BellL", "bg_chains", new Vector3(107.6f, 14.2f, 0f), -5, 0.95f);
            PlaceBg("BG_R4_Chains_BellR", "bg_chains", new Vector3(111.4f, 14.2f, 0f), -5, 0.95f, true);
            PlaceBg("BG_R4_Buttress_SanctL", "bg_buttress", new Vector3(122.4f, 9.85f, 0f), -8, 1.14f);
            PlaceBg("BG_R4_Buttress_SanctR", "bg_buttress", new Vector3(130.6f, 9.85f, 0f), -8, 1.14f, true);
            PlaceBg("BG_R4_Colonnade_SanctBack", "bg_colonnade", new Vector3(126.5f, 9.85f, 0f), -9, 1.22f);
            PlaceBg("BG_R4_Chains_SanctL", "bg_chains", new Vector3(123.6f, 15.2f, 0f), -5, 0.88f);
            PlaceBg("BG_R4_Chains_SanctR", "bg_chains", new Vector3(129.4f, 15.2f, 0f), -5, 0.88f, true);
        }

        private static GameObject CreateSimpleSprite(Transform parent, string name, Sprite sprite, Vector3 pos, int sortingOrder, Material mat, bool flipX = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.material = mat;
            sr.sortingOrder = sortingOrder;
            sr.flipX = flipX;
            return go;
        }

        private static AmbientTorch CreateCenser(Transform parent, string name, Vector3 pos, Dictionary<string, Sprite> fxSprites, Material mat)
        {
            GameObject go = CreateSimpleSprite(parent, name, fxSprites["censer_lit_0"], pos, 2, mat);
            Light2D light = AddPointLight(go.transform, "CenserLight", new Vector3(0f, 1.15f, 0f), Hex("#FFAA4A"), 1.45f, 0.25f, 3.8f);
            AmbientTorch torch = go.AddComponent<AmbientTorch>();
            torch.frame0 = fxSprites["censer_lit_0"];
            torch.frame1 = fxSprites["censer_lit_1"];
            torch.unlitSprite = fxSprites["censer_unlit"];
            torch.spriteRenderer = go.GetComponent<SpriteRenderer>();
            torch.flameLight = light;
            torch.baseIntensity = 1.45f;
            return torch;
        }

        private static void CreateRitualBanner(Transform parent, string name, Vector3 pos, Sprite[] frames, Material mat)
        {
            GameObject go = CreateSimpleSprite(parent, name, frames[0], pos, -2, mat);
            SwayingBanner sb = go.AddComponent<SwayingBanner>();
            sb.frames = frames;
            sb.spriteRenderer = go.GetComponent<SpriteRenderer>();
            sb.frameRate = 7.5f;
        }

        private static void CreateGodRayWithDust(Transform parent, string name, Vector3 pos, Sprite raySpr, Material unlitMat, Material softParticleMat)
        {
            GameObject go = CreateSimpleSprite(parent, name, raySpr, pos, 16, unlitMat);
            go.transform.localScale = new Vector3(1.4f, 1.35f, 1f);

            // Soft luminous dust motes floating inside the god ray (ALL 3 velocity axes use TwoConstants!)
            GameObject dustObj = new GameObject($"{name}_Dust");
            dustObj.transform.SetParent(go.transform);
            dustObj.transform.localPosition = new Vector3(0.4f, -4.0f, 0f);

            ParticleSystem ps = dustObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.78f, 0.55f), new Color(1f, 0.88f, 0.62f, 0.30f));
            main.maxParticles = 16;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.rateOverTime = 2.4f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.8f, 6.0f, 0.5f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.08f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.14f, 0.04f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.85f, 0.75f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.material = softParticleMat;
            rend.sortingOrder = 17;
        }

        private static ParticleSystem CreateStatueNeckDustParticles(Transform parent, Vector3 localPos, Material softParticleMat)
        {
            GameObject go = new GameObject("StatueMysticNeckDust");
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startColor = new ParticleSystem.MinMaxGradient(Hex("#B8B4C2"), Hex("#7D6899"));
            main.gravityModifier = 0.16f;
            main.maxParticles = 28;

            var emission = ps.emission;
            emission.rateOverTime = 7f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.95f, 0.15f, 0.1f);

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.2f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.material = softParticleMat;
            rend.sortingOrder = 2;
            return ps;
        }

        private static void CreateStoneHint(Transform parent, string name, Vector3 pos, Sprite hintSpr, Material unlitMat)
        {
            GameObject go = CreateSimpleSprite(parent, name, hintSpr, pos, -1, unlitMat);
            DiegeticStoneHint hint = go.AddComponent<DiegeticStoneHint>();
            hint.spriteRenderer = go.GetComponent<SpriteRenderer>();
            hint.revealRadius = 6.0f;
        }

        private static void CreateRoomBounds(Transform parent, string name, Vector3 center, Vector2 size, Vector2 minCam, Vector2 maxCam, bool setCheckpoint, Vector3 spawnPoint)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = center;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;

            CameraRoomBounds room = go.AddComponent<CameraRoomBounds>();
            room.roomName = name;
            room.minCameraBounds = minCam;
            room.maxCameraBounds = maxCam;
            room.boundsBlendSpeed = 7.5f;
            room.updateCheckpointOnEnter = setCheckpoint;
            room.roomSpawnPoint = spawnPoint;
        }

        private static void CreateTrainingDummy(Transform parent, string name, Vector3 pos, Sprite c, Sprite l, Sprite r, Material mat, AudioClip chimeSfx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy;
            go.transform.SetParent(parent);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = c;
            sr.material = mat;
            sr.sortingOrder = 8;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.82f;
            col.offset = new Vector2(0f, -0.4f);

            AudioSource audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            Light2D light = AddPointLight(go.transform, "DummyLight", new Vector3(0f, -0.35f, 0f), Hex("#FFD86B"), 1.05f, 0.2f, 2.8f);

            TrainingBellDummy dummy = go.AddComponent<TrainingBellDummy>();
            dummy.frameCenter = c;
            dummy.frameLeft = l;
            dummy.frameRight = r;
            dummy.spriteRenderer = sr;
            dummy.dummyLight = light;
            dummy.audioSource = audio;
            dummy.chimeSfx = chimeSfx;
        }

        private static void CreateBeetleEnemy(Transform parent, string name, Vector3 pos, float minX, float maxX, Sprite[] walkFrames, Sprite[] reactFrames, Material mat)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy;
            go.transform.SetParent(parent);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = walkFrames[0];
            sr.material = mat;
            sr.sortingOrder = 8;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.25f, 1.05f);
            col.offset = new Vector2(0f, 0.52f);

            BeetleEnemy beetle = go.AddComponent<BeetleEnemy>();
            beetle.patrolMinX = minX;
            beetle.patrolMaxX = maxX;
            beetle.moveSpeed = 1.9f;
            beetle.walkFrames = walkFrames;
            beetle.shellReactFrames = reactFrames;
            beetle.spriteRenderer = sr;
            beetle.playerLayer = 1 << LayerPlayer;
            beetle.groundLayer = 1 << LayerGround;
        }

        private static void CreateLanternMoth(Transform parent, string name, Vector3 pos, Sprite[] wingFrames, Material mat)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerEnemy;
            go.transform.SetParent(parent);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = wingFrames[0];
            sr.material = mat;
            sr.sortingOrder = 9;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.78f;

            Light2D light = AddPointLight(go.transform, "MothLanternLight", new Vector3(0f, -0.25f, 0f), Hex("#FFD966"), 1.4f, 0.25f, 3.2f);
            LanternMoth moth = go.AddComponent<LanternMoth>();
            moth.wingFrames = wingFrames;
            moth.spriteRenderer = sr;
            moth.lanternLight = light;
        }

        private static void CreateResonanceBell(Transform parent, string name, Vector3 pos, Sprite center, Sprite left, Sprite right, Material mat, AudioClip bellSfx, float resonanceRadius)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerResonance;
            go.transform.SetParent(parent);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = center;
            sr.material = mat;
            sr.sortingOrder = 6;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;
            col.offset = new Vector2(0f, -0.45f);

            AudioSource audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            Light2D bellLight = AddPointLight(go.transform, "BellGlow", new Vector3(0f, -0.45f, 0f), Hex("#FFD859"), 1.55f, 0.35f, 4.0f);

            ResonanceBell bell = go.AddComponent<ResonanceBell>();
            bell.frameCenter = center;
            bell.frameLeft = left;
            bell.frameRight = right;
            bell.spriteRenderer = sr;
            bell.bellLight = bellLight;
            bell.audioSource = audio;
            bell.bellChimeSfx = bellSfx;
            bell.resonanceRadius = resonanceRadius;
            bell.anchorOffset = new Vector3(0f, -0.45f, 0f);
        }

        private static void CreateResonanceGate(Transform parent, string name, Vector3 pos, Sprite lockedSpr, Sprite unlockedSpr, Material mat, AudioClip gateSfx)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerGround;
            go.transform.SetParent(parent);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = lockedSpr;
            sr.material = mat;
            sr.sortingOrder = 4;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(1.35f, 4.0f);
            col.offset = new Vector2(0f, 2.0f);

            AudioSource audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            Light2D emblemLight = AddPointLight(go.transform, "GateEmblemLight", new Vector3(0f, 2.0f, 0f), Hex("#FFD859"), 1.35f, 0.2f, 3.0f);

            ResonanceGate gate = go.AddComponent<ResonanceGate>();
            gate.lockedSprite = lockedSpr;
            gate.unlockedSprite = unlockedSpr;
            gate.spriteRenderer = sr;
            gate.emblemLight = emblemLight;
            gate.audioSource = audio;
            gate.gateOpenSfx = gateSfx;
        }

        private static void CreateSpikyHazardStrip(Transform parent, string name, Vector3 centerPos, int tileCount, Material mat)
        {
            Tile thornTile = LoadTile("tile_thorns");
            Sprite thornSpr = thornTile != null ? thornTile.sprite : null;

            GameObject go = new GameObject(name);
            go.layer = LayerHazard;
            go.transform.SetParent(parent);
            go.transform.position = centerPos;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(tileCount * 0.96f, 0.65f);
            col.offset = new Vector2(0f, -0.55f);
            go.AddComponent<SpikyHazard>();

            if (thornSpr != null)
            {
                float startX = -(tileCount - 1) * 0.5f;
                for (int i = 0; i < tileCount; i++)
                {
                    GameObject seg = new GameObject($"Spike_{i}");
                    seg.transform.SetParent(go.transform);
                    seg.transform.localPosition = new Vector3(startX + i, -0.5f, 0f);
                    SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
                    sr.sprite = thornSpr;
                    sr.material = mat;
                    sr.sortingOrder = 5;
                }
            }
        }

        private static void CreateSwayingGrass(Transform parent, string name, Vector3 pos, Sprite upright, Sprite left, Sprite right, Material mat)
        {
            GameObject go = CreateSimpleSprite(parent, name, upright, pos, 5, mat);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.85f, 0.75f);
            col.offset = new Vector2(0f, 0.35f);
            SwayingGrass sg = go.AddComponent<SwayingGrass>();
            sg.uprightSprite = upright;
            sg.leanLeftSprite = left;
            sg.leanRightSprite = right;
            sg.spriteRenderer = go.GetComponent<SpriteRenderer>();
        }

        private static void CreateCheckpoint(Transform parent, string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.4f, 3.2f);
            col.offset = new Vector2(0f, 1.6f);
            Light2D light = AddPointLight(go.transform, "CheckpointGlow", new Vector3(0f, 0.9f, 0f), Hex("#FFCA66"), 0.5f, 0.1f, 2.0f);
            go.AddComponent<CheckpointTrigger>().lanternLight = light;
        }

        private static void CreateHazardZone(Transform parent, string name, Vector3 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerHazard;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            go.AddComponent<HazardZone>();
        }

        private static void CreateGoalShrine(Transform parent, string name, Vector3 pos, Sprite shrineSprite, Material mat, AudioClip shrineSfx)
        {
            GameObject go = CreateSimpleSprite(parent, name, shrineSprite, pos, 2, mat);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.2f, 3.2f);
            col.offset = new Vector2(0f, 1.6f);
            AudioSource audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            Light2D light = AddPointLight(go.transform, "PortalLight", new Vector3(0f, 2.0f, 0f), Hex("#FFE07A"), 1.7f, 0.4f, 5.2f);
            GoalShrine shrine = go.AddComponent<GoalShrine>();
            shrine.shrineLight = light;
            shrine.audioSource = audio;
            shrine.shrineChimeSfx = shrineSfx;
        }

        private static void BuildMinimalistHUD(Sprite heartFull, Sprite heartEmpty, Sprite heartFrameSpr, Sprite vignetteSpr)
        {
            // Subtle atmospheric screen-edge vignette (non-blocking, unifies fg/mid/bg into one cohesive painting!)
            if (vignetteSpr != null)
            {
                GameObject vigCanvasObj = new GameObject("AtmosphericVignette_Canvas");
                Canvas vc = vigCanvasObj.AddComponent<Canvas>();
                vc.renderMode = RenderMode.ScreenSpaceOverlay;
                vc.sortingOrder = 40;
                CanvasScaler vs = vigCanvasObj.AddComponent<CanvasScaler>();
                vs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                vs.referenceResolution = new Vector2(1280f, 720f);
                GameObject vImgObj = new GameObject("TwilightVignette");
                vImgObj.transform.SetParent(vigCanvasObj.transform, false);
                RectTransform vRt = vImgObj.AddComponent<RectTransform>();
                vRt.anchorMin = Vector2.zero; vRt.anchorMax = Vector2.one;
                vRt.offsetMin = Vector2.zero; vRt.offsetMax = Vector2.zero;
                Image vImg = vImgObj.AddComponent<Image>();
                vImg.sprite = vignetteSpr;
                vImg.raycastTarget = false;
                vImg.color = new Color(1f, 1f, 1f, 0.36f);
            }

            GameObject canvasObj = new GameObject("MinimalistHUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            CanvasGroup cg = canvasObj.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.interactable = false; cg.blocksRaycasts = false;

            // Ornate gothic brass-and-obsidian backing plate behind the Health Slider + Resonance Energy bar!
            if (heartFrameSpr != null)
            {
                GameObject plateObj = new GameObject("HeartPlateFrame");
                plateObj.transform.SetParent(canvasObj.transform, false);
                RectTransform pRt = plateObj.AddComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0f, 1f); pRt.anchorMax = new Vector2(0f, 1f); pRt.pivot = new Vector2(0f, 1f);
                pRt.anchoredPosition = new Vector2(16f, -14f);
                pRt.sizeDelta = new Vector2(292f, 76f);
                Image pImg = plateObj.AddComponent<Image>();
                pImg.sprite = heartFrameSpr;
                pImg.raycastTarget = false;
            }

            // Legacy heart slots kept inactive (DiegeticHUD builds the animated Health Slider Bar at runtime)
            Image[] hearts = new Image[0];

            // Sleek golden Resonance Energy gauge tucked cleanly beneath the Health Slider
            GameObject resBgObj = new GameObject("ResonanceBarBG");
            resBgObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rbgRt = resBgObj.AddComponent<RectTransform>();
            rbgRt.anchorMin = new Vector2(0f, 1f); rbgRt.anchorMax = new Vector2(0f, 1f); rbgRt.pivot = new Vector2(0f, 1f);
            rbgRt.anchoredPosition = new Vector2(32f, -62f);
            rbgRt.sizeDelta = new Vector2(260f, 10f);
            resBgObj.AddComponent<Image>().color = new Color(0.12f, 0.09f, 0.14f, 0.9f);

            GameObject resFillObj = new GameObject("ResonanceBarFill");
            resFillObj.transform.SetParent(resBgObj.transform, false);
            RectTransform rfRt = resFillObj.AddComponent<RectTransform>();
            rfRt.anchorMin = Vector2.zero; rfRt.anchorMax = Vector2.one;
            rfRt.offsetMin = new Vector2(2f, 2f); rfRt.offsetMax = new Vector2(-2f, -2f);
            Image resFill = resFillObj.AddComponent<Image>();
            resFill.type = Image.Type.Filled;
            resFill.fillMethod = Image.FillMethod.Horizontal;
            resFill.fillAmount = 0.35f;
            resFill.color = new Color(0.88f, 0.72f, 0.34f, 0.95f);

            DiegeticHUD hud = canvasObj.AddComponent<DiegeticHUD>();
            hud.heartImages = hearts; hud.fullHeartSprite = heartFull; hud.emptyHeartSprite = heartEmpty;
            hud.resonanceBarFill = resFill; hud.canvasGroup = cg;
        }

        private static Light2D AddPointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float innerRadius, float outerRadius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            Light2D l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color; l.intensity = intensity;
            l.pointLightInnerRadius = innerRadius; l.pointLightOuterRadius = outerRadius;
            l.falloffIntensity = 0.62f;
            return l;
        }

        private static void ConfigureLayersAndPhysics2D()
        {
            UnityEngine.Object[] tagManagers = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagers != null && tagManagers.Length > 0)
            {
                SerializedObject tagSO = new SerializedObject(tagManagers[0]);
                SerializedProperty layersProp = tagSO.FindProperty("layers");
                SetLayerName(layersProp, LayerPlayer, "Player");
                SetLayerName(layersProp, LayerGround, "Ground");
                SetLayerName(layersProp, LayerResonance, "Resonance");
                SetLayerName(layersProp, LayerEnemy, "Enemy");
                SetLayerName(layersProp, LayerHazard, "Hazard");
                tagSO.ApplyModifiedPropertiesWithoutUndo();
            }
            Physics2D.IgnoreLayerCollision(LayerPlayer, LayerEnemy, true);
            Physics2D.IgnoreLayerCollision(LayerPlayer, LayerResonance, false);
            Physics2D.IgnoreLayerCollision(LayerPlayer, LayerGround, false);
            Physics2D.IgnoreLayerCollision(LayerPlayer, LayerHazard, false);

            UnityEngine.Object[] dynAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Dynamics2D.asset");
            if (dynAssets != null && dynAssets.Length > 0) EditorUtility.SetDirty(dynAssets[0]);
        }

        private static void SetLayerName(SerializedProperty layersProp, int index, string name)
        {
            if (layersProp == null || index < 0 || index >= layersProp.arraySize) return;
            SerializedProperty sp = layersProp.GetArrayElementAtIndex(index);
            if (sp != null) sp.stringValue = name;
        }

        private static void ConfigureInputHandlerBoth()
        {
            UnityEngine.Object[] psAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (psAssets != null && psAssets.Length > 0)
            {
                SerializedObject psSO = new SerializedObject(psAssets[0]);
                SerializedProperty inputProp = psSO.FindProperty("activeInputHandler");
                if (inputProp != null && inputProp.intValue != 2)
                {
                    inputProp.intValue = 2;
                    psSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static Dictionary<string, Sprite> LoadSpriteMap(string assetPath)
        {
            var map = new Dictionary<string, Sprite>();
            foreach (var spr in AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>()) map[spr.name] = spr;
            return map;
        }

        private static Tile LoadTile(string tileName) => AssetDatabase.LoadAssetAtPath<Tile>($"{PixelArtGenerator.ArtTilesRoot}/{tileName}.asset");

        private static Material GetOrCreateSpriteMaterial(string assetPath, string shaderName)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat != null) return mat;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) shader = Shader.Find("Sprites/Default");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, assetPath);
            return mat;
        }

        private static Material GetOrCreateSoftParticleMaterial(string assetPath, Texture2D particleTex)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            if (particleTex != null)
            {
                mat.mainTexture = particleTex;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static PhysicsMaterial2D GetOrCreateFrictionlessMaterial()
        {
            const string path = "Assets/_Project/Art/Frictionless2D.physicsMaterial2D";
            PhysicsMaterial2D mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (mat != null) return mat;
            mat = new PhysicsMaterial2D("Frictionless2D") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); return c; }

        private static void CreateGothicPostProcessVolume()
        {
            const string profilePath = "Assets/_Project/Art/GothicLightingVolume.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            // Clean, crisp 2.5D Cinematic Pixel-Art Post-Processing (Balanced exposure, selective non-blinding Bloom, gentle Split Toning!)
            profile.components.Clear();

            Tonemapping tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.Neutral);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.08f);
            bloom.intensity.Override(0.24f);
            bloom.scatter.Override(0.52f);
            bloom.tint.Override(new Color(1f, 0.94f, 0.84f, 1f));

            SplitToning split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.38f, 0.46f, 0.62f, 1f));
            split.highlights.Override(new Color(1.00f, 0.93f, 0.82f, 1f));
            split.balance.Override(0f);

            ColorAdjustments ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.28f);
            ca.contrast.Override(8f);
            ca.saturation.Override(12f);

            ChromaticAberration chrom = profile.Add<ChromaticAberration>(true);
            chrom.intensity.Override(0.025f);

            FilmGrain grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.06f);
            grain.response.Override(0.75f);

            Vignette vig = profile.Add<Vignette>(true);
            vig.color.Override(new Color(0.06f, 0.05f, 0.12f, 1f));
            vig.intensity.Override(0.11f);
            vig.smoothness.Override(0.55f);

            // Persist sub-assets inside VolumeProfile cleanly!
            foreach (var comp in profile.components)
            {
                if (!AssetDatabase.IsSubAsset(comp))
                    AssetDatabase.AddObjectToAsset(comp, profile);
            }
            EditorUtility.SetDirty(profile);

            GameObject volObj = new GameObject("GlobalPostProcessVolume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        private static void WriteResultLog(string status, string message)
        {
            string logAbs = Path.Combine(Path.GetDirectoryName(Application.dataPath), ResultLogPath);
            File.WriteAllText(logAbs, $"{status}\n{DateTime.Now:O}\n{message}\n");
        }
    }
}
