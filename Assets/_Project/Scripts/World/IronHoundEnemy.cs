using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Fast Grounded Shadow Beast: "Kül Tazısı" (Iron Hound).
    /// Agile Dead Cells-style rusher: prowls, coils low with a yellow '!' warning, then leaps swiftly
    /// across the platform. Rewarding to Parry, Air-Slash, or Pogo-Bounce mid-leap!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(EnemyCombatCore))]
    public class IronHoundEnemy : MonoBehaviour, IDamageable, IParryableAttacker
    {
        public enum State { Patrol, Chase, CoilTelegraph, Leap, Recover, Staggered }

        [Header("Animated Sprites (enemies_v2_hd64)")]
        public Sprite[] idleFrames;
        public Sprite[] runFrames;
        public Sprite[] telFrames;
        public Sprite[] leapFrames;
        public Sprite[] hurtFrames;
        public SpriteRenderer spriteRenderer;
        public Light2D houndLight;

        [Header("Movement & Combat")]
        public float patrolLeftX;
        public float patrolRightX;
        public float patrolSpeed = 2.6f;
        public float chaseSpeed = 5.4f;
        public float aggroRange = 10.2f;
        public float leapTriggerRange = 5.2f;
        public int maxHp = 3;
        public float coilDuration = 0.36f;
        public float leapDuration = 0.38f;
        public float leapSpeed = 13.2f;
        public float leapArcHeight = 1.15f;
        public float recoverDuration = 0.45f;

        public event Action OnDefeated;

        private EnemyCombatCore _combat;
        private PlayerController _player;
        private State _state = State.Patrol;
        private int _facing = -1;
        private float _stateTimer;
        private float _animTimer;
        private float _baseY;
        private float _afterimageTimer;
        private bool _hitPlayerThisLeap;
        private int _playerMask;

        private void Awake()
        {
            _combat = GetComponent<EnemyCombatCore>();
            _baseY = transform.position.y;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (houndLight == null) houndLight = GetComponentInChildren<Light2D>();
            _combat.spriteRenderer = spriteRenderer;
            _combat.knockbackResistance = 0.80f;
            _combat.hitstunDuration = 0.16f;
            _combat.InitHp(maxHp, 1.55f, 35);
            _combat.OnStaggerStarted += () => { _state = State.Staggered; SnapToFloor(); };
            _combat.OnDied += () => OnDefeated?.Invoke();

            int pLayer = LayerMask.NameToLayer("Player");
            _playerMask = 1 << (pLayer >= 0 ? pLayer : 8);

            if (Mathf.Approximately(patrolLeftX, 0f) && Mathf.Approximately(patrolRightX, 0f))
            {
                patrolLeftX = transform.position.x - 4.0f;
                patrolRightX = transform.position.x + 4.0f;
            }
        }

        private bool _isCloseBite;

        private void Start()
        {
            if (_combat != null && _combat.spriteRenderer != null) spriteRenderer = _combat.spriteRenderer;
        }

        private void Update()
        {
            if (_combat.IsDead) return;
            float dt = Time.deltaTime;
            _animTimer += dt;
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();

            _combat.StepKnockback(dt, patrolLeftX - 0.8f, patrolRightX + 0.8f);

            if (_combat.IsStaggered || (_combat.IsHitStunned && _state != State.Leap))
            {
                if (_combat.IsStaggered) _state = State.Staggered;
                SnapToFloor();
                SetFrame(hurtFrames, Mathf.FloorToInt(_animTimer * 8f));
                return;
            }
            else if (_state == State.Staggered)
            {
                _state = State.Chase;
            }

            bool canSee = false;
            float distX = 999f;
            if (_player != null && _player.ControlsEnabled)
            {
                distX = _player.transform.position.x - transform.position.x;
                float distY = Mathf.Abs(_player.transform.position.y - _baseY);
                canSee = Mathf.Abs(distX) <= aggroRange && distY <= 3.2f;
            }

            switch (_state)
            {
                case State.Patrol:
                    SnapToFloor();
                    if (canSee) { _state = State.Chase; break; }
                    Vector3 p = transform.position;
                    p.x += _facing * patrolSpeed * dt;
                    if (p.x <= patrolLeftX) { p.x = patrolLeftX; _facing = 1; }
                    else if (p.x >= patrolRightX) { p.x = patrolRightX; _facing = -1; }
                    transform.position = p;
                    SetFrame(runFrames, Mathf.FloorToInt(_animTimer * 9f));
                    break;

                case State.Chase:
                    SnapToFloor();
                    if (!canSee) { _state = State.Patrol; break; }
                    if (Mathf.Abs(distX) > 0.3f) _facing = distX > 0f ? 1 : -1;
                    if (Mathf.Abs(distX) <= leapTriggerRange)
                    {
                        _isCloseBite = Mathf.Abs(distX) <= 2.25f;
                        _state = State.CoilTelegraph;
                        _stateTimer = _isCloseBite ? coilDuration * 0.72f : coilDuration;
                        _animTimer = 0f;
                        _combat.ShowTelegraphAlert(_stateTimer);
                        break;
                    }
                    Vector3 cp = transform.position;
                    cp.x = Mathf.Clamp(cp.x + _facing * chaseSpeed * dt, patrolLeftX - 0.6f, patrolRightX + 0.6f);
                    transform.position = cp;
                    SetFrame(runFrames, Mathf.FloorToInt(_animTimer * 13f));
                    break;

                case State.CoilTelegraph:
                    SnapToFloor();
                    _stateTimer -= dt;
                    SetFrame(telFrames, Mathf.FloorToInt(_animTimer * 10f));
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Leap;
                        _stateTimer = _isCloseBite ? 0.22f : leapDuration;
                        _hitPlayerThisLeap = false;
                        _afterimageTimer = 0f;
                        CombatFeel.PlayEnemyAttackSfx(transform.position, false, _isCloseBite ? 1.45f : 1.25f);
                        PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.1f, new Color(0.55f, 0.48f, 0.52f, 0.55f), 3, 2.0f, 0.28f, 0.3f, 0.95f);
                    }
                    break;

                case State.Leap:
                    _stateTimer -= dt;
                    float dur = _isCloseBite ? 0.22f : leapDuration;
                    float u = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, dur));
                    Vector3 lp = transform.position;
                    float spd = _isCloseBite ? leapSpeed * 0.48f : leapSpeed;
                    float nextX = lp.x + _facing * spd * dt;
                    bool hitEdge = nextX <= patrolLeftX - 0.5f || nextX >= patrolRightX + 0.5f;
                    lp.x = Mathf.Clamp(nextX, patrolLeftX - 0.6f, patrolRightX + 0.6f);
                    lp.y = _baseY + Mathf.Sin(u * Mathf.PI) * (_isCloseBite ? 0.32f : leapArcHeight);
                    transform.position = lp;
                    if (hitEdge) { SnapToFloor(); _state = State.Recover; _stateTimer = recoverDuration; break; }
                    SetFrame(leapFrames, Mathf.FloorToInt(_animTimer * 14f));

                    _afterimageTimer -= dt;
                    if (_afterimageTimer <= 0f && spriteRenderer != null)
                    {
                        _afterimageTimer = 0.055f;
                        PixelVFX.SpawnAfterimage(spriteRenderer, new Color(0.90f, 0.26f, 0.28f, 0.44f), 0.15f);
                    }

                    if (!_hitPlayerThisLeap)
                    {
                        Collider2D hit = Physics2D.OverlapBox((Vector2)transform.position + new Vector2(_facing * 0.35f, 0.55f),
                            new Vector2(1.35f, 0.85f), 0f, _playerMask);
                        if (hit != null)
                        {
                            PlayerController pc = hit.GetComponentInParent<PlayerController>();
                            if (pc != null && !pc.IsPogoProtected)
                            {
                                _hitPlayerThisLeap = true;
                                pc.TakeDamage(1, new Vector2(_facing, 0.55f), this);
                            }
                        }
                    }

                    if (_stateTimer <= 0f)
                    {
                        SnapToFloor();
                        _state = State.Recover;
                        _stateTimer = recoverDuration;
                    }
                    break;

                case State.Recover:
                    SnapToFloor();
                    _stateTimer -= dt;
                    SetFrame(idleFrames, Mathf.FloorToInt(_animTimer * 6f));
                    if (_stateTimer <= 0f) _state = State.Chase;
                    break;
            }

            if (spriteRenderer != null) spriteRenderer.flipX = _facing < 0;
        }

        private void SnapToFloor()
        {
            Vector3 p = transform.position;
            p.y = _baseY;
            transform.position = p;
        }

        public void OnParried(int playerFacingDir)
        {
            _combat.ApplyStagger(2.2f);
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_combat.IsDead) return HitResponse.None;
            bool midLeapCounter = _state == State.Leap;
            if (midLeapCounter)
            {
                hit.isCrit = true;
                hit.damage = Mathf.Max(2, hit.damage);
                hit.popupLabel = "COUNTER!";
            }
            // ApplyHit FIRST, then stagger so stagger doesn't eat itself on the same frame!
            HitResponse resp = _combat.ApplyHit(hit, patrolLeftX - 0.8f, patrolRightX + 0.8f);
            if (midLeapCounter && resp == HitResponse.Damaged)
            {
                _combat.ApplyStagger(1.25f);
            }
            return resp;
        }

        private void SetFrame(Sprite[] frames, int idx)
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0) return;
            spriteRenderer.sprite = frames[Mathf.Abs(idx) % frames.Length];
        }
    }
}
