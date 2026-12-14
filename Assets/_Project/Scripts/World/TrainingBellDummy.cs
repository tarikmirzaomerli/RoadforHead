using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Hanging iron-and-brass Training Bell-Dummy (Layer 11: Enemy, non-hostile).
    /// Designed for Tutorial Room 3 so the player can safely master aerial Pogo chaining & Dash refresh.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class TrainingBellDummy : MonoBehaviour
    {
        public Sprite frameCenter;
        public Sprite frameLeft;
        public Sprite frameRight;
        public SpriteRenderer spriteRenderer;
        public Light2D dummyLight;
        public AudioSource audioSource;
        public AudioClip chimeSfx;

        private float _swingAmp;
        private float _swingPhase;
        private float _flashTimer;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (dummyLight == null) dummyLight = GetComponentInChildren<Light2D>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (chimeSfx == null) chimeSfx = RetroAudioGenerator.CreateBellClip();
        }

        public void OnStrike(int dir, bool isPogo)
        {
            _swingAmp = 1.0f;
            _swingPhase = dir >= 0 ? 0f : Mathf.PI;
            _flashTimer = 0.22f;

            CombatFeel.PlayBellSfx(chimeSfx, transform.position, 0.58f, isPogo ? 1.08f : 0.96f);

            PixelVFX.SpawnBurst(transform.position, new Color(1f, 0.92f, 0.52f, 1f), 9, 4.0f, 0.28f, 3f, 0.95f);
            PixelVFX.SpawnRingWave(transform.position, new Color(1f, 0.88f, 0.44f, 0.9f), 2.4f, 0.28f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_swingAmp > 0.02f)
            {
                _swingPhase += dt * 16f;
                _swingAmp = Mathf.MoveTowards(_swingAmp, 0f, dt * 1.15f);
                float w = Mathf.Sin(_swingPhase) * _swingAmp;
                transform.rotation = Quaternion.Euler(0f, 0f, w * 18f);
                if (spriteRenderer != null)
                {
                    if (w > 0.25f && frameRight != null) spriteRenderer.sprite = frameRight;
                    else if (w < -0.25f && frameLeft != null) spriteRenderer.sprite = frameLeft;
                    else if (frameCenter != null) spriteRenderer.sprite = frameCenter;
                }
            }
            else
            {
                float gentle = Mathf.Sin(Time.time * 2.1f + transform.position.x) * 3f;
                transform.rotation = Quaternion.Euler(0f, 0f, gentle);
                if (spriteRenderer != null && frameCenter != null) spriteRenderer.sprite = frameCenter;
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.96f, 0.72f, 1f);
                if (dummyLight != null) dummyLight.intensity = 2.4f;
            }
            else
            {
                if (spriteRenderer != null) spriteRenderer.color = Color.white;
                if (dummyLight != null) dummyLight.intensity = 1.05f + Mathf.Sin(Time.time * 3f + transform.position.x) * 0.1f;
            }
        }
    }
}
