using UnityEngine;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Pitfall or thorn hazard zone (Layer 12: Hazard). Safely respawns the player at the last checkpoint.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class HazardZone : MonoBehaviour
    {
        public bool deductHealth = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.RespawnAtCheckpoint(deductHealth);
            }
        }
    }
}
