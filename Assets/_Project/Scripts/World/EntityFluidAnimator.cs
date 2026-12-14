using UnityEngine;

namespace RoadforHead.World
{
    /// <summary>
    /// Fluid secondary animation component attached to Enemies & Bosses' VisualRoot:
    /// - Continuous smooth breathing expansion when idle
    /// - Organic gait bobbing & momentum tilt while moving
    /// - Visceral directional impact recoil, hit-rattle & squash-stretch when damaged!
    /// </summary>
    public class EntityFluidAnimator : MonoBehaviour
    {
        public float breathAmplitude = 0.044f;
        public float breathSpeed = 3.4f;
        public float moveTiltStrength = 6.2f;
        public float moveBobHeight = 0.085f;

        private Transform _parent;
        private Vector3 _lastParentPos;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale;
        private float _phaseOffset;
        private float _recoilTimer;
        private float _rattleTimer;
        private int _recoilDir = 1;
        private bool _heavyRecoil;

        private void Awake()
        {
            _parent = transform.parent != null ? transform.parent : transform;
            _lastParentPos = _parent.position;
            _baseLocalPos = transform.localPosition;
            _baseLocalScale = transform.localScale;
            _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        public void TriggerHitRecoil(int hitDir, bool heavy = false)
        {
            _recoilDir = hitDir >= 0 ? 1 : -1;
            _heavyRecoil = heavy;
            _recoilTimer = heavy ? 0.20f : 0.14f;
            _rattleTimer = heavy ? 0.16f : 0.10f;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;

            // Compute parent world movement speed for fluid stride lean & bob
            float vx = dt > 0.0001f ? (_parent.position.x - _lastParentPos.x) / dt : 0f;
            _lastParentPos = _parent.position;
            float speed01 = Mathf.Clamp01(Mathf.Abs(vx) / 4.5f);

            // Continuous organic breathing + rhythmic movement bob
            float t = Time.time * breathSpeed + _phaseOffset;
            float breathY = 1f + Mathf.Sin(t) * breathAmplitude;
            float breathX = 1f - Mathf.Sin(t) * (breathAmplitude * 0.55f);
            float gaitBob = speed01 * Mathf.Abs(Mathf.Sin(Time.time * 11.5f + _phaseOffset)) * moveBobHeight;
            float targetTilt = Mathf.Clamp(-vx * 0.65f, -moveTiltStrength, moveTiltStrength);

            Vector3 scale = new Vector3(_baseLocalScale.x * breathX, _baseLocalScale.y * breathY, _baseLocalScale.z);
            Vector3 offset = new Vector3(0f, gaitBob, 0f);

            // Visceral hit-stop rattle & directional impact crunch (runs unscaled during hit-stop!)
            if (_recoilTimer > 0f)
            {
                _recoilTimer -= udt;
                float u = Mathf.Clamp01(_recoilTimer / (_heavyRecoil ? 0.20f : 0.14f));
                float crunch = _heavyRecoil ? 0.22f : 0.14f;
                scale.x *= 1f - crunch * u;
                scale.y *= 1f + crunch * 1.15f * u;
                targetTilt += -_recoilDir * (_heavyRecoil ? 9.5f : 6.0f) * u;
            }

            if (_rattleTimer > 0f)
            {
                _rattleTimer -= udt;
                float amp = _heavyRecoil ? 0.14f : 0.08f;
                offset.x += Random.Range(-amp, amp);
                offset.y += Random.Range(-amp * 0.5f, amp * 0.5f);
            }

            transform.localScale = scale;
            transform.localPosition = _baseLocalPos + offset;
            transform.localRotation = Quaternion.Euler(0f, 0f, targetTilt);
        }
    }
}
