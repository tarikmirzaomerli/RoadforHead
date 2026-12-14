using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Seals a Boss Arena behind the player ONLY AFTER the player walks inside the arena,
    /// and automatically opens when the player respawns or the Boss is defeated.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BossArenaLockGate : MonoBehaviour
    {
        public float triggerPlayerX = 446.5f;
        public float triggerMinY = 30.0f;
        public SpriteRenderer spriteRenderer;
        public Light2D sealLight;
        public GameObject bossObjectToWatch;

        private BoxCollider2D _col;
        private PlayerController _player;
        private bool _sealed;

        private void Awake()
        {
            _col = GetComponent<BoxCollider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (sealLight == null) sealLight = GetComponentInChildren<Light2D>();
            SetSealed(false);
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null) _player.OnPlayerRespawned += OnPlayerRespawn;
        }

        private void OnDestroy()
        {
            if (_player != null) _player.OnPlayerRespawned -= OnPlayerRespawn;
        }

        private void OnPlayerRespawn()
        {
            SetSealed(false);
        }

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_player == null) return;

            if (_sealed)
            {
                if (bossObjectToWatch != null && !bossObjectToWatch.activeInHierarchy)
                {
                    SetSealed(false);
                }
                return;
            }

            if (bossObjectToWatch != null && !bossObjectToWatch.activeInHierarchy) return;

            if (_player.ControlsEnabled &&
                _player.transform.position.x >= triggerPlayerX &&
                _player.transform.position.y >= triggerMinY)
            {
                SetSealed(true);
                CameraFollow.Shake(0.22f, 0.25f);
                CombatFeel.PlaySfx(CombatFeel.PropBreakSfx, transform.position + Vector3.up * 2f, 0.85f, 0.72f);
                PixelVFX.SpawnRingWave(transform.position + Vector3.up * 2f, new Color(0.82f, 0.34f, 1f, 0.95f), 3.4f, 0.36f);
            }
        }

        private void SetSealed(bool locked)
        {
            _sealed = locked;
            if (_col != null) _col.enabled = locked;
            if (spriteRenderer != null) spriteRenderer.enabled = locked;
            if (sealLight != null) sealLight.enabled = locked;
        }
    }
}
