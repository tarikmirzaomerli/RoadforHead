using UnityEngine;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// High-detail Armored Forest Beetle (Layer 11: Enemy).
    /// Features 4-frame animated walk cycle, 2-frame armored shell impact reaction,
    /// edge-aware patrol turning, and indestructible pogo-friendly bronze-emerald carapace.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BeetleEnemy : MonoBehaviour
    {
        [Header("Patrol")]
        public float patrolMinX = 64f;
        public float patrolMaxX = 69f;
        public float moveSpeed = 2.0f;
        public LayerMask groundLayer;

        [Header("Sprites (4 Walk + 2 Shell Reaction)")]
        public Sprite[] walkFrames;
        public Sprite[] shellReactFrames;
        public SpriteRenderer spriteRenderer;

        [Header("Combat")]
        public LayerMask playerLayer;

        private int _dir = 1;
        private float _animTimer;
        private int _walkIndex;
        private float _reactTimer;
        private float _knockbackVelX;
        private float _squashTimer;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (playerLayer.value == 0)
            {
                int pLayer = LayerMask.NameToLayer("Player");
                playerLayer = pLayer >= 0 ? (1 << pLayer) : (1 << 8);
            }
            if (groundLayer.value == 0)
            {
                int gLayer = LayerMask.NameToLayer("Ground");
                groundLayer = gLayer >= 0 ? (1 << gLayer) : (1 << 9);
            }
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            float vx = (_reactTimer > 0f ? 0f : _dir * moveSpeed) + _knockbackVelX;
            _knockbackVelX = Mathf.MoveTowards(_knockbackVelX, 0f, 18f * dt);

            Vector3 pos = transform.position;
            pos.x += vx * dt;

            // Patrol bounds + ledge edge detection
            bool ledgeAhead = !Physics2D.Raycast(pos + new Vector3(_dir * 0.58f, 0.15f, 0f), Vector2.down, 0.65f, groundLayer);
            if (pos.x <= patrolMinX || (ledgeAhead && _dir < 0))
            {
                pos.x = Mathf.Max(pos.x, patrolMinX);
                _dir = 1;
            }
            else if (pos.x >= patrolMaxX || (ledgeAhead && _dir > 0))
            {
                pos.x = Mathf.Min(pos.x, patrolMaxX);
                _dir = -1;
            }
            transform.position = pos;

            // Animation: 4-frame shell impact reaction vs 8-frame walk cycle
            if (_reactTimer > 0f)
            {
                _reactTimer -= dt;
                if (spriteRenderer != null && shellReactFrames != null && shellReactFrames.Length > 0)
                {
                    float u = 1f - Mathf.Clamp01(_reactTimer / 0.28f);
                    int rIdx = Mathf.Clamp(Mathf.FloorToInt(u * shellReactFrames.Length), 0, shellReactFrames.Length - 1);
                    spriteRenderer.sprite = shellReactFrames[rIdx];
                }
            }
            else
            {
                _animTimer += dt;
                if (_animTimer >= 0.085f)
                {
                    _animTimer = 0f;
                    if (walkFrames != null && walkFrames.Length > 0)
                    {
                        _walkIndex = (_walkIndex + 1) % walkFrames.Length;
                        if (spriteRenderer != null) spriteRenderer.sprite = walkFrames[_walkIndex];
                    }
                }
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = _dir < 0;
                spriteRenderer.color = _reactTimer > 0.10f ? new Color(1f, 0.95f, 0.65f, 1f) : Color.white;
            }

            if (_squashTimer > 0f)
            {
                _squashTimer = Mathf.MoveTowards(_squashTimer, 0f, dt * 5.2f);
                float sx = 1f + _squashTimer * 0.28f;
                float sy = 1f - _squashTimer * 0.30f;
                transform.localScale = new Vector3(_baseScale.x * sx, _baseScale.y * sy, 1f);
            }
            else
            {
                transform.localScale = _baseScale;
            }

            CheckPlayerContact();
        }

        private void CheckPlayerContact()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.38f);
            Vector2 hurtSize = new Vector2(0.88f, 0.56f);
            Collider2D hit = Physics2D.OverlapBox(center, hurtSize, 0f, playerLayer);
            if (hit == null) return;

            PlayerController player = hit.GetComponentInParent<PlayerController>();
            if (player != null && !player.IsPogoProtected && !player.IsTethering)
            {
                Vector2 knockDir = new Vector2(Mathf.Sign(player.transform.position.x - transform.position.x), 0.7f);
                if (Mathf.Approximately(knockDir.x, 0f)) knockDir.x = _dir;
                player.TakeDamage(1, knockDir);
            }
        }

        public void OnPogoHit()
        {
            _reactTimer = 0.26f;
            _squashTimer = 1.0f;
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.85f, new Color(0.98f, 0.90f, 0.45f, 1f), 8, 3.8f, 0.24f, 5f, 0.9f);
        }

        public void OnSideHit(int hitDir)
        {
            _reactTimer = 0.22f;
            _knockbackVelX = hitDir * 6.8f;
            _squashTimer = 0.7f;
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.52f, new Color(0.95f, 0.88f, 0.7f, 1f), 6, 3.2f, 0.22f, 4f, 0.85f);
        }
    }
}
