using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// STAGE 2 BOSS (100% Brand-New from 0 — The Messenger Clockwork Precision):
    /// THE CHRONO-PENDULUM SENTINEL (Saatli Sarkaç Nöbetçisi) — 28 HP, 2 Phases.
    /// Zero overlap with Boss 1 or Boss 3:
    ///   1. Grand Ceiling-Anchored Pendulum Sweep Arc (visible golden chain from Y=29.5!)
    ///   2. Dual Staggered Rail Saw-Gears (IPogoable low floor roller + mid-air single-rebound gear!)
    ///   3. Diagonal Clock-Hand Cut (parryable diagonal amber laser-lock -> 1.35s embedded-blade punish!)
    ///   4. Phase 2 ("ZAMAN HIZLANIYOR!"): Ignites 2 permanent IPogoable Echo Lanterns + Alternating Floor Steam-Vents!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ClockworkPendulumBoss : MonoBehaviour, IDamageable, IParryableAttacker, IBossShowIntro
    {
        [Header("Sprites (Row 1 + Row 4 Col 9 of v7_bosses_and_enemies_hd64)")]
        public Sprite[] idleFrames;
        public Sprite[] pendulumFrames;
        public Sprite[] telFrames;
        public Sprite[] slashFrames;
        public Sprite castSprite;
        public Sprite staggerSprite;
        public Sprite sawGearSprite;
        public Sprite lanternOrbSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D bossLight;

        [Header("Arena & Progression")]
        public float arenaMinX = 359.5f;
        public float arenaMaxX = 388.5f;
        public float arenaFloorY = 18.0f;
        public float ceilingAnchorY = 29.5f;
        public float activationPlayerX = 361.0f;
        public bool requireDoorTrigger = true;
        public int maxHp = 28;
        public ResonanceGate exitGate;

        public bool IsDefeated => _defeated;
        private Vector2 _chamberCenter;
        private float _chamberZoom = 1.12f;
        private bool _hasChamberFraming;

        private PlayerController _player;
        private Material _origMat;
        private LineRenderer _pendulumChain;
        private LineRenderer _clockLaser;
        private Vector3 _spawnPos;
        private int _hp;
        private int _facing = -1;
        private int _playerMask;
        private int _patternIdx;
        private bool _activated;
        private bool _isIntroPlaying;
        private bool _phase2;
        private bool _defeated;
        private bool _isStaggered;
        private float _staggerTimer;
        private float _flashTimer;
        private float _animTimer;
        private Coroutine _aiRoutine;
        private readonly List<GameObject> _spawnedHazards = new List<GameObject>();
        private readonly List<GameObject> _phase2Lanterns = new List<GameObject>();

        private static readonly Color ClockGold = new Color(1.00f, 0.80f, 0.30f, 1f);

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
            transform.position = new Vector3(_spawnPos.x, ceilingAnchorY - 1.2f, 0f);

            _pendulumChain = CreateLine("PendulumChain", 0.14f, new Color(0.86f, 0.68f, 0.30f, 0.95f), new Color(1f, 0.90f, 0.48f, 0.95f));
            _clockLaser = CreateLine("ClockHandLaser", 0.11f, new Color(1f, 0.72f, 0.22f, 0.95f), new Color(1f, 0.34f, 0.16f, 0.65f));
        }

        private LineRenderer CreateLine(string n, float w, Color c0, Color c1)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(transform, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = w; lr.endWidth = w * 0.7f;
            lr.useWorldSpace = true;
            lr.sortingOrder = 16;
            lr.sharedMaterial = PixelVFX.GetUnlitMaterial();
            lr.startColor = c0; lr.endColor = c1;
            lr.enabled = false;
            return lr;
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
                transform.position = _spawnPos + Vector3.up * (Mathf.Sin(_animTimer * 2.5f) * 0.25f);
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
            _phase2 = false;
            _isStaggered = false;
            GothicMusicManager.SetBossMusic(true);
            if (_aiRoutine != null) StopCoroutine(_aiRoutine);
            _aiRoutine = StartCoroutine(PlayBossIntroAndLoop());
        }

        private IEnumerator PlayBossIntroAndLoop()
        {
            // Theatrical Clockwork Show Intro: Pendulum Descent -> 180° Aerial Pendulum Flourish -> Clock-Hand Cross-Slash Salute!
            if (_player != null) _player.ControlsEnabled = false;
            CinematicLetterbox.SetActive(true);
            if (CameraFollow.Instance != null)
                CameraFollow.Instance.SetCutsceneTarget(new Vector2((arenaMinX + arenaMaxX) * 0.5f, arenaFloorY + 4.4f), 0.35f);
            CameraFollow.SetZoom(0.95f, 4.5f);

            if (DiegeticHUD.Instance != null)
                DiegeticHUD.Instance.ShowStageBanner("AŞAMA II MUHAFIZI", "SAATLİ SARKAÇ NÖBETÇİSİ");

            float midX = (arenaMinX + arenaMaxX) * 0.5f;
            Vector3 ceilAnchor = new Vector3(midX, ceilingAnchorY, 0f);
            Vector3 startTop = new Vector3(midX, ceilingAnchorY - 1.2f, 0f);
            transform.position = startTop;
            _facing = -1;
            if (spriteRenderer != null) spriteRenderer.enabled = true;
            _pendulumChain.enabled = true;
            CombatFeel.PlaySfx(CombatFeel.ParrySfx, _spawnPos, 0.90f, 0.78f);

            // 1. Grand theatrical 180° sweeping pendulum arc flourish across the upper Horologium!
            float t = 0f;
            const float swingDur = 1.25f;
            while (t < swingDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / swingDur);
                float radius = Mathf.Lerp(2.2f, 7.2f, Mathf.Sin(u * Mathf.PI * 0.65f));
                float angle = Mathf.Sin(u * Mathf.PI * 2.0f) * 1.15f;
                Vector3 pos = ceilAnchor + new Vector3(Mathf.Sin(angle) * radius, -Mathf.Cos(angle) * radius, 0f);
                pos.y = Mathf.Max(arenaFloorY + 1.8f, pos.y);
                transform.position = pos;
                _pendulumChain.SetPosition(0, ceilAnchor);
                _pendulumChain.SetPosition(1, pos + Vector3.up * 1.8f);
                SetFrame(pendulumFrames, Mathf.FloorToInt(t * 10f));
                if (Time.frameCount % 6 == 0)
                    PixelVFX.SpawnBurst(pos + Vector3.up * 1.4f, ClockGold, 2, 3.2f, 0.25f, 2f, 0.8f);
                yield return null;
            }

            // 2. Drop gracefully onto the sanctum floor & execute Clock-Hand Cross-Slash Salute!
            Vector3 dropFrom = transform.position;
            t = 0f;
            while (t < 0.36f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.36f);
                transform.position = Vector3.Lerp(dropFrom, _spawnPos, u * u);
                _pendulumChain.SetPosition(0, ceilAnchor);
                _pendulumChain.SetPosition(1, transform.position + Vector3.up * 1.8f);
                yield return null;
            }
            transform.position = _spawnPos;
            _pendulumChain.enabled = false;

            SetFrame(slashFrames, 1);
            CameraFollow.Shake(0.24f, 0.28f);
            CombatFeel.PlaySfx(CombatFeel.DiveSlamSfx, _spawnPos, 0.94f, 0.84f);
            PixelVFX.SpawnEchoBeam(_spawnPos + new Vector3(-3.2f, 3.8f, 0f), _spawnPos + new Vector3(3.2f, 0.4f, 0f), ClockGold, Color.white, 0.32f);
            PixelVFX.SpawnEchoBeam(_spawnPos + new Vector3(-3.2f, 0.4f, 0f), _spawnPos + new Vector3(3.2f, 3.8f, 0f), ClockGold, Color.white, 0.32f);
            PixelVFX.SpawnRingWave(_spawnPos + Vector3.up * 1.8f, ClockGold, 6.4f, 0.50f);
            PixelVFX.SpawnBurst(_spawnPos + Vector3.up * 1.8f, ClockGold, 26, 6.8f, 0.46f, 6f, 1.15f);
            DiegeticHUD.ShowBossBar("SAATLİ SARKAÇ NÖBETÇİSİ", "AŞAMA II MUHAFIZI", maxHp, new[] { 0.50f }, new Color(0.86f, 0.64f, 0.18f, 1f));

            yield return new WaitForSeconds(0.55f);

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
            _pendulumChain.enabled = false;
            _clockLaser.enabled = false;
            _activated = false;
            _isIntroPlaying = false;
            _phase2 = false;
            _isStaggered = false;
            _staggerTimer = 0f;
            _patternIdx = 0;
            _hp = maxHp;
            transform.position = new Vector3(_spawnPos.x, ceilingAnchorY - 1.2f, 0f);
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            _facing = -1;
            CameraFollow.SetZoom(1.0f, 8.0f);
            if (_player != null) _player.ControlsEnabled = true;
            DiegeticHUD.HideBossBar();
            GothicMusicManager.SetBossMusic(false);
        }

        private IEnumerator BossLoop()
        {
            yield return new WaitForSeconds(0.55f);

            while (!_defeated)
            {
                if (_isStaggered)
                {
                    _pendulumChain.enabled = false;
                    _clockLaser.enabled = false;
                    SetSprite(staggerSprite);
                    transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, arenaFloorY, 0f), 14f * Time.deltaTime);
                    _staggerTimer -= Time.deltaTime;
                    if (_staggerTimer <= 0f) _isStaggered = false;
                    yield return null;
                    continue;
                }

                FacePlayer();
                int moveCount = _phase2 ? 4 : 3;
                int move = _patternIdx % moveCount;
                _patternIdx++;

                if (move == 0) yield return StartCoroutine(DoGrandPendulumArc());
                else if (move == 1) yield return StartCoroutine(DoDualRailSawGears());
                else if (move == 2) yield return StartCoroutine(DoDiagonalClockHandCut());
                else yield return StartCoroutine(DoPhase2SteamVentsAndOverheat());

                float rest = _phase2 ? 0.85f : 1.15f;
                float rt = 0f;
                while (rt < rest && !_defeated && !_isStaggered)
                {
                    rt += Time.deltaTime;
                    SetFrame(idleFrames, Mathf.FloorToInt(_animTimer * 5f));
                    yield return null;
                }
            }
        }

        private IEnumerator DoGrandPendulumArc()
        {
            float centerX = (arenaMinX + arenaMaxX) * 0.5f;
            Vector3 anchor = new Vector3(centerX, ceilingAnchorY, 0f);
            float radius = ceilingAnchorY - (arenaFloorY + 0.6f); // sweeps cleanly right across floor!
            float startDeg = (_player != null && _player.transform.position.x < centerX) ? -58f : 58f;
            float endDeg = -startDeg;

            // 1. Float to start apex & anchor visible golden chain!
            Vector3 startPos = anchor + new Vector3(Mathf.Sin(startDeg * Mathf.Deg2Rad) * radius, -Mathf.Cos(startDeg * Mathf.Deg2Rad) * radius, 0f);
            float setupT = 0f;
            while (setupT < 0.45f && !_isStaggered)
            {
                setupT += Time.deltaTime;
                transform.position = Vector3.Lerp(transform.position, startPos, setupT / 0.45f);
                SetFrameClamped(telFrames, setupT / 0.45f);
                _pendulumChain.enabled = true;
                _pendulumChain.SetPosition(0, anchor);
                _pendulumChain.SetPosition(1, transform.position + Vector3.up * 1.9f);
                yield return null;
            }
            if (_isStaggered) { _pendulumChain.enabled = false; yield break; }

            // 2. Swing cleanly across arena (2 sweeps in Phase 2, 1 sweep in Phase 1!)
            int sweeps = _phase2 ? 2 : 1;
            for (int s = 0; s < sweeps; s++)
            {
                float a0 = (s % 2 == 0) ? startDeg : endDeg;
                float a1 = -a0;
                _facing = a1 > a0 ? 1 : -1;
                CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position, 0.85f, 1.05f + s * 0.14f);
                float swingDur = _phase2 ? 0.92f : 1.08f;
                bool hitOnce = false;
                float t = 0f;
                while (t < swingDur && !_isStaggered)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / swingDur);
                    float ease = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI);
                    float deg = Mathf.Lerp(a0, a1, ease);
                    Vector3 p = anchor + new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * radius, -Mathf.Cos(deg * Mathf.Deg2Rad) * radius, 0f);
                    transform.position = p;
                    _pendulumChain.SetPosition(0, anchor);
                    _pendulumChain.SetPosition(1, p + Vector3.up * 1.9f);
                    SetFrame(pendulumFrames, Mathf.FloorToInt(u * 6f));

                    if (!hitOnce && u > 0.12f && u < 0.88f)
                    {
                        Collider2D hit = Physics2D.OverlapCircle((Vector2)p + Vector2.up * 1.25f, 1.25f, _playerMask);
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
                if (_isStaggered) break;
            }
            _pendulumChain.enabled = false;
            // Drop cleanly to floor for punish window
            Vector3 land = new Vector3(Mathf.Clamp(transform.position.x, arenaMinX + 2.5f, arenaMaxX - 2.5f), arenaFloorY, 0f);
            float lt = 0f;
            Vector3 from = transform.position;
            while (lt < 0.25f && !_isStaggered)
            {
                lt += Time.deltaTime;
                transform.position = Vector3.Lerp(from, land, lt / 0.25f);
                yield return null;
            }
            transform.position = land;
        }

        private IEnumerator DoDualRailSawGears()
        {
            // Move to nearest side edge, raise scythe, launch staggered low + rebounding mid-air IPogoable saw-gears!
            float centerX = (arenaMinX + arenaMaxX) * 0.5f;
            float sideX = transform.position.x < centerX ? arenaMinX + 2.2f : arenaMaxX - 2.2f;
            _facing = sideX < centerX ? 1 : -1;
            Vector3 target = new Vector3(sideX, arenaFloorY, 0f);
            float mt = 0f;
            Vector3 from = transform.position;
            while (mt < 0.35f && !_isStaggered)
            {
                mt += Time.deltaTime;
                transform.position = Vector3.Lerp(from, target, mt / 0.35f);
                SetSprite(castSprite);
                yield return null;
            }
            if (_isStaggered) yield break;

            CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position + Vector3.up * 1.6f, 0.85f, 1.32f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.6f, ClockGold, 3.2f, 0.28f);

            // Gear 1: Low floor roller
            SpawnRailSawGear(new Vector3(sideX + _facing * 1.2f, arenaFloorY + 0.65f, 0f), _facing * (_phase2 ? 10.6f : 8.8f), false);
            yield return new WaitForSeconds(0.42f);
            if (_isStaggered || _defeated) yield break;
            // Gear 2: Mid-air track that rebounds ONCE off opposite wall onto the low floor track!
            SpawnRailSawGear(new Vector3(sideX + _facing * 1.2f, arenaFloorY + 2.55f, 0f), _facing * (_phase2 ? 11.4f : 9.4f), true);
            yield return new WaitForSeconds(0.45f);
        }

        private IEnumerator DoDiagonalClockHandCut()
        {
            // Teleport to upper-left or upper-right clock face -> crisp diagonal amber sightline -> diagonal slice into center floor!
            float centerX = (arenaMinX + arenaMaxX) * 0.5f;
            bool leftSide = (_player != null && _player.transform.position.x > centerX);
            Vector3 startPos = new Vector3(leftSide ? arenaMinX + 3.0f : arenaMaxX - 3.0f, arenaFloorY + 6.4f, 0f);
            float destX = Mathf.Clamp(_player != null ? _player.transform.position.x : centerX, arenaMinX + 4.5f, arenaMaxX - 4.5f);
            Vector3 endPos = new Vector3(destX, arenaFloorY, 0f);
            _facing = endPos.x >= startPos.x ? 1 : -1;

            PixelVFX.SpawnBurst(transform.position + Vector3.up * 1.5f, ClockGold, 10, 4.5f, 0.28f, 2f, 0.9f);
            transform.position = startPos;
            PixelVFX.SpawnRingWave(startPos + Vector3.up * 1.4f, ClockGold, 2.8f, 0.26f);

            float telDur = _phase2 ? 0.42f : 0.48f;
            float t = 0f;
            while (t < telDur && !_isStaggered)
            {
                t += Time.deltaTime;
                SetFrameClamped(telFrames, t / telDur);
                _clockLaser.enabled = true;
                _clockLaser.SetPosition(0, startPos + Vector3.up * 1.2f);
                _clockLaser.SetPosition(1, endPos + Vector3.up * 0.5f);
                yield return null;
            }
            _clockLaser.enabled = false;
            if (_isStaggered) yield break;

            CombatFeel.PlayEnemyAttackSfx(startPos, true, 1.15f);
            float dashDur = 0.26f;
            bool hitOnce = false;
            t = 0f;
            while (t < dashDur && !_isStaggered)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dashDur);
                transform.position = Vector3.Lerp(startPos, endPos, u);
                SetFrameClamped(slashFrames, u);
                if (!hitOnce)
                {
                    Collider2D hit = Physics2D.OverlapCircle((Vector2)transform.position + Vector2.up * 1.15f, 1.45f, _playerMask);
                    if (hit != null)
                    {
                        PlayerController pc = hit.GetComponentInParent<PlayerController>();
                        if (pc != null && !pc.IsPogoProtected)
                        {
                            hitOnce = true;
                            pc.TakeDamage(1, new Vector2(_facing, 0.5f), this);
                        }
                    }
                }
                yield return null;
            }
            transform.position = endPos;
            CameraFollow.DirectionalShake(Vector2.down, 0.26f, 0.16f);
            PixelVFX.SpawnBurst(endPos + Vector3.up * 0.3f, ClockGold, 14, 5.4f, 0.34f, 8f, 1.0f);

            // Embedded clock-blade 1.35s punish window!
            float embedT = 0f;
            while (embedT < 1.35f && !_isStaggered && !_defeated)
            {
                embedT += Time.deltaTime;
                SetFrameClamped(slashFrames, 1f);
                yield return null;
            }
        }

        private IEnumerator DoPhase2SteamVentsAndOverheat()
        {
            // Rise to center-high & vent alternating left/right floor grates on I-II-III rhythm (forcing Lantern Pogo!), then overheat!
            float centerX = (arenaMinX + arenaMaxX) * 0.5f;
            Vector3 hover = new Vector3(centerX, arenaFloorY + 4.8f, 0f);
            Vector3 from = transform.position;
            float t = 0f;
            while (t < 0.38f && !_isStaggered)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(from, hover, t / 0.38f);
                SetSprite(castSprite);
                yield return null;
            }
            if (_isStaggered) yield break;

            for (int beat = 0; beat < 2; beat++)
            {
                bool ventLeft = (beat % 2 == 0);
                float ventCenterX = ventLeft ? (arenaMinX + (centerX - arenaMinX) * 0.5f) : (centerX + (arenaMaxX - centerX) * 0.5f);
                float ventHalfW = (arenaMaxX - arenaMinX) * 0.24f;

                // Amber I-II-III floor grate telegraph!
                for (int k = 0; k < 3; k++)
                {
                    CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, new Vector3(ventCenterX, arenaFloorY, 0f), 0.55f, 1.25f + k * 0.15f);
                    PixelVFX.SpawnBurst(new Vector3(ventCenterX + Random.Range(-ventHalfW, ventHalfW), arenaFloorY + 0.15f, 0f),
                        ClockGold, 8, 3.2f, 0.26f, -3f, 0.9f);
                    yield return new WaitForSeconds(0.22f);
                    if (_isStaggered || _defeated) yield break;
                }

                // Steam vent eruption!
                CameraFollow.Shake(0.20f, 0.20f);
                for (float vx = ventCenterX - ventHalfW; vx <= ventCenterX + ventHalfW; vx += 2.2f)
                {
                    PixelVFX.SpawnSmokePuff(new Vector3(vx, arenaFloorY + 1.2f, 0f), new Color(1f, 0.86f, 0.56f, 0.82f), 4, 4.8f, 0.50f, -2f, 1.5f);
                }
                Collider2D hit = Physics2D.OverlapBox(new Vector2(ventCenterX, arenaFloorY + 1.6f), new Vector2(ventHalfW * 2f, 3.0f), 0f, _playerMask);
                if (hit != null)
                {
                    PlayerController pc = hit.GetComponentInParent<PlayerController>();
                    if (pc != null && !pc.IsPogoProtected) pc.TakeDamage(1, Vector2.up);
                }
                yield return new WaitForSeconds(0.30f);
            }

            // Overheated Clockwork Stagger drop (2.0s generous punish!)
            transform.position = new Vector3(centerX, arenaFloorY, 0f);
            _isStaggered = true;
            _staggerTimer = 2.0f;
            CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.1f, "AŞIRI ISINDI!", ClockGold, 1.15f, 2.5f);
        }

        private void SpawnRailSawGear(Vector3 pos, float vx, bool reboundHigh)
        {
            GameObject g = new GameObject("ClockworkSawGear");
            g.layer = LayerMask.NameToLayer("Hazard") >= 0 ? LayerMask.NameToLayer("Hazard") : 12;
            g.transform.position = pos;
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = sawGearSprite != null ? sawGearSprite : PixelVFX.GetPixelSprite();
            sr.material = PixelVFX.GetUnlitMaterial();
            sr.sortingOrder = 17;
            sr.transform.localScale = Vector3.one * 0.82f;

            CircleCollider2D col = g.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.78f;

            PogoRelaySensor pogo = g.AddComponent<PogoRelaySensor>();
            pogo.bounceMultiplier = 1.14f;
            pogo.sparkColor = ClockGold;

            StartCoroutine(AnimateRailGear(g, vx, reboundHigh));
            _spawnedHazards.Add(g);
        }

        private IEnumerator AnimateRailGear(GameObject gear, float vx, bool canRebound)
        {
            float age = 0f;
            bool rebounded = false;
            while (gear != null && age < 4.5f && !_defeated)
            {
                float dt = Time.deltaTime;
                age += dt;
                Vector3 p = gear.transform.position + new Vector3(vx * dt, 0f, 0f);
                if (p.x <= arenaMinX + 0.4f || p.x >= arenaMaxX - 0.4f)
                {
                    if (canRebound && !rebounded)
                    {
                        rebounded = true;
                        vx = -vx * 0.92f;
                        p.y = arenaFloorY + 0.65f; // drops onto low floor track on rebound!
                        PixelVFX.SpawnBurst(p, ClockGold, 10, 4.5f, 0.28f, 4f, 0.9f);
                    }
                    else break;
                }
                gear.transform.position = p;
                gear.transform.Rotate(0f, 0f, -vx * 65f * dt);

                Collider2D hit = Physics2D.OverlapCircle(p, 0.56f, _playerMask);
                if (hit != null)
                {
                    PlayerController pc = hit.GetComponentInParent<PlayerController>();
                    if (pc != null && !pc.IsPogoProtected)
                    {
                        pc.TakeDamage(1, new Vector2(vx >= 0f ? 1f : -1f, 0.45f));
                        break;
                    }
                }
                yield return null;
            }
            if (gear != null) Destroy(gear);
        }

        private void SpawnPhase2EchoLanterns()
        {
            float centerX = (arenaMinX + arenaMaxX) * 0.5f;
            float[] xs = { centerX - 5.8f, centerX + 5.8f };
            for (int i = 0; i < xs.Length; i++)
            {
                GameObject l = new GameObject($"ClockworkEchoLantern_{i}");
                l.layer = LayerMask.NameToLayer("Enemy") >= 0 ? LayerMask.NameToLayer("Enemy") : 11;
                l.transform.position = new Vector3(xs[i], arenaFloorY + 3.0f, 0f);
                SpriteRenderer sr = l.AddComponent<SpriteRenderer>();
                sr.sprite = lanternOrbSprite != null ? lanternOrbSprite : PixelVFX.GetPixelSprite();
                sr.material = PixelVFX.GetUnlitMaterial();
                sr.sortingOrder = 15;
                sr.transform.localScale = Vector3.one * 0.72f;
                CircleCollider2D col = l.AddComponent<CircleCollider2D>();
                col.isTrigger = true; col.radius = 0.92f;
                PogoRelaySensor pogo = l.AddComponent<PogoRelaySensor>();
                pogo.bounceMultiplier = 1.15f;
                pogo.sparkColor = ClockGold;
                Light2D lt = new GameObject("LanternGlow").AddComponent<Light2D>();
                lt.transform.SetParent(l.transform, false);
                lt.lightType = Light2D.LightType.Point;
                lt.color = ClockGold; lt.intensity = 1.8f; lt.pointLightOuterRadius = 3.4f;
                PixelVFX.SpawnRingWave(l.transform.position, ClockGold, 3.0f, 0.34f);
                _phase2Lanterns.Add(l);
            }
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_defeated || _isIntroPlaying) return HitResponse.None;
            if (!_activated) ActivateBoss();

            int dmg = hit.damage + (_isStaggered ? 1 : 0);
            bool isCrit = hit.isCrit || _isStaggered;
            _hp = Mathf.Max(0, _hp - dmg);
            DiegeticHUD.UpdateBossHp(_hp, maxHp);

            _flashTimer = 0.095f;
            if (spriteRenderer != null) spriteRenderer.sharedMaterial = CombatFeel.GetWhiteFlashMaterial();
            EntityFluidAnimator fluid = GetComponentInChildren<EntityFluidAnimator>();
            if (fluid != null) fluid.TriggerHitRecoil(hit.hitDir, isCrit || hit.weight >= HitWeight.Heavy);
            CombatFeel.TriggerHitImpact(hit.hitPoint, new Vector2(hit.hitDir, 0.2f), isCrit ? HitWeight.Crit : hit.weight, isCrit);
            CombatFeel.SpawnDamagePopup(hit.hitPoint + Vector3.up * 0.5f, isCrit ? $"KRİTİK -{dmg}" : $"-{dmg}",
                isCrit ? new Color(1f, 0.90f, 0.32f, 1f) : Color.white, isCrit ? 1.08f : 0.92f, 2.2f);

            if (!_phase2 && _hp > 0 && _hp <= maxHp / 2)
            {
                _phase2 = true;
                CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.5f, "ZAMAN HIZLANIYOR!", ClockGold, 1.35f, 3.0f);
                CameraFollow.Shake(0.32f, 0.35f);
                CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position, 1.0f, 0.78f);
                SpawnPhase2EchoLanterns();
            }

            if (_hp <= 0)
            {
                DefeatBoss();
                return HitResponse.Killed;
            }
            return HitResponse.Damaged;
        }

        public void OnParried(int parryDir)
        {
            if (_defeated) return;
            _pendulumChain.enabled = false;
            _clockLaser.enabled = false;
            _isStaggered = true;
            _staggerTimer = 2.2f;
            CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.2f, "ÇARK KIRILDI!", ClockGold, 1.25f, 2.6f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.5f, ClockGold, 4.8f, 0.38f);
        }

        private void DefeatBoss()
        {
            _defeated = true;
            _isIntroPlaying = false;
            if (_aiRoutine != null) StopCoroutine(_aiRoutine);
            CleanupAll();
            _pendulumChain.enabled = false;
            _clockLaser.enabled = false;
            DiegeticHUD.HideBossBar();
            GothicMusicManager.SetBossMusic(false);

            Vector3 c = transform.position + Vector3.up * 1.8f;
            HitStopManager.Trigger(0.15f);
            CameraFollow.Shake(0.24f, 0.48f);
            CombatFeel.PlaySfx(RetroAudioGenerator.CreateBossDefeatClip(), c, 0.96f, 1.0f, 0f);
            PixelVFX.SpawnBloodSplatter(c, Vector2.up, 34, true, new Color(0.92f, 0.64f, 0.16f, 1f));
            PixelVFX.SpawnRingWave(c, ClockGold, 8.0f, 0.55f);
            PixelVFX.SpawnBurst(c, ClockGold, 36, 8.2f, 0.68f, 8f, 1.3f);

            if (exitGate != null) exitGate.ForceOpen();
            gameObject.SetActive(false);
        }

        private void CleanupAll()
        {
            for (int i = 0; i < _spawnedHazards.Count; i++)
                if (_spawnedHazards[i] != null) Destroy(_spawnedHazards[i]);
            _spawnedHazards.Clear();
            for (int i = 0; i < _phase2Lanterns.Count; i++)
                if (_phase2Lanterns[i] != null) Destroy(_phase2Lanterns[i]);
            _phase2Lanterns.Clear();
        }

        private void FacePlayer() { if (_player != null) _facing = _player.transform.position.x >= transform.position.x ? 1 : -1; }
        private void SetSprite(Sprite s) { if (spriteRenderer != null && s != null) spriteRenderer.sprite = s; }
        private void SetFrame(Sprite[] arr, int i) { if (spriteRenderer != null && arr != null && arr.Length > 0) spriteRenderer.sprite = arr[Mathf.Abs(i) % arr.Length]; }
        private void SetFrameClamped(Sprite[] arr, float u) { if (spriteRenderer != null && arr != null && arr.Length > 0) spriteRenderer.sprite = arr[Mathf.Clamp(Mathf.FloorToInt(u * arr.Length), 0, arr.Length - 1)]; }
    }
}
