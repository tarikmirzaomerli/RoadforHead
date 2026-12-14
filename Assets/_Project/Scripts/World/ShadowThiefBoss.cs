using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Cutscene;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Sweeping dark shadow-flame ground shockwave unleashed by ShadowThiefBoss & MossyStoneGuardian.
    /// Can be jumped over OR Aerial-Pogoed off! Runs on LayerHazard with Kinematic RB + explicit overlap check.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BossShockwave : MonoBehaviour
    {
        public float speed = 10.5f;
        public float lifetime = 3.2f;
        private float _dir = -1f;
        private float _age;
        private int _playerMask;
        private bool _hitPlayer;

        public void Launch(float dirX, float spd, Sprite spr, Color? lightTint = null)
        {
            _dir = dirX >= 0f ? 1f : -1f;
            speed = spd;

            int hazLayer = LayerMask.NameToLayer("Hazard");
            gameObject.layer = hazLayer >= 0 ? hazLayer : 12;
            int pLayer = LayerMask.NameToLayer("Player");
            _playerMask = 1 << (pLayer >= 0 ? pLayer : 8);

            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.flipX = _dir < 0f;
            sr.material = PixelVFX.GetUnlitMaterial();
            sr.sortingOrder = 17;
            if (lightTint.HasValue) sr.color = Color.Lerp(Color.white, lightTint.Value, 0.55f);

            Rigidbody2D rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.45f, 1.15f);
            col.offset = new Vector2(0f, 0.55f);

            GameObject lObj = new GameObject("WaveLight");
            lObj.transform.SetParent(transform, false);
            lObj.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            Light2D lt = lObj.AddComponent<Light2D>();
            lt.lightType = Light2D.LightType.Point;
            lt.color = lightTint ?? new Color(0.68f, 0.25f, 1f, 1f);
            lt.intensity = 1.65f;
            lt.pointLightOuterRadius = 3.2f;
        }

        public void OnPogoed()
        {
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.8f, new Color(1f, 0.90f, 0.45f, 1f), 9, 4.4f, 0.28f, 3f, 0.95f);
            PixelVFX.SpawnLightFlash(transform.position + Vector3.up * 0.8f, new Color(1f, 0.88f, 0.42f, 1f), 2.4f, 3.8f, 0.18f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }
            transform.position += new Vector3(_dir * speed * dt, 0f, 0f);

            if (!_hitPlayer)
            {
                Collider2D hit = Physics2D.OverlapBox((Vector2)transform.position + new Vector2(0f, 0.55f),
                    new Vector2(1.35f, 1.05f), 0f, _playerMask);
                if (hit != null)
                {
                    PlayerController pc = hit.GetComponentInParent<PlayerController>();
                    if (pc != null && !pc.IsPogoProtected)
                    {
                        _hitPlayer = true;
                        pc.TakeDamage(1, new Vector2(_dir, 0.65f));
                    }
                }
            }
        }
    }

    /// <summary>
    /// REDESIGNED FROM SCRATCH — FINAL BOSS: "BAŞSIZLARIN GÖLGESİ"
    /// Full 24-frame animated Hollow Knight / Blasphemous-caliber 3-Phase Boss Duel!
    /// - Continuous animated billowing cloak & glowing statue head (ZERO frozen statue!).
    /// - Move 1: Shadow Dash-Cleave (telegraph glint -> high-speed horizontal cleave + afterimages -> jump/pogo over!).
    /// - Move 2: Abyssal Leap & Meteor Plunge Slam (leaps skyward tracking Traveler -> slams down unleashing twin shockwaves!).
    /// - Move 3: Shadow Blink-Strike (Phase 2/3 vanishes in violet smoke -> reappears behind Traveler -> slashes!).
    /// - Move 4: Arcane Head-Orb Spread (3 deflectable purple orbs -> deflecting golden back into Boss shatters shield & staggers!).
    /// - Phase 1 Shield shattered by Arena Bells, Charged Resonance Wave, or Deflected Orbs -> Kneels in Golden Stagger!
    /// - Phase 2 Corrupts Right Bell into FragileBell! Phase 3 Eclipse Rhythm erupts side spikes & awakens 2 Lantern Moths!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ShadowThiefBoss : MonoBehaviour, IResonanceReceiver, IDamageable, IParryableAttacker
    {
        [Header("24-Frame Animated Sheet (boss_animated_hd64)")]
        public Sprite[] idleFrames;
        public Sprite[] telFrames;
        public Sprite[] dashFrames;
        public Sprite[] leapFrames;
        public Sprite[] plungeFrames;
        public Sprite[] castFrames;
        public Sprite[] staggerFrames;

        [Header("Fallback Legacy Sprites & Projectiles")]
        public Sprite idleSprite;
        public Sprite slashSprite;
        public Sprite castSprite;
        public Sprite kneelSprite;
        public Sprite floatSprite;
        public Sprite shockwaveSprite;
        public Sprite orbShadow0;
        public Sprite orbShadow1;
        public Sprite orbGold0;
        public Sprite orbGold1;
        public SpriteRenderer spriteRenderer;
        public Light2D bossLight;

        [Header("Arena References")]
        public float arenaMinX = 548f;
        public float arenaMaxX = 582f;
        public float arenaFloorY = 96f;
        public ResonanceBell leftBell;
        public FragileResonanceBell rightCorruptibleBell;
        public GameObject[] phase3SideSpikes;
        public GameObject[] phase3LanternMoths;
        public BossHealthBarUI bossHealthBar;
        public EndingCutsceneManager endingCutscene;

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip roarSfx;
        public AudioClip defeatSfx;
        public AudioClip deflectSfx;

        [Header("Stats")]
        public int maxHp = 26;

        private PlayerController _player;
        private int _hp;
        private int _phase = 1;
        private int _patternIndex;
        private bool _fightActive;
        private bool _defeated;
        private bool _shieldActive = true;
        private bool _isStaggered;
        private float _staggerTimer;
        private float _attackCooldown = 1.25f;
        private float _flashTimer;
        private float _animTimer;
        private float _facing = -1f;
        private Vector3 _homePos;
        private Coroutine _attackRoutine;
        private int _playerLayerMask;
        private Material _origBossMat;

        private void Awake()
        {
            _hp = maxHp;
            _homePos = transform.position;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null) _origBossMat = spriteRenderer.sharedMaterial;
            if (bossLight == null) bossLight = GetComponentInChildren<Light2D>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (roarSfx == null) roarSfx = RetroAudioGenerator.CreateBossRoarClip();
            if (defeatSfx == null) defeatSfx = RetroAudioGenerator.CreateBossDefeatClip();
            if (deflectSfx == null) deflectSfx = RetroAudioGenerator.CreateDeflectClip();

            int pLayer = LayerMask.NameToLayer("Player");
            _playerLayerMask = 1 << (pLayer >= 0 ? pLayer : 8);

            SetPhase3ArenaObjects(false);
            if (rightCorruptibleBell != null) rightCorruptibleBell.SetFragileMode(false, 5.0f);
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null) _player.OnPlayerRespawned += OnPlayerRespawned;
        }

        private void OnDestroy()
        {
            if (_player != null) _player.OnPlayerRespawned -= OnPlayerRespawned;
        }

        private void OnPlayerRespawned()
        {
            if (_defeated) return;
            if (_fightActive)
            {
                if (_attackRoutine != null) { StopCoroutine(_attackRoutine); _attackRoutine = null; }
                _fightActive = false;
                _hp = maxHp;
                _phase = 1;
                _patternIndex = 0;
                _shieldActive = true;
                _isStaggered = false;
                transform.position = _homePos;
                SetFrame(idleFrames, idleSprite, 0);
                SetPhase3ArenaObjects(false);
                if (rightCorruptibleBell != null) rightCorruptibleBell.SetFragileMode(false, 5.0f);
                if (bossHealthBar != null)
                {
                    bossHealthBar.SetHealthNormalized(1f);
                    bossHealthBar.Show(false);
                }
            }
        }

        public Vector3 GetReceiverPosition() => transform.position + Vector3.up * 2.2f;

        /// <summary>
        /// Ringing an arena ResonanceBell shatters the Boss's dark shield and forces Golden Stagger!
        /// </summary>
        public void OnResonancePulse(Vector3 pulseOrigin, float pulseRadius)
        {
            if (!_fightActive || _defeated) return;

            if (_shieldActive)
            {
                _shieldActive = false;
                EnterGoldenStagger(4.2f);
                Vector3 c = transform.position + Vector3.up * 2.2f;
                CameraFollow.Shake(0.32f, 0.26f);
                HitStopManager.Trigger(0.085f);
                PixelVFX.SpawnRingWave(c, new Color(1f, 0.90f, 0.48f, 1f), 4.6f, 0.45f);
                PixelVFX.SpawnBurst(c, new Color(0.88f, 0.52f, 1f, 1f), 18, 6.0f, 0.48f, 4f, 1.15f);
                PixelVFX.SpawnLightFlash(c, new Color(1f, 0.88f, 0.45f, 1f), 4.2f, 8.0f, 0.34f);
            }
        }

        public void OnDeflectedOrbHit(Vector3 hitPos)
        {
            if (!_fightActive || _defeated) return;
            _shieldActive = false;
            ApplyDamage(3, hitPos);
            if (!_defeated) EnterGoldenStagger(3.6f);
        }

        public void OnChargedWaveHit(Vector3 hitPos)
        {
            if (!_fightActive || _defeated) return;
            bool wasShielded = _shieldActive;
            _shieldActive = false;
            ApplyDamage(wasShielded ? 2 : 3, hitPos);
            if (!_defeated && wasShielded) EnterGoldenStagger(3.4f);
        }

        public HitResponse ReceiveHit(AttackHitInfo info)
        {
            if (!_fightActive || _defeated) return HitResponse.None;

            if (_shieldActive && _phase == 1 && !info.breaksGuard && !info.isDiveSlam)
            {
                Vector3 c = transform.position + Vector3.up * 2.1f;
                CombatFeel.TriggerShieldClang(c, info.hitDir);
                PixelVFX.SpawnRingWave(c, new Color(0.68f, 0.34f, 0.98f, 0.85f), 2.5f, 0.26f);
                if (leftBell != null)
                {
                    PixelVFX.SpawnRingWave(leftBell.GetAnchorPosition(), new Color(1f, 0.90f, 0.45f, 0.85f), 2.2f, 0.32f);
                }
                return HitResponse.Blocked;
            }

            if (_shieldActive && (info.breaksGuard || info.isDiveSlam))
            {
                _shieldActive = false;
                EnterGoldenStagger(3.0f);
            }

            int dmg = info.isPogo ? Mathf.Max(2, info.damage) : info.damage;
            ApplyDamage(dmg, info.hitPoint.sqrMagnitude > 0.01f ? info.hitPoint : transform.position + Vector3.up * 2.0f, info.isCrit);
            return _defeated ? HitResponse.Killed : HitResponse.Damaged;
        }

        public void OnParried(int playerFacingDir)
        {
            if (!_fightActive || _defeated) return;
            _shieldActive = false;
            EnterGoldenStagger(2.6f);
        }

        public void OnMeleeHit(int hitDir, bool isPogo, int damage = 1)
        {
            ReceiveHit(new AttackHitInfo
            {
                damage = damage,
                hitDir = hitDir,
                hitPoint = transform.position + Vector3.up * 2.0f,
                isPogo = isPogo,
                isCrit = isPogo || damage >= 2,
                breaksGuard = false,
                weight = isPogo ? HitWeight.Heavy : HitWeight.Medium
            });
        }

        private void ApplyDamage(int dmg, Vector3 fxPos, bool isCrit = false)
        {
            _hp = Mathf.Max(0, _hp - dmg);
            _flashTimer = 0.095f;
            if (spriteRenderer != null)
                spriteRenderer.sharedMaterial = isCrit ? CombatFeel.GetGoldFlashMaterial() : CombatFeel.GetWhiteFlashMaterial();
            HitWeight w = _hp <= 0 ? HitWeight.Kill : (isCrit || dmg >= 2 ? HitWeight.Crit : HitWeight.Heavy);
            CombatFeel.TriggerHitImpact(fxPos, new Vector2(-_facing, 0.15f), w, isCrit || dmg >= 2);

            if (bossHealthBar != null) bossHealthBar.SetHealthNormalized(_hp / (float)maxHp);

            if (_hp <= 0)
            {
                DefeatBoss();
                return;
            }

            if (_phase == 1 && _hp <= Mathf.RoundToInt(maxHp * 0.67f))
            {
                TransitionToPhase2();
            }
            else if (_phase == 2 && _hp <= Mathf.RoundToInt(maxHp * 0.34f))
            {
                TransitionToPhase3();
            }
        }

        private void EnterGoldenStagger(float duration)
        {
            if (_attackRoutine != null) { StopCoroutine(_attackRoutine); _attackRoutine = null; }
            _isStaggered = true;
            _staggerTimer = duration;
            Vector3 p = transform.position;
            p.y = arenaFloorY;
            transform.position = p;
            if (bossLight != null)
            {
                bossLight.color = new Color(1f, 0.86f, 0.40f, 1f);
                bossLight.intensity = 2.6f;
            }
        }

        private void TransitionToPhase2()
        {
            _phase = 2;
            _isStaggered = false;
            _shieldActive = false;
            _patternIndex = 0;
            if (_attackRoutine != null) { StopCoroutine(_attackRoutine); _attackRoutine = null; }
            if (audioSource != null && roarSfx != null) audioSource.PlayOneShot(roarSfx, 0.98f);
            CameraFollow.Shake(0.35f, 0.40f);
            Vector3 c = transform.position + Vector3.up * 2.2f;
            PixelVFX.SpawnRingWave(c, new Color(0.68f, 0.28f, 1f, 1f), 6.0f, 0.55f);
            PixelVFX.SpawnLightFlash(c, new Color(0.68f, 0.25f, 1f, 1f), 4.4f, 9.5f, 0.38f);

            if (rightCorruptibleBell != null)
            {
                rightCorruptibleBell.SetFragileMode(true, 5.0f);
                Vector3 bp = rightCorruptibleBell.GetAnchorPosition();
                PixelVFX.SpawnRingWave(bp, new Color(0.55f, 0.95f, 0.85f, 1f), 3.2f, 0.42f);
                PixelVFX.SpawnBurst(bp, new Color(0.68f, 0.32f, 1f, 1f), 14, 4.5f, 0.45f, 3f, 1.0f);
            }
            _attackCooldown = 0.85f;
        }

        private void TransitionToPhase3()
        {
            _phase = 3;
            _isStaggered = false;
            _shieldActive = false;
            _patternIndex = 0;
            if (_attackRoutine != null) { StopCoroutine(_attackRoutine); _attackRoutine = null; }
            if (audioSource != null && roarSfx != null) audioSource.PlayOneShot(roarSfx, 1.0f);
            CameraFollow.Shake(0.42f, 0.48f);
            Vector3 c = transform.position + Vector3.up * 2.4f;
            PixelVFX.SpawnRingWave(c, new Color(0.88f, 0.26f, 1f, 1f), 6.8f, 0.62f);
            PixelVFX.SpawnLightFlash(c, new Color(0.78f, 0.25f, 1f, 1f), 4.8f, 10.5f, 0.42f);

            SetPhase3ArenaObjects(true);
            _attackCooldown = 0.75f;
        }

        private void SetPhase3ArenaObjects(bool active)
        {
            if (phase3SideSpikes != null)
            {
                foreach (var sp in phase3SideSpikes)
                {
                    if (sp == null) continue;
                    sp.SetActive(active);
                    if (active) PixelVFX.SpawnSmokePuff(sp.transform.position + Vector3.up * 0.5f, new Color(0.28f, 0.12f, 0.42f, 0.72f), 4, 1.5f, 0.5f, 0.5f, 1.6f);
                }
            }
            if (phase3LanternMoths != null)
            {
                foreach (var m in phase3LanternMoths)
                {
                    if (m == null) continue;
                    m.SetActive(active);
                    if (active)
                    {
                        PixelVFX.SpawnRingWave(m.transform.position, new Color(1f, 0.90f, 0.45f, 0.95f), 2.4f, 0.38f);
                        PixelVFX.SpawnLightFlash(m.transform.position, new Color(1f, 0.88f, 0.42f, 1f), 2.6f, 4.5f, 0.28f);
                    }
                }
            }
        }

        private void Update()
        {
            if (_defeated) return;
            float dt = Time.deltaTime;
            _animTimer += dt;

            if (_player == null) _player = FindAnyObjectByType<PlayerController>();

            // Always animate billowing idle cloak even before player steps into the arena!
            if (!_fightActive)
            {
                SetFrame(idleFrames, idleSprite, Mathf.FloorToInt(_animTimer * 6.5f));
                if (_player != null && _player.ControlsEnabled &&
                    _player.transform.position.x >= arenaMinX - 1.5f &&
                    _player.transform.position.y >= arenaFloorY - 2.5f)
                {
                    _fightActive = true;
                    if (audioSource != null && roarSfx != null) audioSource.PlayOneShot(roarSfx, 0.95f);
                    CameraFollow.Shake(0.28f, 0.35f);
                    PixelVFX.SpawnRingWave(transform.position + Vector3.up * 2.4f, new Color(0.75f, 0.32f, 1f, 0.95f), 5.5f, 0.52f);
                    if (bossHealthBar != null)
                    {
                        bossHealthBar.SetHealthNormalized(1f);
                        bossHealthBar.Show(true);
                    }
                }
                return;
            }

            if (_player == null || !_player.ControlsEnabled) return;

            // Crisp pure-white silhouette hit flash vs phase-1 dark shield sheen
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.unscaledDeltaTime;
                if (_flashTimer <= 0f && spriteRenderer != null && _origBossMat != null)
                    spriteRenderer.sharedMaterial = _origBossMat;
            }
            else if (spriteRenderer != null)
            {
                spriteRenderer.color = (_shieldActive && _phase == 1)
                    ? new Color(0.84f, 0.72f, 1f, 1f)
                    : Color.white;
            }

            // Golden Stagger Kneel state (animated 2-frame golden kneel!)
            if (_isStaggered)
            {
                _staggerTimer -= dt;
                SetFrame(staggerFrames, kneelSprite, Mathf.FloorToInt(_animTimer * 5f));
                if (_staggerTimer <= 0f)
                {
                    _isStaggered = false;
                    if (_phase == 1) _shieldActive = true;
                    if (bossLight != null)
                    {
                        bossLight.color = new Color(0.68f, 0.28f, 1f, 1f);
                        bossLight.intensity = 1.95f;
                    }
                    _attackCooldown = 0.65f;
                }
                return;
            }

            // While between attacks: animate active prowling/floating idle & track Traveler facing!
            if (_attackRoutine == null)
            {
                _facing = _player.transform.position.x < transform.position.x ? -1f : 1f;
                if (spriteRenderer != null) spriteRenderer.flipX = _facing < 0f;

                SetFrame(idleFrames, idleSprite, Mathf.FloorToInt(_animTimer * 7.5f));

                // Menacing prowling hover drift toward comfortable duel distance
                float desiredX = Mathf.Clamp(_player.transform.position.x - _facing * 7.2f, arenaMinX + 3.2f, arenaMaxX - 3.2f);
                float bobY = arenaFloorY + (_phase == 3 ? 1.15f : 0.28f) + Mathf.Sin(Time.time * 3.2f) * 0.26f;
                transform.position = Vector3.Lerp(transform.position, new Vector3(desiredX, bobY, 0f), dt * 2.6f);

                _attackCooldown -= dt;
                if (_attackCooldown <= 0f)
                {
                    ChooseNextAttack();
                }
            }
        }

        private void ChooseNextAttack()
        {
            _patternIndex++;
            if (_phase == 1)
            {
                int slot = _patternIndex % 3;
                if (slot == 1) _attackRoutine = StartCoroutine(MoveShadowDashCleave(false));
                else if (slot == 2) _attackRoutine = StartCoroutine(MoveAbyssalLeapPlunge());
                else _attackRoutine = StartCoroutine(MoveArcaneOrbCast(1));
            }
            else if (_phase == 2)
            {
                int slot = _patternIndex % 4;
                if (slot == 1) _attackRoutine = StartCoroutine(MoveShadowDashCleave(true)); // Blink + Dash-Cleave!
                else if (slot == 2) _attackRoutine = StartCoroutine(MoveArcaneOrbCast(3));
                else if (slot == 3) _attackRoutine = StartCoroutine(MoveAbyssalLeapPlunge());
                else _attackRoutine = StartCoroutine(MoveShadowDashCleave(false));
            }
            else
            {
                int slot = _patternIndex % 4;
                if (slot == 1) _attackRoutine = StartCoroutine(MoveAbyssalLeapPlunge());
                else if (slot == 2) _attackRoutine = StartCoroutine(MoveShadowDashCleave(true));
                else if (slot == 3) _attackRoutine = StartCoroutine(MoveArcaneOrbCast(3));
                else _attackRoutine = StartCoroutine(MoveShadowDashCleave(true));
            }
        }

        /// <summary>
        /// MOVE 1 & 3: Shadow Dash-Cleave (optionally preceded by a Shadow Blink behind the Traveler!).
        /// Coils with clear violet-crimson glint -> streaks across the arena leaving afterimages & active blade hitbox!
        /// </summary>
        private IEnumerator MoveShadowDashCleave(bool withShadowBlink)
        {
            if (withShadowBlink && _player != null)
            {
                // Dissolve in violet smoke & reappear across from Traveler with crisp warning ring!
                PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 2.0f, new Color(0.32f, 0.12f, 0.52f, 0.85f), 8, 2.4f, 0.45f, 0.7f, 2.0f);
                if (spriteRenderer != null) spriteRenderer.enabled = false;
                yield return new WaitForSeconds(0.24f);
                if (_isStaggered || _defeated) { if (spriteRenderer != null) spriteRenderer.enabled = true; _attackRoutine = null; yield break; }

                float side = (_player.transform.position.x > (arenaMinX + arenaMaxX) * 0.5f) ? -1f : 1f;
                float blinkX = Mathf.Clamp(_player.transform.position.x + side * 7.8f, arenaMinX + 2.8f, arenaMaxX - 2.8f);
                transform.position = new Vector3(blinkX, arenaFloorY, 0f);
                if (spriteRenderer != null) spriteRenderer.enabled = true;
                PixelVFX.SpawnRingWave(transform.position + Vector3.up * 2.0f, new Color(0.88f, 0.36f, 1f, 0.95f), 3.4f, 0.34f);
                PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 1.8f, new Color(0.36f, 0.14f, 0.58f, 0.80f), 6, 2.2f, 0.40f, 0.6f, 1.8f);
            }

            _facing = (_player != null && _player.transform.position.x < transform.position.x) ? -1f : 1f;
            if (spriteRenderer != null) spriteRenderer.flipX = _facing < 0f;

            // Ground cleanly & play 3-frame Telegraph windup + Dead Cells '!' alert!
            Vector3 startPos = new Vector3(transform.position.x, arenaFloorY, 0f);
            transform.position = startPos;
            Vector3 glint = startPos + new Vector3(-_facing * 0.8f, 2.8f, 0f);
            CombatFeel.SpawnTelegraphAlert(transform, new Vector3(0f, 3.85f, 0f), 0.42f);
            PixelVFX.SpawnRingWave(glint, new Color(0.95f, 0.36f, 1f, 0.95f), 2.8f, 0.34f);
            PixelVFX.SpawnLightFlash(glint, new Color(0.92f, 0.32f, 1f, 1f), 3.4f, 6.0f, 0.28f);

            float telDur = _phase == 3 ? 0.38f : 0.48f;
            float t = 0f;
            while (t < telDur)
            {
                if (_isStaggered || _defeated) { _attackRoutine = null; yield break; }
                t += Time.deltaTime;
                int idx = Mathf.FloorToInt(Mathf.Clamp01(t / telDur) * (telFrames != null ? telFrames.Length : 1));
                SetFrame(telFrames, slashSprite, idx);
                yield return null;
            }

            // Blistering Shadow Dash-Cleave across the arena!
            float dashDur = _phase == 3 ? 0.42f : 0.48f;
            float dashSpeed = _phase == 3 ? 25.0f : (_phase == 2 ? 22.5f : 19.5f);
            float afterTimer = 0f;
            bool hitPlayer = false;
            CameraFollow.DirectionalShake(new Vector2(_facing, 0f), 0.22f, 0.18f);

            t = 0f;
            while (t < dashDur)
            {
                if (_isStaggered || _defeated) { _attackRoutine = null; yield break; }
                float dt = Time.deltaTime;
                t += dt;
                float u = Mathf.Clamp01(t / dashDur);
                float ease = 1f - Mathf.Pow(u, 2.2f);
                Vector3 p = transform.position;
                p.x = Mathf.Clamp(p.x + _facing * dashSpeed * Mathf.Max(0.28f, ease) * dt, arenaMinX + 2.2f, arenaMaxX - 2.2f);
                p.y = arenaFloorY;
                transform.position = p;

                int dIdx = Mathf.FloorToInt(u * (dashFrames != null ? dashFrames.Length : 1));
                SetFrame(dashFrames, slashSprite, dIdx);

                afterTimer -= dt;
                if (afterTimer <= 0f && spriteRenderer != null)
                {
                    afterTimer = 0.048f;
                    PixelVFX.SpawnAfterimage(spriteRenderer, new Color(0.68f, 0.22f, 0.96f, 0.55f), 0.20f);
                }

                // Active blade cleave hitbox (jump or pogo over him!)
                if (!hitPlayer && u >= 0.08f && u <= 0.88f)
                {
                    Vector2 boxCenter = (Vector2)transform.position + new Vector2(_facing * 1.45f, 1.35f);
                    Collider2D hit = Physics2D.OverlapBox(boxCenter, new Vector2(2.6f, 1.95f), 0f, _playerLayerMask);
                    if (hit != null)
                    {
                        PlayerController pc = hit.GetComponentInParent<PlayerController>();
                        if (pc != null && !pc.IsPogoProtected)
                        {
                            hitPlayer = true;
                            pc.TakeDamage(1, new Vector2(_facing, 0.6f), this);
                        }
                    }
                }
                yield return null;
            }

            // Brief recovery breath for player punish window
            float recDur = _phase == 3 ? 0.34f : 0.48f;
            t = 0f;
            while (t < recDur)
            {
                if (_isStaggered || _defeated) { _attackRoutine = null; yield break; }
                t += Time.deltaTime;
                SetFrame(idleFrames, idleSprite, Mathf.FloorToInt(_animTimer * 7f));
                yield return null;
            }

            _attackCooldown = _phase == 3 ? 0.65f : (_phase == 2 ? 0.88f : 1.15f);
            _attackRoutine = null;
        }

        /// <summary>
        /// MOVE 2: Abyssal Leap & Meteor Plunge Slam!
        /// Leaps high into the twilight sky tracking above the Traveler -> hangs briefly with a warning glint
        /// -> slams straight down into the stone floor sending TWIN pogoable shockwaves left and right!
        /// </summary>
        private IEnumerator MoveAbyssalLeapPlunge()
        {
            Vector3 start = transform.position;
            float targetX = _player != null
                ? Mathf.Clamp(_player.transform.position.x, arenaMinX + 4.5f, arenaMaxX - 4.5f)
                : (arenaMinX + arenaMaxX) * 0.5f;
            Vector3 apex = new Vector3(targetX, arenaFloorY + 6.6f, 0f);

            PixelVFX.SpawnSmokePuff(start + Vector3.up * 0.4f, new Color(0.32f, 0.14f, 0.48f, 0.72f), 5, 2.0f, 0.4f, 0.6f, 1.6f);

            // Ascend skyward (0.42s) tracking player X smoothly
            float t = 0f;
            float riseDur = 0.42f;
            while (t < riseDur)
            {
                if (_isStaggered || _defeated) { _attackRoutine = null; yield break; }
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / riseDur);
                float ease = 1f - Mathf.Pow(1f - u, 2f);
                if (_player != null)
                {
                    apex.x = Mathf.Lerp(apex.x, Mathf.Clamp(_player.transform.position.x, arenaMinX + 4.5f, arenaMaxX - 4.5f), Time.deltaTime * 4.5f);
                }
                transform.position = Vector3.Lerp(start, apex, ease);
                SetFrame(leapFrames, floatSprite, Mathf.FloorToInt(_animTimer * 9f));
                yield return null;
            }

            // Dramatic apex hang telegraph (0.28s) + Dead Cells '!' alert
            CombatFeel.SpawnTelegraphAlert(transform, new Vector3(0f, 3.3f, 0f), 0.30f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.4f, new Color(0.92f, 0.36f, 1f, 0.95f), 2.8f, 0.28f);
            PixelVFX.SpawnLightFlash(transform.position + Vector3.up * 1.4f, new Color(0.90f, 0.32f, 1f, 1f), 3.2f, 5.5f, 0.24f);
            yield return new WaitForSeconds(_phase == 3 ? 0.22f : 0.30f);
            if (_isStaggered || _defeated) { _attackRoutine = null; yield break; }

            // Meteor Plunge Slam straight down!
            Vector3 slamStart = transform.position;
            Vector3 slamEnd = new Vector3(slamStart.x, arenaFloorY, 0f);
            float slamDur = 0.22f;
            bool hitPlayer = false;
            t = 0f;
            while (t < slamDur)
            {
                if (_isStaggered || _defeated) { _attackRoutine = null; yield break; }
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / slamDur);
                transform.position = Vector3.Lerp(slamStart, slamEnd, u * u);
                SetFrame(plungeFrames, slashSprite, Mathf.FloorToInt(u * (plungeFrames != null ? plungeFrames.Length : 1)));

                if (!hitPlayer)
                {
                    Collider2D hit = Physics2D.OverlapBox((Vector2)transform.position + Vector2.up * 1.1f,
                        new Vector2(2.4f, 2.2f), 0f, _playerLayerMask);
                    if (hit != null)
                    {
                        PlayerController pc = hit.GetComponentInParent<PlayerController>();
                        if (pc != null && !pc.IsPogoProtected)
                        {
                            hitPlayer = true;
                            float push = Mathf.Sign(pc.transform.position.x - transform.position.x);
                            pc.TakeDamage(1, new Vector2(push, 0.7f), this);
                        }
                    }
                }
                yield return null;
            }

            transform.position = slamEnd;
            CameraFollow.DirectionalShake(Vector2.down, 0.36f, 0.24f);
            PixelVFX.SpawnRingWave(slamEnd + Vector3.up * 0.5f, new Color(0.84f, 0.32f, 1f, 1f), 4.2f, 0.36f);
            PixelVFX.SpawnSmokePuff(slamEnd + Vector3.up * 0.3f, new Color(0.36f, 0.20f, 0.52f, 0.82f), 8, 2.8f, 0.52f, 0.7f, 2.0f);
            PixelVFX.SpawnLightFlash(slamEnd + Vector3.up * 0.8f, new Color(0.82f, 0.32f, 1f, 1f), 3.8f, 7.0f, 0.28f);

            // Unleash twin pogoable ground shockwaves left & right!
            float waveSpd = _phase >= 2 ? 11.4f : 9.6f;
            SpawnShockwave(new Vector3(slamEnd.x - 1.2f, arenaFloorY, 0f), -1f, waveSpd);
            SpawnShockwave(new Vector3(slamEnd.x + 1.2f, arenaFloorY, 0f), 1f, waveSpd);

            // Hold slam landing pose briefly (clean punish window!)
            float holdDur = _phase == 3 ? 0.42f : 0.58f;
            t = 0f;
            while (t < holdDur)
            {
                if (_isStaggered || _defeated) { _attackRoutine = null; yield break; }
                t += Time.deltaTime;
                SetFrame(plungeFrames, slashSprite, (plungeFrames != null && plungeFrames.Length > 0) ? plungeFrames.Length - 1 : 0);
                yield return null;
            }

            _attackCooldown = _phase == 3 ? 0.72f : 1.05f;
            _attackRoutine = null;
        }

        /// <summary>
        /// MOVE 4: Arcane Head-Orb Volley!
        /// Channels glowing violet orbs from the stolen Ancestor Statue Head in his chest.
        /// Deflecting ANY orb back golden staggers & blasts the Boss!
        /// </summary>
        private IEnumerator MoveArcaneOrbCast(int orbCount)
        {
            _facing = (_player != null && _player.transform.position.x < transform.position.x) ? -1f : 1f;
            if (spriteRenderer != null) spriteRenderer.flipX = _facing < 0f;

            Vector3 origin = transform.position + new Vector3(_facing * 1.1f, 2.4f, 0f);
            PixelVFX.SpawnRingWave(origin, new Color(0.78f, 0.36f, 1f, 0.95f), 2.8f, 0.34f);

            float castDur = 0.48f;
            float t = 0f;
            while (t < castDur)
            {
                if (_isStaggered || _defeated) { _attackRoutine = null; yield break; }
                t += Time.deltaTime;
                int cIdx = Mathf.FloorToInt(Mathf.Clamp01(t / castDur) * (castFrames != null ? castFrames.Length : 1));
                SetFrame(castFrames, castSprite, cIdx);
                yield return null;
            }

            Vector2 toP = _player != null
                ? ((Vector2)_player.transform.position + Vector2.up * 0.95f - (Vector2)origin).normalized
                : new Vector2(_facing, 0f);

            if (orbCount <= 1)
            {
                SpawnBossOrb(origin, toP, 7.6f);
            }
            else
            {
                float[] angles = _phase == 3 ? new[] { -22f, 0f, 22f } : new[] { -16f, 0f, 16f };
                float spd = _phase == 3 ? 8.2f : 7.6f;
                for (int i = 0; i < angles.Length; i++)
                {
                    SpawnBossOrb(origin, Quaternion.Euler(0f, 0f, angles[i]) * toP, spd);
                }
            }
            PixelVFX.SpawnLightFlash(origin, new Color(0.82f, 0.36f, 1f, 1f), 3.4f, 6.2f, 0.25f);

            yield return new WaitForSeconds(_phase == 3 ? 0.38f : 0.52f);
            _attackCooldown = _phase == 3 ? 0.85f : 1.15f;
            _attackRoutine = null;
        }

        private void SpawnShockwave(Vector3 pos, float dirX, float spd)
        {
            GameObject swObj = new GameObject("BossGroundShockwave");
            swObj.layer = LayerMask.NameToLayer("Hazard") >= 0 ? LayerMask.NameToLayer("Hazard") : 12;
            swObj.transform.position = pos;
            BossShockwave sw = swObj.AddComponent<BossShockwave>();
            sw.Launch(dirX, spd, shockwaveSprite);
        }

        private void SpawnBossOrb(Vector3 origin, Vector2 dir, float spd)
        {
            GameObject orbObj = new GameObject("BossShadowOrb");
            orbObj.layer = LayerMask.NameToLayer("Hazard") >= 0 ? LayerMask.NameToLayer("Hazard") : 12;
            orbObj.transform.position = origin;
            DeflectableProjectile orb = orbObj.AddComponent<DeflectableProjectile>();
            orb.Launch(dir, spd, gameObject, orbShadow0, orbShadow1, orbGold0, orbGold1, deflectSfx);
        }

        private void SetFrame(Sprite[] frames, Sprite fallback, int index)
        {
            if (spriteRenderer == null) return;
            if (frames != null && frames.Length > 0)
            {
                spriteRenderer.sprite = frames[Mathf.Abs(index) % frames.Length];
            }
            else if (fallback != null)
            {
                spriteRenderer.sprite = fallback;
            }
        }

        private void DefeatBoss()
        {
            _defeated = true;
            _fightActive = false;
            if (_attackRoutine != null) { StopCoroutine(_attackRoutine); _attackRoutine = null; }
            SetPhase3ArenaObjects(false);

            if (bossHealthBar != null) bossHealthBar.Show(false);
            if (audioSource != null && defeatSfx != null) audioSource.PlayOneShot(defeatSfx, 1.0f);

            Vector3 c = transform.position + Vector3.up * 2.2f;
            HitStopManager.Trigger(0.15f);
            CameraFollow.Shake(0.48f, 0.72f);
            PixelVFX.SpawnRingWave(c, new Color(1f, 0.92f, 0.52f, 1f), 8.2f, 0.78f);
            PixelVFX.SpawnBurst(c, new Color(1f, 0.90f, 0.46f, 1f), 30, 7.2f, 0.80f, 4f, 1.3f);
            PixelVFX.SpawnSmokePuff(c, new Color(0.22f, 0.10f, 0.36f, 0.88f), 14, 3.0f, 1.0f, 0.9f, 2.8f);
            PixelVFX.SpawnLightFlash(c, new Color(1f, 0.92f, 0.55f, 1f), 5.5f, 13.0f, 0.70f);

            if (endingCutscene != null)
            {
                endingCutscene.PlayEndingSequence(new Vector3(transform.position.x, arenaFloorY + 0.55f, 0f));
            }
            gameObject.SetActive(false);
        }
    }
}
