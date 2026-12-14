using System.Collections;
using UnityEngine;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Cracked / Timed Oxidized Resonance Bell (inherits ResonanceBell so EchoTether & Pogo work seamlessly!).
    /// When grappled or pogoed: emits a high-pitched crack, shakes violently for 1.5s, detaches & falls away,
    /// then reforms with smoke & golden sparks after 4.5s! Also supports temporary Boss Phase 2 corruption mode.
    /// </summary>
    public class FragileResonanceBell : ResonanceBell
    {
        [Header("Fragile Timing")]
        public bool fragileActive = true;
        public float breakDelay = 1.5f;
        public float respawnDelay = 4.5f;
        public Sprite crackedSprite;
        public AudioClip crackSfx;

        private bool _isCracking;
        private bool _isBroken;
        private Vector3 _homePos;
        private Collider2D _col;
        private Coroutine _fragileRoutine;

        public override bool CanBeTargeted => !_isBroken;

        protected override void Awake()
        {
            base.Awake();
            _homePos = transform.position;
            _col = GetComponent<Collider2D>();
            if (crackSfx == null) crackSfx = RetroAudioGenerator.CreateBellCrackClip();
        }

        public void SetFragileMode(bool active, float customRespawnDelay = -1f)
        {
            fragileActive = active;
            if (customRespawnDelay > 0f) respawnDelay = customRespawnDelay;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = active ? new Color(0.76f, 0.96f, 0.92f, 1f) : Color.white;
            }
            if (bellLight != null)
            {
                bellLight.color = active ? new Color(0.55f, 0.92f, 0.85f, 1f) : new Color(1f, 0.84f, 0.35f, 1f);
            }
        }

        public override void Ring(int impulseDir = 1)
        {
            if (_isBroken) return;
            base.Ring(impulseDir);

            if (fragileActive && !_isCracking)
            {
                _fragileRoutine = StartCoroutine(CrackFallAndRespawnRoutine());
            }
        }

        private IEnumerator CrackFallAndRespawnRoutine()
        {
            _isCracking = true;
            if (audioSource != null && crackSfx != null)
            {
                audioSource.pitch = Random.Range(1.05f, 1.18f);
                audioSource.PlayOneShot(crackSfx, 0.85f);
            }
            PixelVFX.SpawnBurst(GetAnchorPosition(), new Color(0.68f, 0.95f, 0.86f, 1f), 7, 3.6f, 0.32f, 4f, 0.85f);

            // 1.5s violent tremor + cracked sprite warning
            float elapsed = 0f;
            while (elapsed < breakDelay)
            {
                elapsed += Time.deltaTime;
                float u = elapsed / Mathf.Max(0.05f, breakDelay);
                float jitter = Mathf.Lerp(0.03f, 0.14f, u);
                transform.position = _homePos + new Vector3(Random.Range(-jitter, jitter), Random.Range(-jitter * 0.5f, jitter * 0.5f), 0f);
                if (spriteRenderer != null)
                {
                    if (crackedSprite != null && u > 0.35f) spriteRenderer.sprite = crackedSprite;
                    bool flash = Mathf.FloorToInt(elapsed * (8f + u * 16f)) % 2 == 0;
                    spriteRenderer.color = flash ? new Color(1f, 0.72f, 0.52f, 1f) : new Color(0.75f, 0.95f, 0.90f, 1f);
                }
                yield return null;
            }

            // Detach & fall away!
            _isBroken = true;
            _isCracking = false;
            if (_col != null) _col.enabled = false;
            if (bellLight != null) bellLight.intensity = 0f;

            Vector3 breakPos = _homePos + Vector3.down * 0.6f;
            PixelVFX.SpawnSmokePuff(breakPos, new Color(0.58f, 0.66f, 0.64f, 0.75f), 5, 1.8f, 0.55f, 0.45f, 1.4f);
            PixelVFX.SpawnBurst(breakPos, new Color(0.85f, 0.78f, 0.62f, 1f), 10, 4.4f, 0.45f, 9f, 0.9f);
            if (audioSource != null && crackSfx != null) audioSource.PlayOneShot(crackSfx, 0.9f);

            // Brief visual plummet before vanishing
            float fallTime = 0.35f;
            float vy = -2.5f;
            while (fallTime > 0f)
            {
                fallTime -= Time.deltaTime;
                vy -= 22f * Time.deltaTime;
                transform.position += new Vector3(0f, vy * Time.deltaTime, 0f);
                transform.Rotate(0f, 0f, 220f * Time.deltaTime);
                if (spriteRenderer != null)
                {
                    Color c = spriteRenderer.color;
                    c.a = Mathf.Clamp01(fallTime / 0.35f);
                    spriteRenderer.color = c;
                }
                yield return null;
            }

            if (spriteRenderer != null) spriteRenderer.enabled = false;
            transform.position = _homePos;
            transform.rotation = Quaternion.identity;

            // Wait remaining respawnDelay (total ~4.5s) then reform with mystical smoke & golden gleam!
            yield return new WaitForSeconds(Mathf.Max(0.2f, respawnDelay - 0.35f));

            _isBroken = false;
            if (_col != null) _col.enabled = true;
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                if (frameCenter != null) spriteRenderer.sprite = frameCenter;
                spriteRenderer.color = fragileActive ? new Color(0.76f, 0.96f, 0.92f, 1f) : Color.white;
            }
            if (bellLight != null) bellLight.intensity = 1.35f;

            Vector3 reformPos = GetAnchorPosition();
            PixelVFX.SpawnSmokePuff(reformPos, new Color(0.85f, 0.95f, 0.88f, 0.55f), 4, 1.2f, 0.42f, 0.4f, 1.2f);
            PixelVFX.SpawnRingWave(reformPos, new Color(0.75f, 0.98f, 0.85f, 0.9f), 1.9f, 0.32f);
            PixelVFX.SpawnLightFlash(reformPos, new Color(0.8f, 1f, 0.9f, 1f), 2.0f, 3.4f, 0.22f);
        }
    }
}
