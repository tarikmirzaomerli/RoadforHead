using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.World;

namespace RoadforHead.Player
{
    /// <summary>
    /// Traveling Golden Resonance Crescent Wave unleashed by the Traveler's Charged Resonance Strike!
    /// Pierces enemies for heavy 3 damage, deflects purple enemy orbs, rings ResonanceBells,
    /// shatters CrystalBarriers, and breaks Boss/Guardian dark shields!
    /// </summary>
    public class ChargedWaveProjectile : MonoBehaviour
    {
        private Sprite _f0;
        private Sprite _f1;
        private SpriteRenderer _sr;
        private Light2D _light;
        private float _dirX = 1f;
        private float _speed = 17.5f;
        private float _maxDistance = 7.4f;
        private float _traveled;
        private float _animTimer;
        private float _trailTimer;
        private bool _toggle;
        private readonly HashSet<Component> _hitTargets = new HashSet<Component>();

        public void Launch(float dirX, Sprite frame0, Sprite frame1)
        {
            _dirX = dirX >= 0f ? 1f : -1f;
            _f0 = frame0;
            _f1 = frame1 != null ? frame1 : frame0;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = _f0;
            _sr.flipX = _dirX < 0f;
            _sr.material = PixelVFX.GetUnlitMaterial();
            _sr.sortingOrder = 23;
            _sr.color = new Color(1f, 0.96f, 0.72f, 1f);
            transform.localScale = Vector3.one * 1.15f;

            GameObject lObj = new GameObject("ChargedWaveLight");
            lObj.transform.SetParent(transform, false);
            _light = lObj.AddComponent<Light2D>();
            _light.lightType = Light2D.LightType.Point;
            _light.color = new Color(1f, 0.84f, 0.34f, 1f);
            _light.intensity = 2.8f;
            _light.pointLightOuterRadius = 4.2f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float step = _speed * dt;
            transform.position += new Vector3(_dirX * step, 0f, 0f);
            _traveled += step;

            _animTimer += dt;
            if (_animTimer >= 0.06f)
            {
                _animTimer = 0f;
                _toggle = !_toggle;
                if (_sr != null) _sr.sprite = _toggle ? _f1 : _f0;
            }

            _trailTimer -= dt;
            if (_trailTimer <= 0f)
            {
                _trailTimer = 0.045f;
                PixelVFX.SpawnBurst(transform.position, new Color(1f, 0.88f, 0.42f, 0.92f), 2, 2.2f, 0.22f, 0.8f, 0.85f);
            }

            // Fade smoothly in final 20% of travel
            float frac = Mathf.Clamp01(_traveled / _maxDistance);
            if (frac > 0.78f && _sr != null)
            {
                float alpha = 1f - ((frac - 0.78f) / 0.22f);
                _sr.color = new Color(1f, 0.96f, 0.72f, alpha);
                if (_light != null) _light.intensity = 2.8f * alpha;
            }

            SweepHits();

            if (_traveled >= _maxDistance)
            {
                Destroy(gameObject);
            }
        }

        private void SweepHits()
        {
            Collider2D[] hits = Physics2D.OverlapBoxAll(transform.position, new Vector2(1.45f, 1.85f), 0f);
            int dirInt = _dirX >= 0f ? 1 : -1;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;

                // Deflect enemy purple orbs golden!
                DeflectableProjectile orb = col.GetComponentInParent<DeflectableProjectile>();
                if (orb != null && !orb.IsDeflected)
                {
                    orb.Deflect(new Vector2(_dirX, 0.06f));
                    continue;
                }

                // Shatter CrystalBarriers directly!
                CrystalBarrier barrier = col.GetComponentInParent<CrystalBarrier>();
                if (barrier != null && MarkHit(barrier))
                {
                    barrier.Shatter();
                    continue;
                }

                // Ring ResonanceBells from afar!
                ResonanceBell bell = col.GetComponentInParent<ResonanceBell>();
                if (bell != null && MarkHit(bell))
                {
                    bell.Ring(dirInt);
                    continue;
                }

                IDeflectableOrbTarget orbTarget = col.GetComponentInParent<IDeflectableOrbTarget>();
                if (orbTarget is Component orbComp && MarkHit(orbComp))
                {
                    orbTarget.OnChargedWaveHit(col.ClosestPoint(transform.position), 3);
                    continue;
                }

                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable is Component dmgComp && MarkHit(dmgComp))
                {
                    damageable.ReceiveHit(new AttackHitInfo
                    {
                        damage = 3,
                        hitDir = dirInt,
                        isPogo = false,
                        isCrit = true,
                        breaksGuard = true,
                        isDiveSlam = false,
                        weight = HitWeight.Crit,
                        hitPoint = col.ClosestPoint(transform.position)
                    });
                    continue;
                }

                BeetleEnemy beetle = col.GetComponentInParent<BeetleEnemy>();
                if (beetle != null && MarkHit(beetle))
                {
                    beetle.OnSideHit(dirInt);
                    continue;
                }

                MossyStoneGuardian guardian = col.GetComponentInParent<MossyStoneGuardian>();
                if (guardian != null && MarkHit(guardian))
                {
                    guardian.OnChargedWaveHit(transform.position);
                    continue;
                }

                ShadowThiefBoss boss = col.GetComponentInParent<ShadowThiefBoss>();
                if (boss != null && MarkHit(boss))
                {
                    boss.OnChargedWaveHit(transform.position);
                    continue;
                }
            }
        }

        private bool MarkHit(Component target)
        {
            if (target == null || _hitTargets.Contains(target)) return false;
            _hitTargets.Add(target);
            return true;
        }
    }
}
