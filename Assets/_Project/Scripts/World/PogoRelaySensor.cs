using System;
using UnityEngine;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Reusable IPogoable sensor attached to Censer Flail heads, Boss Chime-Orbs,
    /// Clockwork Saw-Gears, and Sky Echo Anchors for crisp The Messenger Cloudstep pogo chains!
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PogoRelaySensor : MonoBehaviour, IPogoable
    {
        public bool activePogo = true;
        public float bounceMultiplier = 1.04f;
        public Color sparkColor = new Color(1f, 0.88f, 0.42f, 1f);
        public Action<Vector3> onPogoCallback;

        public bool CanBePogoed => activePogo && isActiveAndEnabled;
        public float PogoBounceMultiplier => bounceMultiplier;

        public void OnPogoed(Vector3 hitPos)
        {
            PixelVFX.SpawnRingWave(hitPos, sparkColor, 2.2f, 0.26f);
            PixelVFX.SpawnBurst(hitPos, sparkColor, 10, 4.8f, 0.28f, 3f, 0.95f);
            PixelVFX.SpawnLightFlash(hitPos, sparkColor, 2.4f, 3.6f, 0.16f);
            CombatFeel.PlaySfx(CombatFeel.ParrySfx, hitPos, 0.72f, 1.25f);
            onPogoCallback?.Invoke(hitPos);
        }
    }
}
