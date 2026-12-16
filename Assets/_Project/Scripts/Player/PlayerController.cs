using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using RoadforHead.Core;
using RoadforHead.World;

namespace RoadforHead.Player
{
    /// <summary>
    /// Razor-sharp Celeste & The Messenger-inspired 2D platformer controller (Unity 6 linearVelocity API).
    /// Includes high-response acceleration/deceleration & instant turn speed, Apex Hang Time (+15% air speed,
    /// 0.5x gravity), Head Corner Correction, -18 max fall clamp, procedural Squash & Stretch,
    /// 3-ghost Dash trail, Wall Slide sparks, and full 15-state snappy Animator integration.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Horizontal Movement (Weighty Blasphemous Cadence)")]
        public float maxMoveSpeed = 6.2f;
        public float acceleration = 54f;
        public float deceleration = 74f;
        public float turnSpeed = 128f;
        public float airAccel = 48f;
        public float airDecel = 44f;
        public float airTurnSpeed = 108f;

        [Header("Jump, Apex Hang & Gravity")]
        public float jumpVelocity = 13.0f;
        public float baseGravityScale = 3.1f;
        public float fallMultiplier = 2.0f;
        public float lowJumpMultiplier = 2.7f;
        public float maxFallSpeed = 17f;
        public float apexVelocityThreshold = 1.4f;
        public float apexGravityMultiplier = 0.55f;
        public float apexSpeedMultiplier = 1.08f;
        public float coyoteTime = 0.14f;
        public float jumpBufferTime = 0.14f;

        [Header("Corner Correction (3-4 px Auto Nudge)")]
        public bool enableCornerCorrection = true;
        public float cornerCheckHeight = 1.90f;
        public float cornerOuterHalfWidth = 0.33f;
        public float cornerInnerHalfWidth = 0.12f;
        public float cornerRayLength = 0.22f;
        public float cornerNudgeDistance = 0.24f;

        [Header("Wall Slide & Wall Jump")]
        public float wallSlideSpeed = 2.5f;
        public Vector2 wallJumpForce = new Vector2(9.4f, 13.2f);
        public float wallJumpLockDuration = 0.11f;

        [Header("Dodge Roll / Dash (Essential Defensive I-Frames)")]
        public float dashSpeed = 15.8f;
        public float dashDuration = 0.20f;
        public float dashCooldown = 0.46f;
        public float dashHitStop = 0.02f;

        [Header("Collision Detection")]
        public LayerMask groundLayer;
        public Vector2 groundCheckOffset = new Vector2(0f, -0.02f);
        public Vector2 groundCheckSize = new Vector2(0.58f, 0.12f);
        public float wallCheckDistance = 0.39f;
        public Vector2 wallCheckSize = new Vector2(0.12f, 1.25f);
        public float wallCheckYOffset = 0.96f;

        [Header("Visuals, Squash & Stretch & Diegetic Light")]
        public Transform visualRoot;
        public SpriteRenderer spriteRenderer;
        public Animator animator;
        public Light2D staffLight;
        public float squashSpringFrequency = 19f;
        public float squashSpringDamping = 0.68f;

        [Header("Health & Audio")]
        public int maxHealth = 3;
        public float invulnerabilityDuration = 1.0f;
        public AudioSource audioSource;
        public AudioClip jumpSfx;
        public AudioClip dashSfx;
        public AudioClip hurtSfx;
        public AudioClip bellCueSfx;

        public bool ControlsEnabled { get; set; } = false;
        public bool IsGrounded { get; private set; }
        public bool IsWallSliding { get; private set; }
        public bool IsDashing { get; private set; }
        public bool IsRolling { get; private set; }
        public bool IsDiveSlamming { get; private set; }
        public bool IsParrying => _parryActiveTimer > 0f;
        public bool IsDodgeInvulnerable => IsDashing || _dodgeIFrameTailTimer > 0f || IsDiveSlamming;
        public bool IsTethering { get; set; }
        public bool IsAtApex { get; private set; }
        public int FacingDirection { get; private set; } = 1;
        public int CurrentHealth { get; private set; }
        public bool HasDashAvailable => _canDash;
        public bool HasCloudstepJump => _hasCloudstepJump;
        public bool IsPogoProtected => _pogoInvulnTimer > 0f;
        public bool RecentlyDashed => IsDashing || _postDashWindowTimer > 0f;
        public bool IsChargingAttack { get; set; }
        public float ChargeProgress { get; set; }

        private Rigidbody2D _rb;
        private float _moveInput;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _wallJumpLockTimer;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _runDustTimer;
        private int _dashGhostsSpawned;
        private float _invulnTimer;
        private float _hurtAnimTimer;
        private float _pogoInvulnTimer;
        private float _staffFlareTimer;
        private float _recoilLockTimer;
        private float _wallSparkTimer;
        private float _dodgeIFrameTailTimer;
        private float _parryActiveTimer;
        private float _parryCooldownTimer;
        private float _diveSlamGhostTimer;
        private float _peakFallSpeed;
        private float _turnSkidCooldown;
        private float _hurtWhiteFlashTimer;
        private Material _origSpriteMat;
        private bool _canDash = true;
        private bool _hasCloudstepJump;
        private int _wallDir;
        private Vector2 _dashDirection;
        private Vector3 _checkpointPos;
        private bool _wasGrounded;
        private Vector3 _visualScale = Vector3.one;
        private Vector3 _scaleVel;
        private float _attackLean;
        private float _dashBufferTimer;
        private float _parryBufferTimer;
        private MeleeAndPogo _meleeRef;

        // Animator parameter hashes (snappy 26-state Dead Cells / Blasphemous controller)
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int AnimVelocityY = Animator.StringToHash("VelocityY");
        private static readonly int AnimIsApex = Animator.StringToHash("IsApex");
        private static readonly int AnimWallSlide = Animator.StringToHash("IsWallSliding");
        private static readonly int AnimIsDashing = Animator.StringToHash("IsDashing");
        private static readonly int AnimIsRolling = Animator.StringToHash("IsRolling");
        private static readonly int AnimIsDiveSlamming = Animator.StringToHash("IsDiveSlamming");
        private static readonly int AnimIsCharging = Animator.StringToHash("IsCharging");
        private static readonly int AnimIsTethering = Animator.StringToHash("IsTethering");
        private static readonly int AnimIsHurt = Animator.StringToHash("IsHurt");
        private static readonly int AnimJumpStart = Animator.StringToHash("JumpStart");
        private static readonly int AnimLand = Animator.StringToHash("Land");
        private static readonly int AnimHardLand = Animator.StringToHash("HardLand");
        private static readonly int AnimTurnSkid = Animator.StringToHash("TurnSkid");
        private static readonly int AnimAttackHoriz = Animator.StringToHash("AttackHoriz");
        private static readonly int AnimAttackCombo2 = Animator.StringToHash("AttackCombo2");
        private static readonly int AnimAttackCombo3 = Animator.StringToHash("AttackCombo3");
        private static readonly int AnimAttackDashThrust = Animator.StringToHash("AttackDashThrust");
        private static readonly int AnimAttackAir = Animator.StringToHash("AttackAir");
        private static readonly int AnimAttackUp = Animator.StringToHash("AttackUp");
        private static readonly int AnimAttackDown = Animator.StringToHash("AttackDown");
        private static readonly int AnimParry = Animator.StringToHash("Parry");
        private static readonly int AnimRaiseStaff = Animator.StringToHash("RaiseStaff");

        private void Awake()
        {
            EnsureGroundTilemapCollidersReady();

            _rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) _origSpriteMat = spriteRenderer.sharedMaterial;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (visualRoot == null && spriteRenderer != null && spriteRenderer.transform != transform)
                visualRoot = spriteRenderer.transform;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            if (groundLayer.value == 0)
            {
                int groundIdx = LayerMask.NameToLayer("Ground");
                groundLayer = groundIdx >= 0 ? (1 << groundIdx) : (1 << 9);
            }

            CurrentHealth = maxHealth;
            _checkpointPos = transform.position;

            if (jumpSfx == null) jumpSfx = RetroAudioGenerator.CreateJumpClip();
            if (dashSfx == null) dashSfx = RetroAudioGenerator.CreateDashClip();
            if (hurtSfx == null) hurtSfx = RetroAudioGenerator.CreateHurtClip();
            if (bellCueSfx == null) bellCueSfx = RetroAudioGenerator.CreateBellClip();
        }

        /// <summary>
        /// Ensures TilemapCollider2D + CompositeCollider2D geometry is baked before the first physics step.
        /// Prevents falling through the floor when a procedurally built scene was saved with empty m_CompositePaths.
        /// </summary>
        private static void EnsureGroundTilemapCollidersReady()
        {
            CompositeCollider2D[] composites = FindObjectsByType<CompositeCollider2D>(FindObjectsSortMode.None);
            bool rebuiltAny = false;
            for (int i = 0; i < composites.Length; i++)
            {
                CompositeCollider2D comp = composites[i];
                if (comp == null || comp.pathCount > 0) continue;

                TilemapCollider2D tileCol = comp.GetComponent<TilemapCollider2D>();
                Tilemap tilemap = comp.GetComponent<Tilemap>();
                if (tileCol == null || tilemap == null) continue;

                tileCol.ProcessTilemapChanges();
                comp.GenerateGeometry();

                if (comp.pathCount == 0)
                {
                    tilemap.RefreshAllTiles();
                    tileCol.enabled = false;
                    tileCol.enabled = true;
                    tileCol.ProcessTilemapChanges();
                    comp.GenerateGeometry();
                }

                if (comp.pathCount == 0)
                {
                    // Final fallback: let TilemapCollider2D collide directly if composite still yields 0 paths
                    tileCol.compositeOperation = Collider2D.CompositeOperation.None;
                    tileCol.ProcessTilemapChanges();
                }

                rebuiltAny = true;
            }

            if (rebuiltAny)
            {
                Physics2D.SyncTransforms();
            }
        }

        private void Start()
        {
            _rb.gravityScale = baseGravityScale;
            if (DiegeticHUD.Instance != null)
            {
                DiegeticHUD.Instance.UpdateHearts(CurrentHealth, maxHealth);
            }
            UpdateDiegeticStaffLight();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_hurtAnimTimer > 0f) _hurtAnimTimer -= dt;
            if (_pogoInvulnTimer > 0f) _pogoInvulnTimer -= dt;
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= dt;
            if (_wallJumpLockTimer > 0f) _wallJumpLockTimer -= dt;
            if (_staffFlareTimer > 0f) _staffFlareTimer -= dt;
            if (_recoilLockTimer > 0f) _recoilLockTimer -= dt;
            if (_postDashWindowTimer > 0f) _postDashWindowTimer -= dt;
            if (_dodgeIFrameTailTimer > 0f) _dodgeIFrameTailTimer -= dt;
            if (_parryActiveTimer > 0f) _parryActiveTimer -= dt;
            if (_parryCooldownTimer > 0f) _parryCooldownTimer -= dt;
            if (_turnSkidCooldown > 0f) _turnSkidCooldown -= dt;
            if (_hurtWhiteFlashTimer > 0f) _hurtWhiteFlashTimer -= Time.unscaledDeltaTime;

            CheckEnvironment();
            UpdateSquashAndStretch(dt);
            UpdateVisualFeedback();
            UpdateFocusHeal(dt);

            if (!ControlsEnabled)
            {
                _moveInput = 0f;
                IsAtApex = false;
                UpdateAnimator();
                return;
            }

            if (IsTethering)
            {
                IsAtApex = false;
                UpdateAnimator();
                return;
            }

            _moveInput = GameInput.Horizontal();

            // Grounded landing squash, HardLand vs soft Land, Dive-Slam crash, dust, coyote & dash refresh
            if (IsGrounded)
            {
                if (IsDiveSlamming)
                {
                    ExecuteDiveSlamLanding();
                }
                else if (!_wasGrounded && _rb.linearVelocity.y <= 0.1f)
                {
                    bool hardLand = _peakFallSpeed >= 14.2f;
                    if (hardLand)
                    {
                        ApplySquashStretch(1.22f, 0.78f);
                        TriggerAnim(AnimHardLand);
                        CameraFollow.DirectionalShake(Vector2.down, 0.16f, 0.10f);
                        PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.08f,
                            new Color(0.80f, 0.75f, 0.66f, 0.68f), 6, 2.4f, 0.42f, 0.44f, 1.35f, 0.35f);
                        PixelVFX.SpawnDirectionalBurst(transform.position + Vector3.up * 0.06f, Vector2.up, 80f,
                            new Color(0.90f, 0.84f, 0.72f, 0.90f), 8, 3.4f, 0.28f, 5f, 0.92f);
                    }
                    else
                    {
                        ApplySquashStretch(1.09f, 0.92f);
                        TriggerAnim(AnimLand);
                        PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.08f,
                            new Color(0.76f, 0.72f, 0.64f, 0.55f), 4, 1.8f, 0.38f, 0.38f, 1.18f, 0.35f);
                        PixelVFX.SpawnDirectionalBurst(transform.position + Vector3.up * 0.06f, Vector2.up, 75f,
                            new Color(0.86f, 0.80f, 0.68f, 0.82f), 5, 2.8f, 0.24f, 4f, 0.82f);
                    }
                }
                else if (Mathf.Abs(_rb.linearVelocity.x) > 4.2f)
                {
                    // Sharp Turn-Skid animation + dust when reversing sprint direction!
                    if (_turnSkidCooldown <= 0f && Mathf.Abs(_moveInput) > 0.3f && Mathf.Sign(_moveInput) != Mathf.Sign(_rb.linearVelocity.x))
                    {
                        _turnSkidCooldown = 0.28f;
                        TriggerAnim(AnimTurnSkid);
                        ApplySquashStretch(0.92f, 1.06f);
                        PixelVFX.SpawnSmokePuff(transform.position + new Vector3(Mathf.Sign(_rb.linearVelocity.x) * 0.26f, 0.08f, 0f),
                            new Color(0.82f, 0.78f, 0.70f, 0.58f), 3, 1.6f, 0.32f, 0.32f, 0.95f, 0.30f);
                    }

                    _runDustTimer -= dt;
                    if (_runDustTimer <= 0f)
                    {
                        _runDustTimer = 0.19f;
                        PixelVFX.SpawnSmokePuff(transform.position + new Vector3(-FacingDirection * 0.24f, 0.08f, 0f),
                            new Color(0.72f, 0.68f, 0.60f, 0.42f), 2, 1.1f, 0.34f, 0.28f, 0.85f, 0.32f);
                    }
                }
                _peakFallSpeed = 0f;
                _coyoteTimer = coyoteTime;
                _canDash = true;
                _hasCloudstepJump = false;
            }
            else
            {
                _coyoteTimer -= dt;
                if (_rb.linearVelocity.y < 0f)
                    _peakFallSpeed = Mathf.Max(_peakFallSpeed, -_rb.linearVelocity.y);
            }
            _wasGrounded = IsGrounded;

            // Dead Cells Dive-Slam (Down + Jump while airborne!)
            if (!IsGrounded && !IsDashing && !IsDiveSlamming && GameInput.Vertical() < -0.55f && GameInput.JumpDown())
            {
                StartDiveSlam();
            }

            // Input Buffers for Dash/Roll (0.10s) & Parry (0.10s) — never drop defensive inputs!
            if (GameInput.DashDown()) _dashBufferTimer = 0.10f;
            else if (_dashBufferTimer > 0f) _dashBufferTimer -= dt;

            if (GameInput.ParryDown()) _parryBufferTimer = 0.10f;
            else if (_parryBufferTimer > 0f) _parryBufferTimer -= dt;

            // Bell-Parry Stance (E or F) — cancels attack recovery cleanly!
            if (_parryBufferTimer > 0f && !IsDashing && !IsDiveSlamming && _parryCooldownTimer <= 0f && !HitStopManager.IsFrozen)
            {
                _parryBufferTimer = 0f;
                StartParryStance();
            }

            // Jump Buffer (skip if triggering Dive-Slam)
            if (GameInput.JumpDown() && !IsDiveSlamming && (IsGrounded || _coyoteTimer > 0f || _wallDir != 0 || GameInput.Vertical() >= -0.55f))
            {
                _jumpBufferTimer = jumpBufferTime;
            }
            else
            {
                _jumpBufferTimer -= dt;
            }

            // Instant Facing flip
            if (!IsDashing && _wallJumpLockTimer <= 0f && Mathf.Abs(_moveInput) > 0.05f)
            {
                SetFacing(_moveInput > 0f ? 1 : -1);
            }

            // Wall slide + wall friction dust/sparks
            IsWallSliding = !IsGrounded && !IsDashing && _wallDir != 0 &&
                            _rb.linearVelocity.y < 0.1f &&
                            (_moveInput * _wallDir > 0.1f);

            if (IsWallSliding)
            {
                _wallSparkTimer -= dt;
                if (_wallSparkTimer <= 0f)
                {
                    _wallSparkTimer = 0.09f;
                    Vector3 sparkPos = transform.position + new Vector3(_wallDir * 0.34f, 0.85f, 0f);
                    PixelVFX.SpawnSmokePuff(sparkPos, new Color(0.78f, 0.74f, 0.66f, 0.42f), 1, 0.9f, 0.32f, 0.26f, 0.75f, 0.45f);
                    PixelVFX.SpawnDirectionalBurst(sparkPos, new Vector2(-_wallDir, 0.8f), 40f,
                        new Color(0.98f, 0.88f, 0.62f, 0.88f), 2, 2.5f, 0.22f, 5f, 0.75f);
                }
            }

            // Apex Hang Time detection
            IsAtApex = !IsGrounded && !IsDashing && !IsWallSliding && Mathf.Abs(_rb.linearVelocity.y) < apexVelocityThreshold;

            // Dash / Ground Dodge-Roll (with 0.10s buffer + clean attack-recovery cancel!)
            if (_dashBufferTimer > 0f && _canDash && !IsDashing && _dashCooldownTimer <= 0f && !HitStopManager.IsFrozen)
            {
                _dashBufferTimer = 0f;
                StartDash();
            }

            // Jump / Wall Jump / Cloudstep Air-Jump execution
            if (_jumpBufferTimer > 0f && !IsDashing)
            {
                if (_coyoteTimer > 0f)
                {
                    PerformJump();
                }
                else if (_wallDir != 0 && !IsGrounded)
                {
                    PerformWallJump();
                }
                else if (_hasCloudstepJump && !IsGrounded)
                {
                    PerformCloudstepJump();
                }
            }

            UpdateAnimator();
        }

        private void FixedUpdate()
        {
            if (IsTethering)
            {
                _rb.gravityScale = 0f;
                return;
            }

            if (!ControlsEnabled)
            {
                Vector2 v = _rb.linearVelocity;
                v.x = Mathf.MoveTowards(v.x, 0f, deceleration * Time.fixedDeltaTime);
                _rb.linearVelocity = v;
                _rb.gravityScale = baseGravityScale;
                return;
            }

            if (IsDiveSlamming)
            {
                _rb.gravityScale = 0f;
                _rb.linearVelocity = new Vector2(0f, -26.5f);
                _diveSlamGhostTimer -= Time.fixedDeltaTime;
                if (_diveSlamGhostTimer <= 0f)
                {
                    _diveSlamGhostTimer = 0.035f;
                    PixelVFX.SpawnAfterimage(spriteRenderer, new Color(1f, 0.86f, 0.38f, 0.65f), 0.18f);
                }
                return;
            }

            if (IsDashing)
            {
                _dashTimer -= Time.fixedDeltaTime;
                _rb.gravityScale = 0f;
                float totalDur = IsRolling ? 0.215f : dashDuration;
                float progress = Mathf.Clamp01(1f - (_dashTimer / Mathf.Max(0.05f, totalDur)));
                float rollMult = IsRolling ? (progress > 0.72f ? Mathf.Lerp(0.86f, 0.45f, (progress - 0.72f) / 0.28f) : 0.86f) : 1.0f;
                _rb.linearVelocity = _dashDirection * (dashSpeed * rollMult);

                if (_dashGhostsSpawned < 3 && progress >= (_dashGhostsSpawned * 0.30f))
                {
                    _dashGhostsSpawned++;
                    Color ghostTint = _dashGhostsSpawned == 1
                        ? new Color(1f, 0.92f, 0.52f, 0.72f)
                        : (_dashGhostsSpawned == 2
                            ? new Color(1f, 0.78f, 0.36f, 0.55f)
                            : new Color(0.95f, 0.55f, 0.32f, 0.38f));
                    PixelVFX.SpawnAfterimage(spriteRenderer, ghostTint, 0.20f);
                }

                if (_dashTimer <= 0f)
                {
                    EndDash();
                }
                return;
            }

            Vector2 vel = _rb.linearVelocity;

            // Corner Correction while rising so player slides around platform lips cleanly
            if (enableCornerCorrection && vel.y > 0.2f && !IsGrounded)
            {
                TryCornerCorrection();
            }

            // Razor-sharp horizontal acceleration, instant turn speed, and +15% Apex air control
            if (_wallJumpLockTimer <= 0f && _recoilLockTimer <= 0f)
            {
                float speedCap = IsAtApex ? maxMoveSpeed * apexSpeedMultiplier : maxMoveSpeed;
                float targetSpeed = _moveInput * speedCap;
                bool isReversing = Mathf.Abs(_moveInput) > 0.05f && Mathf.Abs(vel.x) > 0.1f && Mathf.Sign(_moveInput) != Mathf.Sign(vel.x);

                float rate;
                if (IsGrounded)
                {
                    rate = isReversing ? turnSpeed : (Mathf.Abs(targetSpeed) > 0.05f ? acceleration : deceleration);
                }
                else
                {
                    rate = isReversing ? airTurnSpeed : (Mathf.Abs(targetSpeed) > 0.05f ? airAccel : airDecel);
                }

                vel.x = Mathf.MoveTowards(vel.x, targetSpeed, rate * Time.fixedDeltaTime);
            }

            // Gravity curve: Apex Hang (0.5x gravity) / Variable Jump / Fast Fall / -18 max clamp
            if (IsWallSliding)
            {
                _rb.gravityScale = baseGravityScale;
                vel.y = Mathf.Max(vel.y, -wallSlideSpeed);
            }
            else if (IsAtApex)
            {
                _rb.gravityScale = baseGravityScale * apexGravityMultiplier;
            }
            else if (vel.y < 0f)
            {
                _rb.gravityScale = baseGravityScale;
                vel.y += Physics2D.gravity.y * baseGravityScale * (fallMultiplier - 1f) * Time.fixedDeltaTime;
                if (vel.y < -maxFallSpeed) vel.y = -maxFallSpeed;
            }
            else if (vel.y > 0f && !GameInput.JumpHeld())
            {
                _rb.gravityScale = baseGravityScale;
                vel.y += Physics2D.gravity.y * baseGravityScale * (lowJumpMultiplier - 1f) * Time.fixedDeltaTime;
            }
            else
            {
                _rb.gravityScale = baseGravityScale;
            }

            // Apply active WindCurrentZone push (neutralizes fallMultiplier in updrafts so wind genuinely lifts!)
            if (_windPushCount > 0)
            {
                Vector2 avgWind = _windPushAccum / _windPushCount;
                vel.x += avgWind.x * Time.fixedDeltaTime * 5.2f;
                if (avgWind.y > 0.5f)
                {
                    _rb.gravityScale = baseGravityScale * 0.22f;
                    vel.y = Mathf.MoveTowards(vel.y, Mathf.Max(avgWind.y * 1.15f, 7.2f), 48f * Time.fixedDeltaTime);
                }
                else if (Mathf.Abs(avgWind.y) > 0.05f)
                {
                    vel.y += avgWind.y * Time.fixedDeltaTime * 4.5f;
                }
                _windPushAccum = Vector2.zero;
                _windPushCount = 0;
            }

            _rb.linearVelocity = vel;
        }

        private void TryCornerCorrection()
        {
            Vector2 pos = _rb.position;
            Vector2 leftOuter = pos + new Vector2(-cornerOuterHalfWidth, cornerCheckHeight);
            Vector2 leftInner = pos + new Vector2(-cornerInnerHalfWidth, cornerCheckHeight);
            Vector2 rightInner = pos + new Vector2(cornerInnerHalfWidth, cornerCheckHeight);
            Vector2 rightOuter = pos + new Vector2(cornerOuterHalfWidth, cornerCheckHeight);

            bool hitLO = Physics2D.Raycast(leftOuter, Vector2.up, cornerRayLength, groundLayer);
            bool hitLI = Physics2D.Raycast(leftInner, Vector2.up, cornerRayLength, groundLayer);
            bool hitRI = Physics2D.Raycast(rightInner, Vector2.up, cornerRayLength, groundLayer);
            bool hitRO = Physics2D.Raycast(rightOuter, Vector2.up, cornerRayLength, groundLayer);

            if (hitLO && !hitLI && !hitRI)
            {
                _rb.position += new Vector2(cornerNudgeDistance, 0f);
            }
            else if (hitRO && !hitRI && !hitLI)
            {
                _rb.position += new Vector2(-cornerNudgeDistance, 0f);
            }
        }

        private void CheckEnvironment()
        {
            Vector2 groundOrigin = (Vector2)transform.position + groundCheckOffset;
            IsGrounded = Physics2D.OverlapBox(groundOrigin, groundCheckSize, 0f, groundLayer) != null;

            Vector2 rightOrigin = (Vector2)transform.position + new Vector2(wallCheckDistance, wallCheckYOffset);
            Vector2 leftOrigin = (Vector2)transform.position + new Vector2(-wallCheckDistance, wallCheckYOffset);
            bool rightWall = Physics2D.OverlapBox(rightOrigin, wallCheckSize, 0f, groundLayer) != null;
            bool leftWall = Physics2D.OverlapBox(leftOrigin, wallCheckSize, 0f, groundLayer) != null;

            if (rightWall) _wallDir = 1;
            else if (leftWall) _wallDir = -1;
            else _wallDir = 0;
        }

        private void PerformJump()
        {
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            Vector2 vel = _rb.linearVelocity;
            vel.y = jumpVelocity;
            _rb.linearVelocity = vel;

            ApplySquashStretch(0.93f, 1.07f);
            TriggerAnim(AnimJumpStart);
            PlaySfx(jumpSfx, 0.72f, Random.Range(0.96f, 1.06f));
            PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.08f,
                new Color(0.82f, 0.78f, 0.68f, 0.48f), 3, 1.4f, 0.34f, 0.34f, 1.05f, 0.4f);
            PixelVFX.SpawnDirectionalBurst(transform.position + Vector3.up * 0.05f, Vector2.up, 70f,
                new Color(0.95f, 0.9f, 0.75f, 0.9f), 5, 2.9f, 0.22f, 4f, 0.85f);
        }

        private void PerformWallJump()
        {
            _jumpBufferTimer = 0f;
            int awayDir = -_wallDir;
            SetFacing(awayDir);
            _wallJumpLockTimer = wallJumpLockDuration;
            _rb.linearVelocity = new Vector2(awayDir * wallJumpForce.x, wallJumpForce.y);
            IsWallSliding = false;

            ApplySquashStretch(0.93f, 1.07f);
            TriggerAnim(AnimJumpStart);
            PlaySfx(jumpSfx, 0.76f, 1.12f);
            PixelVFX.SpawnDirectionalBurst(transform.position + new Vector3(_wallDir * 0.35f, 0.65f, 0f),
                new Vector2(awayDir, 0.7f), 45f, new Color(0.95f, 0.9f, 0.75f, 0.9f), 7, 3.2f, 0.24f, 4f, 0.9f);
        }

        private void StartDash()
        {
            if (_meleeRef == null) _meleeRef = GetComponent<MeleeAndPogo>();
            if (_meleeRef != null) _meleeRef.CancelActiveAttackForDodge();
            _recoilLockTimer = 0f;

            IsDashing = true;
            IsRolling = IsGrounded;
            IsDiveSlamming = false;
            _parryActiveTimer = 0f;
            _canDash = false;
            _dashTimer = IsRolling ? 0.215f : dashDuration;
            _dashCooldownTimer = dashCooldown;
            _dashGhostsSpawned = 0;

            float dirX = Mathf.Abs(_moveInput) > 0.1f ? Mathf.Sign(_moveInput) : FacingDirection;
            SetFacing(dirX > 0f ? 1 : -1);
            _dashDirection = new Vector2(dirX, 0f);
            _rb.linearVelocity = _dashDirection * (IsRolling ? dashSpeed * 0.86f : dashSpeed);
            _rb.gravityScale = 0f;

            ApplySquashStretch(IsRolling ? 1.18f : 1.24f, IsRolling ? 0.78f : 0.80f);
            CameraFollow.Shake(0.08f, 0.07f);
            PlaySfx(dashSfx, 0.76f, Random.Range(0.96f, 1.06f));
            PixelVFX.SpawnLightFlash(transform.position + Vector3.up * 0.72f, new Color(1f, 0.84f, 0.42f, 1f), 2.1f, 3.8f, 0.14f);
            PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.45f, new Color(0.92f, 0.82f, 0.58f, 0.44f), 4, 1.9f, 0.34f, 0.4f, 1.15f, 0.25f);
            PixelVFX.SpawnDirectionalBurst(transform.position + Vector3.up * 0.68f, -_dashDirection, 35f,
                new Color(1f, 0.9f, 0.48f, 0.95f), 9, 4.6f, 0.24f, 1.2f, 0.95f);
        }

        public void CancelParryOnAttack()
        {
            _parryActiveTimer = 0f;
        }

        private void PerformCloudstepJump()
        {
            _hasCloudstepJump = false;
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            Vector2 vel = _rb.linearVelocity;
            vel.y = jumpVelocity * 0.98f;
            _rb.linearVelocity = vel;

            ApplySquashStretch(0.84f, 1.18f);
            TriggerAnim(AnimJumpStart);
            CombatFeel.PlaySfx(CombatFeel.CloudstepSfx, transform.position, 0.78f, 1.06f, 0.04f);
            Vector3 feet = transform.position + Vector3.up * 0.14f;
            PixelVFX.SpawnRingWave(feet, new Color(1f, 0.90f, 0.44f, 0.95f), 2.4f, 0.26f);
            PixelVFX.SpawnRingWave(feet, new Color(1f, 0.98f, 0.80f, 0.85f), 1.5f, 0.18f);
            PixelVFX.SpawnDirectionalBurst(feet, Vector2.down, 75f, new Color(1f, 0.92f, 0.56f, 0.95f), 10, 4.2f, 0.28f, 3f, 0.95f);
            PixelVFX.SpawnLightFlash(feet, new Color(1f, 0.88f, 0.44f, 1f), 2.2f, 3.6f, 0.18f);
        }

        /// <summary>
        /// The Messenger-inspired Hit-to-Reset Air Jump (Cloudstep):
        /// Striking any enemy, boss, orb, or bell while airborne refreshes 1 crisp air-jump + brief hang!
        /// </summary>
        public void GrantAirJump(bool addHangLift = true)
        {
            if (IsGrounded) return;
            _hasCloudstepJump = true;
            _pogoInvulnTimer = Mathf.Max(_pogoInvulnTimer, 0.18f);
            RefreshDash();
            if (addHangLift && _rb != null && _rb.linearVelocity.y < 3.6f)
            {
                Vector2 v = _rb.linearVelocity;
                v.y = Mathf.Max(v.y, 3.6f);
                _rb.linearVelocity = v;
            }
            Vector3 feet = transform.position + Vector3.up * 0.22f;
            PixelVFX.SpawnRingWave(feet, new Color(1f, 0.92f, 0.46f, 0.88f), 1.85f, 0.22f);
            CombatFeel.PlaySfx(CombatFeel.CloudstepSfx, transform.position, 0.56f, 0.92f, 0.04f);
        }

        private void EndDash()
        {
            IsDashing = false;
            IsRolling = false;
            _postDashWindowTimer = 0.22f;
            _dodgeIFrameTailTimer = 0.14f;
            _rb.gravityScale = baseGravityScale;
            Vector2 vel = _rb.linearVelocity;
            float cap = maxMoveSpeed * 1.12f;
            vel.x = Mathf.Clamp(vel.x, -cap, cap);
            _rb.linearVelocity = vel;
        }

        private void StartDiveSlam()
        {
            IsDiveSlamming = true;
            IsWallSliding = false;
            _diveSlamGhostTimer = 0f;
            _rb.linearVelocity = new Vector2(0f, -26.5f);
            _rb.gravityScale = 0f;
            ApplySquashStretch(0.76f, 1.28f);
            PlaySfx(dashSfx, 0.80f, 0.78f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 0.8f, new Color(1f, 0.90f, 0.44f, 0.95f), 2.1f, 0.20f);
        }

        private void ExecuteDiveSlamLanding()
        {
            IsDiveSlamming = false;
            _rb.gravityScale = baseGravityScale;
            _rb.linearVelocity = Vector2.zero;
            _dodgeIFrameTailTimer = 0.18f;
            ApplySquashStretch(1.32f, 0.70f);
            TriggerAnim(AnimHardLand);

            Vector3 impactPos = transform.position;
            CombatFeel.TriggerDiveSlamImpact(impactPos);

            // AoE shockwave hits all enemies, breakable props & Dive-Slam fragile floor slabs!
            int mask = (1 << 11) | (1 << 10) | (1 << 12) | (1 << 9) | (1 << 0);
            Collider2D[] hits = Physics2D.OverlapCircleAll((Vector2)impactPos + Vector2.up * 0.4f, 3.25f, mask);
            var processed = new System.Collections.Generic.HashSet<GameObject>();
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                GameObject root = hits[i].attachedRigidbody != null ? hits[i].attachedRigidbody.gameObject : hits[i].gameObject;
                if (root == gameObject || processed.Contains(root)) continue;

                IDamageable dmg = hits[i].GetComponentInParent<IDamageable>();
                if (dmg != null)
                {
                    processed.Add(root);
                    int dir = hits[i].transform.position.x >= impactPos.x ? 1 : -1;
                    dmg.ReceiveHit(new AttackHitInfo
                    {
                        damage = 2,
                        hitDir = dir,
                        isPogo = false,
                        isCrit = true,
                        breaksGuard = true,
                        isDiveSlam = true,
                        weight = HitWeight.Crit,
                        hitPoint = hits[i].transform.position + Vector3.up * 0.7f
                    });
                    AddResonanceEnergy(14f);
                }
            }
        }

        private void StartParryStance()
        {
            if (_meleeRef == null) _meleeRef = GetComponent<MeleeAndPogo>();
            if (_meleeRef != null) _meleeRef.CancelActiveAttackForDodge();
            _recoilLockTimer = 0f;
            _parryActiveTimer = 0.26f;
            _parryCooldownTimer = 0.50f;
            _staffFlareTimer = 0.28f;
            TriggerAnim(AnimParry);
            ApplySquashStretch(1.08f, 0.94f);
            PlaySfx(bellCueSfx, 0.55f, 1.48f);
            Vector3 wardPos = transform.position + new Vector3(FacingDirection * 0.65f, 1.05f, 0f);
            PixelVFX.SpawnRingWave(wardPos, new Color(1f, 0.92f, 0.52f, 0.92f), 1.8f, 0.20f);
            PixelVFX.SpawnLightFlash(wardPos, new Color(1f, 0.92f, 0.50f, 1f), 2.4f, 3.6f, 0.16f);

            // Also immediately deflect any nearby enemy projectile!
            int hazMask = 1 << (LayerMask.NameToLayer("Hazard") >= 0 ? LayerMask.NameToLayer("Hazard") : 12);
            Collider2D[] orbs = Physics2D.OverlapCircleAll(wardPos, 2.2f, hazMask);
            for (int i = 0; i < orbs.Length; i++)
            {
                DeflectableProjectile orb = orbs[i].GetComponentInParent<DeflectableProjectile>();
                if (orb != null && !orb.IsDeflected)
                {
                    orb.Deflect(new Vector2(FacingDirection, 0.05f));
                    CombatFeel.TriggerPerfectParry(orb.transform.position);
                    AddResonanceEnergy(30f);
                    RefreshDash();
                    _parryCooldownTimer = 0.12f;
                }
            }
        }

        public void AddPlatformDelta(Vector2 delta)
        {
            if (IsTethering || IsDashing || IsDiveSlamming) return;
            if (_rb != null)
            {
                _rb.position += delta;
            }
            else
            {
                transform.position += (Vector3)delta;
            }
        }

        public event System.Action OnPlayerRespawned;
        public float ResonanceEnergy { get; private set; } = 35f;
        public float maxResonanceEnergy = 100f;
        public float focusHealCost = 50f;
        public float focusHealDuration = 1.2f;
        private float _focusHealTimer;
        private float _focusFxTimer;
        private float _postDashWindowTimer;
        private Vector2 _windPushAccum;
        private int _windPushCount;

        public void AddResonanceEnergy(float amount)
        {
            ResonanceEnergy = Mathf.Clamp(ResonanceEnergy + amount, 0f, maxResonanceEnergy);
            if (DiegeticHUD.Instance != null)
            {
                DiegeticHUD.Instance.UpdateResonance(ResonanceEnergy / maxResonanceEnergy);
            }
        }

        public bool TryConsumeResonanceEnergy(float cost)
        {
            if (ResonanceEnergy < cost) return false;
            ResonanceEnergy = Mathf.Max(0f, ResonanceEnergy - cost);
            if (DiegeticHUD.Instance != null)
                DiegeticHUD.Instance.UpdateResonance(ResonanceEnergy / maxResonanceEnergy);
            return true;
        }

        public void GrantBriefInvuln(float duration)
        {
            _invulnTimer = Mathf.Max(_invulnTimer, duration);
        }

        public void UpgradeMaxHealth(int addHearts = 1)
        {
            maxHealth = Mathf.Clamp(maxHealth + addHearts, 3, 5);
            CurrentHealth = maxHealth;
            if (DiegeticHUD.Instance != null)
            {
                DiegeticHUD.Instance.UpdateHearts(CurrentHealth, maxHealth);
            }
        }

        public void HealFull()
        {
            CurrentHealth = maxHealth;
            AddResonanceEnergy(50f);
            if (DiegeticHUD.Instance != null)
            {
                DiegeticHUD.Instance.UpdateHearts(CurrentHealth, maxHealth);
            }
        }

        public void RegisterWindPush(Vector2 windVel)
        {
            _windPushAccum += windVel;
            _windPushCount++;
        }

        public void TeleportTo(Vector3 worldPos, bool resetVelocity = true)
        {
            transform.position = worldPos;
            if (resetVelocity && _rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        public void RefreshDash()
        {
            _canDash = true;
            _dashCooldownTimer = 0f;
            _staffFlareTimer = 0.24f;
        }

        public void ApplyPogoBounce(float bounceVelocity)
        {
            if (IsDashing) EndDash();
            _coyoteTimer = 0f;
            _pogoInvulnTimer = 0.24f;
            RefreshDash();

            Vector2 vel = _rb.linearVelocity;
            vel.y = bounceVelocity;
            _rb.linearVelocity = vel;
            ApplySquashStretch(0.80f, 1.24f);
        }

        public void ApplyHorizontalRecoil(float recoilVelX, float duration = 0.08f)
        {
            if (IsDashing || IsTethering) return;
            _recoilLockTimer = duration;
            Vector2 vel = _rb.linearVelocity;
            vel.x = recoilVelX;
            _rb.linearVelocity = vel;
        }

        public void ApplyForwardLunge(float lungeVelX, float duration = 0.075f)
        {
            if (IsTethering) return;
            if (IsDashing) EndDash();
            _recoilLockTimer = duration;
            Vector2 vel = _rb.linearVelocity;
            vel.x = lungeVelX;
            _rb.linearVelocity = vel;
        }

        public void FlashStaffFlare(float duration = 0.25f)
        {
            _staffFlareTimer = Mathf.Max(_staffFlareTimer, duration);
        }

        public void SetTetherVelocity(Vector2 velocity)
        {
            if (IsDashing) IsDashing = false;
            IsDiveSlamming = false;
            IsTethering = true;
            _rb.gravityScale = 0f;
            _rb.linearVelocity = velocity;
        }

        public void EndTetherLaunch(Vector2 launchVelocity)
        {
            IsTethering = false;
            _rb.gravityScale = baseGravityScale;
            _rb.linearVelocity = launchVelocity;
            RefreshDash();
            AddResonanceEnergy(16f);
            _pogoInvulnTimer = 0.22f;
            ApplySquashStretch(0.86f, 1.16f);
        }

        private void UpdateFocusHeal(float dt)
        {
            if (!ControlsEnabled || !IsGrounded || IsDashing || IsTethering || Mathf.Abs(_moveInput) > 0.1f ||
                CurrentHealth >= maxHealth || ResonanceEnergy < focusHealCost || !GameInput.FocusHealHeld())
            {
                _focusHealTimer = 0f;
                return;
            }

            _focusHealTimer += dt;
            _focusFxTimer -= dt;
            if (_focusFxTimer <= 0f)
            {
                _focusFxTimer = 0.14f;
                PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.92f, 0.52f, 0.9f), 2, 1.8f, 0.30f, -1.5f, 0.8f);
            }

            if (_focusHealTimer >= focusHealDuration)
            {
                _focusHealTimer = 0f;
                ResonanceEnergy = Mathf.Max(0f, ResonanceEnergy - focusHealCost);
                CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + 1);
                _staffFlareTimer = 0.45f;
                PlaySfx(bellCueSfx, 0.85f, 1.25f);
                if (DiegeticHUD.Instance != null)
                {
                    DiegeticHUD.Instance.UpdateHearts(CurrentHealth, maxHealth);
                    DiegeticHUD.Instance.UpdateResonance(ResonanceEnergy / maxResonanceEnergy);
                }
                Vector3 c = transform.position + Vector3.up * 1.0f;
                PixelVFX.SpawnRingWave(c, new Color(1f, 0.94f, 0.56f, 1f), 3.0f, 0.40f);
                PixelVFX.SpawnBurst(c, new Color(1f, 0.95f, 0.62f, 1f), 14, 4.2f, 0.42f, 0.5f, 1.0f);
                PixelVFX.SpawnLightFlash(c, new Color(1f, 0.90f, 0.48f, 1f), 3.0f, 5.2f, 0.30f);
            }
        }

        public void TriggerAttackAnim(int directionMode)
        {
            // 0 = Combo1, 1 = Up, 2 = Down Pogo, 3 = Combo2, 4 = Combo3 Finisher, 5 = DashThrust, 6 = AirSlash
            switch (directionMode)
            {
                case 1: TriggerAnim(AnimAttackUp); break;
                case 2: TriggerAnim(AnimAttackDown); break;
                case 3: TriggerAnim(AnimAttackCombo2); break;
                case 4: TriggerAnim(AnimAttackCombo3); break;
                case 5: TriggerAnim(AnimAttackDashThrust); break;
                case 6: TriggerAnim(AnimAttackAir); break;
                default: TriggerAnim(AnimAttackHoriz); break;
            }

            bool heavy = directionMode == 4;
            ApplySquashStretch(heavy ? 1.18f : 1.12f, heavy ? 0.85f : 0.90f);
            _attackLean = heavy ? -7f : -4.5f;
        }

        public void PlayStaffRaiseCue()
        {
            SetFacing(1);
            TriggerAnim(AnimRaiseStaff);
            ApplySquashStretch(0.90f, 1.12f);
            _staffFlareTimer = 1.35f;
            PlaySfx(bellCueSfx, 0.72f, 1.18f);
            PixelVFX.SpawnRingWave(transform.position + new Vector3(0.28f, 2.55f, 0f), new Color(1f, 0.90f, 0.44f, 1f), 3.6f, 0.58f);
            PixelVFX.SpawnBurst(transform.position + new Vector3(0.28f, 2.55f, 0f), new Color(1f, 0.94f, 0.58f, 1f), 14, 4.2f, 0.52f, 1.4f, 1.05f);
            PixelVFX.SpawnLightFlash(transform.position + new Vector3(0.28f, 2.55f, 0f), new Color(1f, 0.88f, 0.42f, 1f), 3.4f, 6.2f, 0.42f);
        }

        public void SetFacing(int dir)
        {
            FacingDirection = dir >= 0 ? 1 : -1;
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * FacingDirection;
            transform.localScale = s;
        }

        public void SetCheckpoint(Vector3 worldPos)
        {
            _checkpointPos = worldPos;
        }

        public void ApplySquashStretch(float scaleX, float scaleY)
        {
            _visualScale = new Vector3(scaleX, scaleY, 1f);
            _scaleVel = Vector3.zero;
            if (visualRoot != null)
            {
                visualRoot.localScale = _visualScale;
            }
        }

        private void UpdateSquashAndStretch(float dt)
        {
            EnemyMotionJuice.StepSpring(ref _visualScale, ref _scaleVel, Vector3.one, squashSpringFrequency, squashSpringDamping, dt);
            _attackLean = Mathf.Lerp(_attackLean, 0f, 1f - Mathf.Exp(-9f * dt));
            if (visualRoot != null)
            {
                visualRoot.localScale = _visualScale;
                // Subtle fluid forward lean tilt ONLY while grounded sprinting or dashing (100% upright while falling!)
                float targetLean = 0f;
                if (IsDashing)
                {
                    targetLean = -5.0f;
                }
                else if (ControlsEnabled && IsGrounded && Mathf.Abs(_rb.linearVelocity.x) > 1.5f)
                {
                    targetLean = -Mathf.Clamp(Mathf.Abs(_rb.linearVelocity.x) / maxMoveSpeed, 0f, 1f) * 3.2f;
                }
                Quaternion targetRot = Quaternion.Euler(0f, 0f, targetLean + _attackLean);
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRot, dt * 14f);
            }
        }

        public void TakeDamage(int amount, Vector2 knockbackDir, IParryableAttacker attacker = null)
        {
            if (!ControlsEnabled || _invulnTimer > 0f || _pogoInvulnTimer > 0f || IsTethering) return;

            // Dead Cells Perfect Bell-Parry!
            if (IsParrying)
            {
                _parryActiveTimer = 0f;
                _parryCooldownTimer = 0.08f;
                _invulnTimer = 0.35f;
                AddResonanceEnergy(32f);
                RefreshDash();
                _staffFlareTimer = 0.50f;
                ApplySquashStretch(1.18f, 0.86f);
                CombatFeel.TriggerPerfectParry(transform.position + new Vector3(FacingDirection * 0.65f, 1.05f, 0f));
                if (attacker != null) attacker.OnParried(FacingDirection);
                return;
            }

            // Dead Cells Dodge-Roll I-Frames! Rolling through an attack awards a Perfect Dodge energy burst!
            if (IsDodgeInvulnerable)
            {
                AddResonanceEnergy(18f);
                _staffFlareTimer = 0.30f;
                CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 2.0f, "SIYRILMA!", new Color(1f, 0.92f, 0.48f, 1f), 0.92f, 2.2f);
                PixelVFX.SpawnRingWave(transform.position + Vector3.up * 0.85f, new Color(1f, 0.94f, 0.56f, 0.90f), 2.1f, 0.22f);
                return;
            }

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            _invulnTimer = invulnerabilityDuration;
            _hurtAnimTimer = 0.28f;
            _hurtWhiteFlashTimer = 0.09f;
            ApplySquashStretch(1.24f, 0.76f);

            if (DiegeticHUD.Instance != null)
            {
                DiegeticHUD.Instance.UpdateHearts(CurrentHealth, maxHealth);
            }

            PlaySfx(hurtSfx, 0.85f, 1f);
            CameraFollow.Shake(0.24f, 0.18f);
            HitStopManager.Trigger(0.06f);
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 0.75f, new Color(0.95f, 0.35f, 0.3f, 1f), 10, 4.4f, 0.32f, 6f, 1f);

            if (CurrentHealth <= 0)
            {
                RespawnAtCheckpoint(false);
            }
            else
            {
                if (IsDashing) EndDash();
                Vector2 kb = knockbackDir.sqrMagnitude > 0.01f ? knockbackDir.normalized : new Vector2(-FacingDirection, 0.6f).normalized;
                _recoilLockTimer = 0.16f;
                _rb.linearVelocity = new Vector2(kb.x * 7.8f, Mathf.Max(kb.y * 8f, 6.8f));
            }
        }

        public void RespawnAtCheckpoint(bool deductHealth)
        {
            if (deductHealth && _invulnTimer <= 0f)
            {
                CurrentHealth = Mathf.Max(0, CurrentHealth - 1);
                PlaySfx(hurtSfx, 0.8f, 0.95f);
            }

            if (CurrentHealth <= 0)
            {
                CurrentHealth = maxHealth;
            }

            if (DiegeticHUD.Instance != null)
            {
                DiegeticHUD.Instance.UpdateHearts(CurrentHealth, maxHealth);
            }

            IsDashing = false;
            IsTethering = false;
            _hurtAnimTimer = 0f;
            _rb.gravityScale = baseGravityScale;
            _rb.linearVelocity = Vector2.zero;
            transform.position = _checkpointPos + Vector3.up * 0.25f;
            _invulnTimer = 0.85f;
            RefreshDash();
            CameraFollow.Shake(0.16f, 0.14f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 0.7f, new Color(1f, 0.9f, 0.55f, 0.95f), 2.2f, 0.32f);
            PixelVFX.SpawnLightFlash(transform.position + Vector3.up * 0.7f, new Color(1f, 0.88f, 0.48f, 1f), 2.2f, 3.8f, 0.24f);
            OnPlayerRespawned?.Invoke();
        }

        private void UpdateVisualFeedback()
        {
            if (spriteRenderer != null)
            {
                if (_hurtWhiteFlashTimer > 0f)
                {
                    Material flashMat = CombatFeel.GetWhiteFlashMaterial();
                    if (spriteRenderer.sharedMaterial != flashMat) spriteRenderer.sharedMaterial = flashMat;
                }
                else if (_origSpriteMat != null && spriteRenderer.sharedMaterial != _origSpriteMat)
                {
                    spriteRenderer.sharedMaterial = _origSpriteMat;
                }

                if (IsParrying)
                {
                    spriteRenderer.color = new Color(1f, 0.96f, 0.72f, 1f);
                }
                else if (IsDashing)
                {
                    spriteRenderer.color = new Color(1f, 0.96f, 0.82f, 0.88f);
                }
                else if (_invulnTimer > 0f)
                {
                    bool flash = Mathf.FloorToInt(_invulnTimer * 18f) % 2 == 0;
                    spriteRenderer.color = flash ? new Color(1f, 0.62f, 0.62f, 0.65f) : Color.white;
                }
                else
                {
                    spriteRenderer.color = Color.white;
                }
            }
            UpdateDiegeticStaffLight();
        }

        private void UpdateDiegeticStaffLight()
        {
            if (staffLight == null) return;

            Color targetColor;
            float baseIntensity;

            if (CurrentHealth >= 3)
            {
                targetColor = new Color(1f, 0.88f, 0.45f);
                baseIntensity = _canDash ? 1.25f : 0.75f;
            }
            else if (CurrentHealth == 2)
            {
                targetColor = new Color(1f, 0.66f, 0.28f);
                baseIntensity = _canDash ? 0.95f : 0.58f;
            }
            else
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f);
                targetColor = Color.Lerp(new Color(0.95f, 0.3f, 0.22f), new Color(1f, 0.6f, 0.3f), pulse);
                baseIntensity = Mathf.Lerp(0.45f, 1.1f, pulse);
            }

            if (IsChargingAttack)
            {
                float cPulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
                targetColor = Color.Lerp(new Color(1f, 0.82f, 0.34f), new Color(1f, 0.98f, 0.72f), ChargeProgress);
                baseIntensity = Mathf.Lerp(1.35f, 3.1f, ChargeProgress) + (ChargeProgress >= 0.99f ? 0.55f * cPulse : 0f);
            }
            else if (_staffFlareTimer > 0f)
            {
                targetColor = new Color(1f, 0.97f, 0.74f);
                baseIntensity = 2.2f;
            }

            staffLight.color = Color.Lerp(staffLight.color, targetColor, Time.deltaTime * 10f);
            staffLight.intensity = Mathf.Lerp(staffLight.intensity, baseIntensity, Time.deltaTime * 10f);
        }

        private void TriggerAnim(int hash)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(hash);
            }
        }

        private void UpdateAnimator()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetFloat(AnimSpeed, Mathf.Abs(_rb.linearVelocity.x));
            animator.SetBool(AnimIsGrounded, IsGrounded);
            animator.SetFloat(AnimVelocityY, _rb.linearVelocity.y);
            animator.SetBool(AnimIsApex, IsAtApex);
            animator.SetBool(AnimWallSlide, IsWallSliding);
            animator.SetBool(AnimIsDashing, IsDashing);
            animator.SetBool(AnimIsRolling, IsRolling);
            animator.SetBool(AnimIsDiveSlamming, IsDiveSlamming);
            animator.SetBool(AnimIsCharging, IsChargingAttack);
            animator.SetBool(AnimIsTethering, IsTethering);
            animator.SetBool(AnimIsHurt, _hurtAnimTimer > 0f);
        }

        public void PlaySfx(AudioClip clip, float volume = 0.8f, float pitch = 1f)
        {
            if (clip == null) return;
            if (clip == bellCueSfx)
            {
                CombatFeel.PlayBellSfx(clip, transform.position, volume, pitch);
                return;
            }
            if (audioSource != null)
            {
                audioSource.pitch = pitch;
                audioSource.PlayOneShot(clip, volume);
            }
        }
    }
}
