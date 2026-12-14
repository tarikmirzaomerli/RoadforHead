using UnityEngine;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Horizontal or Vertical Wind Current Zone in Canyon (Act 2) and Tower (Act 3) rooms.
    /// Applies steady directional wind push to PlayerController, requiring Dash or EchoTether to pierce headwinds!
    /// Spawns ambient streaking wind gusts inside the zone for crisp visual readability.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class WindCurrentZone : MonoBehaviour
    {
        public Vector2 windVelocity = new Vector2(-5.4f, 0f);
        public float gustInterval = 0.16f;
        public Color gustColor = new Color(0.84f, 0.90f, 0.96f, 0.48f);

        private BoxCollider2D _box;
        private float _gustTimer;

        private void Awake()
        {
            _box = GetComponent<BoxCollider2D>();
            _box.isTrigger = true;
        }

        private void Update()
        {
            if (_box == null) return;
            _gustTimer -= Time.deltaTime;
            if (_gustTimer <= 0f)
            {
                _gustTimer = gustInterval;
                Bounds b = _box.bounds;
                Vector3 spawnPos;
                if (Mathf.Abs(windVelocity.x) >= Mathf.Abs(windVelocity.y))
                {
                    float sx = windVelocity.x < 0f ? b.max.x : b.min.x;
                    spawnPos = new Vector3(sx, Random.Range(b.min.y + 0.3f, b.max.y - 0.3f), 0f);
                }
                else
                {
                    float sy = windVelocity.y > 0f ? b.min.y : b.max.y;
                    spawnPos = new Vector3(Random.Range(b.min.x + 0.3f, b.max.x - 0.3f), sy, 0f);
                }
                Vector2 dir = windVelocity.normalized;
                float spd = Mathf.Clamp(windVelocity.magnitude * 1.4f, 4.5f, 12f);
                PixelVFX.SpawnDirectionalBurst(spawnPos, dir, 4f, gustColor, 1, spd, 0.65f, 0f, 1.35f);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            PlayerController pc = other.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                pc.RegisterWindPush(windVelocity);
            }
        }
    }
}
