using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Animated Ranged Stone Priest sentinel (Layer 11: Enemy).
    /// Full 10-frame animation: 4-frame idle breathing/robed stance, 3-frame arcane orb chanting
    /// windup, 2-frame energetic staff cast, and 1-frame white hit-flash recoil!
    /// Fires deflectable purple energy orbs toward the Traveler when within range.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(EnemyCombatCore))]
    public class StonePriest : MonoBehaviour, IDamageable
    {
        [Header("Animated Sprites (10-Frame Set)")]
        public Sprite[] idleFrames;
        public Sprite[] chantFrames;
        public Sprite[] castFrames;
        public Sprite idleSprite;
        public Sprite castSprite;
        public Sprite hurtSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D staffLight;

        [Header("Projectile Visuals")]
        public Sprite orbShadow0;
        public Sprite orbShadow1;
        public Sprite orbGold0;
        public Sprite orbGold1;
        public AudioClip deflectSfx;

        [Header("Combat & Firing")]
        public float aggroRange = 16.5f;
        public float fireInterval = 2.4f;
        public float castWindup = 0.50f;
        public float orbSpeed = 7.4f;
        public int maxHp = 3;
        public bool immuneToMelee = false;
        public Vector3 fireOffset = new Vector3(0.55f, 1.55f, 0f);

        [Header("Optional Room Progression Link")]
        public ResonanceGate unlockGateOnDefeat;
        public CrystalBarrier shatterBarrierOnDefeat;

        public event Action OnDefeated;

        private EnemyCombatCore _combat;
        private PlayerController _player;
        private float _cooldown;
        private float _windupTimer;
        private float _castFollowTimer;
        private float _hurtTimer;
        private float _animTimer;
        private bool _isWindingUp;
        private float _homeX;
        private int _rapidHitsTaken;

        private void Awake()
        {
            _combat = GetComponent<EnemyCombatCore>();
            _homeX = transform.position.x;
            _cooldown = 1.15f;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (staffLight == null) staffLight = GetComponentInChildren<Light2D>();
            _combat.spriteRenderer = spriteRenderer;
            _combat.knockbackResistance = 1.10f;
            _combat.InitHp(maxHp, 2.35f, 50);
            _combat.OnDied += HandleDefeatSideEffects;
        }

        private void Start()
        {
            if (_combat != null && _combat.spriteRenderer != null) spriteRenderer = _combat.spriteRenderer;
        }

        private void Update()
        {
            if (_combat.IsDead) return;
            float dt = Time.deltaTime;
            _animTimer += dt;

            // Stationary caster: idle breathing only, even while knockback slides the root.
            if (_combat.Juice != null)
                _combat.Juice.SetLocomotion(false, 0f, false, spriteRenderer != null && spriteRenderer.flipX ? -1 : 1);

            // Clamp knockback to priest's platform so he NEVER floats off ledges into mid-air!
            _combat.StepKnockback(dt, _homeX - 1.35f, _homeX + 1.35f);

            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_player == null || !_player.ControlsEnabled)
            {
                PlayIdleAnim();
                return;
            }

            if (_hurtTimer > 0f || _combat.IsStaggered)
            {
                if (_hurtTimer > 0f) _hurtTimer -= dt;
                if (spriteRenderer != null && hurtSprite != null) spriteRenderer.sprite = hurtSprite;
                return;
            }

            Vector2 toPlayer = (Vector2)_player.transform.position - (Vector2)transform.position;
            float dist = toPlayer.magnitude;
            if (spriteRenderer != null && Mathf.Abs(toPlayer.x) > 0.2f)
            {
                spriteRenderer.flipX = toPlayer.x < 0f;
            }

            // Line-of-Sight check against solid stone walls (ignoring CrystalBarriers so Room 2.1 puzzle works!)
            bool hasLineOfSight = true;
            if (dist <= aggroRange)
            {
                Vector2 orig = GetFireOrigin();
                Vector2 target = (Vector2)_player.transform.position + Vector2.up * 0.95f;
                RaycastHit2D[] wallHits = Physics2D.RaycastAll(orig, (target - orig).normalized, Vector2.Distance(orig, target), _combat.groundLayer);
                for (int w = 0; w < wallHits.Length; w++)
                {
                    if (wallHits[w].collider != null &&
                        wallHits[w].collider.GetComponentInParent<CrystalBarrier>() == null &&
                        wallHits[w].collider.GetComponentInParent<EchoPhantomPlatform>() == null)
                    {
                        hasLineOfSight = false;
                        break;
                    }
                }
            }

            if (dist > aggroRange || !hasLineOfSight)
            {
                _isWindingUp = false;
                PlayIdleAnim();
                if (staffLight != null) staffLight.intensity = 1.0f + 0.12f * Mathf.Sin(Time.time * 3.5f);
                return;
            }

            if (_castFollowTimer > 0f)
            {
                _castFollowTimer -= dt;
                SetAnimFrame(castFrames, castSprite, Mathf.FloorToInt(_animTimer * 12f));
                if (staffLight != null) staffLight.intensity = 2.6f;
                return;
            }

            if (_isWindingUp)
            {
                _windupTimer -= dt;
                float u = 1f - Mathf.Clamp01(_windupTimer / Mathf.Max(0.01f, castWindup));
                int cIdx = (chantFrames != null && chantFrames.Length > 0)
                    ? Mathf.Clamp(Mathf.FloorToInt(u * chantFrames.Length), 0, chantFrames.Length - 1)
                    : 0;
                SetAnimFrame(chantFrames, castSprite, cIdx);
                if (staffLight != null) staffLight.intensity = Mathf.Lerp(1.4f, 2.8f, u);

                if (_windupTimer <= 0f)
                {
                    _isWindingUp = false;
                    _castFollowTimer = 0.24f;
                    _cooldown = fireInterval;
                    FireOrb(toPlayer);
                }
            }
            else
            {
                PlayIdleAnim();
                if (staffLight != null) staffLight.intensity = 1.15f + 0.16f * Mathf.Sin(Time.time * 4f);
                _cooldown -= dt;
                if (_cooldown <= 0f)
                {
                    _isWindingUp = true;
                    _windupTimer = castWindup;
                    _combat.ShowTelegraphAlert(castWindup);
                    PixelVFX.SpawnRingWave(GetFireOrigin(), new Color(0.78f, 0.42f, 1f, 0.85f), 1.6f, 0.28f);
                    PixelVFX.SpawnBurst(GetFireOrigin(), new Color(0.78f, 0.42f, 1f, 0.9f), 5, 2.2f, 0.28f, 0f, 0.8f);
                }
            }
        }

        private void PlayIdleAnim()
        {
            SetAnimFrame(idleFrames, idleSprite, Mathf.FloorToInt(_animTimer * 5.5f));
        }

        private void SetAnimFrame(Sprite[] frames, Sprite fallback, int index)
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

        private Vector3 GetFireOrigin()
        {
            float sx = (spriteRenderer != null && spriteRenderer.flipX) ? -Mathf.Abs(fireOffset.x) : Mathf.Abs(fireOffset.x);
            return transform.position + new Vector3(sx, fireOffset.y, 0f);
        }

        private void FireOrb(Vector2 toPlayer)
        {
            Vector3 origin = GetFireOrigin();
            Vector2 targetPos = (Vector2)_player.transform.position + Vector2.up * 0.95f;
            Vector2 dir = (targetPos - (Vector2)origin).normalized;

            GameObject orbObj = new GameObject("StonePriest_Orb");
            orbObj.layer = LayerMask.NameToLayer("Hazard") >= 0 ? LayerMask.NameToLayer("Hazard") : 12;
            orbObj.transform.position = origin;

            DeflectableProjectile orb = orbObj.AddComponent<DeflectableProjectile>();
            orb.Launch(dir, orbSpeed, gameObject, orbShadow0, orbShadow1, orbGold0, orbGold1, deflectSfx);
            // Negated facing: the staff discharge kicks the robe backward instead of lunging forward.
            if (_combat.Juice != null) _combat.Juice.TriggerAttackStrike(dir.x < 0f ? 1 : -1, 0.8f);
            CombatFeel.PlayEnemyAttackSfx(origin, false, 1.22f);

            PixelVFX.SpawnLightFlash(origin, new Color(0.75f, 0.36f, 1f, 1f), 2.2f, 3.5f, 0.16f);
        }

        public void OnDeflectedOrbHit()
        {
            if (_combat.IsDead) return;
            _combat.ApplyHit(new AttackHitInfo
            {
                damage = 99,
                hitDir = spriteRenderer != null && spriteRenderer.flipX ? 1 : -1,
                isCrit = true,
                breaksGuard = true,
                weight = HitWeight.Kill,
                hitPoint = transform.position + Vector3.up * 1.1f
            });
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_combat.IsDead) return HitResponse.None;
            if (immuneToMelee && !hit.breaksGuard && hit.damage < 3)
            {
                CombatFeel.TriggerShieldClang(transform.position + Vector3.up * 1.1f, hit.hitDir);
                return HitResponse.Blocked;
            }
            _hurtTimer = 0.20f;
            _isWindingUp = false;
            return _combat.ApplyHit(hit);
        }

        public void OnMeleeHit(int hitDir, bool isPogo, int damage = 1)
        {
            ReceiveHit(new AttackHitInfo
            {
                damage = damage,
                hitDir = hitDir,
                isPogo = isPogo,
                isCrit = damage >= 2,
                breaksGuard = damage >= 2,
                weight = damage >= 2 ? HitWeight.Heavy : HitWeight.Light,
                hitPoint = transform.position + Vector3.up * 1.1f
            });
        }

        private void HandleDefeatSideEffects()
        {
            Vector3 c = transform.position + Vector3.up * 1.1f;
            if (unlockGateOnDefeat != null) unlockGateOnDefeat.OnResonancePulse(c, 999f);
            if (shatterBarrierOnDefeat != null) shatterBarrierOnDefeat.Shatter();
            OnDefeated?.Invoke();
        }
    }
}
