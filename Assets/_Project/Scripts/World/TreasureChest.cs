using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Ornate Shovel Knight Treasure Chest hidden behind secret walls & upper routes!
    /// Striking it pops the lid open with fanfare & bursts a fountain of Gold Gems (+ optional Heal Chalice).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class TreasureChest : MonoBehaviour, IDamageable
    {
        public Sprite closedSprite;
        public Sprite openSprite;
        public Sprite healChaliceSprite;
        public int goldReward = 150;
        public bool dropsHealChalice = true;
        public SpriteRenderer spriteRenderer;
        public Light2D chestLight;

        private bool _opened;

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (chestLight == null) chestLight = GetComponentInChildren<Light2D>();
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_opened) return HitResponse.None;
            _opened = true;

            if (spriteRenderer != null && openSprite != null) spriteRenderer.sprite = openSprite;
            if (chestLight != null) { chestLight.intensity = 3.0f; chestLight.color = new Color(1f, 0.90f, 0.42f); }

            Vector3 c = transform.position + Vector3.up * 0.85f;
            HitStopManager.Trigger(0.055f);
            CameraFollow.DirectionalShake(Vector2.up, 0.24f, 0.16f);
            CombatFeel.PlaySfx(CombatFeel.ParrySfx, c, 0.88f, 1.12f);
            CombatFeel.SpawnDamagePopup(c + Vector3.up * 0.45f, "KADİM SANDIK!", new Color(1f, 0.92f, 0.34f, 1f), 1.12f, 2.6f);
            PixelVFX.SpawnRingWave(c, new Color(1f, 0.92f, 0.46f, 1f), 3.4f, 0.36f);
            PixelVFX.SpawnBurst(c, new Color(1f, 0.92f, 0.46f, 1f), 18, 6.0f, 0.42f, 5f, 1.05f);

            var pc = FindAnyObjectByType<RoadforHead.Player.PlayerController>();
            if (pc != null) pc.AddResonanceEnergy(100f);

            if (dropsHealChalice)
            {
                GameObject hObj = new GameObject("ChestHealChalice");
                hObj.transform.position = c + Vector3.up * 0.25f;
                SpriteRenderer hSr = hObj.AddComponent<SpriteRenderer>();
                hSr.sprite = healChaliceSprite != null ? healChaliceSprite : PixelVFX.GetPixelSprite();
                hSr.material = PixelVFX.GetUnlitMaterial();
                hSr.sortingOrder = 16;
                BoxCollider2D hCol = hObj.AddComponent<BoxCollider2D>();
                hCol.isTrigger = true;
                hCol.size = new Vector2(0.95f, 1.1f);
                hObj.AddComponent<HealChalicePickup>();
            }
            return HitResponse.Damaged;
        }
    }
}
