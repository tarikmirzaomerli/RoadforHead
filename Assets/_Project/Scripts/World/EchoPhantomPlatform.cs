using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Echo Phantom Platform (implements IResonanceReceiver).
    /// Normally a faint translucent ancient stone silhouette with Collider2D disabled.
    /// When any nearby ResonanceBell or FragileResonanceBell rings, solidifies brightly for 4.0 seconds
    /// (blinking gently during the final 1.0s warning window before fading back!).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class EchoPhantomPlatform : MonoBehaviour, IResonanceReceiver
    {
        [Header("Sprites")]
        public Sprite ghostSprite;
        public Sprite solidSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D platformLight;

        [Header("Timing")]
        public float solidDuration = 4.0f;
        public float warningWindow = 1.0f;
        public AudioClip solidifySfx;

        private BoxCollider2D _col;
        private AudioSource _audio;
        private float _solidTimer;
        private bool _isSolid;

        private void Awake()
        {
            _col = GetComponent<BoxCollider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (platformLight == null) platformLight = GetComponentInChildren<Light2D>();
            _audio = GetComponent<AudioSource>();
            if (solidifySfx == null) solidifySfx = RetroAudioGenerator.CreatePhantomSolidifyClip();

            SetSolidState(false, false);
        }

        public Vector3 GetReceiverPosition() => transform.position;

        public void OnResonancePulse(Vector3 pulseOrigin, float pulseRadius)
        {
            bool wasSolid = _isSolid;
            _solidTimer = solidDuration;
            SetSolidState(true, !wasSolid);
        }

        private void SetSolidState(bool solid, bool playFx)
        {
            _isSolid = solid;
            if (_col != null) _col.enabled = solid;
            if (spriteRenderer != null)
            {
                if (solid && solidSprite != null) spriteRenderer.sprite = solidSprite;
                else if (!solid && ghostSprite != null) spriteRenderer.sprite = ghostSprite;
                spriteRenderer.color = solid ? Color.white : new Color(0.82f, 0.92f, 1f, 0.55f);
            }
            if (platformLight != null)
            {
                platformLight.intensity = solid ? 1.45f : 0.18f;
                platformLight.color = solid ? new Color(1f, 0.86f, 0.42f, 1f) : new Color(0.55f, 0.72f, 0.95f, 1f);
            }

            if (playFx)
            {
                if (_audio != null && solidifySfx != null) _audio.PlayOneShot(solidifySfx, 0.65f);
                PixelVFX.SpawnRingWave(transform.position, new Color(1f, 0.90f, 0.48f, 0.85f), 2.2f, 0.30f);
                PixelVFX.SpawnBurst(transform.position, new Color(1f, 0.92f, 0.52f, 1f), 7, 2.8f, 0.34f, 1.5f, 0.85f);
                PixelVFX.SpawnLightFlash(transform.position, new Color(1f, 0.88f, 0.42f, 1f), 2.1f, 3.6f, 0.20f);
            }
        }

        private void Update()
        {
            if (!_isSolid)
            {
                if (spriteRenderer != null)
                {
                    float shimmer = 0.45f + 0.14f * Mathf.Sin(Time.time * 2.8f + transform.position.x);
                    spriteRenderer.color = new Color(0.82f, 0.92f, 1f, shimmer);
                }
                return;
            }

            _solidTimer -= Time.deltaTime;
            if (_solidTimer <= 0f)
            {
                SetSolidState(false, false);
                PixelVFX.SpawnSmokePuff(transform.position, new Color(0.72f, 0.82f, 0.96f, 0.50f), 3, 1.1f, 0.35f, 0.4f, 1.1f);
                return;
            }

            if (_solidTimer <= warningWindow && spriteRenderer != null)
            {
                float rate = Mathf.Lerp(10f, 24f, 1f - (_solidTimer / warningWindow));
                bool blink = Mathf.FloorToInt(Time.time * rate) % 2 == 0;
                spriteRenderer.color = blink ? new Color(1f, 0.92f, 0.62f, 1f) : new Color(1f, 0.82f, 0.42f, 0.42f);
                if (platformLight != null) platformLight.intensity = blink ? 1.6f : 0.45f;
            }
        }
    }
}
