using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Ancient carved stone gate bearing a golden bell emblem.
    /// Implements IResonanceReceiver: when a nearby Resonance Bell chimes, the gate glows,
    /// rumbles with falling stone dust, and lowers cleanly into the earth to open the path.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ResonanceGate : MonoBehaviour, IResonanceReceiver
    {
        public Sprite lockedSprite;
        public Sprite unlockedSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D emblemLight;
        public AudioSource audioSource;
        public AudioClip gateOpenSfx;
        public float lowerDistance = 4.1f;
        public float openDuration = 1.05f;
        public bool lockedByBoss = false;

        private bool _isOpen;
        private BoxCollider2D _collider;

        private void Awake()
        {
            _collider = GetComponent<BoxCollider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (emblemLight == null) emblemLight = GetComponentInChildren<Light2D>();
            if (gateOpenSfx == null) gateOpenSfx = RetroAudioGenerator.CreateGateOpenClip();
        }

        public Vector3 GetReceiverPosition()
        {
            return transform.position + Vector3.up * 2.0f;
        }

        public void OnResonancePulse(Vector3 sourcePosition, float radius)
        {
            // Boss-sealed gates CANNOT be skipped by ringing arena bells — only ForceOpen() on Boss defeat unlocks them!
            if (_isOpen || lockedByBoss) return;
            _isOpen = true;
            StartCoroutine(OpenGateRoutine());
        }

        public void ForceOpen()
        {
            if (_isOpen) return;
            lockedByBoss = false;
            _isOpen = true;
            StartCoroutine(OpenGateRoutine());
        }

        private IEnumerator OpenGateRoutine()
        {
            if (spriteRenderer != null && unlockedSprite != null)
            {
                spriteRenderer.sprite = unlockedSprite;
            }
            if (emblemLight != null)
            {
                emblemLight.intensity = 2.6f;
                emblemLight.color = new Color(1f, 0.96f, 0.62f);
            }

            Vector3 emblemPos = transform.position + Vector3.up * 2.0f;
            PixelVFX.SpawnRingWave(emblemPos, new Color(1f, 0.92f, 0.45f, 1f), 3.0f, 0.35f);
            PixelVFX.SpawnBurst(emblemPos, new Color(1f, 0.9f, 0.48f, 1f), 10, 4.0f, 0.35f, 3f, 0.95f);

            if (audioSource != null && gateOpenSfx != null)
            {
                audioSource.PlayOneShot(gateOpenSfx, 0.9f);
            }
            CameraFollow.Shake(0.18f, 0.55f);

            yield return new WaitForSeconds(0.14f);

            // Disable collider quickly so player flying from slingshot never bumps into lowering stone!
            if (_collider != null) _collider.enabled = false;

            Vector3 startPos = transform.position;
            Vector3 endPos = startPos + Vector3.down * lowerDistance;
            float t = 0f;
            float dustTimer = 0f;

            while (t < openDuration)
            {
                t += Time.deltaTime;
                dustTimer -= Time.deltaTime;
                float u = Mathf.Clamp01(t / openDuration);
                float ease = u * u * (3f - 2f * u);

                float rumbleX = Mathf.Sin(t * 55f) * 0.05f * (1f - u);
                transform.position = Vector3.Lerp(startPos, endPos, ease) + new Vector3(rumbleX, 0f, 0f);

                if (dustTimer <= 0f)
                {
                    dustTimer = 0.08f;
                    PixelVFX.SpawnDirectionalBurst(startPos + new Vector3(Random.Range(-0.55f, 0.55f), 0.15f, 0f),
                        Vector2.up, 55f, new Color(0.68f, 0.63f, 0.58f, 0.9f), 3, 2.5f, 0.35f, 6f, 0.9f);
                }

                if (emblemLight != null)
                {
                    emblemLight.intensity = Mathf.Lerp(2.4f, 0f, u);
                }
                yield return null;
            }

            transform.position = endPos;
            gameObject.SetActive(false);
        }
    }
}
