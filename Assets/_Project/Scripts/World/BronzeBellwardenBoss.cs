using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// STAGE 1 BOSS (100% Built from 0 — The Messenger Inspired):
    /// THE BRONZE BELLWARDEN (Tunç Çan Muhafızı) — 22 HP, 2 Phases.
    /// Zero passive contact spam; pure rhythmic telegraph -> dodge/pogo -> punish loop:
    ///   1. Vaulting Bell-Slam + Molten Bronze-Gold Ground Shockwaves (Phase 2: double-beat + chime shards)
    ///   2. Bouncing Resonance Chime-Orbs (IPogoable Cloudstep Playground -> "CLOUDSTEP CRIT!" 3 dmg!)
    ///   3. Parryable Bull-Charge Bell Sweep -> 2.0s Stagger punish window!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BronzeBellwardenBoss : MonoBehaviour, IDamageable, IParryableAttacker, IBossShowIntro
    {
        [Header("Sprites (Row 0 of v7_bosses_and_enemies_hd64)")]
        public Sprite[] idleFrames;
        public Sprite[] walkFrames;
        public Sprite[] telFrames;
        public Sprite[] leapFrames;
        public Sprite slamSprite;
        public Sprite staggerSprite;
        public Sprite chimeOrbSprite;
        public Sprite shockwaveSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D bossLight;

        [Header("Arena & Progression")]
        public float arenaMinX = 183.2f;
        public float arenaMaxX = 207.8f;
        public float arenaFloorY = 4.0f;
        public float activationPlayerX = 185.0f;
        public bool requireDoorTrigger = true;
        public int maxHp = 22;
        public ResonanceGate exitGate;

        public bool IsDefeated => _defeated;
        private Vector2 _chamberCenter;
        private float _chamberZoom = 1.12f;
        private bool _hasChamberFraming;

        private PlayerController _player;
        private Material _origMat;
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

        private static readonly Color BronzeGold = new Color(1.00f, 0.74f, 0.26f, 1f);

        private void Awake()
        {
            _spawnPos = transform.position;
            _hp = maxHp;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (bossLight == null) bossLight = GetComponentInChildren<Light2D>();
            if (spriteRenderer != null)
            {
                _origMat = spriteRenderer.sharedMaterial;
                spriteRenderer.enabled = false; // Hidden high in belfry rafters until dramatic entrance drop!
            }
            int pLayer = LayerMask.NameToLayer("Player");
            _playerMask = 1 << (pLayer >= 0 ? pLayer : 8);
            GetComponent<BoxCollider2D>().isTrigger = true;
            transform.position = _spawnPos + Vector3.up * 10.5f;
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
                Mathf.Abs(_player.transform.position.y - arenaFloorY) < 6f)
            {
                ActivateBoss();
            }
            if (!_activated)
            {
                SetFrame(idleFrames, Mathf.FloorToInt(_animTimer * 3.5f));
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
            // Theatrical Boss Show Intro Sequence (Camera spotlight -> Rafter plunge -> Double Bell-Mace Show Slam -> Roar -> Standoff!)
            if (_player != null) _player.ControlsEnabled = false;
            CinematicLetterbox.SetActive(true);
            if (CameraFollow.Instance != null)
                CameraFollow.Instance.SetCutsceneTarget(new Vector2(_spawnPos.x - 1.5f, _spawnPos.y + 3.2f), 0.35f);
            CameraFollow.SetZoom(0.92f, 4.5f);

            if (DiegeticHUD.Instance != null)
                DiegeticHUD.Instance.ShowStageBanner("AŞAMA I MUHAFIZI", "TUNÇ ÇAN MUHAFIZI");

            Vector3 dropStart = _spawnPos + Vector3.up * 10.5f;
            transform.position = dropStart;
            _facing = -1;
            if (spriteRenderer != null) spriteRenderer.enabled = true;
            CombatFeel.PlayBellSfx(CombatFeel.BellChimeSfx, _spawnPos, 0.95f, 0.68f);

            yield return new WaitForSeconds(0.45f);

            // 1. Plunge from the vaulted foundry rafters onto the sanctum floor!
            float t = 0f;
            const float dropDur = 0.44f;
            while (t < dropDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dropDur);
                transform.position = Vector3.Lerp(dropStart, _spawnPos, u * u);
                SetFrameClamped(leapFrames, u);
                UpdateLight(BronzeGold, Mathf.Lerp(1.4f, 3.6f, u));
                yield return null;
            }
            transform.position = _spawnPos;
            SetSprite(slamSprite);
            CameraFollow.DirectionalShake(Vector2.down, 0.28f, 0.32f);
            CombatFeel.PlaySfx(CombatFeel.DiveSlamSfx, _spawnPos, 0.98f, 0.68f);
            PixelVFX.SpawnRingWave(_spawnPos + Vector3.up * 0.4f, BronzeGold, 6.8f, 0.55f);
            PixelVFX.SpawnBurst(_spawnPos + Vector3.up * 0.4f, BronzeGold, 28, 7.2f, 0.50f, 9f, 1.2f);
            PixelVFX.SpawnSmokePuff(_spawnPos + Vector3.up * 0.25f, new Color(0.75f, 0.68f, 0.58f, 0.78f), 10, 3.8f, 0.56f, 0.6f, 2.2f);

            yield return new WaitForSeconds(0.45f);

            // 2. SIGNATURE SHOW MOVE — Double Ceremonial Bell-Mace Floor Slam & War-Cry!
            for (int beat = 0; beat < 2; beat++)
            {
                float wind = 0f;
                while (wind < 0.28f)
                {
                    wind += Time.deltaTime;
                    SetFrameClamped(telFrames, wind / 0.28f);
                    UpdateLight(new Color(1f, 0.62f, 0.20f, 1f), Mathf.Lerp(1.6f, 3.4f, wind / 0.28f));
                    yield return null;
                }
                SetSprite(slamSprite);
                CameraFollow.DirectionalShake(Vector2.down, 0.24f, 0.20f);
                CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, _spawnPos, 0.92f, 0.74f + beat * 0.10f);
                PixelVFX.SpawnRingWave(_spawnPos + Vector3.up * 0.6f, BronzeGold, 5.4f + beat * 2.0f, 0.42f);
                PixelVFX.SpawnBurst(_spawnPos + Vector3.up * 0.6f, BronzeGold, 18, 6.4f, 0.42f, 8f, 1.1f);
                yield return new WaitForSeconds(0.24f);
            }

            // 3. Roar & frame isolated Boss Chamber cleanly!
            CombatFeel.PlaySfx(RetroAudioGenerator.CreateBossRoarClip(), _spawnPos, 0.95f, 0.92f, 0f);
            PixelVFX.SpawnLightFlash(_spawnPos + Vector3.up * 2.0f, BronzeGold, 4.2f, 9.0f, 0.36f);
            DiegeticHUD.ShowBossBar("TUNÇ ÇAN MUHAFIZI", "AŞAMA I MUHAFIZI", maxHp, new[] { 0.50f }, new Color(0.84f, 0.48f, 0.16f, 1f));

            yield return new WaitForSeconds(0.48f);

            SetFrame(idleFrames, 0);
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
            CleanupHazards();
            _activated = false;
            _isIntroPlaying = false;
            _phase2 = false;
            _isStaggered = false;
            _staggerTimer = 0f;
            _patternIdx = 0;
            _hp = maxHp;
            transform.position = _spawnPos + Vector3.up * 10.5f;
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
                    SetSprite(staggerSprite);
                    UpdateLight(new Color(1f, 0.86f, 0.42f, 1f), 1.0f);
                    _staggerTimer -= Time.deltaTime;
                    if (_staggerTimer <= 0f) _isStaggered = false;
                    yield return null;
                    continue;
                }

                FacePlayer();
                int move = _patternIdx % 3;
                _patternIdx++;

                if (move == 0) yield return StartCoroutine(DoVaultingBellSlam());
                else if (move == 1) yield return StartCoroutine(DoBouncingChimeOrbs());
                else yield return StartCoroutine(DoBullChargeSweep());

                // Clean rhythmic punish window (The Messenger style — ZERO cheap instant overlap!)
                float rest = _phase2 ? 0.95f : 1.25f;
                float rt = 0f;
                while (rt < rest && !_defeated && !_isStaggered)
                {
                    rt += Time.deltaTime;
                    SetFrame(idleFrames, Mathf.FloorToInt(_animTimer * 5f));
                    UpdateLight(BronzeGold, 1.25f);
                    yield return null;
                }
            }
        }

        private IEnumerator DoVaultingBellSlam()
        {
            float tempo = _phase2 ? 1.22f : 1.0f;
            // 1. Crouch Telegraph
            float telDur = 0.48f / tempo;
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.4f, BronzeGold, 2.8f, 0.30f);
            CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position, 0.72f, 0.90f);
            float t = 0f;
            while (t < telDur && !_isStaggered)
            {
                t += Time.deltaTime;
                SetFrameClamped(telFrames, t / telDur);
                UpdateLight(new Color(1f, 0.56f, 0.18f, 1f), Mathf.Lerp(1.4f, 3.0f, t / telDur));
                yield return null;
            }
            if (_isStaggered) yield break;

            // 2. High Parabolic Vault toward Player X
            Vector3 start = transform.position;
            float targetX = _player != null
                ? Mathf.Clamp(_player.transform.position.x, arenaMinX + 2.0f, arenaMaxX - 2.0f)
                : (arenaMinX + arenaMaxX) * 0.5f;
            Vector3 end = new Vector3(targetX, arenaFloorY, 0f);
            float leapDur = 0.62f / tempo;
            float peakH = 5.4f;
            t = 0f;
            while (t < leapDur && !_isStaggered)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / leapDur);
                float arcY = 4f * peakH * u * (1f - u);
                transform.position = Vector3.Lerp(start, end, u) + Vector3.up * arcY;
                SetFrameClamped(leapFrames, u);
                UpdateLight(BronzeGold, 2.8f);
                yield return null;
            }
            transform.position = end;
            if (_isStaggered) yield break;

            // 3. Earth-Shattering Bronze Bell-Slam + Twin Molten Bronze Shockwaves!
            SetSprite(slamSprite);
            CameraFollow.DirectionalShake(Vector2.down, 0.42f, 0.22f);
            CombatFeel.PlaySfx(CombatFeel.DiveSlamSfx, transform.position, 0.96f, 0.74f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 0.25f, BronzeGold, 4.8f, 0.36f);
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.3f, BronzeGold, 18, 6.2f, 0.42f, 9f, 1.05f);

            DamagePlayerInBox((Vector2)transform.position + Vector2.up * 1.15f, new Vector2(3.2f, 2.0f), 1, false);
            SpawnBronzeShockwave(transform.position + Vector3.left * 0.9f, -1f, _phase2 ? 10.6f : 9.0f);
            SpawnBronzeShockwave(transform.position + Vector3.right * 0.9f, 1f, _phase2 ? 10.6f : 9.0f);

            if (_phase2)
            {
                yield return new WaitForSeconds(0.28f);
                if (!_defeated && !_isStaggered)
                {
                    CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position, 0.78f, 1.12f);
                    SpawnBronzeShockwave(transform.position + Vector3.left * 0.5f, -1f, 7.6f);
                    SpawnBronzeShockwave(transform.position + Vector3.right * 0.5f, 1f, 7.6f);
                }
            }
            yield return new WaitForSeconds(0.32f);
        }

        private IEnumerator DoBouncingChimeOrbs()
        {
            // Strike chest-bell to release 3 rhythmic IPogoable bouncing Chime-Orbs!
            float telDur = _phase2 ? 0.38f : 0.48f;
            CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position + Vector3.up * 1.8f, 0.90f, 1.08f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.6f, new Color(1f, 0.92f, 0.46f, 1f), 3.6f, 0.32f);
            float t = 0f;
            while (t < telDur && !_isStaggered)
            {
                t += Time.deltaTime;
                SetFrameClamped(telFrames, t / telDur);
                yield return null;
            }
            if (_isStaggered) yield break;

            SetSprite(slamSprite);
            int orbCount = _phase2 ? 4 : 3;
            for (int i = 0; i < orbCount; i++)
            {
                if (_defeated || _isStaggered) yield break;
                FacePlayer();
                float spdX = _facing * (5.6f + i * 1.15f);
                float vy = 7.4f + (i % 2) * 1.8f;
                SpawnBouncingChimeOrb(transform.position + new Vector3(_facing * 1.2f, 1.65f, 0f), new Vector2(spdX, vy));
                CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position, 0.65f, 1.22f + i * 0.08f);
                yield return new WaitForSeconds(_phase2 ? 0.24f : 0.30f);
            }
            yield return new WaitForSeconds(0.35f);
        }

        private IEnumerator DoBullChargeSweep()
        {
            FacePlayer();
            float telDur = _phase2 ? 0.42f : 0.52f;
            CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.1f, "!", new Color(1f, 0.36f, 0.22f, 1f), 1.2f, 1.4f);
            CombatFeel.PlayEnemyAttackSfx(transform.position, true, 0.72f);
            float t = 0f;
            while (t < telDur && !_isStaggered)
            {
                t += Time.deltaTime;
                SetFrameClamped(telFrames, t / telDur);
                UpdateLight(new Color(1f, 0.28f, 0.16f, 1f), Mathf.Lerp(1.6f, 3.2f, t / telDur));
                yield return null;
            }
            if (_isStaggered) yield break;

            float rushSpeed = _phase2 ? 14.8f : 12.2f;
            float rushDur = 0.88f;
            bool hitOnce = false;
            t = 0f;
            while (t < rushDur && !_isStaggered)
            {
                t += Time.deltaTime;
                Vector3 p = transform.position;
                p.x += _facing * rushSpeed * Time.deltaTime;
                if (p.x <= arenaMinX + 0.8f || p.x >= arenaMaxX - 0.8f)
                {
                    p.x = Mathf.Clamp(p.x, arenaMinX + 0.8f, arenaMaxX - 0.8f);
                    transform.position = p;
                    CameraFollow.Shake(0.22f, 0.16f);
                    break;
                }
                transform.position = p;
                SetFrame(walkFrames, Mathf.FloorToInt(_animTimer * 12f));
                UpdateLight(new Color(1f, 0.40f, 0.16f, 1f), 2.8f);

                if (!hitOnce)
                {
                    if (DamagePlayerInBox((Vector2)transform.position + new Vector2(_facing * 0.9f, 1.1f), new Vector2(2.4f, 1.85f), 1, true))
                        hitOnce = true;
                }
                yield return null;
            }
            if (!_isStaggered)
            {
                SetSprite(slamSprite);
                yield return new WaitForSeconds(0.26f);
            }
        }

        private bool DamagePlayerInBox(Vector2 center, Vector2 size, int dmg, bool parryable)
        {
            Collider2D hit = Physics2D.OverlapBox(center, size, 0f, _playerMask);
            if (hit == null) return false;
            PlayerController pc = hit.GetComponentInParent<PlayerController>();
            if (pc == null || pc.IsPogoProtected) return false;
            pc.TakeDamage(dmg, new Vector2(_facing, 0.55f), parryable ? this : null);
            return true;
        }

        private void SpawnBronzeShockwave(Vector3 pos, float dirX, float spd)
        {
            if (shockwaveSprite == null) return;
            GameObject swObj = new GameObject("BellwardenShockwave");
            swObj.transform.position = pos;
            BossShockwave sw = swObj.AddComponent<BossShockwave>();
            sw.Launch(dirX, spd, shockwaveSprite, BronzeGold);
            _spawnedHazards.Add(swObj);
        }

        private void SpawnBouncingChimeOrb(Vector3 pos, Vector2 initVel)
        {
            GameObject o = new GameObject("BouncingChimeOrb");
            o.layer = LayerMask.NameToLayer("Hazard") >= 0 ? LayerMask.NameToLayer("Hazard") : 12;
            o.transform.position = pos;
            SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
            sr.sprite = chimeOrbSprite != null ? chimeOrbSprite : PixelVFX.GetPixelSprite();
            sr.material = PixelVFX.GetUnlitMaterial();
            sr.sortingOrder = 17;
            sr.transform.localScale = Vector3.one * 0.72f;

            CircleCollider2D col = o.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.75f;

            PogoRelaySensor pogo = o.AddComponent<PogoRelaySensor>();
            pogo.bounceMultiplier = 1.12f;
            pogo.sparkColor = new Color(1f, 0.90f, 0.42f, 1f);

            Light2D lt = new GameObject("OrbLight").AddComponent<Light2D>();
            lt.transform.SetParent(o.transform, false);
            lt.lightType = Light2D.LightType.Point;
            lt.color = BronzeGold;
            lt.intensity = 1.6f;
            lt.pointLightOuterRadius = 2.8f;

            StartCoroutine(AnimateBouncingOrb(o, initVel));
            _spawnedHazards.Add(o);
        }

        private IEnumerator AnimateBouncingOrb(GameObject orb, Vector2 vel)
        {
            float age = 0f;
            while (orb != null && age < 4.6f && !_defeated)
            {
                float dt = Time.deltaTime;
                age += dt;
                vel.y -= 18.5f * dt;
                Vector3 p = orb.transform.position + (Vector3)(vel * dt);
                if (p.y <= arenaFloorY + 0.55f)
                {
                    p.y = arenaFloorY + 0.55f;
                    vel.y = Mathf.Abs(vel.y) * 0.88f;
                    if (vel.y < 6.8f) vel.y = 7.4f;
                    PixelVFX.SpawnRingWave(new Vector3(p.x, arenaFloorY + 0.1f, 0f), BronzeGold, 1.5f, 0.18f);
                }
                if (p.x <= arenaMinX + 0.5f || p.x >= arenaMaxX - 0.5f)
                {
                    vel.x = -vel.x;
                    p.x = Mathf.Clamp(p.x, arenaMinX + 0.5f, arenaMaxX - 0.5f);
                }
                orb.transform.position = p;
                orb.transform.Rotate(0f, 0f, -vel.x * 48f * dt);

                Collider2D hit = Physics2D.OverlapCircle(p, 0.50f, _playerMask);
                if (hit != null)
                {
                    PlayerController pc = hit.GetComponentInParent<PlayerController>();
                    if (pc != null && !pc.IsPogoProtected)
                    {
                        pc.TakeDamage(1, new Vector2(vel.x >= 0f ? 1f : -1f, 0.5f));
                        break;
                    }
                }
                yield return null;
            }
            if (orb != null) Destroy(orb);
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_defeated || _isIntroPlaying) return HitResponse.None;
            if (!_activated) ActivateBoss();

            // Cloudstep Crit: Striking Bellwarden mid-air within 1.45s after hitting a Chime-Orb deals 3 dmg!
            bool cloudstepCrit = (_player != null && !_player.IsGrounded) && (Time.time - MeleeAndPogo.LastCloudstepPogoTime <= 1.45f);
            int dmg = cloudstepCrit ? 3 : (hit.damage + (_isStaggered ? 1 : 0));
            bool isCrit = cloudstepCrit || hit.isCrit || _isStaggered;

            _hp = Mathf.Max(0, _hp - dmg);
            DiegeticHUD.UpdateBossHp(_hp, maxHp);

            _flashTimer = 0.095f;
            if (spriteRenderer != null) spriteRenderer.sharedMaterial = CombatFeel.GetWhiteFlashMaterial();
            EntityFluidAnimator fluid = GetComponentInChildren<EntityFluidAnimator>();
            if (fluid != null) fluid.TriggerHitRecoil(hit.hitDir, isCrit || hit.weight >= HitWeight.Heavy);
            CombatFeel.TriggerHitImpact(hit.hitPoint, new Vector2(hit.hitDir, 0.2f), isCrit ? HitWeight.Crit : hit.weight, isCrit);
            if (cloudstepCrit)
            {
                CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.1f, "CLOUDSTEP KRİTİK! -3", new Color(1f, 0.94f, 0.34f, 1f), 1.22f, 2.8f);
            }
            else
            {
                CombatFeel.SpawnDamagePopup(hit.hitPoint + Vector3.up * 0.5f, isCrit ? $"KRİTİK -{dmg}" : $"-{dmg}",
                    isCrit ? new Color(1f, 0.88f, 0.28f, 1f) : Color.white, isCrit ? 1.08f : 0.92f, 2.2f);
            }

            if (!_phase2 && _hp > 0 && _hp <= maxHp / 2)
            {
                _phase2 = true;
                CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.5f, "ÇANIN GAZABI!", new Color(1f, 0.52f, 0.16f, 1f), 1.35f, 3.0f);
                CameraFollow.Shake(0.32f, 0.35f);
                CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position, 1.0f, 0.62f);
                PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.5f, BronzeGold, 6.2f, 0.45f);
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
            _isStaggered = true;
            _staggerTimer = 2.0f;
            CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 3.2f, "SERSEMLEDİ!", new Color(1f, 0.92f, 0.36f, 1f), 1.25f, 2.6f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.5f, BronzeGold, 4.4f, 0.38f);
        }

        private void DefeatBoss()
        {
            _defeated = true;
            _isIntroPlaying = false;
            if (_aiRoutine != null) StopCoroutine(_aiRoutine);
            CleanupHazards();
            DiegeticHUD.HideBossBar();
            GothicMusicManager.SetBossMusic(false);

            Vector3 c = transform.position + Vector3.up * 1.6f;
            HitStopManager.Trigger(0.14f);
            CameraFollow.Shake(0.24f, 0.45f);
            CombatFeel.PlaySfx(RetroAudioGenerator.CreateBossDefeatClip(), c, 0.96f, 1.0f, 0f);
            PixelVFX.SpawnBloodSplatter(c, Vector2.up, 34, true, new Color(0.84f, 0.42f, 0.12f, 1f));
            PixelVFX.SpawnRingWave(c, BronzeGold, 7.5f, 0.55f);
            PixelVFX.SpawnBurst(c, BronzeGold, 32, 7.8f, 0.65f, 8f, 1.25f);

            if (exitGate != null) exitGate.ForceOpen();
            gameObject.SetActive(false);
        }

        private void CleanupHazards()
        {
            for (int i = 0; i < _spawnedHazards.Count; i++)
                if (_spawnedHazards[i] != null) Destroy(_spawnedHazards[i]);
            _spawnedHazards.Clear();
        }

        private void FacePlayer()
        {
            if (_player == null) return;
            _facing = _player.transform.position.x >= transform.position.x ? 1 : -1;
        }

        private void SetSprite(Sprite s) { if (spriteRenderer != null && s != null) spriteRenderer.sprite = s; }
        private void SetFrame(Sprite[] arr, int i) { if (spriteRenderer != null && arr != null && arr.Length > 0) spriteRenderer.sprite = arr[Mathf.Abs(i) % arr.Length]; }
        private void SetFrameClamped(Sprite[] arr, float u) { if (spriteRenderer != null && arr != null && arr.Length > 0) spriteRenderer.sprite = arr[Mathf.Clamp(Mathf.FloorToInt(u * arr.Length), 0, arr.Length - 1)]; }
        private void UpdateLight(Color col, float intensity) { if (bossLight != null) { bossLight.color = col; bossLight.intensity = intensity; } }
    }
}
