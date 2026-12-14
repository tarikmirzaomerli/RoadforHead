using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Secret Echo Upgrade Shrine tucked on rewarding upper/risky routes (4 across the world!).
    /// Permanently grants either +1 Max Heart (and full heal!) OR +20% Echo Tether Range!
    /// Also used in Room 3.7 Summit Preparation Altar to restore full health before the Final Boss.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class EchoShrineUpgrade : MonoBehaviour
    {
        public enum UpgradeKind { MaxHealthHeart, TetherRangeBoost, FullRestAltar }

        public UpgradeKind upgradeKind = UpgradeKind.MaxHealthHeart;
        public Sprite dormantSprite;
        public Sprite awakenedSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D shrineLight;
        public AudioClip upgradeSfx;

        private bool _claimed;

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (shrineLight == null) shrineLight = GetComponentInChildren<Light2D>();
            if (upgradeSfx == null) upgradeSfx = RetroAudioGenerator.CreateShrineClip();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_claimed && upgradeKind != UpgradeKind.FullRestAltar) return;
            PlayerController pc = other.GetComponentInParent<PlayerController>();
            if (pc == null) return;

            _claimed = true;
            if (spriteRenderer != null && awakenedSprite != null) spriteRenderer.sprite = awakenedSprite;
            if (shrineLight != null)
            {
                shrineLight.intensity = 2.8f;
                shrineLight.color = new Color(1f, 0.92f, 0.50f, 1f);
            }

            if (upgradeKind == UpgradeKind.MaxHealthHeart)
            {
                pc.UpgradeMaxHealth(1);
            }
            else if (upgradeKind == UpgradeKind.TetherRangeBoost)
            {
                EchoTether tether = pc.GetComponent<EchoTether>();
                if (tether != null) tether.UpgradeRange(1.20f);
                pc.HealFull();
            }
            else
            {
                pc.HealFull();
            }

            Vector3 c = transform.position + Vector3.up * 1.8f;
            if (upgradeSfx != null) AudioSource.PlayClipAtPoint(upgradeSfx, c, 0.95f);
            CameraFollow.Shake(0.18f, 0.25f);
            PixelVFX.SpawnRingWave(c, new Color(1f, 0.94f, 0.56f, 1f), 4.8f, 0.60f);
            PixelVFX.SpawnBurst(c, new Color(1f, 0.92f, 0.48f, 1f), 20, 5.2f, 0.58f, 2.2f, 1.1f);
            PixelVFX.SpawnLightFlash(c, new Color(1f, 0.90f, 0.45f, 1f), 3.8f, 7.2f, 0.45f);
        }
    }
}
