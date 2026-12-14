using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Flying Lantern Moth (Layer 11: Enemy / Aerial Pogo Stepping-Stone).
    /// Hovers with a luminous 4-frame wing-flap cycle and warm amber Point Light 2D,
    /// allowing the Traveler to chain aerial Pogo strikes across high gaps and secret ledges!
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class LanternMoth : MonoBehaviour
    {
        [Header("Sprites (4 Wing-Flap Frames)")]
        public Sprite[] wingFrames;
        public SpriteRenderer spriteRenderer;
        public Light2D lanternLight;

        [Header("Hover Motion")]
        public float hoverAmplitudeY = 0.32f;
        public float hoverAmplitudeX = 0.45f;
        public float hoverFrequency = 2.2f;

        private Vector3 _homePos;
        private float _animTimer;
        private int _frameIndex;
        private float _dipOffset;
        private float _flashTimer;
        private float _seed;

        private void Awake()
        {
            _homePos = transform.position;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (lanternLight == null) lanternLight = GetComponentInChildren<Light2D>();
            _seed = _homePos.x * 0.9f + _homePos.y * 0.5f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Gentle figure-8 forest moth hover
            float t = Time.time * hoverFrequency + _seed;
            float ox = Mathf.Sin(t * 0.65f) * hoverAmplitudeX;
            float oy = Mathf.Sin(t) * hoverAmplitudeY;

            _dipOffset = Mathf.Lerp(_dipOffset, 0f, dt * 6.5f);
            transform.position = _homePos + new Vector3(ox, oy + _dipOffset, 0f);

            // 8-frame silky wing flap animation (flaps faster right after being pogoed!)
            float frameInterval = _flashTimer > 0f ? 0.038f : 0.065f;
            _animTimer += dt;
            if (_animTimer >= frameInterval)
            {
                _animTimer = 0f;
                if (wingFrames != null && wingFrames.Length > 0)
                {
                    _frameIndex = (_frameIndex + 1) % wingFrames.Length;
                    if (spriteRenderer != null) spriteRenderer.sprite = wingFrames[_frameIndex];
                }
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = Mathf.Cos(t * 0.65f) < 0f;
                if (_flashTimer > 0f)
                {
                    _flashTimer -= dt;
                    spriteRenderer.color = new Color(1f, 0.98f, 0.72f, 1f);
                }
                else
                {
                    spriteRenderer.color = Color.white;
                }
            }

            if (lanternLight != null)
            {
                float flare = _flashTimer > 0f ? 1.4f : 0f;
                lanternLight.intensity = 1.35f + Mathf.Sin(Time.time * 5f + _seed) * 0.15f + flare;
            }
        }

        public void OnPogoHit()
        {
            _dipOffset = -0.45f;
            _flashTimer = 0.24f;
            PixelVFX.SpawnBurst(transform.position, new Color(1f, 0.92f, 0.45f, 1f), 9, 3.8f, 0.35f, 1.2f, 0.95f);
            PixelVFX.SpawnRingWave(transform.position, new Color(1f, 0.94f, 0.56f, 0.9f), 2.0f, 0.25f);
        }

        public void OnSideHit(int hitDir)
        {
            _dipOffset = -0.2f;
            _flashTimer = 0.18f;
            PixelVFX.SpawnBurst(transform.position, new Color(1f, 0.86f, 0.42f, 1f), 6, 3.0f, 0.28f, 1.5f, 0.85f);
        }
    }
}
