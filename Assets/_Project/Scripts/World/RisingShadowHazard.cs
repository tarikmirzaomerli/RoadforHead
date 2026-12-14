using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Act 3 Room 3.5 Escape Sequence: Rising Shadow Mist Hazard.
    /// Activates when the Traveler crosses the activation height and rises steadily up the tower shaft,
    /// forcing an intense climb using Wall Jump + Dash + Pogo + EchoTether!
    /// Automatically resets cleanly if the player respawns at the Room 3.5 altar checkpoint.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class RisingShadowHazard : MonoBehaviour
    {
        public float startY = 72.5f;
        public float stopY = 95.2f;
        public float triggerPlayerY = 75.5f;
        public float triggerMinX = 508f;
        public float triggerMaxX = 548f;
        public float riseSpeed = 2.65f;

        private bool _active;
        private bool _completed;
        private float _smokeTimer;
        private PlayerController _player;

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            Vector3 p = transform.position;
            p.y = startY;
            transform.position = p;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null)
            {
                _player.OnPlayerRespawned += ResetHazard;
            }
        }

        private void OnDestroy()
        {
            if (_player != null)
            {
                _player.OnPlayerRespawned -= ResetHazard;
            }
        }

        public void ResetHazard()
        {
            if (_completed) return;
            _active = false;
            Vector3 p = transform.position;
            p.y = startY;
            transform.position = p;
        }

        private void Update()
        {
            if (_completed) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_player == null || !_player.ControlsEnabled) return;

            Vector3 pp = _player.transform.position;
            if (!_active)
            {
                if (pp.x >= triggerMinX && pp.x <= triggerMaxX && pp.y >= triggerPlayerY && pp.y < stopY)
                {
                    _active = true;
                    CameraFollow.Shake(0.22f, 0.35f);
                    PixelVFX.SpawnLightFlash(new Vector3(pp.x, startY + 1.5f, 0f), new Color(0.65f, 0.22f, 0.95f, 1f), 3.4f, 8.0f, 0.35f);
                }
                return;
            }

            // Player safely reached the Summit Altar!
            if (pp.x > triggerMaxX || pp.y >= stopY + 1.0f)
            {
                _completed = true;
                _active = false;
                return;
            }

            Vector3 pos = transform.position;
            pos.y = Mathf.MoveTowards(pos.y, stopY, riseSpeed * Time.deltaTime);
            transform.position = pos;

            _smokeTimer -= Time.deltaTime;
            if (_smokeTimer <= 0f)
            {
                _smokeTimer = 0.08f;
                float rx = Random.Range(triggerMinX + 2f, triggerMaxX - 2f);
                PixelVFX.SpawnSmokePuff(new Vector3(rx, pos.y + 1.4f, 0f),
                    new Color(0.24f, 0.10f, 0.38f, 0.78f), 2, 1.4f, 0.55f, 0.7f, 2.0f, 0.9f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_active || _completed) return;
            PlayerController pc = other.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                pc.RespawnAtCheckpoint(true);
            }
        }
    }
}
