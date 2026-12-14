using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Cutscene;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// STAGE 3 FINAL BOSS (100% Rebuilt from 0 — The Messenger 3-Phase Masterpiece):
    /// THE ECLIPSE USURPER, KEEPER OF THE STOLEN HEAD (Tutulma Gaspçısı) — 36 HP, 3 Distinct Phases!
    /// Implements IDamageable, IParryableAttacker, AND IDeflectableOrbTarget (4 dmg + 1.8s stagger!).
    ///   - Phase 1 (Shadow Duelist): Crescent Cross-Dash (parryable), Deflectable Tri-Orb Volley, Eclipse Meteor Dive.
    ///   - Phase 2 (Belfry Sky-Dance — Pure The Messenger Cloudstep!): Ascends to +6.4u wrapped in Eclipse Aegis,
    ///     ignites 3 physics-verified IPogoable Sky Anchors (+2.8u / +5.2u) while sweeping low Chime-Beams.
    ///     3 Sky-Hits SHATTER the Aegis -> dramatic crash into 3.0s Vulnerable Execution Stagger!
    ///     Runs 2 grounded duel moves between Sky-Dances so it never stalls!
    ///   - Phase 3 (Solar Eclipse Finale): Double Afterimage Cross-Dash + Vertical Eclipse Light Pillars + Twin Deflectable Orbs!
    ///   - On defeat: floor-clamped headDropPos -> triggers full EndingCutsceneManager Ancestor Head Reclamation!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class MessengerEclipseBoss : MonoBehaviour, IDamageable, IParryableAttacker, IDeflectableOrbTarget, IBossShowIntro
    {
        [Header("Sprites (Row 2 of v7_bosses_and_enemies_hd64)")]
        public Sprite[] idleFrames;
        public Sprite[] dashFrames;
        public Sprite[] skyFrames;
        public Sprite[] diveFrames;
        public Sprite[] staggerFrames;
        public Sprite skyAnchorSprite;
        public Sprite shockwaveSprite;
        public Sprite orbShadow0;
        public Sprite orbShadow1;
        public Sprite orbGold0;
        public Sprite orbGold1;
        public AudioClip deflectSfx;
        public AudioClip bossRoarSfx;
        public AudioClip bossDefeatSfx;
        public SpriteRenderer spriteRenderer;
        public Light2D bossLight;

        [Header("Arena & Ending Cutscene")]
        public float arenaMinX = 483.5f;
        public float arenaMaxX = 515.5f;
        public float arenaFloorY = 34.0f;
        public float activationPlayerX = 484.5f;
        public bool requireDoorTrigger = true;
        public int maxHp = 36;
        public EndingCutsceneManager endingCutscene;

        public bool IsDefeated => _defeated;
        private Vector2 _chamberCenter;
        private float _chamberZoom = 1.12f;
        private bool _hasChamberFraming;

        private PlayerController _player;
        private Material _origMat;
        private LineRenderer _telegraphLine;
        private Vector3 _spawnPos;
        private int _hp;
        private int _phase = 1;
        private int _facing = -1;
        private int _playerMask;
        private int _patternIdx;
        private int _p2GroundedCount;
        private int _skyAegisHits;
        private bool _inSkyDance;
        private bool _activated;
        private bool _isIntroPlaying;
        private bool _defeated;
        private bool _isStaggered;
        private float _staggerTimer;
        private float _flashTimer;
        private float _animTimer;
        private Coroutine _aiRoutine;
        private readonly List<GameObject> _activeSkyAnchors = new List<GameObject>();
        private readonly List<GameObject> _activeHazards = new List<GameObject>();

        private static readonly Color EclipseViolet = new Color(0.76f, 0.34f, 1.00f, 1f);
        private static readonly Color SolarGold = new Color(1.00f, 0.84f, 0.34f, 1f);

        private void Awake()
        {
            _spawnPos = transform.position;
            _hp = maxHp;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (bossLight == null) bossLight = GetComponentInChildren<Light2D>();
            if (spriteRenderer != null)
            {
                _origMat = spriteRenderer.sharedMaterial;
                spriteRenderer.enabled = false;
            }
            int pLayer = LayerMask.NameToLayer("Player");
            _playerMask = 1 << (pLayer >= 0 ? pLayer : 8);
            GetComponent<BoxCollider2D>().isTrigger = true;

            GameObject lrObj = new GameObject("EclipseTelegraphLine");
            lrObj.transform.SetParent(transform, false);
            _telegraphLine = lrObj.AddComponent<LineRenderer>();
            _telegraphLine.positionCount = 2;
            _telegraphLine.startWidth = 0.14f;
            _telegraphLine.endWidth = 0.14f;
            _telegraphLine.useWorldSpace = true;
            _telegraphLine.sortingOrder = 18;
            _telegraphLine.sharedMaterial = PixelVFX.GetUnlitMaterial();
            _telegraphLine.startColor = new Color(1f, 0.28f, 0.42f, 0.92f);
            _telegraphLine.endColor = new Color(1f, 0.84f, 0.34f, 0.92f);
            _telegraphLine.enabled = false;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null) _player.OnPlayerRespawned += ResetBoss;
        }

        private void OnDestroy()
        {
            if (_player != null) _player.OnPlayerRespawned -= ResetBoss;
        }

        private void Update()
        {
            if (_defeated) return;
            _animTimer += Time.deltaTime;
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.unscaledDeltaTime;
                if (_flashTimer <= 0f && spriteRenderer != null && _origMat != null)
                    spriteRenderer.sharedMaterial = _origMat;
            }
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (!_activated && !requireDoorTrigger && _player != null && _player.ControlsEnabled &&
                _player.transform.position.x >= activationPlayerX &&
                _player.transform.position.x <= arenaMaxX + 2f &&
                Mathf.Abs(_player.transform.position.y - arenaFloorY) < 8f)
            {
                ActivateBoss();
            }
            if (!_activated)
            {
                SetFrame(idleFrames, Mathf.FloorToInt(_animTimer * 4f));
                transform.position = _spawnPos + Vector3.up * (Mathf.Sin(_animTimer * 2.4f) * 0.22f);
            }
            if (spriteRenderer != null) spriteRenderer.flipX = _facing < 0;
        }

        public void TriggerFromChamberDoor(Vector2 chamberCenter, float chamberZoom)
        {
            if (_defeated || _activated) return;
            _chamberCenter = chamberCenter;
            _chamberZoom = chamberZoom;
            _hasChamberFraming = true;
            ActivateBoss();
        }

        private void ActivateBoss()
        {
            _activated = true;
            _isIntroPlaying = true;
            _hp = maxHp;
            _phase = 1;
            _isStaggered = false;
            _inSkyDance = false;
            _p2GroundedCount = 2; // trigger Sky-Dance immediately upon entering Phase 2!
            GothicMusicManager.SetBossMusic(true);
            if (_aiRoutine != null) StopCoroutine(_aiRoutine);
            _aiRoutine = StartCoroutine(PlayBossIntroAndLoop());
        }

        private IEnumerator PlayBossIntroAndLoop()
        {
            // Theatrical Final Boss Show Intro: Solar Eclipse Lightning -> Astral Materialize -> Twin Afterimage Cross-Dash Flourish -> Eclipse Roar!
            if (_player != null) _player.ControlsEnabled = false;
            CinematicLetterbox.SetActive(true);
            if (CameraFollow.Instance != null)
                CameraFollow.Instance.SetCutsceneTarget(new Vector2(_spawnPos.x - 1.5f, _spawnPos.y + 3.6f), 0.35f);
            CameraFollow.SetZoom(0.92f, 4.5f);

            if (DiegeticHUD.Instance != null)
                DiegeticHUD.Instance.ShowStageBanner("SON MUHAFIZ", "TUTULMA GASPÇISI");

            // 1. Solar Eclipse Lightning Pillar materializes the Usurper high in the sanctum!
            Vector3 skyOrigin = _spawnPos + Vector3.up * 12f;
            PixelVFX.SpawnEchoBeam(skyOrigin, _spawnPos + Vector3.up * 1.2f, SolarGold, EclipseViolet, 0.56f);
            PixelVFX.SpawnRingWave(_spawnPos + Vector3.up * 2.2f, SolarGold, 7.6f, 0.56f);
            CombatFeel.PlaySfx(bossRoarSfx != null ? bossRoarSfx : RetroAudioGenerator.CreateBossRoarClip(), _spawnPos, 0.96f, 0.96f, 0f);

            transform.position = _spawnPos + Vector3.up * 3.0f;
            _facing = -1;
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                spriteRenderer.color = new Color(1f, 1f, 1f, 0f);
            }

            float t = 0f;
            const float matDur = 0.65f;
            while (t < matDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / matDur);
                transform.position = Vector3.Lerp(_spawnPos + Vector3.up * 3.0f, _spawnPos + Vector3.up * 1.2f, 1f - Mathf.Pow(1f - u, 3f));
                if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 1f, 1f, u);
                SetFrame(skyFrames, Mathf.FloorToInt(t * 7f));
                UpdateLight(Color.Lerp(SolarGold, EclipseViolet, u), Mathf.Lerp(4.4f, 2.2f, u));
                yield return null;
            }
            if (spriteRenderer != null) spriteRenderer.color = Color.white;

            // 2. SIGNATURE SHOW MOVE — Blazing Twin-Afterimage Astral Cross-Dash Flourish across the sanctum!
            Vector3 leftFlash = new Vector3(arenaMinX + 4.5f, arenaFloorY + 2.8f, 0f);
            Vector3 rightFlash = new Vector3(arenaMaxX - 3.5f, arenaFloorY + 3.2f, 0f);
            Vector3[] waypoints = { leftFlash, rightFlash, _spawnPos };
            for (int w = 0; w < waypoints.Length; w++)
            {
                Vector3 a = transform.position;
                Vector3 b = waypoints[w];
                _facing = b.x >= a.x ? 1 : -1;
                PixelVFX.SpawnEchoBeam(a + Vector3.up * 1.4f, b + Vector3.up * 1.4f, SolarGold, EclipseViolet, 0.28f);
                CombatFeel.PlaySfx(CombatFeel.EchoStrikeSfx, b, 0.85f, 1.05f + w * 0.1f);
                for (int g = 0; g < 4; g++)
                {
                    transform.position = Vector3.Lerp(a, b, g / 3f);
                    SetFrame(dashFrames, g % 2);
                    PixelVFX.SpawnAfterimage(spriteRenderer, Color.Lerp(SolarGold, EclipseViolet, g / 3f), 0.34f);
                    yield return new WaitForSeconds(0.045f);
                }
                transform.position = b;
                PixelVFX.SpawnRingWave(b + Vector3.up * 1.5f, w == 2 ? SolarGold : EclipseViolet, 4.8f, 0.36f);
            }
            _facing = -1;

            // 3. Thunderous Eclipse Landing & isolated chamber framing!
            CameraFollow.Shake(0.26f, 0.36f);
            PixelVFX.SpawnRingWave(_spawnPos + Vector3.up * 1.8f, EclipseViolet, 7.0f, 0.52f);
            PixelVFX.SpawnBurst(_spawnPos + Vector3.up * 1.8f, SolarGold, 30, 7.6f, 0.50f, 4f, 1.25f);
            DiegeticHUD.ShowBossBar("TUTULMA GASPÇISI", "ÇALINAN BAŞIN EFENDİSİ", maxHp, new[] { 0.333f, 0.666f }, new Color(0.56f, 0.16f, 0.78f, 1f));

            yield return new WaitForSeconds(0.56f);

            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.ReleaseCutsceneTarget();
                if (_hasChamberFraming)
                    CameraFollow.Instance.SetIsolatedBossChamber(_chamberCenter, _chamberZoom);
            }
            CinematicLetterbox.SetActive(false);
            _isIntroPlaying = false;
            if (_player != null) _player.ControlsEnabled = true;

            yield return StartCoroutine(BossLoop());
        }

        public void ResetBoss()
        {
            if (_defeated) return;
            if (_aiRoutine != null) { StopCoroutine(_aiRoutine); _aiRoutine = null; }
            CleanupAll();
            _telegraphLine.enabled = false;
            _activated = false;
            _isIntroPlaying = false;
            _phase = 1;
            _inSkyDance = false;
            _isStaggered = false;
            _staggerTimer = 0f;
            _patternIdx = 0;
            _hp = maxHp;
            transform.position = _spawnPos;
            if (spriteRenderer != null) { spriteRenderer.enabled = false; spriteRenderer.color = Color.white; }
            _facing = -1;
            CameraFollow.SetZoom(1.0f, 8.0f);
            if (_player != null) _player.ControlsEnabled = true;
            DiegeticHUD.HideBossBar();
            GothicMusicManager.SetBossMusic(false);
        }

        private IEnumerator BossLoop()
        {
            yield return new WaitForSeconds(0.65f);

            while (!_defeated)
            {
                if (_isStaggered)
                {
                    _telegraphLine.enabled = false;
                    SetFrame(staggerFrames, Mathf.FloorToInt(_animTimer * 5f));
                    transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, arenaFloorY, 0f), 16f * Time.deltaTime);
                    UpdateLight(SolarGold, 1.3f);
                    _staggerTimer -= Time.deltaTime;
                    if (_staggerTimer <= 0f) _isStaggered = false;
                    yield return null;
                    continue;
                }

                FacePlayer();

                if (_phase == 2 && _p2GroundedCount >= 2)
                {
                    _p2GroundedCount = 0;
                    yield return StartCoroutine(DoBelfrySkyDance());
                }
                else if (_phase == 3)
                {
                    int m = _patternIdx % 3;
                    _patternIdx++;
                    if (m == 0) yield return StartCoroutine(DoCrescentCrossDash(doubleDash: true));
                    else if (m == 1) yield return StartCoroutine(DoVerticalEclipsePillars());
                    else yield return StartCoroutine(DoDeflectableOrbVolley(2));
                }
                else
                {
                    int m = _patternIdx % 3;
                    _patternIdx++;
                    if (m == 0) yield return StartCoroutine(DoCrescentCrossDash(doubleDash: false));
                    else if (m == 1) yield return StartCoroutine(DoDeflectableOrbVolley(1));
                    else yield return StartCoroutine(DoEclipseMeteorDive());
                    if (_phase == 2) _p2GroundedCount++;
                }

                float rest = _phase == 3 ? 0.78f : 1.05f;
                float rt = 0f;
                while (rt < rest && !_defeated && !_isStaggered)
                {
                    rt += Time.deltaTime;
                    SetFrame(idleFrames, Mathf.FloorToInt(_animTimer * 5f));
                    UpdateLight(EclipseViolet, 1.6f);
                    yield return null;
                }
            }
        }

        private IEnumerator DoCrescentCrossDash(bool doubleDash)
        {
            int dashes = doubleDash ? 2 : 1;
            for (int d = 0; d < dashes; d++)
            {
                if (_isStaggered || _defeated) yield break;
                float centerX = (arenaMinX + arenaMaxX) * 0.5f;
                bool startLeft = (d == 0) ? (transform.position.x < centerX) : (transform.position.x < centerX);
                Vector3 startPos = new Vector3(startLeft ? arenaMinX + 1.8f : arenaMaxX - 1.8f, arenaFloorY + 0.4f, 0f);
                Vector3 endPos = new Vector3(startLeft ? arenaMaxX - 1.8f : arenaMinX + 1.8f, arenaFloorY + 0.4f, 0f);
                _facing = startLeft ? 1 : -1;
                transform.position = startPos;

                // Crisp horizontal crimson-gold telegraph laser!
                float telDur = doubleDash ? 0.40f : 0.46f;
                CombatFeel.PlayEnemyAttackSfx(startPos, true, 1.25f);
                float t = 0f;
                while (t < telDur && !_isStaggered)
                {
                    t += Time.deltaTime;
                    SetFrame(idleFrames, 1);
                    _telegraphLine.enabled = true;
                    _telegraphLine.SetPosition(0, startPos + Vector3.up * 1.15f);
                    _telegraphLine.SetPosition(1, endPos + Vector3.up * 1.15f);
                    yield return null;
                }
                _telegraphLine.enabled = false;
                if (_isStaggered) yield break;

                // Lightning-fast cross-arena crescent dash!
                float dashDur = doubleDash ? 0.34f : 0.40f;
                bool hitOnce = false;
                t = 0f;
                while (t < dashDur && !_isStaggered)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dashDur);
                    transform.position = Vector3.Lerp(startPos, endPos, u);
                    SetFrame(dashFrames, Mathf.FloorToInt(u * 6f));
                    UpdateLight(SolarGold, 3.0f);
                    if (!hitOnce)
                    {
                        Collider2D hit = Physics2D.OverlapBox((Vector2)transform.position + Vector2.up * 1.1f, new Vector2(2.4f, 1.8f), 0f, _playerMask);
                        if (hit != null)
                        {
                            PlayerController pc = hit.GetComponentInParent<PlayerController>();
                            if (pc != null && !pc.IsPogoProtected)
                            {
                                hitOnce = true;
                                pc.TakeDamage(1, new Vector2(_facing, 0.55f), this);
                            }
                        }
                    }
                    yield return null;
                }
                transform.position = new Vector3(endPos.x, arenaFloorY, 0f);
                PixelVFX.SpawnBurst(transform.position + Vector3.up * 1.1f, EclipseViolet, 10, 4.8f, 0.28f, 4f, 0.95f);
                if (d == 0 && doubleDash) yield return new WaitForSeconds(0.24f);
            }
        }

        private IEnumerator DoDeflectableOrbVolley(int count)
        {
            FacePlayer();
            SetFrame(skyFrames, 0);
            UpdateLight(EclipseViolet, 2.4f);
            yield return new WaitForSeconds(0.32f);

            for (int i = 0; i < count; i++)
            {
                if (_isStaggered || _defeated) yield break;
                FacePlayer();
                Vector3 orig = transform.position + new Vector3(_facing * 1.1f, 1.85f, 0f);
                Vector2 dir = _player != null
                    ? ((Vector2)(_player.transform.position + Vector3.up * 1.0f - orig)).normalized
                    : new Vector2(_facing, 0f);
                GameObject orbObj = new GameObject("EclipseDeflectOrb");
                orbObj.transform.position = orig;
                DeflectableProjectile proj = orbObj.AddComponent<DeflectableProjectile>();
                proj.Launch(dir, _phase == 3 ? 9.4f : 8.2f, gameObject, orbShadow0, orbShadow1, orbGold0, orbGold1, deflectSfx);
                _activeHazards.Add(orbObj);
                PixelVFX.SpawnRingWave(orig, EclipseViolet, 2.2f, 0.24f);
                yield return new WaitForSeconds(0.45f);
            }
            yield return new WaitForSeconds(0.35f);
        }

        private IEnumerator DoEclipseMeteorDive()
        {
            float targetX = _player != null
                ? Mathf.Clamp(_player.transform.position.x, arenaMinX + 2.5f, arenaMaxX - 2.5f)
                : (arenaMinX + arenaMaxX) * 0.5f;
            Vector3 skyPos = new Vector3(targetX, arenaFloorY + 6.6f, 0f);
            Vector3 landPos = new Vector3(targetX, arenaFloorY, 0f);

            PixelVFX.SpawnBurst(transform.position + Vector3.up * 1.5f, EclipseViolet, 12, 4.5f, 0.26f, 2f, 0.9f);
            transform.position = skyPos;

            float telDur = 0.52f;
            float t = 0f;
            while (t < telDur && !_isStaggered)
            {
                t += Time.deltaTime;
                SetFrame(diveFrames, 0);
                _telegraphLine.enabled = true;
                _telegraphLine.SetPosition(0, skyPos + Vector3.up * 0.5f);
                _telegraphLine.SetPosition(1, landPos);
                yield return null;
            }
            _telegraphLine.enabled = false;
            if (_isStaggered) yield break;

            float diveDur = 0.24f;
            bool hitOnce = false;
            t = 0f;
            while (t < diveDur && !_isStaggered)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(skyPos, landPos, t / diveDur);
                SetFrame(diveFrames, 1);
                if (!hitOnce)
                {
                    Collider2D hit = Physics2D.OverlapCircle((Vector2)transform.position + Vector2.up * 1.0f, 1.35f, _playerMask);
                    if (hit != null)
                    {
                        PlayerController pc = hit.GetComponentInParent<PlayerController>();
                        if (pc != null && !pc.IsPogoProtected) { hitOnce = true; pc.TakeDamage(1, Vector2.up); }
                    }
                }
                yield return null;
            }
            transform.position = landPos;
            CameraFollow.DirectionalShake(Vector2.down, 0.42f, 0.24f);
            CombatFeel.PlaySfx(CombatFeel.DiveSlamSfx, landPos, 0.95f, 0.76f);
            PixelVFX.SpawnRingWave(landPos + Vector3.up * 0.2f, EclipseViolet, 5.0f, 0.36f);

            if (shockwaveSprite != null)
            {
                SpawnEclipseWave(landPos + Vector3.left * 0.8f, -1f, 9.8f);
                SpawnEclipseWave(landPos + Vector3.right * 0.8f, 1f, 9.8f);
            }
            yield return new WaitForSeconds(0.45f);
        }

        private IEnumerator DoBelfrySkyDance()
        {
            // Signature The Messenger Phase 2 Cloudstep Sequence!
            _inSkyDance = true;
            _skyAegisHits = 3;
            float centerX = (arenaMinX + arenaMaxX) * 0.5f;
            Vector3 skyHover = new Vector3(centerX, arenaFloorY + 6.4f, 0f);
            CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.4f, "GÖKYÜZÜ DANSI!", SolarGold, 1.32f, 2.8f);

            Vector3 from = transform.position;
            float t = 0f;
            while (t < 0.48f && !_defeated)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(from, skyHover, t / 0.48f);
                SetFrame(skyFrames, 0);
                yield return null;
            }
            transform.position = skyHover;
            SpawnSkyEchoAnchors(centerX);

            float maxSkyTime = 12.0f;
            float elapsed = 0f;
            float beamTimer = 1.4f;
            while (_inSkyDance && elapsed < maxSkyTime && !_defeated && !_isStaggered)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                beamTimer -= dt;
                transform.position = skyHover + new Vector3(Mathf.Sin(elapsed * 1.8f) * 1.4f, Mathf.Cos(elapsed * 2.6f) * 0.25f, 0f);
                SetFrame(skyFrames, Mathf.FloorToInt(_animTimer * 5f));
                UpdateLight(SolarGold, 2.8f);

                if (beamTimer <= 0f)
                {
                    beamTimer = 2.25f;
                    // Low floor shockwaves sweep across ground to encourage aerial Cloudstep staying aloft!
                    if (shockwaveSprite != null)
                    {
                        SpawnEclipseWave(new Vector3(arenaMinX + 1.0f, arenaFloorY, 0f), 1f, 8.8f);
                        SpawnEclipseWave(new Vector3(arenaMaxX - 1.0f, arenaFloorY, 0f), -1f, 8.8f);
                    }
                    CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position, 0.78f, 1.18f);
                }
                yield return null;
            }

            CleanupSkyAnchors();
            _inSkyDance = false;

            if (_skyAegisHits <= 0 && !_defeated)
            {
                // Aegis Shattered -> Dramatic crash to floor + 3.0s Vulnerable Execution Stagger!
                Vector3 crash = new Vector3(centerX, arenaFloorY, 0f);
                float ct = 0f;
                Vector3 cur = transform.position;
                while (ct < 0.24f)
                {
                    ct += Time.deltaTime;
                    transform.position = Vector3.Lerp(cur, crash, ct / 0.24f);
                    yield return null;
                }
                transform.position = crash;
                CameraFollow.DirectionalShake(Vector2.down, 0.50f, 0.30f);
                PixelVFX.SpawnRingWave(crash + Vector3.up * 1.0f, SolarGold, 6.2f, 0.42f);
                CombatFeel.SpawnDamagePopup(crash + Vector3.up * 3.4f, "KALKAN KIRILDI!", SolarGold, 1.35f, 3.0f);
                _isStaggered = true;
                _staggerTimer = 3.0f;
            }
            else
            {
                transform.position = new Vector3(centerX, arenaFloorY, 0f);
            }
        }

        private IEnumerator DoVerticalEclipsePillars()
        {
            // Phase 3 Exclusive: 4 telegraphed vertical solar-eclipse pillars with guaranteed wide safe lanes!
            float centerX = (arenaMinX + arenaMaxX) * 0.5f;
            transform.position = new Vector3(centerX, arenaFloorY + 4.2f, 0f);
            SetFrame(skyFrames, 1);

            float span = arenaMaxX - arenaMinX - 4f;
            float offset = Random.value > 0.5f ? 0f : 3.2f;
            float[] pillarXs = new float[4];
            for (int i = 0; i < 4; i++)
                pillarXs[i] = Mathf.Clamp(arenaMinX + 2.5f + offset + i * (span / 3.6f), arenaMinX + 2f, arenaMaxX - 2f);

            // Telegraph floor markers (0.68s crisp readable warning!)
            CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position, 0.90f, 0.82f);
            for (int pulse = 0; pulse < 3; pulse++)
            {
                for (int i = 0; i < pillarXs.Length; i++)
                {
                    PixelVFX.SpawnRingWave(new Vector3(pillarXs[i], arenaFloorY + 0.15f, 0f), SolarGold, 2.2f, 0.22f);
                    PixelVFX.SpawnBurst(new Vector3(pillarXs[i], arenaFloorY + 0.3f, 0f), EclipseViolet, 6, 4.5f, 0.28f, -4f, 0.95f);
                }
                yield return new WaitForSeconds(0.24f);
                if (_isStaggered || _defeated) yield break;
            }

            // Pillars erupt!
            CameraFollow.Shake(0.32f, 0.26f);
            CombatFeel.PlaySfx(CombatFeel.DiveSlamSfx, transform.position, 0.90f, 0.92f);
            for (int i = 0; i < pillarXs.Length; i++)
            {
                for (float py = arenaFloorY + 0.8f; py <= arenaFloorY + 8.0f; py += 1.5f)
                    PixelVFX.SpawnBurst(new Vector3(pillarXs[i], py, 0f), (i % 2 == 0) ? EclipseViolet : SolarGold, 6, 3.2f, 0.36f, 0f, 1.25f);

                Collider2D hit = Physics2D.OverlapBox(new Vector2(pillarXs[i], arenaFloorY + 4.2f), new Vector2(1.85f, 8.2f), 0f, _playerMask);
                if (hit != null)
                {
                    PlayerController pc = hit.GetComponentInParent<PlayerController>();
                    if (pc != null && !pc.IsPogoProtected) pc.TakeDamage(1, Vector2.up);
                }
            }

            yield return new WaitForSeconds(0.40f);
            transform.position = new Vector3(centerX, arenaFloorY, 0f);
        }

        private void SpawnSkyEchoAnchors(float centerX)
        {
            CleanupSkyAnchors();
            // Physics-verified heights: player jump = 3.5u, pogo = 3.9u -> +2.8u side anchors -> +5.2u center -> +6.4u Usurper!
            Vector3[] pts =
            {
                new Vector3(centerX - 5.2f, arenaFloorY + 2.8f, 0f),
                new Vector3(centerX + 5.2f, arenaFloorY + 2.8f, 0f),
                new Vector3(centerX,        arenaFloorY + 5.2f, 0f)
            };
            for (int i = 0; i < pts.Length; i++)
            {
                GameObject a = new GameObject($"EclipseSkyAnchor_{i}");
                a.layer = LayerMask.NameToLayer("Enemy") >= 0 ? LayerMask.NameToLayer("Enemy") : 11;
                a.transform.position = pts[i];
                SpriteRenderer sr = a.AddComponent<SpriteRenderer>();
                sr.sprite = skyAnchorSprite != null ? skyAnchorSprite : PixelVFX.GetPixelSprite();
                sr.material = PixelVFX.GetUnlitMaterial();
                sr.sortingOrder = 16;
                sr.transform.localScale = Vector3.one * 0.76f;
                CircleCollider2D col = a.AddComponent<CircleCollider2D>();
                col.isTrigger = true; col.radius = 1.05f;
                PogoRelaySensor pogo = a.AddComponent<PogoRelaySensor>();
                pogo.bounceMultiplier = 1.14f;
                pogo.sparkColor = SolarGold;
                Light2D lt = new GameObject("AnchorGlow").AddComponent<Light2D>();
                lt.transform.SetParent(a.transform, false);
                lt.lightType = Light2D.LightType.Point;
                lt.color = SolarGold; lt.intensity = 1.9f; lt.pointLightOuterRadius = 3.2f;
                PixelVFX.SpawnRingWave(pts[i], SolarGold, 2.8f, 0.30f);
                _activeSkyAnchors.Add(a);
            }
        }

        private void SpawnEclipseWave(Vector3 pos, float dirX, float spd)
        {
            GameObject swObj = new GameObject("EclipseShockwave");
            swObj.transform.position = pos;
            BossShockwave sw = swObj.AddComponent<BossShockwave>();
            sw.Launch(dirX, spd, shockwaveSprite, EclipseViolet);
            _activeHazards.Add(swObj);
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_defeated || _isIntroPlaying) return HitResponse.None;
            if (!_activated) ActivateBoss();

            if (_inSkyDance)
            {
                _skyAegisHits--;
                int skyDmg = Mathf.Max(1, hit.damage);
                ApplyBossDamage(skyDmg, hit.hitPoint, hit.hitDir, true, _skyAegisHits > 0 ? $"KALKAN ({_skyAegisHits})" : "KALKAN KIRILDI!");
                if (_skyAegisHits <= 0) _inSkyDance = false;
                return _hp <= 0 ? HitResponse.Killed : HitResponse.Damaged;
            }

            int dmg = hit.damage + (_isStaggered ? 1 : 0);
            bool crit = hit.isCrit || _isStaggered;
            ApplyBossDamage(dmg, hit.hitPoint, hit.hitDir, crit, null);
            return _hp <= 0 ? HitResponse.Killed : HitResponse.Damaged;
        }

        public void OnDeflectedOrbHit(Vector3 hitPos)
        {
            if (_defeated) return;
            _isStaggered = true;
            _staggerTimer = 1.8f;
            if (_inSkyDance) { _skyAegisHits = 0; _inSkyDance = false; }
            ApplyBossDamage(4, hitPos, _facing * -1, true, "YANSITMA KRİTİK! -4");
        }

        public void OnChargedWaveHit(Vector3 hitPos, int damage)
        {
            if (_defeated) return;
            if (_inSkyDance)
            {
                _skyAegisHits = Mathf.Max(0, _skyAegisHits - 1);
                if (_skyAegisHits <= 0) _inSkyDance = false;
            }
            ApplyBossDamage(Mathf.Max(3, damage), hitPos, _facing * -1, true, $"YANKI DALGASI -{damage}");
        }

        public void OnParried(int parryDir)
        {
            if (_defeated) return;
            _telegraphLine.enabled = false;
            _isStaggered = true;
            _staggerTimer = 2.0f;
            CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.2f, "PARRY! SERSEMLEDİ!", SolarGold, 1.25f, 2.6f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.6f, SolarGold, 5.0f, 0.38f);
        }

        private void ApplyBossDamage(int dmg, Vector3 hitPos, int hitDir, bool isCrit, string customPopup)
        {
            _hp = Mathf.Max(0, _hp - dmg);
            DiegeticHUD.UpdateBossHp(_hp, maxHp);

            _flashTimer = 0.095f;
            if (spriteRenderer != null) spriteRenderer.sharedMaterial = CombatFeel.GetWhiteFlashMaterial();
            EntityFluidAnimator fluid = GetComponentInChildren<EntityFluidAnimator>();
            if (fluid != null) fluid.TriggerHitRecoil(hitDir, isCrit);
            CombatFeel.TriggerHitImpact(hitPos, new Vector2(hitDir, 0.2f), isCrit ? HitWeight.Crit : HitWeight.Medium, isCrit);
            string label = customPopup ?? (isCrit ? $"KRİTİK -{dmg}" : $"-{dmg}");
            CombatFeel.SpawnDamagePopup(hitPos + Vector3.up * 0.55f, label, isCrit ? SolarGold : Color.white, isCrit ? 1.12f : 0.94f, 2.3f);

            int newPhase = _hp <= maxHp / 3 ? 3 : (_hp <= (maxHp * 2) / 3 ? 2 : 1);
            if (_hp > 0 && newPhase > _phase)
            {
                _phase = newPhase;
                string banner = _phase == 2 ? "FAZ II — GÖKYÜZÜ DANSI!" : "FAZ III — GÜNEŞ TUTULMASI!";
                CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.6f, banner, _phase == 3 ? SolarGold : EclipseViolet, 1.38f, 3.2f);
                CameraFollow.Shake(0.36f, 0.42f);
                if (bossRoarSfx != null) AudioSource.PlayClipAtPoint(bossRoarSfx, transform.position, 0.95f);
                PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.8f, _phase == 3 ? SolarGold : EclipseViolet, 7.2f, 0.52f);
            }

            if (_hp <= 0) DefeatBoss();
        }

        private void DefeatBoss()
        {
            _defeated = true;
            _isIntroPlaying = false;
            if (_aiRoutine != null) StopCoroutine(_aiRoutine);
            CleanupAll();
            _telegraphLine.enabled = false;
            DiegeticHUD.HideBossBar();
            GothicMusicManager.SetBossMusic(false);

            // Clamp headDropPos strictly onto the arena floor so Ancestor Head NEVER floats mid-air or inside walls!
            Vector3 headDropPos = new Vector3(
                Mathf.Clamp(transform.position.x, arenaMinX + 4.0f, arenaMaxX - 4.0f),
                arenaFloorY + 0.5f,
                0f);

            HitStopManager.Trigger(0.18f);
            CameraFollow.Shake(0.24f, 0.55f);
            CombatFeel.PlaySfx(bossDefeatSfx != null ? bossDefeatSfx : RetroAudioGenerator.CreateBossDefeatClip(), headDropPos, 1.0f, 1.0f, 0f);
            PixelVFX.SpawnBloodSplatter(headDropPos + Vector3.up * 1.2f, Vector2.up, 38, true, new Color(0.68f, 0.14f, 0.88f, 1f));
            PixelVFX.SpawnRingWave(headDropPos + Vector3.up * 1.2f, SolarGold, 9.0f, 0.65f);
            PixelVFX.SpawnBurst(headDropPos + Vector3.up * 1.2f, SolarGold, 44, 8.8f, 0.78f, 7f, 1.35f);

            if (endingCutscene != null)
            {
                endingCutscene.PlayEndingSequence(headDropPos);
            }
            gameObject.SetActive(false);
        }

        private void CleanupSkyAnchors()
        {
            for (int i = 0; i < _activeSkyAnchors.Count; i++)
                if (_activeSkyAnchors[i] != null) Destroy(_activeSkyAnchors[i]);
            _activeSkyAnchors.Clear();
        }

        private void CleanupAll()
        {
            CleanupSkyAnchors();
            for (int i = 0; i < _activeHazards.Count; i++)
                if (_activeHazards[i] != null) Destroy(_activeHazards[i]);
            _activeHazards.Clear();
        }

        private void FacePlayer() { if (_player != null) _facing = _player.transform.position.x >= transform.position.x ? 1 : -1; }
        private void SetFrame(Sprite[] arr, int i) { if (spriteRenderer != null && arr != null && arr.Length > 0) spriteRenderer.sprite = arr[Mathf.Abs(i) % arr.Length]; }
        private void UpdateLight(Color col, float intensity) { if (bossLight != null) { bossLight.color = col; bossLight.intensity = intensity; } }
    }
}
