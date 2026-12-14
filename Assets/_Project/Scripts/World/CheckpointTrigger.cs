using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Diegetic checkpoint lantern. Gently flares warm gold when passed for the first time.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CheckpointTrigger : MonoBehaviour
    {
        public Light2D lanternLight;
        private bool _activated;

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            player.SetCheckpoint(transform.position);
            if (!_activated)
            {
                _activated = true;
                if (lanternLight != null)
                {
                    lanternLight.intensity = 1.85f;
                    lanternLight.color = new Color(1f, 0.9f, 0.5f);
                }
                PixelVFX.SpawnRingWave(transform.position + Vector3.up * 0.7f, new Color(1f, 0.9f, 0.5f, 0.95f), 1.9f, 0.35f);
            }
        }
    }
}
