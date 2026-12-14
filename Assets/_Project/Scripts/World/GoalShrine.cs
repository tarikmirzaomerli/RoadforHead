using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Whispering Roots Summit Shrine at the end of the Vertical Slice parkour.
    /// Resonates with warm golden light and a celebratory 8-bit chord when the traveler reaches it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class GoalShrine : MonoBehaviour
    {
        public Light2D shrineLight;
        public AudioSource audioSource;
        public AudioClip shrineChimeSfx;

        private bool _reached;

        private void Awake()
        {
            if (shrineChimeSfx == null) shrineChimeSfx = RetroAudioGenerator.CreateShrineClip();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_reached) return;
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            _reached = true;
            if (shrineLight != null)
            {
                shrineLight.intensity = 2.6f;
                shrineLight.color = new Color(1f, 0.94f, 0.58f);
            }
            if (audioSource != null && shrineChimeSfx != null)
            {
                audioSource.PlayOneShot(shrineChimeSfx, 0.9f);
            }

            CameraFollow.Shake(0.14f, 0.25f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.1f, new Color(1f, 0.94f, 0.52f, 1f), 4.0f, 0.6f);
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 1.0f, new Color(1f, 0.88f, 0.42f, 1f), 16, 4.8f, 0.65f, 2f, 1.1f);
        }

        private void Update()
        {
            if (_reached && shrineLight != null)
            {
                shrineLight.intensity = 2.2f + Mathf.Sin(Time.time * 4f) * 0.35f;
            }
        }
    }
}
