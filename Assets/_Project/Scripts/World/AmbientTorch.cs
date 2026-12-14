using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Ritual Censer / Brazier with warm flickering Point Light 2D.
    /// Can be extinguished dramatically during the Opening Cutscene when the Ancestor Statue's head is stolen!
    /// </summary>
    public class AmbientTorch : MonoBehaviour
    {
        public Sprite frame0;
        public Sprite frame1;
        public Sprite unlitSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D flameLight;
        public float baseIntensity = 1.4f;
        public bool startLit = true;

        private bool _isLit = true;
        private float _timer;
        private bool _toggle;
        private float _seed;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (flameLight == null) flameLight = GetComponentInChildren<Light2D>();
            _seed = transform.position.x * 1.7f + transform.position.y;
            _isLit = startLit;
            ApplyLitState(false);
        }

        public void Extinguish()
        {
            if (!_isLit) return;
            _isLit = false;
            ApplyLitState(true);
        }

        public void Ignite()
        {
            _isLit = true;
            ApplyLitState(false);
        }

        private void ApplyLitState(bool spawnAsh)
        {
            if (!_isLit)
            {
                if (spriteRenderer != null && unlitSprite != null) spriteRenderer.sprite = unlitSprite;
                if (flameLight != null) flameLight.intensity = 0f;
                if (spawnAsh)
                {
                    PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 1.18f,
                        new Color(0.62f, 0.66f, 0.74f, 0.62f), 5, 1.1f, 0.85f, 0.45f, 1.65f, 1.15f);
                    PixelVFX.SpawnDirectionalBurst(transform.position + Vector3.up * 1.15f, Vector2.up, 35f,
                        new Color(0.95f, 0.68f, 0.36f, 0.80f), 4, 2.2f, 0.45f, -0.4f, 0.75f);
                }
            }
            else
            {
                if (spriteRenderer != null && frame0 != null) spriteRenderer.sprite = frame0;
                if (flameLight != null) flameLight.intensity = baseIntensity;
            }
        }

        private void Update()
        {
            if (!_isLit) return;

            _timer += Time.deltaTime;
            if (_timer >= 0.16f)
            {
                _timer = 0f;
                _toggle = !_toggle;
                if (spriteRenderer != null && frame0 != null && frame1 != null)
                {
                    spriteRenderer.sprite = _toggle ? frame1 : frame0;
                }
            }

            if (flameLight != null)
            {
                float flicker = Mathf.Sin(Time.time * 11f + _seed) * 0.08f + Mathf.Sin(Time.time * 23f + _seed) * 0.05f;
                flameLight.intensity = baseIntensity + flicker;
            }
        }
    }
}
