using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Animated Gothic Sentinel: "Kül Şövalyesi" (Ash Knight).
    /// Full 12-frame animation set: 6-frame armored stride walk, 3-frame overhead crimson-glint
    /// telegraph windup, and 3-frame explosive lunging greatsword cleave!
    /// Uses explicit OverlapBox against Player layer (Layer 8) for rock-solid melee hit detection.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(EnemyCombatCore))]
    public class AshKnightEnemy : MonoBehaviour, IDamageable, IParryableAttacker
    {
        public enum State { Patrol, Chase, Telegraph, Attack, Recover, Staggered }

        [Header("Animated Frames (enemies_animated_hd64)")]
        public Sprite[] walkFrames;
        public Sprite[] telegraphFrames;
        public Sprite[] attackFrames;
        public SpriteRenderer spriteRenderer;
        public Light2D knightLight;

        [Header("Movement & Patrol")]
        public float patrolLeftX;
        public float patrolRightX;
        public float patrolSpeed = 2.0f;
        public float chaseSpeed = 3.5f;
        public float aggroRange = 8.8f;
        public float attackRange = 3.2f;

        [Header("Combat Tuning")]
        public int maxHp = 4;
        public float telegraphDuration = 0.48f;
        public float attackDuration = 0.28f;
        public float recoverDuration = 0.56f;
        public float lungeSpeed = 9.8f;

        public event Action OnDefeated;

        private EnemyCombatCore _combat;
        private PlayerController _player;
        private State _state = State.Patrol;
        private int _facing = -1;
        private float _stateTimer;
        private float _animTimer;
        private float _afterimageTimer;
        private bool _attackHitPlayer;
        private int _playerLayerMask;

        private void Awake()
        {
            _combat = GetComponent<EnemyCombatCore>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (knightLight == null) knightLight = GetComponentInChildren<Light2D>();
            _combat.spriteRenderer = spriteRenderer;
            _combat.knockbackResistance = 1.05f;
            _combat.InitHp(maxHp, 2.45f);
            _combat.OnStaggerStarted += () => { _state = State.Staggered; _animTimer = 0f; };
            _combat.OnDied += () => OnDefeated?.Invoke();
            int pLayer = LayerMask.NameToLayer("Player");
            _playerLayerMask = 1 << (pLayer >= 0 ? pLayer : 8);

            if (Mathf.Approximately(patrolLeftX, 0f) && Mathf.Approximately(patrolRightX, 0f))
            {
                patrolLeftX = transform.position.x - 3.2f;
                patrolRightX = transform.position.x + 3.2f;
            }
        }

        private bool _comboFollowupPending;

        private void Start()
        {
            if (_combat != null && _combat.spriteRenderer != null) spriteRenderer = _combat.spriteRenderer;
        }

        private void Update()
        {
            if (_combat.IsDead) return;
            float dt = Time.deltaTime;
            _animTimer += dt;

            if (_combat.Juice != null)
            {
                bool walking = !_combat.IsStaggered && !_combat.IsHitStunned && (_state == State.Patrol || _state == State.Chase);
                _combat.Juice.SetLocomotion(walking, _state == State.Chase ? 1f : patrolSpeed / chaseSpeed, false, _facing);
            }

            if (_player == null) _player = FindAnyObjectByType<PlayerController>();

            _combat.StepKnockback(dt, patrolLeftX - 0.8f, patrolRightX + 0.8f);

            if (_combat.IsStaggered || (_combat.IsHitStunned && _state != State.Attack))
            {
                if (_combat.IsStaggered) _state = State.Staggered;
                SetFrame(telegraphFrames != null && telegraphFrames.Length > 0 ? telegraphFrames : walkFrames, 0);
                UpdateLight(new Color(1f, 0.88f, 0.36f, 1f), 1.35f);
                return;
            }
            else if (_state == State.Staggered)
            {
                _state = State.Chase;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = _state == State.Telegraph
                    ? new Color(1f, 0.84f, 0.80f, 1f)
                    : Color.white;
            }

            bool canSeePlayer = false;
            float distX = 999f;
            float distY = 999f;
            if (_player != null && _player.ControlsEnabled)
            {
                distX = _player.transform.position.x - transform.position.x;
                distY = Mathf.Abs(_player.transform.position.y - transform.position.y);
                canSeePlayer = Mathf.Abs(distX) <= aggroRange && distY <= 2.8f;
            }

            switch (_state)
            {
                case State.Patrol:
                    UpdatePatrol(dt, canSeePlayer);
                    break;
                case State.Chase:
                    UpdateChase(dt, canSeePlayer, distX);
                    break;
                case State.Telegraph:
                    UpdateTelegraph(dt);
                    break;
                case State.Attack:
                    UpdateAttack(dt);
                    break;
                case State.Recover:
                    UpdateRecover(dt);
                    break;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = _facing < 0;
            }
        }

        private void UpdatePatrol(float dt, bool canSeePlayer)
        {
            if (canSeePlayer)
            {
                _state = State.Chase;
                return;
            }

            Vector3 pos = transform.position;
            pos.x += _facing * patrolSpeed * dt;
            if (pos.x <= patrolLeftX) { pos.x = patrolLeftX; _facing = 1; }
            else if (pos.x >= patrolRightX) { pos.x = patrolRightX; _facing = -1; }
            transform.position = pos;

            SetFrame(walkFrames, Mathf.FloorToInt(_animTimer * 7.5f));
            UpdateLight(new Color(0.92f, 0.34f, 0.24f, 1f), 0.75f);
        }

        private void UpdateChase(float dt, bool canSeePlayer, float distX)
        {
            if (!canSeePlayer)
            {
                _state = State.Patrol;
                return;
            }

            if (Mathf.Abs(distX) > 0.25f) _facing = distX > 0f ? 1 : -1;

            if (Mathf.Abs(distX) <= attackRange)
            {
                EnterTelegraph();
                return;
            }

            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x + _facing * chaseSpeed * dt, patrolLeftX - 0.5f, patrolRightX + 0.5f);
            transform.position = pos;

            SetFrame(walkFrames, Mathf.FloorToInt(_animTimer * 10.5f));
            UpdateLight(new Color(1f, 0.32f, 0.22f, 1f), 1.05f);
        }

        private void EnterTelegraph()
        {
            _state = State.Telegraph;
            _stateTimer = telegraphDuration;
            _animTimer = 0f;

            _combat.ShowTelegraphAlert(telegraphDuration);
            Vector3 glintPos = transform.position + new Vector3(-_facing * 0.35f, 1.85f, 0f);
            PixelVFX.SpawnRingWave(glintPos, new Color(1f, 0.28f, 0.26f, 0.95f), 1.9f, 0.26f);
            PixelVFX.SpawnLightFlash(glintPos, new Color(1f, 0.25f, 0.22f, 1f), 2.4f, 3.8f, 0.20f);
        }

        private void UpdateTelegraph(float dt)
        {
            _stateTimer -= dt;
            float u = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, telegraphDuration));
            int idx = telegraphFrames != null && telegraphFrames.Length > 0
                ? Mathf.Clamp(Mathf.FloorToInt(u * telegraphFrames.Length), 0, telegraphFrames.Length - 1)
                : 0;
            SetFrame(telegraphFrames, idx);
            UpdateLight(new Color(1f, 0.24f, 0.22f, 1f), Mathf.Lerp(1.2f, 2.5f, u));

            if (_stateTimer <= 0f)
            {
                _state = State.Attack;
                _stateTimer = attackDuration;
                _animTimer = 0f;
                _attackHitPlayer = false;
                _afterimageTimer = 0f;
                if (_combat.Juice != null) _combat.Juice.TriggerAttackStrike(_facing);
                CameraFollow.Shake(0.11f, 0.10f);
                CombatFeel.PlayEnemyAttackSfx(transform.position, false, 0.92f);
                PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.12f,
                    new Color(0.55f, 0.50f, 0.48f, 0.55f), 3, 2.2f, 0.30f, 0.32f, 1.0f);
            }
        }

        private void UpdateAttack(float dt)
        {
            _stateTimer -= dt;
            float u = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, attackDuration));

            // Explosive lunge forward clamped safely to platform bounds
            float lungeMul = Mathf.Lerp(1.25f, 0.25f, u);
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x + _facing * lungeSpeed * lungeMul * dt, patrolLeftX - 0.5f, patrolRightX + 0.5f);
            transform.position = pos;

            int idx = attackFrames != null && attackFrames.Length > 0
                ? Mathf.Clamp(Mathf.FloorToInt(u * attackFrames.Length), 0, attackFrames.Length - 1)
                : 0;
            SetFrame(attackFrames, idx);
            UpdateLight(new Color(1f, 0.30f, 0.22f, 1f), 2.2f);

            _afterimageTimer -= dt;
            if (_afterimageTimer <= 0f && spriteRenderer != null)
            {
                _afterimageTimer = 0.055f;
                PixelVFX.SpawnAfterimage(spriteRenderer, new Color(0.85f, 0.24f, 0.26f, 0.45f), 0.16f);
            }

            // Explicit sword hitbox check against Player (Layer 8)!
            if (!_attackHitPlayer && u >= 0.12f && u <= 0.85f)
            {
                Vector2 boxCenter = (Vector2)transform.position + new Vector2(_facing * 1.15f, 0.95f);
                Collider2D hit = Physics2D.OverlapBox(boxCenter, new Vector2(1.85f, 1.35f), 0f, _playerLayerMask);
                if (hit != null)
                {
                    PlayerController pc = hit.GetComponentInParent<PlayerController>();
                    if (pc != null && !pc.IsPogoProtected)
                    {
                        _attackHitPlayer = true;
                        pc.TakeDamage(1, new Vector2(_facing, 0.55f), this);
                    }
                }
            }

            if (_stateTimer <= 0f)
            {
                if (!_comboFollowupPending && _player != null && Mathf.Abs(_player.transform.position.x - transform.position.x) <= 3.6f)
                {
                    _comboFollowupPending = true;
                    _facing = _player.transform.position.x >= transform.position.x ? 1 : -1;
                    _state = State.Telegraph;
                    _stateTimer = telegraphDuration * 0.58f;
                    _animTimer = 0f;
                    _combat.ShowTelegraphAlert(_stateTimer);
                }
                else
                {
                    _comboFollowupPending = false;
                    _state = State.Recover;
                    _stateTimer = recoverDuration;
                    _animTimer = 0f;
                }
            }
        }

        private void UpdateRecover(float dt)
        {
            _stateTimer -= dt;
            SetFrame(walkFrames, 0);
            UpdateLight(new Color(0.88f, 0.38f, 0.28f, 1f), 0.8f);
            if (_stateTimer <= 0f)
            {
                _state = State.Chase;
            }
        }

        public void OnParried(int playerFacingDir)
        {
            _combat.ApplyStagger(2.2f);
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_combat.IsDead) return HitResponse.None;
            bool interrupt = _state == State.Telegraph && hit.breaksGuard;
            if (interrupt) hit.popupLabel = "BREAK!";
            HitResponse resp = _combat.ApplyHit(hit, patrolLeftX - 0.8f, patrolRightX + 0.8f);
            if (interrupt && resp == HitResponse.Damaged)
            {
                _combat.ApplyStagger(1.5f);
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
                breaksGuard = damage >= 2,
                weight = damage >= 2 ? HitWeight.Heavy : HitWeight.Light,
                hitPoint = transform.position + Vector3.up * 1.1f
            });
        }

        private void SetFrame(Sprite[] frames, int index)
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0) return;
            spriteRenderer.sprite = frames[Mathf.Abs(index) % frames.Length];
        }

        private void UpdateLight(Color col, float intensity)
        {
            if (knightLight == null) return;
            knightLight.color = Color.Lerp(knightLight.color, col, Time.deltaTime * 10f);
            knightLight.intensity = Mathf.Lerp(knightLight.intensity, intensity, Time.deltaTime * 10f);
        }
    }
}
