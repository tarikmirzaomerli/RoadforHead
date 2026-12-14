using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// Shared contract for bosses or special entities that react specially to
    /// deflected golden orbs or charged resonance waves (bonus damage + forced stagger).
    /// </summary>
    public interface IDeflectableOrbTarget
    {
        void OnDeflectedOrbHit(Vector3 hitPos);
        void OnChargedWaveHit(Vector3 hitPos, int damage);
    }
}
