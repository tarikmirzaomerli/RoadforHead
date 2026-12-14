using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// Shared contract for any aerial/combat target the Traveler can Pogo-bounce (Cloudstep) off:
    /// Censer Flail heads, Boss 1 Bouncing Chime-Orbs, Boss 2 Clockwork Saw-Gears, Boss 3 Sky Echo Anchors, etc.
    /// </summary>
    public interface IPogoable
    {
        /// <summary>Return false if temporarily non-pogoable (e.g., despawning).</summary>
        bool CanBePogoed { get; }

        /// <summary>Extra bounce multiplier (1.0f = normal pogo, 1.18f = super Cloudstep launch).</summary>
        float PogoBounceMultiplier { get; }

        /// <summary>Called when the Traveler's downward Pogo strike connects with this object.</summary>
        void OnPogoed(Vector3 hitPos);
    }
}
