using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Hanging brass Resonance Bell (Layer 10: Resonance).
    /// Targetable by Echo Tether and Pogo strikes. Emits an expanding sonic/light RingWave
    /// that activates any nearby IResonanceReceiver (such as ResonanceGate).
    /// </summary>
    public class ResonanceBell : MonoBehaviour
    {
        [Header("Sprites (Center, SwayLeft, SwayRight)")]
        public Sprite frameCenter;
        public Sprite frameLeft;
        public Sprite frameRight;

        [Header("Resonance Wave")]
        public float resonanceRadius = 15f;
        public float waveVisualMaxScale = 8.5f;

        [Header("Visuals & Audio")]
        public SpriteRenderer spriteRenderer;
        public Light2D bellLight;
        public AudioSource audioSource;
        public AudioClip bellChimeSfx;
        public Vector3 anchorOffset = new Vector3(0f, -0.45f, 0f);

        private float _swingAmplitude;
        private float _swingPhase;
        private float _lightFlare;
        private float _baseIntensity = 1.45f;

        public virtual bool CanBeTargeted => true;

        protected virtual void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (bellLight == null) bellLight = GetComponentInChildren<Light2D>();
            if (bellChimeSfx == null) bellChimeSfx = RetroAudioGenerator.CreateBellClip();
            if (bellLight != null) _baseIntensity = bellLight.intensity;
            EnsureHangingChain();
        }

        protected virtual void EnsureHangingChain()
        {
            // Never let bells float mysteriously in mid-air — attach a dark wrought-iron chain up to the ceiling/arch!
            if (GetComponent<LineRenderer>() != null) return;
            int gLayer = LayerMask.NameToLayer("Ground");
            int mask = 1 << (gLayer >= 0 ? gLayer : 9);
            Vector3 topStart = transform.position + Vector3.up * 0.15f;
            RaycastHit2D ceilHit = Physics2D.Raycast(topStart, Vector2.up, 12f, mask);
            float chainHeight = ceilHit.collider != null ? Mathf.Clamp(ceilHit.distance + 0.15f, 1.2f, 12f) : 6.2f;

            LineRenderer lr = gameObject.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = 0.085f;
            lr.endWidth = 0.085f;
            lr.sortingOrder = 5;
            lr.material = PixelVFX.GetUnlitMaterial();
            lr.startColor = new Color(0.24f, 0.21f, 0.26f, 0.95f);
            lr.endColor = new Color(0.14f, 0.12f, 0.16f, 0.95f);
            lr.SetPosition(0, topStart);
            lr.SetPosition(1, topStart + Vector3.up * chainHeight);
        }

        public Vector3 GetAnchorPosition()
        {
            return transform.position + anchorOffset;
        }

        public virtual void Ring(int hitDirection = 1)
        {
            _swingAmplitude = 1.0f;
            _swingPhase = hitDirection >= 0 ? 0f : Mathf.PI;
            _lightFlare = 1.0f;

            CombatFeel.PlayBellSfx(bellChimeSfx, transform.position, 0.72f, 0.98f);

            Vector3 origin = GetAnchorPosition();
            // Expanding golden resonance shockwaves + dynamic chamber light flash
            PixelVFX.SpawnRingWave(origin, new Color(1f, 0.94f, 0.52f, 0.96f), waveVisualMaxScale, 0.58f);
            PixelVFX.SpawnRingWave(origin, new Color(1f, 0.82f, 0.30f, 0.78f), waveVisualMaxScale * 0.65f, 0.42f);
            PixelVFX.SpawnBurst(origin, new Color(1f, 0.90f, 0.44f, 1f), 11, 4.4f, 0.38f, 2f, 1.05f);
            PixelVFX.SpawnLightFlash(origin, new Color(1f, 0.88f, 0.42f, 1f), 3.0f, 5.4f, 0.28f);

            BroadcastResonancePulse(origin);
        }

        private void BroadcastResonancePulse(Vector3 origin)
        {
            MonoBehaviour[] allBehaviours = FindObjectsByType<MonoBehaviour>();
            for (int i = 0; i < allBehaviours.Length; i++)
            {
                if (allBehaviours[i] is IResonanceReceiver receiver)
                {
                    float dist = Vector3.Distance(origin, receiver.GetReceiverPosition());
                    if (dist <= resonanceRadius)
                    {
                        receiver.OnResonancePulse(origin, resonanceRadius);
                    }
                }
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_swingAmplitude > 0.02f)
            {
                _swingPhase += dt * 15f;
                _swingAmplitude = Mathf.MoveTowards(_swingAmplitude, 0f, dt * 0.68f);
                float wave = Mathf.Sin(_swingPhase) * _swingAmplitude;

                if (spriteRenderer != null)
                {
                    if (wave > 0.25f && frameRight != null) spriteRenderer.sprite = frameRight;
                    else if (wave < -0.25f && frameLeft != null) spriteRenderer.sprite = frameLeft;
                    else if (frameCenter != null) spriteRenderer.sprite = frameCenter;
                }

                transform.rotation = Quaternion.Euler(0f, 0f, wave * 13f);
            }
            else
            {
                float gentle = Mathf.Sin(Time.time * 1.9f + transform.position.x) * 2.5f;
                transform.rotation = Quaternion.Euler(0f, 0f, gentle);
                if (spriteRenderer != null && frameCenter != null)
                {
                    spriteRenderer.sprite = frameCenter;
                }
            }

            if (bellLight != null)
            {
                if (_lightFlare > 0f) _lightFlare = Mathf.MoveTowards(_lightFlare, 0f, dt * 2.2f);
                float pulse = 0.08f * Mathf.Sin(Time.time * 3.5f + transform.position.x);
                bellLight.intensity = _baseIntensity + pulse + _lightFlare * 2.5f;
            }
        }
    }
}
