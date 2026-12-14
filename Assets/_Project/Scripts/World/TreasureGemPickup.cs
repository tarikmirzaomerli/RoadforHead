using UnityEngine;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    public class TreasureGemPickup : MonoBehaviour
    {
        private int _value = 10;
        private Color _glow = Color.yellow;
        private Vector2 _vel;
        private float _age;
        private int _bounces;
        private int _groundMask;
        private PlayerController _player;
        private bool _collected;

        public void Init(int value, Color glow, Vector2 launchVel)
        {
            _value = value;
            _glow = glow;
            _vel = launchVel;
            int g = LayerMask.NameToLayer("Ground");
            _groundMask = 1 << (g >= 0 ? g : 9);
        }

        private void Update()
        {
            if (_collected) return;
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > 14f) { Destroy(gameObject); return; }

            if (_player == null) _player = FindAnyObjectByType<PlayerController>();

            if (_age > 0.22f && _player != null && _player.ControlsEnabled)
            {
                Vector3 pCenter = _player.transform.position + Vector3.up * 0.9f;
                Vector3 toP = pCenter - transform.position;
                float dist = toP.magnitude;
                if (dist <= 0.72f)
                {
                    Collect();
                    return;
                }
                if (dist <= 3.6f)
                {
                    _vel = Vector2.Lerp(_vel, toP.normalized * 13.5f, dt * 11f);
                    transform.position += (Vector3)(_vel * dt);
                    return;
                }
            }

            _vel.y -= 24f * dt;
            Vector3 next = transform.position + (Vector3)(_vel * dt);

            if (_vel.y < 0f)
            {
                RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, Mathf.Abs(_vel.y * dt) + 0.22f, _groundMask);
                if (hit.collider != null)
                {
                    next.y = hit.point.y + 0.20f;
                    if (_bounces < 2 && Mathf.Abs(_vel.y) > 2.2f)
                    {
                        _vel.y = Mathf.Abs(_vel.y) * 0.48f;
                        _vel.x *= 0.68f;
                        _bounces++;
                        CombatFeel.PlaySfx(CombatFeel.TelegraphSfx, next, 0.22f, 1.35f + _bounces * 0.18f, 0.04f);
                    }
                    else
                    {
                        _vel.y = 0f;
                        _vel.x = Mathf.MoveTowards(_vel.x, 0f, 10f * dt);
                    }
                }
            }

            transform.position = next;
        }

        private void Collect()
        {
            _collected = true;
            DiegeticHUD.AddGold(_value);
            if (_player != null) _player.AddResonanceEnergy(3.5f);
            float pitch = _value >= 50 ? 1.48f : (_value >= 25 ? 1.26f : 1.08f);
            CombatFeel.PlaySfx(CombatFeel.TelegraphSfx, transform.position, 0.45f, pitch, 0.04f);
            CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 0.35f, $"+{_value}", _glow, 0.72f, 2.1f);
            PixelVFX.SpawnBurst(transform.position, _glow, 4, 2.6f, 0.22f, 2f, 0.65f);
            Destroy(gameObject);
        }
    }
}
