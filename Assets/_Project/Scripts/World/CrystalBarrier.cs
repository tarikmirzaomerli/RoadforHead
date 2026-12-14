using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Ancient Resonance Crystal Barrier blocking corridors until shattered by a
    /// deflected golden DeflectableProjectile!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CrystalBarrier : MonoBehaviour, IDamageable
    {
        public Sprite intactSprite;
        public Sprite crackedSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D crystalLight;
        public AudioClip shatterSfx;
        public int hitsToBreak = 1;

        private int _hitsTaken;
        private int _heavyHits;
        private bool _shattered;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (crystalLight == null) crystalLight = GetComponentInChildren<Light2D>();
            if (shatterSfx == null) shatterSfx = RetroAudioGenerator.CreateCrystalShatterClip();
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_shattered) return HitResponse.None;
            Vector3 center = transform.position + Vector3.up * 1.8f;
            if (hit.breaksGuard || hit.isDiveSlam)
            {
                _heavyHits++;
                if (_heavyHits >= 2)
                {
                    Shatter();
                    return HitResponse.Killed;
                }
                if (spriteRenderer != null && crackedSprite != null) spriteRenderer.sprite = crackedSprite;
                PixelVFX.SpawnBurst(center, new Color(0.95f, 0.72f, 1f, 1f), 12, 4.8f, 0.35f, 5f, 1f);
                CombatFeel.SpawnDamagePopup(center + Vector3.up * 0.4f, "ÇATLADI!", new Color(1f, 0.86f, 0.45f, 1f), 0.95f, 2.2f);
                CameraFollow.Shake(0.18f, 0.14f);
                return HitResponse.Damaged;
            }

            CombatFeel.TriggerShieldClang(center, hit.hitDir);
            CombatFeel.SpawnDamagePopup(center + Vector3.up * 0.5f, "KÜREYİ YANSIT!", new Color(0.88f, 0.72f, 1f, 1f), 0.88f, 2.0f);
            return HitResponse.Blocked;
        }

        public void OnDeflectedOrbHit(Vector3 hitPos)
        {
            if (_shattered) return;
            _hitsTaken++;

            if (_hitsTaken >= hitsToBreak)
            {
                Shatter();
            }
            else
            {
                if (spriteRenderer != null && crackedSprite != null) spriteRenderer.sprite = crackedSprite;
                PixelVFX.SpawnBurst(hitPos, new Color(0.95f, 0.72f, 1f, 1f), 10, 4.4f, 0.35f, 4f, 1f);
                CameraFollow.Shake(0.18f, 0.14f);
            }
        }

        public void Shatter()
        {
            if (_shattered) return;
            _shattered = true;

            Vector3 center = transform.position + Vector3.up * 1.8f;
            if (shatterSfx != null) AudioSource.PlayClipAtPoint(shatterSfx, center, 0.95f);
            HitStopManager.Trigger(0.07f);
            CameraFollow.Shake(0.28f, 0.24f);
            PixelVFX.SpawnRingWave(center, new Color(1f, 0.88f, 0.50f, 1f), 3.6f, 0.42f);
            PixelVFX.SpawnBurst(center, new Color(0.86f, 0.56f, 1f, 1f), 18, 6.2f, 0.55f, 9f, 1.15f);
            PixelVFX.SpawnBurst(center, new Color(1f, 0.92f, 0.48f, 1f), 12, 5.2f, 0.45f, 4f, 1.0f);
            PixelVFX.SpawnLightFlash(center, new Color(1f, 0.86f, 0.48f, 1f), 3.6f, 6.0f, 0.30f);

            gameObject.SetActive(false);
        }
    }
}
