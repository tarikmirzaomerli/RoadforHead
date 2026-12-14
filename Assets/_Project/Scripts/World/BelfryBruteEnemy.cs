using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Towering Heavy Juggernaut: "Çan Celladı" (Belfry Brute).
    /// Wields a colossal cracked bronze bell-maul. Raises it overhead with an unmistakable yellow '!'
    /// warning, then smashes the stone floor unleashing a pogoable/jumpable shockwave!
    /// High poise against light hits, but Parrying, Combo-3, or Dive-Slam staggers him wide open!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(EnemyCombatCore))]
    public class BelfryBruteEnemy : MonoBehaviour, IDamageable, IParryableAttacker
    {
        public enum State { Patrol, Stalk, Telegraph, Slam, Recover, Staggered }

        [Header("Animated Sprites (enemies_v2_hd64)")]
        public Sprite[] walkFrames;
        public Sprite[] telFrames;
        public Sprite[] slamFrames;
        public Sprite[] staggerFrames;
        public Sprite shockwaveSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D bruteLight;

        [Header("Movement & Combat")]
        public float patrolLeftX;
        public float patrolRightX;
        public float patrolSpeed = 1.4f;
        public float stalkSpeed = 2.1f;
        public float aggroRange = 10.5f;
        public float slamRange = 4.6f;
        public int maxHp = 7;
        public float telegraphDuration = 0.62f;
        public float slamDuration = 0.34f;
        public float recoverDuration = 0.90f;

        public event Action OnDefeated;

        private EnemyCombatCore _combat;
        private PlayerController _player;
        private State _state = State.Patrol;
        private int _facing = -1;
        private float _stateTimer;
        private float _animTimer;
        private bool _slamImpactDone;
        private int _playerMask;

        private void Awake()
        {
            _combat = GetComponent<EnemyCombatCore>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (bruteLight == null) bruteLight = GetComponentInChildren<Light2D>();
            _combat.spriteRenderer = spriteRenderer;
            _combat.knockbackResistance = 1.90f;
            _combat.hitstunDuration = 0.0f; // Heavy Juggernaut poise!
            _combat.InitHp(maxHp, 2.90f, 80);
            _combat.OnStaggerStarted += () => { _state = State.Staggered; _animTimer = 0f; };
            _combat.OnDied += () => OnDefeated?.Invoke();

            int pLayer = LayerMask.NameToLayer("Player");
            _playerMask = 1 << (pLayer >= 0 ? pLayer : 8);

            if (Mathf.Approximately(patrolLeftX, 0f) && Mathf.Approximately(patrolRightX, 0f))
            {
                patrolLeftX = transform.position.x - 3.5f;
                patrolRightX = transform.position.x + 3.5f;
            }
        }

        private bool _hitPlayerThisSlam;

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

            _combat.StepKnockback(dt, patrolLeftX - 0.6f, patrolRightX + 0.6f);

            if (_combat.IsStaggered)
            {
                _state = State.Staggered;
                SetFrame(staggerFrames, Mathf.FloorToInt(_animTimer * 6f));
                UpdateBruteLight(new Color(1f, 0.90f, 0.36f, 1f), 1.6f);
                return;
            }
            else if (_state == State.Staggered)
            {
                _state = State.Stalk;
            }

            bool canSee = false;
            float distX = 999f;
            if (_player != null && _player.ControlsEnabled)
            {
                distX = _player.transform.position.x - transform.position.x;
                float distY = Mathf.Abs(_player.transform.position.y - transform.position.y);
                canSee = Mathf.Abs(distX) <= aggroRange && distY <= 3.5f;
            }

            switch (_state)
            {
                case State.Patrol:
                    if (canSee) { _state = State.Stalk; break; }
                    Vector3 p = transform.position;
                    p.x += _facing * patrolSpeed * dt;
                    if (p.x <= patrolLeftX) { p.x = patrolLeftX; _facing = 1; }
                    else if (p.x >= patrolRightX) { p.x = patrolRightX; _facing = -1; }
                    transform.position = p;
                    SetFrame(walkFrames, Mathf.FloorToInt(_animTimer * 5.5f));
                    break;

                case State.Stalk:
                    if (!canSee) { _state = State.Patrol; break; }
                    if (Mathf.Abs(distX) > 0.4f) _facing = distX > 0f ? 1 : -1;
                    if (Mathf.Abs(distX) <= slamRange)
                    {
                        _state = State.Telegraph;
                        _stateTimer = telegraphDuration;
                        _animTimer = 0f;
                        _combat.ShowTelegraphAlert(telegraphDuration);
                        break;
                    }
                    Vector3 sp = transform.position;
                    sp.x = Mathf.Clamp(sp.x + _facing * stalkSpeed * dt, patrolLeftX - 0.5f, patrolRightX + 0.5f);
                    transform.position = sp;
                    SetFrame(walkFrames, Mathf.FloorToInt(_animTimer * 7f));
                    break;

                case State.Telegraph:
                    _stateTimer -= dt;
                    float tu = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, telegraphDuration));
                    SetFrameClamped(telFrames, Mathf.FloorToInt(tu * (telFrames != null ? telFrames.Length : 1)));
                    UpdateBruteLight(new Color(1f, 0.42f, 0.18f, 1f), Mathf.Lerp(1.2f, 3.0f, tu));
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Slam;
                        _stateTimer = slamDuration;
                        _slamImpactDone = false;
                        _hitPlayerThisSlam = false;
                    }
                    break;

                case State.Slam:
                    _stateTimer -= dt;
                    float su = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, slamDuration));
                    SetFrameClamped(slamFrames, Mathf.FloorToInt(su * (slamFrames != null ? slamFrames.Length : 1)));
                    UpdateBruteLight(new Color(1f, 0.72f, 0.24f, 1f), 2.8f);

                    Vector3 impactPos = transform.position + new Vector3(_facing * 1.45f, 0.12f, 0f);
                    if (!_slamImpactDone && su >= 0.22f)
                    {
                        _slamImpactDone = true;
                        CameraFollow.DirectionalShake(Vector2.down, 0.32f, 0.18f);
                        CombatFeel.PlaySfx(CombatFeel.DiveSlamSfx, impactPos, 0.85f, 0.82f);
                        PixelVFX.SpawnRingWave(impactPos, new Color(1f, 0.78f, 0.34f, 0.95f), 3.6f, 0.30f);
                        PixelVFX.SpawnSmokePuff(impactPos, new Color(0.62f, 0.56f, 0.52f, 0.65f), 5, 2.5f, 0.42f, 0.4f, 1.4f);

                        if (shockwaveSprite != null)
                        {
                            GameObject swObj = new GameObject("BruteShockwave");
                            swObj.transform.position = impactPos;
                            BossShockwave sw = swObj.AddComponent<BossShockwave>();
                            sw.Launch(_facing, 9.2f, shockwaveSprite, new Color(1.0f, 0.72f, 0.24f, 1f));
                        }
                    }

                    // Multi-frame active slam hitbox window (0.22..0.62) so heavy maul impact feels authentic!
                    if (!_hitPlayerThisSlam && su >= 0.22f && su <= 0.62f)
                    {
                        Collider2D hit = Physics2D.OverlapBox((Vector2)impactPos + Vector2.up * 0.95f, new Vector2(2.45f, 1.90f), 0f, _playerMask);
                        if (hit != null)
                        {
                            PlayerController pc = hit.GetComponentInParent<PlayerController>();
                            if (pc != null && !pc.IsPogoProtected)
                            {
                                _hitPlayerThisSlam = true;
                                pc.TakeDamage(1, new Vector2(_facing, 0.7f), this);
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
                    if (ru < 0.55f && slamFrames != null && slamFrames.Length > 0)
                        SetFrameClamped(slamFrames, slamFrames.Length - 1);
                    else
                        SetFrame(walkFrames, 0);
                    UpdateBruteLight(new Color(1f, 0.56f, 0.22f, 1f), 1.0f);
                    if (_stateTimer <= 0f)
                    {
                        // Punish players camping directly behind him with a rapid reverse slam!
                        if (canSee && Mathf.Abs(distX) <= 3.6f && Mathf.Sign(distX) != _facing)
                        {
                            _facing = distX > 0f ? 1 : -1;
                            _state = State.Telegraph;
                            _stateTimer = telegraphDuration * 0.72f;
                            _combat.ShowTelegraphAlert(_stateTimer);
                        }
                        else
                        {
                            _state = State.Stalk;
                        }
                    }
                    break;
            }

            if (spriteRenderer != null) spriteRenderer.flipX = _facing < 0;
        }

        public void OnParried(int playerFacingDir)
        {
            _combat.ApplyStagger(2.5f);
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_combat.IsDead) return HitResponse.None;
            bool interrupt = _state == State.Telegraph && (hit.breaksGuard || hit.isCrit);
            if (interrupt) hit.popupLabel = "BREAK!";
            HitResponse resp = _combat.ApplyHit(hit, patrolLeftX - 0.6f, patrolRightX + 0.6f);
            if (interrupt && resp == HitResponse.Damaged)
            {
                _combat.ApplyStagger(1.85f);
            }
            return resp;
        }

        private void UpdateBruteLight(Color col, float intensity)
        {
            if (bruteLight == null) return;
            bruteLight.color = Color.Lerp(bruteLight.color, col, Time.deltaTime * 10f);
            bruteLight.intensity = Mathf.Lerp(bruteLight.intensity, intensity, Time.deltaTime * 10f);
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
    }
}
