using UnityEngine;

namespace RoadforHead.World
{
    /// <summary>
    /// Procedural weight for enemy and boss visuals: spring squash, telegraph anticipation, strike lunge,
    /// hit recoil and locomotion cadence. Sole writer of the visual child's localScale, localPosition and
    /// localRotation (until death, when EnemyCombatCore takes over rotation for the corpse tumble).
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyMotionJuice : MonoBehaviour
    {
        private const float Omega = 19f;
        private const float Zeta = 0.68f;

        private SpriteRenderer _sprite;
        private Transform _parent;
        private Vector3 _baseScale;
        private Vector3 _basePos;
        private Quaternion _baseRot;
        private Vector3 _lastParentPos;
        private float _phase;

        private Vector3 _squash = Vector3.one;
        private Vector3 _squashVel;
        private Vector3 _tilt;
        private Vector3 _tiltVel;

        private float _telegraphTimer;
        private int _telegraphFacing;
        private float _jitterTimer;
        private float _jitterAmp;
        private bool _dead;

        private bool _explicitLocomotion;
        private bool _moving;
        private float _speed01;
        private bool _isFlyer;
        private int _moveFacing = 1;
        private float _hoverY;

        private int Facing => _sprite != null && _sprite.flipX ? -1 : 1;

        /// <summary>Returns the juice on a dedicated visual child, adding it if missing. Never attaches to a root.</summary>
        public static EnemyMotionJuice For(Transform visual)
        {
            if (visual == null || visual.parent == null) return null;
            return visual.TryGetComponent(out EnemyMotionJuice juice) ? juice : visual.gameObject.AddComponent<EnemyMotionJuice>();
        }

        public static void StepSpring(ref Vector3 value, ref Vector3 velocity, Vector3 target, float omega, float zeta, float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            int steps = Mathf.CeilToInt(dt * 120f);
            if (steps <= 0) return;
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                velocity += ((target - value) * (omega * omega) - velocity * (2f * zeta * omega)) * h;
                value += velocity * h;
            }
        }

        private void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            _parent = transform.parent != null ? transform.parent : transform;
            _baseScale = transform.localScale;
            _basePos = transform.localPosition;
            _baseRot = transform.localRotation;
            _lastParentPos = _parent.position;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        public void PulseSquash(float xMult, float yMult)
        {
            if (_dead) return;
            _squash = new Vector3(xMult, yMult, 1f);
            _squashVel = Vector3.zero;
        }

        /// <param name="facing">-1 or 1 to lock the lean direction, 0 to follow the sprite's flipX.</param>
        public void TriggerTelegraph(int facing, float duration)
        {
            if (_dead) return;
            _telegraphFacing = facing;
            _telegraphTimer = duration;
        }

        public void TriggerAttackStrike(int facing, float intensity = 1f)
        {
            if (_dead) return;
            _telegraphTimer = 0f;
            PulseSquash(1f + 0.18f * intensity, 1f - 0.14f * intensity);
            SetTilt(-9f * intensity * (facing < 0 ? -1 : 1));
        }

        /// <param name="knockbackDir">Direction the hit pushes toward; 0 means "away from the facing side".</param>
        public void TriggerHitRecoil(int knockbackDir, bool heavy = false)
        {
            if (_dead) return;
            int dir = knockbackDir != 0 ? (knockbackDir > 0 ? 1 : -1) : -Facing;
            _telegraphTimer = 0f;
            PulseSquash(1.22f, 0.78f);
            SetTilt(-dir * (heavy ? 9.5f : 6f));
            _jitterTimer = heavy ? 0.14f : 0.09f;
            _jitterAmp = heavy ? 0.10f : 0.065f;
        }

        public void SetLocomotion(bool moving, float speed01, bool isFlyer, int facing)
        {
            _explicitLocomotion = true;
            _moving = moving;
            _speed01 = Mathf.Clamp01(speed01);
            _isFlyer = isFlyer;
            _moveFacing = facing < 0 ? -1 : 1;
        }

        public void NotifyDeath()
        {
            _dead = true;
            _jitterTimer = 0.12f;
            _jitterAmp = 0.10f;
            transform.localScale = _baseScale;
        }

        private void SetTilt(float degrees)
        {
            _tilt = new Vector3(0f, 0f, degrees);
            _tiltVel = Vector3.zero;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;

            // Rattle runs unscaled so it stays alive through hit-stop. Horizontal only: feet stay on the ground.
            float jitterX = 0f;
            bool wasJittering = _jitterTimer > 0f;
            if (wasJittering)
            {
                _jitterTimer -= Time.unscaledDeltaTime;
                if (_jitterTimer > 0f) jitterX = Random.Range(-_jitterAmp, _jitterAmp);
            }

            if (_dead)
            {
                if (wasJittering) transform.localPosition = _basePos + new Vector3(jitterX, 0f, 0f);
                return;
            }

            if (!_explicitLocomotion)
            {
                // Enemies and bosses without explicit wiring derive their stride from parent movement.
                float vx = dt > 0.0001f ? (_parent.position.x - _lastParentPos.x) / dt : 0f;
                _speed01 = Mathf.Clamp01(Mathf.Abs(vx) / 4.5f);
                _moving = _speed01 > 0.1f;
                _moveFacing = vx < 0f ? -1 : 1;
            }
            _lastParentPos = _parent.position;

            Vector3 targetScale = Vector3.one;
            float targetTilt = 0f;
            if (_telegraphTimer > 0f)
            {
                _telegraphTimer -= dt;
                int facing = _telegraphFacing != 0 ? _telegraphFacing : Facing;
                targetScale = new Vector3(1.12f, 0.88f, 1f);
                targetTilt = 6f * facing;
            }
            else if (_moving && !_isFlyer)
            {
                float step = Mathf.Abs(Mathf.Sin(Time.time * 9f + _phase));
                targetScale = new Vector3(1f + 0.025f * step * _speed01, 1f - 0.035f * step * _speed01, 1f);
                targetTilt = -3.5f * _speed01 * _moveFacing;
            }
            else
            {
                float breath = Mathf.Sin(Time.time * 3f + _phase);
                targetScale = new Vector3(1f - 0.015f * breath, 1f + 0.028f * breath, 1f);
            }

            StepSpring(ref _squash, ref _squashVel, targetScale, Omega, Zeta, dt);
            StepSpring(ref _tilt, ref _tiltVel, new Vector3(0f, 0f, targetTilt), Omega, Zeta, dt);

            float hoverTarget = _isFlyer ? Mathf.Sin(Time.time * 2.4f + _phase) * 0.07f : 0f;
            _hoverY = Mathf.Lerp(_hoverY, hoverTarget, 1f - Mathf.Exp(-8f * dt));

            transform.localScale = Vector3.Scale(_baseScale, new Vector3(_squash.x, _squash.y, 1f));
            transform.localRotation = _baseRot * Quaternion.Euler(0f, 0f, _tilt.z);
            transform.localPosition = _basePos + new Vector3(jitterX, _hoverY, 0f);
        }
    }
}
