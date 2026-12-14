using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// New Gothic Enemy 2 (Reviewer-Redesigned Ambush Predator — 100% distinct from BellWraith!):
    /// Cathedral Gargoyle Stalker (Katedral Çörteni).
    /// State cycle:
    ///   StonePerch (camouflaged armored statue on high ledge)
    ///   -> Wake (0.45s crimson eyes ignite + cracking stone dust)
    ///   -> LaserLock (0.42s crisp straight diagonal sightline beam to player)
    ///   -> Straight Meteor Dive (raycasted against Ground layer — NEVER clips walls/floors!)
    ///   -> FloorStuck (1.35s grounded punish window with talons buried in stone!)
    ///   -> RePerch (swift wing-hop back to stone perch).
    /// Mid-air Pogo during Meteor Dive yields a 1.18x Cloudstep super-bounce + "COUNTER!" CRIT!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(EnemyCombatCore))]
    public class GargoyleStalkerEnemy : MonoBehaviour, IDamageable, IParryableAttacker, IPogoable
    {
        private float _lastPogoBounceMultiplier = 1f;
        public bool CanBePogoed => false; // Handled via IDamageable; exposes super-bounce multiplier cleanly!
        public float PogoBounceMultiplier => _lastPogoBounceMultiplier;
        public void OnPogoed(Vector3 hitPos) { }
        public Sprite perchSprite;
        public Sprite[] wakeFrames;
        public Sprite lockSprite;
        public Sprite[] diveFrames;
        public Sprite stuckSprite;
        public Sprite hurtSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D eyeLight;

        [Header("Ambush & Meteor Dive")]
        public float aggroRange = 13.5f;
        public float wakeDuration = 0.45f;
        public float lockDuration = 0.42f;
        public float diveSpeed = 16.5f;
        public float stuckDuration = 1.35f;
        public int maxHp = 4;

        private enum State { StonePerch, Wake, LaserLock, MeteorDive, FloorStuck, RePerch }
        private State _state = State.StonePerch;
        private EnemyCombatCore _combat;
        private PlayerController _player;
        private LineRenderer _sightline;
        private Vector3 _perchPos;
        private Vector2 _diveDir;
        private Vector3 _diveTargetPos;
        private int _facing = -1;
        private int _playerMask;
        private float _stateTimer;
        private float _animTimer;
        private float _reperchCooldown;
        private bool _hitPlayerThisDive;

        private void Awake()
        {
            _combat = GetComponent<EnemyCombatCore>();
            _perchPos = transform.position;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (eyeLight == null) eyeLight = GetComponentInChildren<Light2D>();
            _combat.spriteRenderer = spriteRenderer;
            _combat.knockbackResistance = 1.15f;
            _combat.InitHp(maxHp, 2.2f, 75);
            int pLayer = LayerMask.NameToLayer("Player");
            _playerMask = 1 << (pLayer >= 0 ? pLayer : 8);

            // Crisp diagonal red-gold laser sightline for LaserLock telegraph!
            GameObject lrObj = new GameObject("SightlineBeam");
            lrObj.transform.SetParent(transform, false);
            _sightline = lrObj.AddComponent<LineRenderer>();
            _sightline.positionCount = 2;
            _sightline.startWidth = 0.09f;
            _sightline.endWidth = 0.04f;
            _sightline.useWorldSpace = true;
            _sightline.sortingOrder = 19;
            _sightline.sharedMaterial = PixelVFX.GetUnlitMaterial();
            _sightline.startColor = new Color(1f, 0.24f, 0.20f, 0.92f);
            _sightline.endColor = new Color(1f, 0.72f, 0.28f, 0.35f);
            _sightline.enabled = false;
        }

        private void Start()
        {
            if (_combat != null && _combat.spriteRenderer != null) spriteRenderer = _combat.spriteRenderer;
            _perchPos = transform.position;
        }

        private void Update()
        {
            if (_combat.IsDead)
            {
                if (_sightline != null) _sightline.enabled = false;
                return;
            }

            float dt = Time.deltaTime;
            _animTimer += dt;
            if (_reperchCooldown > 0f) _reperchCooldown -= dt;
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();

            if (_combat.IsStaggered || _combat.IsHitStunned)
            {
                if (_sightline != null) _sightline.enabled = false;
                if (spriteRenderer != null && hurtSprite != null) spriteRenderer.sprite = hurtSprite;
                return;
            }

            switch (_state)
            {
                case State.StonePerch:
                    if (_sightline != null) _sightline.enabled = false;
                    if (spriteRenderer != null && perchSprite != null) spriteRenderer.sprite = perchSprite;
                    UpdateEyeLight(new Color(0.70f, 0.22f, 0.22f, 1f), 0.25f);
                    if (_reperchCooldown <= 0f && _player != null && _player.ControlsEnabled)
                    {
                        float d = Vector2.Distance(_player.transform.position, transform.position);
                        if (d <= aggroRange && _player.transform.position.y <= transform.position.y + 2.2f)
                        {
                            _facing = _player.transform.position.x >= transform.position.x ? 1 : -1;
                            _state = State.Wake;
                            _stateTimer = wakeDuration;
                            PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.9f, new Color(0.62f, 0.60f, 0.56f, 0.72f), 5, 2.2f, 0.40f, 0.4f, 1.2f);
                            CombatFeel.PlaySfx(CombatFeel.PropBreakSfx, transform.position, 0.68f, 0.82f);
                        }
                    }
                    break;

                case State.Wake:
                    _stateTimer -= dt;
                    float wu = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, wakeDuration));
                    SetFrameClamped(wakeFrames, Mathf.FloorToInt(wu * (wakeFrames != null ? wakeFrames.Length : 1)));
                    UpdateEyeLight(new Color(1f, 0.18f, 0.16f, 1f), Mathf.Lerp(0.5f, 2.8f, wu));
                    if (_stateTimer <= 0f)
                    {
                        BeginLaserLock();
                    }
                    break;

                case State.LaserLock:
                    _stateTimer -= dt;
                    if (spriteRenderer != null && lockSprite != null) spriteRenderer.sprite = lockSprite;
                    UpdateEyeLight(new Color(1f, 0.14f, 0.14f, 1f), 3.0f);
                    if (_sightline != null)
                    {
                        _sightline.enabled = true;
                        float pulse = 0.05f + 0.07f * Mathf.Abs(Mathf.Sin(_animTimer * 28f));
                        _sightline.startWidth = pulse;
                        _sightline.SetPosition(0, transform.position + Vector3.up * 0.9f);
                        _sightline.SetPosition(1, _diveTargetPos);
                    }
                    if (_stateTimer <= 0f)
                    {
                        if (_sightline != null) _sightline.enabled = false;
                        _state = State.MeteorDive;
                        _hitPlayerThisDive = false;
                        CombatFeel.PlayEnemyAttackSfx(transform.position, true, 1.18f);
                    }
                    break;

                case State.MeteorDive:
                    float step = diveSpeed * dt;
                    Vector3 cur = transform.position;
                    Vector3 toTarget = _diveTargetPos - cur;
                    SetFrameClamped(diveFrames, Mathf.FloorToInt(_animTimer * 12f) % Mathf.Max(1, diveFrames != null ? diveFrames.Length : 1));
                    UpdateEyeLight(new Color(1f, 0.24f, 0.14f, 1f), 2.8f);

                    if (!_hitPlayerThisDive)
                    {
                        Collider2D pHit = Physics2D.OverlapCircle((Vector2)cur + Vector2.up * 0.85f, 0.95f, _playerMask);
                        if (pHit != null)
                        {
                            PlayerController pc = pHit.GetComponentInParent<PlayerController>();
                            if (pc != null && !pc.IsPogoProtected)
                            {
                                _hitPlayerThisDive = true;
                                pc.TakeDamage(1, new Vector2(_diveDir.x >= 0f ? 1f : -1f, 0.45f), this);
                            }
                        }
                    }

                    // Raycast ahead against Ground so Gargoyle NEVER clips into floors or walls!
                    RaycastHit2D wallHit = Physics2D.Raycast(cur + Vector3.up * 0.45f, _diveDir, step + 0.45f, _combat.groundLayer);
                    if (wallHit.collider != null || toTarget.magnitude <= step + 0.22f)
                    {
                        Vector3 impact = wallHit.collider != null ? (Vector3)wallHit.point : _diveTargetPos;
                        transform.position = new Vector3(impact.x, impact.y, 0f);
                        EnterFloorStuck();
                    }
                    else
                    {
                        transform.position = cur + (Vector3)(_diveDir * step);
                    }
                    break;

                case State.FloorStuck:
                    _stateTimer -= dt;
                    if (spriteRenderer != null && stuckSprite != null) spriteRenderer.sprite = stuckSprite;
                    UpdateEyeLight(new Color(1f, 0.65f, 0.30f, 1f), 0.95f);
                    // If countered mid-air, slam smoothly down onto the stone floor instead of freezing in air!
                    RaycastHit2D floorDrop = Physics2D.Raycast(transform.position + Vector3.up * 0.35f, Vector2.down, 14.0f, _combat.groundLayer);
                    if (floorDrop.collider != null && transform.position.y > floorDrop.point.y + 0.06f)
                    {
                        transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, floorDrop.point.y, 0f), 18.0f * dt);
                    }
                    if (_stateTimer <= 0f)
                    {
                        _state = State.RePerch;
                        _facing = _perchPos.x >= transform.position.x ? 1 : -1;
                    }
                    break;

                case State.RePerch:
                    SetFrameClamped(wakeFrames, 1);
                    UpdateEyeLight(new Color(0.95f, 0.30f, 0.25f, 1f), 1.35f);
                    transform.position = Vector3.MoveTowards(transform.position, _perchPos, 10.5f * dt);
                    if (Vector3.Distance(transform.position, _perchPos) <= 0.12f)
                    {
                        transform.position = _perchPos;
                        _state = State.StonePerch;
                        _reperchCooldown = 1.65f;
                    }
                    break;
            }

            if (spriteRenderer != null) spriteRenderer.flipX = _facing < 0;
        }

        private void BeginLaserLock()
        {
            _state = State.LaserLock;
            _stateTimer = lockDuration;
            _combat.ShowTelegraphAlert(lockDuration);

            Vector3 origin = transform.position + Vector3.up * 0.9f;
            Vector3 target = _player != null ? (_player.transform.position + Vector3.up * 0.5f) : (transform.position + new Vector3(_facing * 4f, -4f, 0f));
            Vector2 dir = ((Vector2)(target - origin)).normalized;
            if (dir.y > -0.18f) dir = new Vector2(dir.x >= 0f ? 0.85f : -0.85f, -0.52f).normalized;
            _diveDir = dir;
            _facing = _diveDir.x >= 0f ? 1 : -1;

            // Pre-cast against Ground layer to lock exact crisp landing point!
            RaycastHit2D hit = Physics2D.Raycast(origin, _diveDir, 15.0f, _combat.groundLayer);
            _diveTargetPos = hit.collider != null
                ? new Vector3(hit.point.x, hit.point.y, 0f)
                : (origin + (Vector3)(_diveDir * 9.5f));
        }

        private void EnterFloorStuck()
        {
            _state = State.FloorStuck;
            _stateTimer = stuckDuration;
            CameraFollow.DirectionalShake(Vector2.down, 0.20f, 0.12f);
            CombatFeel.PlaySfx(CombatFeel.DiveSlamSfx, transform.position, 0.72f, 1.12f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 0.15f, new Color(0.88f, 0.82f, 0.74f, 0.90f), 2.8f, 0.26f);
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.2f, new Color(0.66f, 0.62f, 0.58f, 1f), 12, 4.6f, 0.34f, 8f, 0.9f);
        }

        public HitResponse ReceiveHit(AttackHitInfo hit)
        {
            if (_combat.IsDead) return HitResponse.None;

            // StonePerch camouflage is stone-armored against casual pokes (unless Heavy/Crit) -> forces wake!
            if (_state == State.StonePerch && !hit.breaksGuard && !hit.isDiveSlam)
            {
                CombatFeel.TriggerShieldClang(transform.position + Vector3.up * 0.9f, hit.hitDir);
                _facing = hit.hitDir < 0 ? 1 : -1;
                _state = State.Wake;
                _stateTimer = wakeDuration * 0.6f;
                return HitResponse.Blocked;
            }

            _lastPogoBounceMultiplier = 1f;
            // Mid-air Pogo during MeteorDive = The Messenger Cloudstep COUNTER CRIT (1.18x multiplier via IPogoable)!
            if (_state == State.MeteorDive && hit.isPogo)
            {
                _lastPogoBounceMultiplier = 1.18f;
                CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 2.0f, "KONTRA!", new Color(1f, 0.92f, 0.32f, 1f), 1.15f, 2.6f);
                AttackHitInfo counterHit = hit;
                counterHit.damage = hit.damage + 1;
                counterHit.isCrit = true;
                counterHit.weight = HitWeight.Crit;
                HitResponse resp = _combat.ApplyHit(counterHit);
                if (resp == HitResponse.Damaged)
                {
                    _combat.ApplyStagger(1.6f);
                    _state = State.FloorStuck;
                    _stateTimer = 1.0f;
                }
                return resp;
            }

            bool crit = hit.isCrit || _state == State.FloorStuck || _combat.IsStaggered;
            AttackHitInfo mod = hit;
            mod.damage = hit.damage + (_state == State.FloorStuck ? 1 : 0);
            mod.isCrit = crit;
            mod.weight = crit ? HitWeight.Crit : hit.weight;
            return _combat.ApplyHit(mod);
        }

        public void OnParried(int parryDir)
        {
            if (_combat.IsDead) return;
            if (_sightline != null) _sightline.enabled = false;
            _combat.ApplyStagger(2.1f);
            _state = State.FloorStuck;
            _stateTimer = 1.4f;
        }

        private void SetFrameClamped(Sprite[] frames, int idx)
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0) return;
            spriteRenderer.sprite = frames[Mathf.Clamp(idx, 0, frames.Length - 1)];
        }

        private void UpdateEyeLight(Color col, float intensity)
        {
            if (eyeLight == null) return;
            eyeLight.color = col;
            eyeLight.intensity = intensity;
            eyeLight.transform.localPosition = new Vector3(_facing * 0.38f, 1.18f, 0f);
        }
    }
}
