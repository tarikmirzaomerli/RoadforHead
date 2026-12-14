using UnityEngine;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Giant chained Pendulum Bell swinging left-right from a high ceiling pivot (inherits ResonanceBell!).
    /// Grappling it via EchoTether grants a massive 2x slingshot boost in the bell's current swing direction!
    /// </summary>
    public class SwingingBell : ResonanceBell
    {
        [Header("Pendulum Motion")]
        public float chainLength = 3.8f;
        public float maxSwingAngleDeg = 36f;
        public float swingSpeed = 1.65f;
        public float swingLaunchMultiplier = 4.6f;

        private Vector3 _pivotPos;
        private Vector3 _prevPos;
        private Vector2 _currentVel;
        private LineRenderer _chainLine;
        private float _phaseOffset;

        protected override void Awake()
        {
            base.Awake();
            _pivotPos = transform.position + Vector3.up * chainLength;
            _phaseOffset = transform.position.x * 0.21f;
            _prevPos = transform.position;
            BuildChainLine();
        }

        protected override void EnsureHangingChain()
        {
            // SwingingBell builds its own dynamic pendulum LineRenderer in BuildChainLine()!
        }

        private void BuildChainLine()
        {
            _chainLine = GetComponent<LineRenderer>();
            if (_chainLine == null) _chainLine = gameObject.AddComponent<LineRenderer>();
            _chainLine.positionCount = 2;
            _chainLine.startWidth = 0.14f;
            _chainLine.endWidth = 0.14f;
            _chainLine.useWorldSpace = true;
            _chainLine.sortingOrder = 6;
            _chainLine.material = PixelVFX.GetUnlitMaterial();
            _chainLine.startColor = new Color(0.28f, 0.24f, 0.30f, 1f);
            _chainLine.endColor = new Color(0.45f, 0.38f, 0.42f, 1f);
        }

        private void LateUpdate()
        {
            float angleDeg = Mathf.Sin(Time.time * swingSpeed + _phaseOffset) * maxSwingAngleDeg;
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 nextPos = _pivotPos + new Vector3(Mathf.Sin(rad) * chainLength, -Mathf.Cos(rad) * chainLength, 0f);
            float dt = Mathf.Max(0.001f, Time.deltaTime);
            _currentVel = ((Vector2)(nextPos - _prevPos)) / dt;
            _prevPos = nextPos;

            transform.position = nextPos;
            transform.rotation = Quaternion.Euler(0f, 0f, angleDeg * 0.85f);

            if (_chainLine != null)
            {
                _chainLine.SetPosition(0, _pivotPos);
                _chainLine.SetPosition(1, transform.position + Vector3.up * 0.25f);
            }
        }

        public Vector2 GetSwingVelocityBoost()
        {
            float dirX = Mathf.Abs(_currentVel.x) > 0.3f ? Mathf.Sign(_currentVel.x) : 1f;
            return new Vector2(dirX * swingLaunchMultiplier, 1.8f);
        }
    }
}
