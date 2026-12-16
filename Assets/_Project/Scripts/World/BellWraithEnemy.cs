using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Animated Aerial Phantom: "Çan Hayaleti" (Bell Wraith).
    /// Full 8-frame spectral animation set: 4-frame hovering cloak drift, 2-frame glowing cyan coil
    /// telegraph, and 2-frame curved spectral swoop dive! Pogoable mid-air for thrilling aerial duels!
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D), typeof(EnemyCombatCore))]
    public class BellWraithEnemy : MonoBehaviour, IDamageable, IParryableAttacker
    {
        public enum State { Hover, Telegraph, Swoop, Return }

        [Header("Animated Frames (enemies_animated_hd64)")]
        public Sprite[] floatFrames;
        public Sprite[] telegraphFrames;
        public Sprite[] diveFrames;
        public SpriteRenderer spriteRenderer;
        public Light2D wraithLight;

        [Header("Hover & Swoop Tuning")]
        public float hoverAmplitudeX = 1.6f;
        public float hoverAmplitudeY = 0.55f;
        public float aggroRange = 10.0f;
        public float swoopCooldown = 2.1f;
        public float telegraphDuration = 0.46f;
        public float swoopDuration = 0.56f;
        public int maxHp = 3;

        public event Action OnDefeated;

        private EnemyCombatCore _combat;
        private PlayerController _player;
        private State _state = State.Hover;
        private Vector3 _homePos;
        private Vector3 _swoopStart;
        private Vector3 _swoopApex;
        private Vector3 _swoopEnd;
        private float _stateTimer;
        private float _cooldownTimer;
        private float _animTimer;
        private float _afterimageTimer;
        private Vector2 _knockbackVel;
        private bool _hitPlayerThisSwoop;
        private int _playerLayerMask;

        private void Awake()
        {
            _combat = GetComponent<EnemyCombatCore>();
            _homePos = transform.position;
            _cooldownTimer = UnityEngine.Random.Range(0.9f, 1.7f);
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (wraithLight == null) wraithLight = GetComponentInChildren<Light2D>();
            _combat.spriteRenderer = spriteRenderer;
            _combat.usesGroundedWallSplat = false;
            _combat.InitHp(maxHp, 1.45f);
            _combat.OnStaggerStarted += () => { _state = State.Return; _stateTimer = 0.7f; };
            _combat.OnDied += () => OnDefeated?.Invoke();
            int pLayer = LayerMask.NameToLayer("Player");
            _playerLayerMask = 1 << (pLayer >= 0 ? pLayer : 8);
        }

        private void Update()
        {
            if (_combat.IsDead) return;
            float dt = Time.deltaTime;
            _animTimer += dt;

            if (_combat.Juice != null)
                _combat.Juice.SetLocomotion(!_combat.IsStaggered, 1f, true, spriteRenderer != null && spriteRenderer.flipX ? -1 : 1);

            if (_player == null) _player = FindAnyObjectByType<PlayerController>();

            if (_knockbackVel.sqrMagnitude > 0.04f)
            {
                transform.position += (Vector3)(_knockbackVel * dt);
                _knockbackVel = Vector2.MoveTowards(_knockbackVel, Vector2.zero, 18f * dt);
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = _state == State.Telegraph
                    ? new Color(0.75f, 0.98f, 1f, 1f)
                    : Color.white;
            }

            if (_combat.IsStaggered)
            {
                SetFrame(floatFrames, Mathf.FloorToInt(_animTimer * 4f));
                return;
            }

            switch (_state)
            {
                case State.Hover:
                    UpdateHover(dt);
                    break;
                case State.Telegraph:
                    UpdateTelegraph(dt);
                    break;
                case State.Swoop:
                    UpdateSwoop(dt);
                    break;
                case State.Return:
                    UpdateReturn(dt);
                    break;
            }
        }

        private void UpdateHover(float dt)
        {
            float t = Time.time + _homePos.x * 0.27f;
            Vector3 target = _homePos + new Vector3(
                Mathf.Sin(t * 1.35f) * hoverAmplitudeX,
                Mathf.Sin(t * 2.7f) * hoverAmplitudeY,
                0f);
            transform.position = Vector3.Lerp(transform.position, target, dt * 3.5f);

            SetFrame(floatFrames, Mathf.FloorToInt(_animTimer * 8f));
            UpdateLight(new Color(0.38f, 0.85f, 0.95f, 1f), 1.15f);

            if (_player != null && _player.ControlsEnabled)
            {
                Vector2 toP = (Vector2)_player.transform.position - (Vector2)transform.position;
                if (spriteRenderer != null && Mathf.Abs(toP.x) > 0.2f)
                    spriteRenderer.flipX = toP.x < 0f;

                if (toP.magnitude <= aggroRange)
                {
                    _cooldownTimer -= dt;
                    if (_cooldownTimer <= 0f)
                    {
                        BeginTelegraph();
                    }
                }
            }
        }

        private void BeginTelegraph()
        {
            _state = State.Telegraph;
            _stateTimer = telegraphDuration;
            _animTimer = 0f;
            _swoopStart = transform.position;
            Vector3 playerPos = _player != null ? _player.transform.position + Vector3.up * 0.9f : transform.position + Vector3.down * 3f;
            // Ground-clearance clamp so Bell Wraith swoops cleanly over stone floors instead of clipping through!
            RaycastHit2D floorHit = Physics2D.Raycast(new Vector2(playerPos.x, _swoopStart.y), Vector2.down, 12f, _combat.groundLayer);
            if (floorHit.collider != null)
            {
                playerPos.y = Mathf.Max(playerPos.y, floorHit.point.y + 1.1f);
            }
            _swoopApex = playerPos;
            float dirX = Mathf.Sign(playerPos.x - _swoopStart.x);
            if (Mathf.Approximately(dirX, 0f)) dirX = -1f;
            _swoopEnd = new Vector3(_homePos.x + dirX * 1.4f, _homePos.y + 0.4f, 0f);

            if (spriteRenderer != null) spriteRenderer.flipX = dirX < 0f;
            _combat.ShowTelegraphAlert(telegraphDuration);
            PixelVFX.SpawnRingWave(transform.position, new Color(0.45f, 0.96f, 1f, 0.95f), 2.1f, 0.28f);
            PixelVFX.SpawnLightFlash(transform.position, new Color(0.42f, 0.94f, 1f, 1f), 2.5f, 4.2f, 0.22f);
        }

        private void UpdateTelegraph(float dt)
        {
            _stateTimer -= dt;
            // Subtle upward anticipation pull-back before diving!
            transform.position += Vector3.up * (0.85f * dt);
            SetFrame(telegraphFrames, Mathf.FloorToInt(_animTimer * 10f));
            UpdateLight(new Color(0.45f, 1f, 1f, 1f), 2.5f);

            if (_stateTimer <= 0f)
            {
                _state = State.Swoop;
                _stateTimer = swoopDuration;
                _swoopStart = transform.position;
                _hitPlayerThisSwoop = false;
                _afterimageTimer = 0f;
                if (_combat.Juice != null) _combat.Juice.TriggerAttackStrike(spriteRenderer != null && spriteRenderer.flipX ? -1 : 1);
                CombatFeel.PlayEnemyAttackSfx(transform.position, false, 1.55f);
            }
        }

        private void UpdateSwoop(float dt)
        {
            _stateTimer -= dt;
            float u = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, swoopDuration));
            // Smooth quadratic Bezier swoop through Traveler's position!
            float inv = 1f - u;
            Vector3 control = _swoopApex * 2f - 0.5f * (_swoopStart + _swoopEnd);
            transform.position = (inv * inv) * _swoopStart + (2f * inv * u) * control + (u * u) * _swoopEnd;

            SetFrame(diveFrames, Mathf.FloorToInt(_animTimer * 12f));
            UpdateLight(new Color(0.35f, 0.98f, 1f, 1f), 2.2f);

            _afterimageTimer -= dt;
            if (_afterimageTimer <= 0f && spriteRenderer != null)
            {
                _afterimageTimer = 0.055f;
                PixelVFX.SpawnAfterimage(spriteRenderer, new Color(0.35f, 0.88f, 0.98f, 0.46f), 0.18f);
            }

            if (!_hitPlayerThisSwoop)
            {
                Collider2D hit = Physics2D.OverlapCircle(transform.position, 0.72f, _playerLayerMask);
                if (hit != null)
                {
                    PlayerController pc = hit.GetComponentInParent<PlayerController>();
                    if (pc != null && !pc.IsPogoProtected)
                    {
                        _hitPlayerThisSwoop = true;
                        float pushDir = Mathf.Sign(pc.transform.position.x - transform.position.x);
                        pc.TakeDamage(1, new Vector2(pushDir, 0.5f), this);
                    }
                }
            }

            if (_stateTimer <= 0f)
            {
                _state = State.Return;
                _stateTimer = 0.45f;
            }
        }

        private void UpdateReturn(float dt)
        {
            _stateTimer -= dt;
            transform.position = Vector3.Lerp(transform.position, _homePos, dt * 4.2f);
            SetFrame(floatFrames, Mathf.FloorToInt(_animTimer * 8f));
            UpdateLight(new Color(0.38f, 0.85f, 0.95f, 1f), 1.2f);

            if (_stateTimer <= 0f)
            {
                _state = State.Hover;
                _cooldownTimer = swoopCooldown;
            }
        }

        public void OnParried(int playerFacingDir)
        {
            _knockbackVel = new Vector2(playerFacingDir * 7.5f, 2.2f);
            _combat.ApplyStagger(2.2f);
        }

        private void Start()
        {
            if (_combat != null && _combat.spriteRenderer != null) spriteRenderer = _combat.spriteRenderer;
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_combat.IsDead) return HitResponse.None;
            _knockbackVel = hit.isPogo ? new Vector2(0f, -5.0f) : new Vector2(hit.hitDir * 7.2f, 2.0f);
            bool midSwoop = _state == State.Swoop;
            if (midSwoop)
            {
                hit.isCrit = true;
                hit.damage = Mathf.Max(2, hit.damage);
                hit.popupLabel = "COUNTER!";
                // Interrupt Bezier swoop so knockback actually launches it backward!
                _state = State.Return;
                _stateTimer = 0.55f;
            }
            HitResponse resp = _combat.ApplyHit(hit);
            if (midSwoop && resp == HitResponse.Damaged)
            {
                _combat.ApplyStagger(1.1f);
            }
            return resp;
        }

        public void OnHit(int damage, int hitDir, bool isPogo)
        {
            ReceiveHit(new AttackHitInfo
            {
                damage = damage,
                hitDir = hitDir,
                isPogo = isPogo,
                isCrit = damage >= 2,
                weight = damage >= 2 ? HitWeight.Heavy : HitWeight.Light,
                hitPoint = transform.position
            });
        }

        private void SetFrame(Sprite[] frames, int index)
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0) return;
            spriteRenderer.sprite = frames[Mathf.Abs(index) % frames.Length];
        }

        private void UpdateLight(Color col, float intensity)
        {
            if (wraithLight == null) return;
            wraithLight.color = Color.Lerp(wraithLight.color, col, Time.deltaTime * 10f);
            wraithLight.intensity = Mathf.Lerp(wraithLight.intensity, intensity, Time.deltaTime * 10f);
        }
    }
}
