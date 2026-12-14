using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Grounded Tower-Shielded Gothic Knight: "Kalkanlı Muhafız" (Shield Sentinel).
    /// Dead Cells / Shovel Knight classic tactical enemy:
    /// - Frontal light strikes CLANG harmlessly off his iron tower shield (pushing player back).
    /// - Dodge-Rolling behind him lands a guaranteed BACKSTAB CRIT!
    /// - Pogoing from above, Dive-Slam, Combo-3 Finisher, Charged Wave, or Bell-Parry SHATTERS his guard into Stagger!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(EnemyCombatCore))]
    public class ShieldSentinelEnemy : MonoBehaviour, IDamageable, IParryableAttacker
    {
        public enum State { Patrol, Advance, Guard, Telegraph, Bash, Recover, Staggered }

        [Header("Animated Sprites (enemies_v2_hd64)")]
        public Sprite[] walkFrames;
        public Sprite[] guardFrames;
        public Sprite[] telFrames;
        public Sprite[] bashFrames;
        public Sprite[] staggerFrames;
        public SpriteRenderer spriteRenderer;
        public Light2D sentinelLight;

        [Header("Movement & Combat")]
        public float patrolLeftX;
        public float patrolRightX;
        public float patrolSpeed = 1.6f;
        public float advanceSpeed = 2.4f;
        public float aggroRange = 9.5f;
        public float attackRange = 3.1f;
        public int maxHp = 5;
        public float telegraphDuration = 0.48f;
        public float bashDuration = 0.28f;
        public float bashSpeed = 10.5f;
        public float recoverDuration = 0.62f;

        public event Action OnDefeated;

        private EnemyCombatCore _combat;
        private PlayerController _player;
        private State _state = State.Patrol;
        private int _facing = -1;
        private float _stateTimer;
        private float _animTimer;
        private float _guardHoldTimer;
        private float _turnCommitTimer;
        private int _blockedHitsInRow;
        private bool _hitPlayerThisBash;
        private int _playerMask;

        private void Awake()
        {
            _combat = GetComponent<EnemyCombatCore>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (sentinelLight == null) sentinelLight = GetComponentInChildren<Light2D>();
            _combat.spriteRenderer = spriteRenderer;
            _combat.knockbackResistance = 1.45f;
            _combat.hitstunDuration = 0.0f; // Heavy tower-shield poise!
            _combat.InitHp(maxHp, 2.55f, 55);
            _combat.OnStaggerStarted += () => { _state = State.Staggered; _animTimer = 0f; };
            _combat.OnDied += () => OnDefeated?.Invoke();

            int pLayer = LayerMask.NameToLayer("Player");
            _playerMask = 1 << (pLayer >= 0 ? pLayer : 8);

            if (Mathf.Approximately(patrolLeftX, 0f) && Mathf.Approximately(patrolRightX, 0f))
            {
                patrolLeftX = transform.position.x - 3.0f;
                patrolRightX = transform.position.x + 3.0f;
            }
        }

        private void Start()
        {
            if (_combat != null && _combat.spriteRenderer != null) spriteRenderer = _combat.spriteRenderer;
        }

        private void Update()
        {
            if (_combat.IsDead) return;
            float dt = Time.deltaTime;
            _animTimer += dt;
            if (_turnCommitTimer > 0f) _turnCommitTimer -= dt;
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();

            _combat.StepKnockback(dt, patrolLeftX - 0.8f, patrolRightX + 0.8f);

            if (_combat.IsStaggered)
            {
                _state = State.Staggered;
                SetFrame(staggerFrames, Mathf.FloorToInt(_animTimer * 6f));
                UpdateLight(new Color(1f, 0.88f, 0.36f, 1f), 1.4f);
                return;
            }
            else if (_state == State.Staggered)
            {
                _state = State.Advance;
            }

            bool canSee = false;
            float distX = 999f;
            if (_player != null && _player.ControlsEnabled)
            {
                distX = _player.transform.position.x - transform.position.x;
                float distY = Mathf.Abs(_player.transform.position.y - transform.position.y);
                canSee = Mathf.Abs(distX) <= aggroRange && distY <= 3.0f;
            }

            switch (_state)
            {
                case State.Patrol:
                    if (canSee) { _state = State.Advance; break; }
                    Vector3 p = transform.position;
                    p.x += _facing * patrolSpeed * dt;
                    if (p.x <= patrolLeftX) { p.x = patrolLeftX; _facing = 1; }
                    else if (p.x >= patrolRightX) { p.x = patrolRightX; _facing = -1; }
                    transform.position = p;
                    SetFrame(walkFrames, Mathf.FloorToInt(_animTimer * 6f));
                    UpdateLight(new Color(0.85f, 0.56f, 0.28f, 1f), 0.75f);
                    break;

                case State.Advance:
                    if (!canSee) { _state = State.Patrol; break; }
                    // REAL 0.42s deliberate turn commitment so rolling behind him genuinely exposes his back!
                    if (Mathf.Abs(distX) > 0.55f)
                    {
                        int desired = distX > 0f ? 1 : -1;
                        if (desired != _facing)
                        {
                            if (_turnCommitTimer <= 0f)
                            {
                                _facing = desired;
                                _turnCommitTimer = 0.42f;
                            }
                        }
                    }
                    if (Mathf.Abs(distX) <= attackRange && Mathf.Sign(distX) == _facing)
                    {
                        EnterTelegraph();
                        break;
                    }
                    Vector3 ap = transform.position;
                    ap.x = Mathf.Clamp(ap.x + _facing * advanceSpeed * dt, patrolLeftX - 0.5f, patrolRightX + 0.5f);
                    transform.position = ap;
                    SetFrame(walkFrames, Mathf.FloorToInt(_animTimer * 8f));
                    UpdateLight(new Color(0.95f, 0.52f, 0.25f, 1f), 1.0f);
                    break;

                case State.Guard:
                    _guardHoldTimer -= dt;
                    SetFrame(guardFrames, Mathf.FloorToInt(_animTimer * 6f));
                    UpdateLight(new Color(0.76f, 0.88f, 1f, 1f), 1.5f);
                    if (_guardHoldTimer <= 0f)
                    {
                        if (canSee && Mathf.Abs(distX) <= attackRange + 0.8f) EnterTelegraph();
                        else _state = State.Advance;
                    }
                    break;

                case State.Telegraph:
                    _stateTimer -= dt;
                    float tu = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, telegraphDuration));
                    SetFrameClamped(telFrames, Mathf.FloorToInt(tu * (telFrames != null ? telFrames.Length : 1)));
                    UpdateLight(new Color(1f, 0.34f, 0.22f, 1f), Mathf.Lerp(1.2f, 2.6f, tu));
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Bash;
                        _stateTimer = bashDuration;
                        _hitPlayerThisBash = false;
                        CameraFollow.Shake(0.12f, 0.10f);
                        CombatFeel.PlayEnemyAttackSfx(transform.position, true, 0.96f);
                    }
                    break;

                case State.Bash:
                    _stateTimer -= dt;
                    float bu = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, bashDuration));
                    Vector3 bp = transform.position;
                    bp.x = Mathf.Clamp(bp.x + _facing * bashSpeed * Mathf.Lerp(1.25f, 0.2f, bu) * dt, patrolLeftX - 0.5f, patrolRightX + 0.5f);
                    transform.position = bp;
                    SetFrameClamped(bashFrames, Mathf.FloorToInt(bu * (bashFrames != null ? bashFrames.Length : 1)));
                    UpdateLight(new Color(1f, 0.32f, 0.20f, 1f), 2.3f);

                    if (!_hitPlayerThisBash && bu >= 0.10f && bu <= 0.85f)
                    {
                        Vector2 boxCenter = (Vector2)transform.position + new Vector2(_facing * 1.15f, 1.0f);
                        Collider2D hit = Physics2D.OverlapBox(boxCenter, new Vector2(1.75f, 1.45f), 0f, _playerMask);
                        if (hit != null)
                        {
                            PlayerController pc = hit.GetComponentInParent<PlayerController>();
                            if (pc != null && !pc.IsPogoProtected)
                            {
                                _hitPlayerThisBash = true;
                                pc.TakeDamage(1, new Vector2(_facing, 0.55f), this);
                            }
                        }
                    }

                    if (_stateTimer <= 0f)
                    {
                        _state = State.Recover;
                        _stateTimer = recoverDuration;
                    }
                    break;

                case State.Recover:
                    _stateTimer -= dt;
                    float ru = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, recoverDuration));
                    if (ru < 0.45f && bashFrames != null && bashFrames.Length > 0)
                        SetFrameClamped(bashFrames, bashFrames.Length - 1);
                    else
                        SetFrame(guardFrames != null && guardFrames.Length > 0 ? guardFrames : walkFrames, 0);
                    UpdateLight(new Color(0.85f, 0.56f, 0.28f, 1f), 0.75f);
                    if (_stateTimer <= 0f) _state = State.Advance;
                    break;
            }

            if (spriteRenderer != null) spriteRenderer.flipX = _facing < 0;
        }

        private void EnterTelegraph()
        {
            _state = State.Telegraph;
            _stateTimer = telegraphDuration;
            _animTimer = 0f;
            _combat.ShowTelegraphAlert(telegraphDuration);
        }

        public void OnParried(int playerFacingDir)
        {
            _combat.ApplyStagger(2.4f);
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_combat.IsDead) return HitResponse.None;

            // True relative-X front check (fixes hitDir bug when standing behind enemy!)
            bool isFromFront = _player != null
                ? (Mathf.Sign(_player.transform.position.x - transform.position.x) == _facing)
                : (hit.hitDir == -_facing);
            bool shieldUp = !_combat.IsStaggered && _state != State.Recover && !hit.isPogo && !hit.isDiveSlam;

            if (isFromFront && shieldUp && !hit.breaksGuard)
            {
                _blockedHitsInRow++;
                _turnCommitTimer = 0.25f;
                Vector3 clangPos = transform.position + new Vector3(_facing * 0.65f, 1.1f, 0f);
                CombatFeel.TriggerShieldClang(clangPos, hit.hitDir);
                if (_blockedHitsInRow >= 2)
                {
                    // Counter-Thrust punish when player mashes into his tower shield!
                    _blockedHitsInRow = 0;
                    _state = State.Telegraph;
                    _stateTimer = telegraphDuration * 0.65f;
                    _combat.ShowTelegraphAlert(_stateTimer);
                }
                else
                {
                    _state = State.Guard;
                    _guardHoldTimer = 0.38f;
                }
                return HitResponse.Blocked;
            }

            _blockedHitsInRow = 0;
            // Backstab CRIT! Rolling behind the Shield Sentinel guarantees massive crit damage!
            if (!isFromFront && !hit.isPogo)
            {
                hit.isCrit = true;
                hit.damage = Mathf.Max(2, hit.damage + 1);
                hit.weight = HitWeight.Crit;
                hit.popupLabel = "BACKSTAB!";
            }

            return _combat.ApplyHit(hit, patrolLeftX - 0.8f, patrolRightX + 0.8f);
        }

        private void SetFrame(Sprite[] frames, int idx)
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0) return;
            spriteRenderer.sprite = frames[Mathf.Abs(idx) % frames.Length];
        }

        private void SetFrameClamped(Sprite[] frames, int idx)
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0) return;
            spriteRenderer.sprite = frames[Mathf.Clamp(idx, 0, frames.Length - 1)];
        }

        private void UpdateLight(Color col, float intensity)
        {
            if (sentinelLight == null) return;
            sentinelLight.color = Color.Lerp(sentinelLight.color, col, Time.deltaTime * 10f);
            sentinelLight.intensity = Mathf.Lerp(sentinelLight.intensity, intensity, Time.deltaTime * 10f);
        }
    }
}
