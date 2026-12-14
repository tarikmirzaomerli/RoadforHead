using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// New Gothic Enemy 1: Censer Flail-Acolyte (Buhurdanlı Mürid).
    /// Mid-range Blasphemous penitent zoner wielding a blazing chained bronze incense censer.
    /// - Clear ember windup telegraph (0.52s) -> wide low/mid sweeping censer arc.
    /// - Features an active IPogoable censer-head sensor so skilled players can Cloudstep-Pogo
    ///   over the blazing flail OR Parry it (IParryableAttacker) for 2.2s Stagger + ember burst!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(EnemyCombatCore))]
    public class CenserAcolyteEnemy : MonoBehaviour, IDamageable, IParryableAttacker
    {
        public Sprite[] idleFrames;
        public Sprite[] walkFrames;
        public Sprite[] windupFrames;
        public Sprite[] swingFrames;
        public Sprite hurtSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D censerLight;

        [Header("Patrol & Combat")]
        public float patrolLeftX;
        public float patrolRightX;
        public float walkSpeed = 2.15f;
        public float aggroRange = 10.5f;
        public float attackRange = 3.85f;
        public float windupDuration = 0.52f;
        public float swingDuration = 0.34f;
        public float recoverDuration = 0.72f;
        public int maxHp = 4;

        private enum State { Patrol, Advance, Windup, Swing, Recover }
        private State _state = State.Patrol;
        private EnemyCombatCore _combat;
        private PlayerController _player;
        private PogoRelaySensor _censerPogoSensor;
        private BoxCollider2D _censerPogoCol;
        private int _facing = 1;
        private int _playerMask;
        private float _stateTimer;
        private float _animTimer;
        private bool _hitPlayerThisSwing;

        private void Awake()
        {
            _combat = GetComponent<EnemyCombatCore>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (censerLight == null) censerLight = GetComponentInChildren<Light2D>();
            _combat.spriteRenderer = spriteRenderer;
            _combat.knockbackResistance = 0.85f;
            _combat.InitHp(maxHp, 2.35f, 65);
            int pLayer = LayerMask.NameToLayer("Player");
            _playerMask = 1 << (pLayer >= 0 ? pLayer : 8);

            // Child IPogoable sensor positioned over the blazing censer head during active swings!
            GameObject sensorObj = new GameObject("CenserHeadPogoSensor");
            sensorObj.layer = LayerMask.NameToLayer("Enemy") >= 0 ? LayerMask.NameToLayer("Enemy") : 11;
            sensorObj.transform.SetParent(transform, false);
            _censerPogoCol = sensorObj.AddComponent<BoxCollider2D>();
            _censerPogoCol.isTrigger = true;
            _censerPogoCol.size = new Vector2(1.45f, 1.05f);
            _censerPogoCol.enabled = false;
            _censerPogoSensor = sensorObj.AddComponent<PogoRelaySensor>();
            _censerPogoSensor.activePogo = false;
            _censerPogoSensor.bounceMultiplier = 1.08f;
            _censerPogoSensor.sparkColor = new Color(1f, 0.62f, 0.24f, 1f);
        }

        private void Start()
        {
            if (_combat != null && _combat.spriteRenderer != null) spriteRenderer = _combat.spriteRenderer;
            if (patrolRightX <= patrolLeftX + 0.5f)
            {
                patrolLeftX = transform.position.x - 2.6f;
                patrolRightX = transform.position.x + 2.6f;
            }
        }

        private void Update()
        {
            if (_combat.IsDead)
            {
                SetCenserSensor(false);
                return;
            }

            float dt = Time.deltaTime;
            _animTimer += dt;
            _combat.StepKnockback(dt, patrolLeftX - 0.5f, patrolRightX + 0.5f);

            if (_player == null) _player = FindAnyObjectByType<PlayerController>();

            if (_combat.IsStaggered || _combat.IsHitStunned)
            {
                SetCenserSensor(false);
                if (spriteRenderer != null && hurtSprite != null) spriteRenderer.sprite = hurtSprite;
                UpdateLight(new Color(1f, 0.72f, 0.34f, 1f), 0.75f);
                return;
            }

            bool canSee = _player != null && _player.ControlsEnabled &&
                          Mathf.Abs(_player.transform.position.y - transform.position.y) < 3.4f &&
                          Mathf.Abs(_player.transform.position.x - transform.position.x) <= aggroRange;
            float distX = _player != null ? (_player.transform.position.x - transform.position.x) : 99f;

            switch (_state)
            {
                case State.Patrol:
                    SetCenserSensor(false);
                    Vector3 p = transform.position;
                    p.x += _facing * walkSpeed * 0.65f * dt;
                    if (p.x <= patrolLeftX) { p.x = patrolLeftX; _facing = 1; }
                    else if (p.x >= patrolRightX) { p.x = patrolRightX; _facing = -1; }
                    transform.position = p;
                    SetFrame(walkFrames, Mathf.FloorToInt(_animTimer * 5.5f));
                    UpdateLight(new Color(1f, 0.56f, 0.20f, 1f), 1.15f + 0.15f * Mathf.Sin(_animTimer * 6f));
                    if (canSee) _state = State.Advance;
                    break;

                case State.Advance:
                    SetCenserSensor(false);
                    if (!canSee) { _state = State.Patrol; break; }
                    _facing = distX >= 0f ? 1 : -1;
                    float absX = Mathf.Abs(distX);
                    if (absX <= attackRange)
                    {
                        _state = State.Windup;
                        _stateTimer = windupDuration;
                        _combat.ShowTelegraphAlert(windupDuration);
                        CombatFeel.PlaySfx(CombatFeel.BellChimeSfx, transform.position + Vector3.up * 1.2f, 0.55f, 1.35f);
                        break;
                    }
                    Vector3 ap = transform.position;
                    ap.x = Mathf.Clamp(ap.x + _facing * walkSpeed * dt, patrolLeftX - 0.5f, patrolRightX + 0.5f);
                    transform.position = ap;
                    SetFrame(walkFrames, Mathf.FloorToInt(_animTimer * 7f));
                    UpdateLight(new Color(1f, 0.58f, 0.22f, 1f), 1.35f);
                    break;

                case State.Windup:
                    SetCenserSensor(false);
                    _stateTimer -= dt;
                    float wu = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, windupDuration));
                    SetFrameClamped(windupFrames, Mathf.FloorToInt(wu * (windupFrames != null ? windupFrames.Length : 1)));
                    UpdateLight(new Color(1f, 0.38f, 0.14f, 1f), Mathf.Lerp(1.4f, 2.9f, wu));
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Swing;
                        _stateTimer = swingDuration;
                        _hitPlayerThisSwing = false;
                        CombatFeel.PlayEnemyAttackSfx(transform.position, true, 0.88f);
                        PixelVFX.SpawnBurst(transform.position + new Vector3(_facing * 1.9f, 1.0f, 0f),
                            new Color(1f, 0.54f, 0.16f, 1f), 10, 4.8f, 0.30f, 4f, 0.9f);
                    }
                    break;

                case State.Swing:
                    _stateTimer -= dt;
                    float su = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, swingDuration));
                    SetFrameClamped(swingFrames, Mathf.FloorToInt(su * (swingFrames != null ? swingFrames.Length : 1)));
                    UpdateLight(new Color(1f, 0.44f, 0.14f, 1f), 2.7f);

                    // Activate IPogoable censer-head sensor in front of the acolyte!
                    bool activeWindow = su >= 0.12f && su <= 0.84f;
                    SetCenserSensor(activeWindow);
                    if (_censerPogoSensor != null)
                        _censerPogoSensor.transform.localPosition = new Vector3(_facing * Mathf.Lerp(1.35f, 2.35f, su), 1.15f, 0f);

                    if (!_hitPlayerThisSwing && activeWindow)
                    {
                        // Strictly low/mid horizontal sweep (height 1.15u) so jumping/pogoing over feels crisp!
                        Vector2 boxCenter = (Vector2)transform.position + new Vector2(_facing * 1.75f, 0.72f);
                        Collider2D hit = Physics2D.OverlapBox(boxCenter, new Vector2(2.60f, 1.15f), 0f, _playerMask);
                        if (hit != null)
                        {
                            PlayerController pc = hit.GetComponentInParent<PlayerController>();
                            if (pc != null && !pc.IsPogoProtected)
                            {
                                _hitPlayerThisSwing = true;
                                pc.TakeDamage(1, new Vector2(_facing, 0.45f), this);
                            }
                        }
                    }

                    if (_stateTimer <= 0f)
                    {
                        SetCenserSensor(false);
                        _state = State.Recover;
                        _stateTimer = recoverDuration;
                    }
                    break;

                case State.Recover:
                    SetCenserSensor(false);
                    _stateTimer -= dt;
                    float ru = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, recoverDuration));
                    if (ru < 0.45f && swingFrames != null && swingFrames.Length > 0)
                        SetFrameClamped(swingFrames, swingFrames.Length - 1);
                    else
                        SetFrame(idleFrames, Mathf.FloorToInt(_animTimer * 4f));
                    UpdateLight(new Color(1f, 0.52f, 0.20f, 1f), 1.0f);
                    if (_stateTimer <= 0f) _state = canSee ? State.Advance : State.Patrol;
                    break;
            }

            if (spriteRenderer != null) spriteRenderer.flipX = _facing < 0;
        }

        private void SetCenserSensor(bool active)
        {
            if (_censerPogoCol != null) _censerPogoCol.enabled = active;
            if (_censerPogoSensor != null) _censerPogoSensor.activePogo = active;
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_combat.IsDead) return HitResponse.None;
            bool backstab = (hit.hitDir == _facing && !_combat.IsStaggered);
            int dmg = hit.damage + (backstab ? 1 : 0);
            bool crit = hit.isCrit || backstab || _combat.IsStaggered;
            if (backstab) CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 2.2f, "ARKADAN!", new Color(1f, 0.88f, 0.24f, 1f), 0.96f, 2.2f);
            if (_state != State.Swing)
            {
                _state = State.Recover;
                _stateTimer = 0.22f;
            }
            AttackHitInfo mod = hit;
            mod.damage = dmg;
            mod.isCrit = crit;
            mod.weight = crit ? HitWeight.Crit : hit.weight;
            return _combat.ApplyHit(mod, patrolLeftX - 0.5f, patrolRightX + 0.5f);
        }

        public void OnParried(int parryDir)
        {
            if (_combat.IsDead) return;
            SetCenserSensor(false);
            _combat.ApplyStagger(2.2f);
            _state = State.Recover;
            _stateTimer = 0.55f;
            Vector3 c = transform.position + new Vector3(_facing * 1.4f, 1.1f, 0f);
            PixelVFX.SpawnRingWave(c, new Color(1f, 0.62f, 0.22f, 1f), 3.4f, 0.34f);
            PixelVFX.SpawnBurst(c, new Color(1f, 0.52f, 0.16f, 1f), 16, 6.4f, 0.42f, 7f, 1.05f);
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
            if (censerLight == null) return;
            censerLight.color = col;
            censerLight.intensity = intensity;
            censerLight.transform.localPosition = new Vector3(_facing * 1.15f, 1.15f, 0f);
        }
    }
}
