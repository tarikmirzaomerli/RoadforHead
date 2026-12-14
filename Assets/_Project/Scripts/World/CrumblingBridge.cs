using System.Collections;
using UnityEngine;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Ancient Cracked Stone Bridge: trembles & sheds dust for 0.6s once stepped on,
    /// then collapses into the chasm and reforms cleanly after 3.8s!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CrumblingBridge : MonoBehaviour
    {
        public Sprite intactSprite;
        public Sprite crackedSprite;
        public SpriteRenderer spriteRenderer;
        public float crumbleDelay = 0.6f;
        public float reformDelay = 3.8f;
        public AudioClip crackSfx;

        private BoxCollider2D _col;
        private Vector3 _homePos;
        private bool _triggered;

        private void Awake()
        {
            _col = GetComponent<BoxCollider2D>();
            _homePos = transform.position;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (crackSfx == null) crackSfx = RetroAudioGenerator.CreateBellCrackClip();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_triggered) return;
            if (collision.collider.GetComponentInParent<PlayerController>() != null)
            {
                StartCoroutine(CrumbleRoutine());
            }
        }

        private IEnumerator CrumbleRoutine()
        {
            _triggered = true;
            if (spriteRenderer != null && crackedSprite != null) spriteRenderer.sprite = crackedSprite;
            if (crackSfx != null) AudioSource.PlayClipAtPoint(crackSfx, _homePos, 0.6f);

            float t = 0f;
            while (t < crumbleDelay)
            {
                t += Time.deltaTime;
                float j = Mathf.Lerp(0.03f, 0.11f, t / crumbleDelay);
                transform.position = _homePos + new Vector3(Random.Range(-j, j), Random.Range(-j * 0.5f, j * 0.5f), 0f);
                if (Random.value < 0.35f)
                    PixelVFX.SpawnBurst(_homePos + new Vector3(Random.Range(-1.1f, 1.1f), -0.1f, 0f),
                        new Color(0.68f, 0.64f, 0.58f, 0.85f), 1, 1.5f, 0.35f, 7f, 0.7f);
                yield return null;
            }

            // Collapse!
            if (_col != null) _col.enabled = false;
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            PixelVFX.SpawnSmokePuff(_homePos, new Color(0.62f, 0.58f, 0.52f, 0.65f), 5, 1.8f, 0.45f, 0.5f, 1.4f);
            PixelVFX.SpawnBurst(_homePos, new Color(0.72f, 0.66f, 0.56f, 1f), 10, 4.2f, 0.48f, 10f, 0.9f);
            transform.position = _homePos;

            yield return new WaitForSeconds(reformDelay);

            // Reform!
            if (_col != null) _col.enabled = true;
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                if (intactSprite != null) spriteRenderer.sprite = intactSprite;
            }
            PixelVFX.SpawnRingWave(_homePos, new Color(1f, 0.90f, 0.52f, 0.7f), 2.0f, 0.28f);
            _triggered = false;
        }
    }
}
