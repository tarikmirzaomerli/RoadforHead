using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Deflectable Shadow/Gold Energy Orb fired by StonePriests and the Final Boss.
    /// Runs on LayerHazard (Layer 12) with a Kinematic Rigidbody2D + per-frame overlap sweep
    /// so it ALWAYS damages the Player when purple, ALWAYS deflects on MeleeAndPogo (including Pogo!),
    /// passes through CrystalBarriers while purple (so Room 1.5/1.6 puzzles work cleanly!),
    /// and SHATTERS CrystalBarriers, defeats StonePriests, and staggers ShadowThiefBoss when Golden!
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class DeflectableProjectile : MonoBehaviour
    {
        public Sprite shadowFrame0;
        public Sprite shadowFrame1;
        public Sprite goldFrame0;
        public Sprite goldFrame1;
        public AudioClip deflectSfx;

        public float speed = 7.4f;
        public float deflectedSpeedMultiplier = 1.85f;
        public float lifetime = 6.0f;

        public bool IsDeflected { get; private set; }
        public GameObject Owner { get; private set; }

        private Vector2 _dir = Vector2.left;
        private SpriteRenderer _sr;
        private Light2D _light;
        private float _age;
        private float _animTimer;
        private bool _toggle;
        private float _trailTimer;
        private bool _destroyed;

        public void Launch(Vector2 direction, float launchSpeed, GameObject owner,
            Sprite s0, Sprite s1, Sprite g0, Sprite g1, AudioClip deflClip = null)
        {
            // CRITICAL: Put on Hazard layer (Layer 12) so Player (8) collides with it AND MeleeAndPogo detects it!
            int hazLayer = LayerMask.NameToLayer("Hazard");
            gameObject.layer = hazLayer >= 0 ? hazLayer : 12;

            _dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.left;
            speed = launchSpeed;
            Owner = owner;
            shadowFrame0 = s0;
            shadowFrame1 = s1 != null ? s1 : s0;
            goldFrame0 = g0 != null ? g0 : s0;
            goldFrame1 = g1 != null ? g1 : goldFrame0;
            deflectSfx = deflClip != null ? deflClip : RetroAudioGenerator.CreateDeflectClip();

            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = shadowFrame0;
            _sr.material = PixelVFX.GetUnlitMaterial();
            _sr.sortingOrder = 18;

            _light = GetComponentInChildren<Light2D>();
            if (_light == null)
            {
                GameObject lObj = new GameObject("OrbLight");
                lObj.transform.SetParent(transform, false);
                _light = lObj.AddComponent<Light2D>();
                _light.lightType = Light2D.LightType.Point;
                _light.pointLightInnerRadius = 0.2f;
                _light.pointLightOuterRadius = 2.6f;
                _light.falloffIntensity = 0.6f;
            }
            _light.color = new Color(0.68f, 0.30f, 1f, 1f);
            _light.intensity = 1.65f;

            // CRITICAL: Kinematic Rigidbody2D guarantees OnTriggerEnter2D fires against static barriers, priests & boss!
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.simulated = true;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;
        }

        public void Deflect(Vector2 fallbackAimDir)
        {
            if (IsDeflected || _destroyed) return;
            IsDeflected = true;
            _age = 0f;
            speed *= deflectedSpeedMultiplier;

            if (Owner != null && Owner.activeInHierarchy)
            {
                Vector2 toOwner = ((Vector2)Owner.transform.position + Vector2.up * 1.15f) - (Vector2)transform.position;
                if (toOwner.sqrMagnitude > 0.25f)
                {
                    _dir = toOwner.normalized;
                }
                else
                {
                    _dir = fallbackAimDir.sqrMagnitude > 0.01f ? fallbackAimDir.normalized : -_dir;
                }
            }
            else
            {
                _dir = fallbackAimDir.sqrMagnitude > 0.01f ? fallbackAimDir.normalized : -_dir;
            }

            if (_sr != null && goldFrame0 != null) _sr.sprite = goldFrame0;
            if (_light != null)
            {
                _light.color = new Color(1f, 0.88f, 0.36f, 1f);
                _light.intensity = 2.6f;
                _light.pointLightOuterRadius = 3.8f;
            }

            if (deflectSfx != null) AudioSource.PlayClipAtPoint(deflectSfx, transform.position, 0.85f);
            HitStopManager.Trigger(0.055f);
            CameraFollow.Shake(0.16f, 0.12f);
            PixelVFX.SpawnRingWave(transform.position, new Color(1f, 0.92f, 0.45f, 1f), 2.4f, 0.28f);
            PixelVFX.SpawnBurst(transform.position, new Color(1f, 0.94f, 0.52f, 1f), 12, 5.2f, 0.32f, 2f, 1.05f);
            PixelVFX.SpawnLightFlash(transform.position, new Color(1f, 0.88f, 0.40f, 1f), 3.2f, 4.8f, 0.22f);
        }

        private void Update()
        {
            if (_destroyed) return;
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= lifetime)
            {
                ImpactAndDestroy();
                return;
            }

            transform.position += (Vector3)(_dir * (speed * dt));
            transform.Rotate(0f, 0f, (IsDeflected ? -420f : 260f) * dt);

            // Belt-and-suspenders overlap check prevents high-speed tunneling through barriers, priests, boss, or player!
            CheckOverlapHits();
            if (_destroyed) return;

            _animTimer += dt;
            if (_animTimer >= 0.075f)
            {
                _animTimer = 0f;
                _toggle = !_toggle;
                if (_sr != null)
                {
                    _sr.sprite = IsDeflected
                        ? (_toggle ? goldFrame1 : goldFrame0)
                        : (_toggle ? shadowFrame1 : shadowFrame0);
                }
            }

            _trailTimer -= dt;
            if (_trailTimer <= 0f)
            {
                _trailTimer = 0.055f;
                Color trailCol = IsDeflected
                    ? new Color(1f, 0.88f, 0.40f, 0.9f)
                    : new Color(0.62f, 0.25f, 0.92f, 0.85f);
                PixelVFX.SpawnBurst(transform.position, trailCol, 1, 1.2f, 0.22f, 0.4f, 0.72f);
            }
        }

        private void CheckOverlapHits()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 0.46f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null || hits[i].gameObject == gameObject) continue;
                HandleCollision(hits[i]);
                if (_destroyed) return;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_destroyed || other == null) return;
            HandleCollision(other);
        }

        private void HandleCollision(Collider2D other)
        {
            if (_destroyed || other == null) return;

            if (!IsDeflected)
            {
                PlayerController pc = other.GetComponentInParent<PlayerController>();
                if (pc != null)
                {
                    if (pc.IsParrying)
                    {
                        CombatFeel.TriggerPerfectParry(transform.position);
                        Deflect(-_dir);
                        return;
                    }
                    pc.TakeDamage(1, _dir);
                    ImpactAndDestroy();
                    return;
                }

                // Undeflected purple orbs pass straight through CrystalBarriers so Room 1.5/1.6 puzzles work cleanly!
                if (other.GetComponentInParent<CrystalBarrier>() != null) return;
            }
            else
            {
                // Deflected Golden Orb SHATTERS CrystalBarriers!
                CrystalBarrier barrier = other.GetComponentInParent<CrystalBarrier>();
                if (barrier != null)
                {
                    barrier.OnDeflectedOrbHit(transform.position);
                    ImpactAndDestroy();
                    return;
                }

                // Deflected Golden Orb defeats StonePriests!
                StonePriest priest = other.GetComponentInParent<StonePriest>();
                if (priest != null)
                {
                    priest.OnDeflectedOrbHit();
                    ImpactAndDestroy();
                    return;
                }

                // Unified V7 Boss / special target deflected orb reaction (bonus dmg + forced stagger!)
                IDeflectableOrbTarget orbTarget = other.GetComponentInParent<IDeflectableOrbTarget>();
                if (orbTarget != null)
                {
                    orbTarget.OnDeflectedOrbHit(transform.position);
                    ImpactAndDestroy();
                    return;
                }

                // Deflected Golden Orb staggers & damages ShadowThiefBoss!
                ShadowThiefBoss boss = other.GetComponentInParent<ShadowThiefBoss>();
                if (boss != null)
                {
                    boss.OnDeflectedOrbHit(transform.position);
                    ImpactAndDestroy();
                    return;
                }

                // Deflected Golden Orb shatters Act 1 Mini-Boss MossyStoneGuardian's crystal shield!
                MossyStoneGuardian guardian = other.GetComponentInParent<MossyStoneGuardian>();
                if (guardian != null)
                {
                    guardian.OnDeflectedOrbHit(transform.position);
                    ImpactAndDestroy();
                    return;
                }

                // Deflected Golden Orb also smashes any IDamageable enemy (ShieldSentinel, IronHound, BelfryBrute, AshKnight, BellWraith)!
                IDamageable dmgTarget = other.GetComponentInParent<IDamageable>();
                if (dmgTarget != null)
                {
                    HitResponse resp = dmgTarget.ReceiveHit(new AttackHitInfo
                    {
                        damage = 3,
                        hitDir = _dir.x >= 0f ? 1 : -1,
                        hitPoint = transform.position,
                        isCrit = true,
                        breaksGuard = true,
                        weight = HitWeight.Crit
                    });
                    if (resp != HitResponse.None)
                    {
                        ImpactAndDestroy();
                        return;
                    }
                }
            }

            // Solid terrain stops the orb (ignoring CrystalBarriers & PhantomPlatforms)
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (other.gameObject.layer == groundLayer &&
                other.GetComponentInParent<CrystalBarrier>() == null &&
                other.GetComponentInParent<EchoPhantomPlatform>() == null)
            {
                ImpactAndDestroy();
            }
        }

        private void ImpactAndDestroy()
        {
            if (_destroyed) return;
            _destroyed = true;
            Color c = IsDeflected ? new Color(1f, 0.90f, 0.44f, 1f) : new Color(0.64f, 0.28f, 0.96f, 1f);
            PixelVFX.SpawnBurst(transform.position, c, 8, 3.8f, 0.28f, 2.5f, 0.9f);
            PixelVFX.SpawnSmokePuff(transform.position, new Color(c.r, c.g, c.b, 0.45f), 2, 1.2f, 0.34f, 0.35f, 1.1f);
            Destroy(gameObject);
        }
    }
}
