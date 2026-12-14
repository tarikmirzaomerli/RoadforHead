using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    public enum BreakablePropKind
    {
        Urn,
        Crate,
        SecretWall,
        DiveSlamFloor
    }

    /// <summary>
    /// Shovel Knight-inspired interactive breakable props:
    /// - Relic Urns & Crates (shatter in 1 hit, award Resonance Energy & optionally drop a Healing Chalice!)
    /// - Cracked Secret Walls (shatter in 2 hits or 1 Heavy/Charged strike -> reveal hidden Shovel Knight alcoves!)
    /// - Fragile Dive-Slam Floor Slabs (shatter dramatically on Dive-Slam or Heavy downward impact!)
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BreakableProp : MonoBehaviour, IDamageable
    {
        public BreakablePropKind kind = BreakablePropKind.Urn;
        public int maxHp = 1;
        public bool dropsHealChalice = false;
        public Sprite healChaliceSprite;
        public float resonanceReward = 15f;
        public SpriteRenderer spriteRenderer;

        private int _hp;
        private Material _origMat;
        private float _flashTimer;
        private bool _broken;

        private void Awake()
        {
            _hp = Mathf.Max(1, maxHp);
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null) _origMat = spriteRenderer.sharedMaterial;
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.unscaledDeltaTime;
                if (_flashTimer <= 0f && spriteRenderer != null && _origMat != null)
                {
                    spriteRenderer.sharedMaterial = _origMat;
                }
            }
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_broken) return HitResponse.None;

            if (kind == BreakablePropKind.DiveSlamFloor && !hit.isDiveSlam && !hit.breaksGuard)
            {
                // Shovel Knight shovel-drop fallback: aerial Down+Attack Pogo cracks it in 2 hits!
                if (hit.isPogo)
                {
                    _hp -= 1;
                    _flashTimer = 0.08f;
                    if (spriteRenderer != null) spriteRenderer.sharedMaterial = CombatFeel.GetWhiteFlashMaterial();
                    if (_hp <= 0)
                    {
                        Shatter(hit.hitDir);
                        return HitResponse.Killed;
                    }
                    CombatFeel.PlaySfx(CombatFeel.PropBreakSfx, transform.position, 0.80f);
                    CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 0.6f, "ÇATLADI!", new Color(1f, 0.86f, 0.40f, 1f), 0.92f, 2.2f);
                    PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.2f, new Color(0.86f, 0.76f, 0.58f, 1f), 10, 4.2f, 0.28f, 8f, 0.9f);
                    return HitResponse.Damaged;
                }
                CombatFeel.TriggerShieldClang(transform.position, hit.hitDir);
                return HitResponse.Blocked;
            }

            _hp -= (hit.isDiveSlam || hit.breaksGuard) ? _hp : Mathf.Max(1, hit.damage);
            _flashTimer = 0.08f;
            if (spriteRenderer != null) spriteRenderer.sharedMaterial = CombatFeel.GetWhiteFlashMaterial();

            if (_hp <= 0)
            {
                Shatter(hit.hitDir);
                return HitResponse.Killed;
            }

            CombatFeel.PlaySfx(CombatFeel.PropBreakSfx, transform.position, 0.72f);
            CameraFollow.DirectionalShake(new Vector2(hit.hitDir, 0.1f), 0.14f, 0.09f);
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.5f, new Color(0.86f, 0.76f, 0.58f, 1f), 8, 3.8f, 0.28f, 8f, 0.85f);
            return HitResponse.Damaged;
        }

        private void Shatter(int hitDir)
        {
            _broken = true;
            Vector3 c = transform.position + (kind == BreakablePropKind.DiveSlamFloor ? Vector3.zero : Vector3.up * 0.75f);
            HitStopManager.Trigger(kind == BreakablePropKind.SecretWall || kind == BreakablePropKind.DiveSlamFloor ? 0.075f : 0.032f);
            CameraFollow.DirectionalShake(new Vector2(hitDir, -0.2f), kind == BreakablePropKind.SecretWall ? 0.26f : 0.15f, 0.14f);
            CombatFeel.PlaySfx(CombatFeel.PropBreakSfx, c, 0.90f);
            // Shovel Knight gem burst from every smashed urn, crate & cracked secret wall!
            int gemAmt = kind == BreakablePropKind.SecretWall ? 40 : (kind == BreakablePropKind.Crate ? 25 : 15);
            TreasureManager.SpawnGemFountain(c, gemAmt);

            Color debris = kind == BreakablePropKind.Crate
                ? new Color(0.62f, 0.44f, 0.26f, 1f)
                : (kind == BreakablePropKind.Urn ? new Color(0.76f, 0.56f, 0.36f, 1f) : new Color(0.58f, 0.54f, 0.64f, 1f));
            PixelVFX.SpawnBurst(c, debris, 14, 5.2f, 0.46f, 11f, 1.0f);
            PixelVFX.SpawnBurst(c, new Color(1f, 0.90f, 0.48f, 1f), 7, 3.8f, 0.34f, 3f, 0.85f);
            PixelVFX.SpawnSmokePuff(c, new Color(0.72f, 0.68f, 0.60f, 0.55f), 4, 1.8f, 0.42f, 0.35f, 1.25f);

            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null && resonanceReward > 0f)
            {
                pc.AddResonanceEnergy(resonanceReward);
            }

            if (dropsHealChalice)
            {
                SpawnHealChalice(c);
            }

            gameObject.SetActive(false);
        }

        private void SpawnHealChalice(Vector3 pos)
        {
            GameObject go = new GameObject("HealChalicePickup");
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = healChaliceSprite;
            sr.material = PixelVFX.GetUnlitMaterial();
            sr.sortingOrder = 14;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.0f, 1.1f);
            col.offset = new Vector2(0f, 0.5f);

            GameObject lObj = new GameObject("ChaliceLight");
            lObj.transform.SetParent(go.transform, false);
            lObj.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            Light2D lt = lObj.AddComponent<Light2D>();
            lt.lightType = Light2D.LightType.Point;
            lt.color = new Color(1f, 0.52f, 0.48f, 1f);
            lt.intensity = 1.6f;
            lt.pointLightOuterRadius = 3.0f;

            go.AddComponent<HealChalicePickup>();
        }
    }

    public class HealChalicePickup : MonoBehaviour
    {
        private Vector3 _basePos;

        private void Start() => _basePos = transform.position;

        private void Update()
        {
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 4f) * 0.12f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController pc = other.GetComponentInParent<PlayerController>();
            if (pc == null) return;
            pc.HealFull();
            CombatFeel.PlaySfx(CombatFeel.ParrySfx, transform.position, 0.85f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 0.5f, new Color(1f, 0.62f, 0.52f, 1f), 3.0f, 0.36f);
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.88f, 0.52f, 1f), 14, 4.4f, 0.38f, 2f, 1.0f);
            Destroy(gameObject);
        }
    }
}
