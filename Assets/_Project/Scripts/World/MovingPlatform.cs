using UnityEngine;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Butter-smooth Shovel Knight rhythmic moving stone platform (Layer 9: Ground).
    /// Uses a Kinematic Rigidbody2D + MovePosition() and sticks grounded passengers cleanly
    /// on BOTH horizontal and downward vertical travel (zero micro-hop jitter!).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector3 moveOffset = new Vector3(5.5f, 0f, 0f);
        public float cycleSpeed = 1.15f;
        public float phaseOffset = 0f;

        private Vector3 _startPos;
        private Vector3 _lastPos;
        private BoxCollider2D _col;
        private Rigidbody2D _rb;
        private int _playerMask;

        private void Awake()
        {
            _startPos = transform.position;
            _lastPos = _startPos;
            _col = GetComponent<BoxCollider2D>();
            _rb = GetComponent<Rigidbody2D>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.gravityScale = 0f;

            int pLayer = LayerMask.NameToLayer("Player");
            _playerMask = 1 << (pLayer >= 0 ? pLayer : 8);
        }

        private void FixedUpdate()
        {
            float t = 0.5f - 0.5f * Mathf.Cos((Time.fixedTime * cycleSpeed) + phaseOffset);
            Vector3 nextPos = _startPos + moveOffset * t;
            Vector2 delta = (Vector2)(nextPos - _lastPos);

            if (delta.sqrMagnitude > 0.000001f && _col != null)
            {
                // Detect passenger slightly above top surface BEFORE moving so downward vertical lifts NEVER drop out from under feet!
                Vector2 topCheck = (Vector2)_lastPos + _col.offset + new Vector2(0f, _col.size.y * 0.5f + 0.16f);
                Vector2 checkSize = new Vector2(_col.size.x * 0.96f, 0.34f);
                Collider2D hit = Physics2D.OverlapBox(topCheck, checkSize, 0f, _playerMask);
                if (hit != null)
                {
                    PlayerController pc = hit.GetComponentInParent<PlayerController>();
                    if (pc != null && (pc.IsGrounded || delta.y < 0f))
                    {
                        pc.AddPlatformDelta(delta);
                    }
                }
            }

            _rb.MovePosition(nextPos);
            _lastPos = nextPos;
        }
    }
}
