using UnityEngine;

namespace RoadforHead.World
{
    /// <summary>
    /// Dynamic 8-bit wind-swaying grass tuft that physically bends when the Traveler moves through it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class SwayingGrass : MonoBehaviour
    {
        public Sprite uprightSprite;
        public Sprite leanLeftSprite;
        public Sprite leanRightSprite;
        public SpriteRenderer spriteRenderer;

        private float _bendAngle;
        private float _bendVelocity;
        private float _seed;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            _seed = transform.position.x * 1.37f + transform.position.y;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            ApplyRustle(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            Rigidbody2D rb = other.attachedRigidbody;
            if (rb != null && Mathf.Abs(rb.linearVelocity.x) > 1.2f)
            {
                float targetBend = Mathf.Clamp(-rb.linearVelocity.x * 3.8f, -26f, 26f);
                _bendAngle = Mathf.Lerp(_bendAngle, targetBend, Time.deltaTime * 14f);
            }
        }

        private void ApplyRustle(Collider2D other)
        {
            Rigidbody2D rb = other.attachedRigidbody;
            float dir = (rb != null && Mathf.Abs(rb.linearVelocity.x) > 0.2f)
                ? Mathf.Sign(rb.linearVelocity.x)
                : Mathf.Sign(transform.position.x - other.transform.position.x);
            _bendVelocity += -dir * 165f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float windTarget = Mathf.Sin(Time.time * 2.4f + _seed) * 6.5f + Mathf.Sin(Time.time * 5.1f + _seed) * 2.5f;

            // Spring-damper sway back to gentle breeze
            float springForce = (windTarget - _bendAngle) * 48f;
            _bendVelocity += springForce * dt;
            _bendVelocity *= Mathf.Exp(-7.5f * dt);
            _bendAngle = Mathf.Clamp(_bendAngle + _bendVelocity * dt, -32f, 32f);

            transform.rotation = Quaternion.Euler(0f, 0f, _bendAngle);

            if (spriteRenderer != null)
            {
                if (_bendAngle > 10f && leanLeftSprite != null) spriteRenderer.sprite = leanLeftSprite;
                else if (_bendAngle < -10f && leanRightSprite != null) spriteRenderer.sprite = leanRightSprite;
                else if (uprightSprite != null) spriteRenderer.sprite = uprightSprite;
            }
        }
    }
}
