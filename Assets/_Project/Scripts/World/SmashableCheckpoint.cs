using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Interactive Shovel Knight Checkpoint Waystone!
    /// - Walk past: ignites golden lantern, saves respawn point, and restores full health!
    /// - SMASH (2 hits or Heavy/Dive-Slam): shatters the waystone for a +150 Gold Jackpot!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class SmashableCheckpoint : MonoBehaviour, IDamageable
    {
        public SpriteRenderer spriteRenderer;
        public Light2D flameLight;
        public Vector3 respawnOffset = new Vector3(0f, 0.25f, 0f);
        public int smashJackpot = 150;

        private bool _lit;
        private bool _smashed;
        private int _hp = 2;

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (flameLight == null) flameLight = GetComponentInChildren<Light2D>();
            if (flameLight != null) flameLight.intensity = 1.1f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_smashed || _lit) return;
            PlayerController pc = other.GetComponentInParent<PlayerController>();
            if (pc == null) return;

            _lit = true;
            pc.SetCheckpoint(transform.position + respawnOffset);
            if (pc.CurrentHealth < pc.maxHealth) pc.HealFull();
            if (flameLight != null)
            {
                flameLight.color = new Color(1f, 0.88f, 0.42f, 1f);
                flameLight.intensity = 2.6f;
                flameLight.pointLightOuterRadius = 7.2f;
            }
            Vector3 top = transform.position + Vector3.up * 2.1f;
            CombatFeel.PlaySfx(CombatFeel.TelegraphSfx, top, 0.72f, 1.12f);
            CombatFeel.SpawnDamagePopup(top + Vector3.up * 0.4f, "KAYIT NOKTASI", new Color(1f, 0.92f, 0.56f, 1f), 0.95f, 2.2f);
            PixelVFX.SpawnRingWave(top, new Color(1f, 0.90f, 0.46f, 0.95f), 2.8f, 0.36f);
            PixelVFX.SpawnBurst(top, new Color(1f, 0.90f, 0.48f, 1f), 12, 4.2f, 0.35f, 2f, 0.95f);
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_smashed) return HitResponse.None;
            _hp -= (hit.breaksGuard || hit.isDiveSlam) ? 2 : 1;
            Vector3 c = transform.position + Vector3.up * 1.3f;

            if (_hp > 0)
            {
                CombatFeel.PlaySfx(CombatFeel.PropBreakSfx, c, 0.78f);
                CameraFollow.DirectionalShake(new Vector2(hit.hitDir, 0.1f), 0.16f, 0.10f);
                PixelVFX.SpawnBurst(c, new Color(0.84f, 0.78f, 0.64f, 1f), 8, 4.0f, 0.28f, 8f, 0.85f);
                return HitResponse.Damaged;
            }

            _smashed = true;
            if (flameLight != null) flameLight.intensity = 0f;
            if (spriteRenderer != null) spriteRenderer.color = new Color(0.38f, 0.34f, 0.42f, 0.85f);
            HitStopManager.Trigger(0.062f);
            CameraFollow.Shake(0.26f, 0.18f);
            CombatFeel.PlaySfx(CombatFeel.EnemyDeathSfx, c, 0.88f, 1.18f);
            CombatFeel.SpawnDamagePopup(c + Vector3.up * 0.6f, $"RİSK ÖDÜLÜ +{smashJackpot}!", new Color(1f, 0.86f, 0.28f, 1f), 1.18f, 3.0f);
            PixelVFX.SpawnRingWave(c, new Color(1f, 0.86f, 0.36f, 1f), 3.6f, 0.36f);
            PixelVFX.SpawnBurst(c, new Color(0.74f, 0.68f, 0.58f, 1f), 18, 6.2f, 0.44f, 10f, 1.0f);
            TreasureManager.SpawnGemFountain(c, smashJackpot);
            return HitResponse.Killed;
        }
    }
}
