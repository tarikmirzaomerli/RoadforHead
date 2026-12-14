using UnityEngine;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Spiky Bramble / Thorn Hazard (Layer 12: Hazard).
    /// Damages the Traveler on body contact, AND can be cleanly Pogo-bounced off using aerial Down+Attack!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class SpikyHazard : MonoBehaviour
    {
        private void OnTriggerStay2D(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.IsPogoProtected || player.IsTethering) return;

            Vector2 kb = new Vector2(-player.FacingDirection * 0.6f, 1f);
            player.TakeDamage(1, kb);
        }

        public void OnPogoSpark(Vector2 hitPoint)
        {
            PixelVFX.SpawnDirectionalBurst(hitPoint, Vector2.up, 55f, new Color(1f, 0.94f, 0.62f, 1f), 8, 4.4f, 0.22f, 6f, 0.9f);
        }
    }
}
