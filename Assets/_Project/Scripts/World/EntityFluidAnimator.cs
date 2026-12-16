using UnityEngine;

namespace RoadforHead.World
{
    /// <summary>
    /// Thin shim kept on the VisualRoot of existing enemies and bosses (scene and builder reference it).
    /// All procedural motion lives in <see cref="EnemyMotionJuice"/>, the single writer of the visual transform.
    /// </summary>
    public class EntityFluidAnimator : MonoBehaviour
    {
        private EnemyMotionJuice _juice;

        private void Awake()
        {
            _juice = EnemyMotionJuice.For(transform);
        }

        public void TriggerHitRecoil(int hitDir, bool heavy = false)
        {
            if (_juice != null) _juice.TriggerHitRecoil(hitDir, heavy);
        }
    }
}
