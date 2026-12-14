using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// Implemented by ancient mechanisms (such as ResonanceGate) that react to Resonance Bell waves.
    /// </summary>
    public interface IResonanceReceiver
    {
        Vector3 GetReceiverPosition();
        void OnResonancePulse(Vector3 sourcePosition, float radius);
    }
}
