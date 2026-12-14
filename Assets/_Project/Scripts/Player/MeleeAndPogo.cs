using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RoadforHead.Core;
using RoadforHead.World;

namespace RoadforHead.Player
{
    /// <summary>
    /// Dead Cells-caliber Kinetic Staff Combat & Aerial Pogo:
    /// - Multi-frame active hitbox sweep (0.075s) synced to the blade swing (zero 1-frame whiffs!).
    /// - Sticky forward 3-Hit Combo momentum (NO anti-combo backward recoil pushing enemies out of Combo 2/3!).
    /// - 5 distinct blazing Slash VFX silhouettes (Combo 1 angled whip, Combo 2 rising reverse uppercut,
    ///   Combo 3 colossal overhead crescent cleave, Dash-Thrust piercing lance beam, Air sweeping crescent),
    ///   all running on Time.unscaledDeltaTime so slashes blaze dynamically during Hit-Stop!
    /// - Safe ChargeHold that NEVER cuts off active swing animations!
    /// - Hit-Stop input buffering so button presses during freeze-frames execute cleanly on frame 1 after resume.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class MeleeAndPogo : MonoBehaviour
    {
        [Header("Combat Timing (Weighty Blasphemous Cadence)")]
        public float attackCooldown = 0.38f;
        public float finisherCooldown = 0.54f;
        public float attackBufferTime = 0.16f;
        public float comboWindow = 0.82f;
        public float chargeThreshold = 0.64f;

        [Header("Hitboxes (Wider Cleaving Arc)")]
        public Vector2 horizontalBoxSize = new Vector2(3.30f, 2.05f);
        public Vector2 verticalBoxSize = new Vector2(2.45f, 2.20f);
        public float horizontalOffset = 1.56f;
        public float upOffset = 2.15f;
        public float downOffset = -0.35f;
        public LayerMask hitLayers;

        [Header("Signature Ability — Resonance Bell-Breaker (Q)")]
        public float echoStrikeCost = 75f;
        public float echoStrikeDistance = 5.4f;
        public float echoStrikeCooldown = 3.5f;
        private float _echoStrikeCooldownTimer;

        [Header("Pogo & Recoil")]
        public float pogoBounceForce = 14.2f;
        public float pogoHitStopDuration = 0.052f;
        public float sideHitRecoilSpeed = 4.2f;

        [Header("Visuals & Audio")]
        public Sprite slashSprite0;
        public Sprite slashSprite1;
        public Sprite slashSprite2;
        public Sprite chargedWaveSprite0;
        public Sprite chargedWaveSprite1;
        public AudioClip attackSfx;
        public AudioClip pogoSfx;
        public AudioClip bellFinisherSfx;

        public static float LastCloudstepPogoTime = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMeleeStatics()
        {
            LastCloudstepPogoTime = -10f;
        }

        private PlayerController _player;
        private float _cooldownTimer;
        private float _attackBufferTimer;
        private int _comboStep;
        private float _comboResetTimer;
        private float _chargeTimer;
        private bool _holdingAttack;
        private bool _chargeReadyCuePlayed;
        private float _chargeSparkTimer;
        private Coroutine _activeSweep;
        private Material _unlitSlashMat;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            if (attackSfx == null) attackSfx = RetroAudioGenerator.CreateAttackClip();
            if (pogoSfx == null) pogoSfx = RetroAudioGenerator.CreatePogoClip();
            if (bellFinisherSfx == null) bellFinisherSfx = RetroAudioGenerator.CreateBellClip();
        }

        private void Update()
        {
            if (!_player.ControlsEnabled)
            {
                ResetCharge();
                return;
            }

            // Always capture input buffer even during hit-stop freeze so controls feel razor-responsive!
            if (GameInput.AttackDown())
            {
                _attackBufferTimer = attackBufferTime;
                _holdingAttack = true;
                _chargeTimer = 0f;
                _chargeReadyCuePlayed = false;
            }

            // Never fire attacks while world is frozen in Hit-Stop — execute on very first resumed frame!
            if (HitStopManager.IsFrozen) return;

            float dt = Time.deltaTime;
            if (_cooldownTimer > 0f) _cooldownTimer -= dt;
            if (_echoStrikeCooldownTimer > 0f) _echoStrikeCooldownTimer -= dt;
            if (_attackBufferTimer > 0f) _attackBufferTimer -= dt;
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }

            if (_player.IsDashing || _player.IsTethering || _player.IsDiveSlamming)
            {
                ResetCharge();
                return;
            }

            // Signature Ability [Q]: YANKI HÜCUMU (Resonance Bell-Breaker Dash-Strike, costs 50% Resonance!)
            if (GameInput.EchoStrikeDown() && _echoStrikeCooldownTimer <= 0f)
            {
                if (_player.TryConsumeResonanceEnergy(echoStrikeCost))
                {
                    StartCoroutine(PerformEchoBlinkStrike());
                    return;
                }
                else
                {
                    CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 2.2f, "YANKI YETERSİZ!", new Color(0.86f, 0.72f, 0.42f, 0.95f), 0.85f, 2.0f);
                }
            }

            if (_attackBufferTimer > 0f && _cooldownTimer <= 0f)
            {
                _attackBufferTimer = 0f;
                _player.CancelParryOnAttack();
                PerformAttack();
            }

            // Hold-to-charge Golden Resonance Strike — ONLY enters ChargeHold after swing cooldown finishes (never cuts off mid-swing!)
            if (_holdingAttack && GameInput.AttackHeld())
            {
                _chargeTimer += dt;
                if (_cooldownTimer <= 0f && _chargeTimer >= 0.26f)
                {
                    float frac = Mathf.Clamp01((_chargeTimer - 0.26f) / Mathf.Max(0.1f, chargeThreshold - 0.26f));
                    _player.IsChargingAttack = true;
                    _player.ChargeProgress = frac;

                    _chargeSparkTimer -= dt;
                    if (_chargeSparkTimer <= 0f)
                    {
                        _chargeSparkTimer = frac >= 1f ? 0.08f : 0.14f;
                        Vector3 staffTip = transform.position + new Vector3(_player.FacingDirection * 0.55f, 1.25f, 0f);
                        PixelVFX.SpawnBurst(staffTip, new Color(1f, 0.90f, 0.45f, 0.92f), frac >= 1f ? 3 : 1, 2.0f, 0.24f, -1.2f, 0.78f);
                    }

                    if (frac >= 1f && !_chargeReadyCuePlayed)
                    {
                        _chargeReadyCuePlayed = true;
                        Vector3 staffTip = transform.position + new Vector3(_player.FacingDirection * 0.55f, 1.25f, 0f);
                        _player.PlaySfx(bellFinisherSfx, 0.62f, 1.42f);
                        PixelVFX.SpawnRingWave(staffTip, new Color(1f, 0.94f, 0.52f, 0.95f), 1.9f, 0.24f);
                        PixelVFX.SpawnLightFlash(staffTip, new Color(1f, 0.90f, 0.46f, 1f), 2.8f, 4.5f, 0.18f);
                    }
                }
            }

            if (_holdingAttack && (GameInput.AttackUp() || !GameInput.AttackHeld()))
            {
                bool readyToFire = _chargeTimer >= chargeThreshold;
                ResetCharge();
                if (readyToFire && _cooldownTimer <= 0.08f)
                {
                    PerformChargedResonanceStrike();
                }
            }
        }

        public void CancelActiveAttackForDodge()
        {
            if (_activeSweep != null)
            {
                StopCoroutine(_activeSweep);
                _activeSweep = null;
            }
            _cooldownTimer = 0f;
            ResetCharge();
        }

        private void ResetCharge()
        {
            _holdingAttack = false;
            _chargeTimer = 0f;
            _chargeReadyCuePlayed = false;
            _player.IsChargingAttack = false;
            _player.ChargeProgress = 0f;
        }

        private IEnumerator PerformEchoBlinkStrike()
        {
            _echoStrikeCooldownTimer = echoStrikeCooldown;
            _cooldownTimer = 0.28f;
            ResetCharge();
            _player.CancelParryOnAttack();
            _player.GrantBriefInvuln(0.32f);

            float horiz = GameInput.Horizontal();
            if (Mathf.Abs(horiz) > 0.1f) _player.SetFacing(horiz > 0f ? 1 : -1);
            int dir = _player.FacingDirection;

            _player.TriggerAttackAnim(4);
            _player.FlashStaffFlare(0.48f);
            _player.ApplySquashStretch(1.34f, 0.76f);
            CombatFeel.PlaySfx(CombatFeel.EchoStrikeSfx, transform.position, 0.96f, 1.0f, 0.04f);
            CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * 2.4f, "YANKI HÜCUMU!", new Color(1f, 0.92f, 0.36f, 1f), 1.15f, 2.6f);

            Vector3 startPos = transform.position;
            int gLayer = LayerMask.NameToLayer("Ground");
            int groundMask = 1 << (gLayer >= 0 ? gLayer : 9);
            RaycastHit2D wallCheck = Physics2D.Raycast(startPos + Vector3.up * 0.95f, Vector2.right * dir, echoStrikeDistance, groundMask);
            float travelDist = wallCheck.collider != null ? Mathf.Max(0.4f, wallCheck.distance - 0.55f) : echoStrikeDistance;
            Vector3 endPos = startPos + Vector3.right * (dir * travelDist);

            // Blazing golden-crimson lightning slash beam along the blink corridor!
            PixelVFX.SpawnEchoBeam(startPos + Vector3.up * 1.05f, endPos + Vector3.up * 1.05f,
                new Color(1f, 0.96f, 0.72f, 1f), new Color(0.95f, 0.32f, 0.18f, 0.90f), 0.28f);

            // Spawn 6 shimmering golden afterimages along the blink path!
            for (int i = 0; i < 6; i++)
            {
                float u = i / 5f;
                Vector3 ghostPos = Vector3.Lerp(startPos, endPos, u);
                transform.position = ghostPos;
                PixelVFX.SpawnAfterimage(_player.spriteRenderer, new Color(1f, 0.84f, 0.34f, 0.78f - u * 0.14f), 0.32f);
                PixelVFX.SpawnBurst(ghostPos + Vector3.up * 1.0f, new Color(1f, 0.88f, 0.38f, 1f), 5, 4.6f, 0.28f, 2f, 1.05f);
            }

            // Sweep the entire blink corridor: SHATTERS SHIELDS, deals 3 CRIT dmg, auto-deflects purple orbs!
            Vector2 mid = (startPos + endPos) * 0.5f + Vector3.up * 1.0f;
            Vector2 sweepBox = new Vector2(travelDist + 1.6f, 2.2f);
            int queryMask = hitLayers | (1 << 0) | (1 << 9);
            Collider2D[] hits = Physics2D.OverlapBoxAll(mid, sweepBox, 0f, queryMask);
            var hitSet = new HashSet<GameObject>();

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;

                DeflectableProjectile orb = col.GetComponentInParent<DeflectableProjectile>();
                if (orb != null && !orb.IsDeflected)
                {
                    orb.Deflect(new Vector2(dir, 0.08f));
                    CombatFeel.TriggerPerfectParry(orb.transform.position);
                    continue;
                }

                IDamageable dmgTarget = col.GetComponentInParent<IDamageable>();
                if (dmgTarget != null)
                {
                    MonoBehaviour mb = dmgTarget as MonoBehaviour;
                    GameObject root = mb != null ? mb.gameObject : col.gameObject;
                    if (root == gameObject || hitSet.Contains(root)) continue;
                    hitSet.Add(root);
                    dmgTarget.ReceiveHit(new AttackHitInfo
                    {
                        damage = 3,
                        hitDir = dir,
                        isPogo = false,
                        isCrit = true,
                        breaksGuard = true,
                        isDiveSlam = false,
                        weight = HitWeight.Crit,
                        hitPoint = col.ClosestPoint(mid),
                        popupLabel = "YANKI!"
                    });
                }
            }

            transform.position = endPos;
            _player.RefreshDash();
            CameraFollow.DirectionalShake(new Vector2(dir, 0f), 0.34f, 0.16f);
            PixelVFX.SpawnRingWave(endPos + Vector3.up * 1.0f, new Color(1f, 0.92f, 0.42f, 1f), 3.8f, 0.30f);
            SpawnDistinctSlashVisual((Vector2)mid, 3, dir);
            yield return null;
        }

        private void PerformChargedResonanceStrike()
        {
            _cooldownTimer = 0.26f;
            _comboStep = 0;

            float horiz = GameInput.Horizontal();
            if (Mathf.Abs(horiz) > 0.1f) _player.SetFacing(horiz > 0f ? 1 : -1);

            _player.TriggerAttackAnim(4);
            _player.ApplyForwardLunge(_player.FacingDirection * 5.8f, 0.09f);
            _player.ApplySquashStretch(1.24f, 0.82f);
            _player.FlashStaffFlare(0.35f);
            _player.PlaySfx(bellFinisherSfx, 0.90f, 1.05f);
            _player.PlaySfx(attackSfx, 0.85f, 0.82f);

            Vector3 spawnPos = transform.position + new Vector3(_player.FacingDirection * 1.15f, 0.95f, 0f);
            CameraFollow.DirectionalShake(new Vector2(_player.FacingDirection, 0.1f), 0.28f, 0.15f);
            PixelVFX.SpawnRingWave(spawnPos, new Color(1f, 0.90f, 0.44f, 1f), 2.8f, 0.28f);
            PixelVFX.SpawnBurst(spawnPos, new Color(1f, 0.92f, 0.50f, 1f), 14, 5.6f, 0.28f, 2f, 1.05f);
            PixelVFX.SpawnLightFlash(spawnPos, new Color(1f, 0.88f, 0.42f, 1f), 3.4f, 5.8f, 0.22f);

            GameObject waveObj = new GameObject("ChargedResonanceWave");
            waveObj.transform.position = spawnPos;
            ChargedWaveProjectile wave = waveObj.AddComponent<ChargedWaveProjectile>();
            wave.Launch(_player.FacingDirection,
                chargedWaveSprite0 != null ? chargedWaveSprite0 : slashSprite0,
                chargedWaveSprite1 != null ? chargedWaveSprite1 : slashSprite1);
        }

        private void PerformAttack()
        {
            float horiz = GameInput.Horizontal();
            float vert = GameInput.Vertical();
            // Pogo mechanic removed in V9 — replaced with Hit-to-Reset Air Jump (Cloudstep) on ANY aerial hit!
            bool isDownPogo = false;
            bool isUpAttack = vert > 0.45f;

            if (!isDownPogo && !isUpAttack && Mathf.Abs(horiz) > 0.1f)
            {
                _player.SetFacing(horiz > 0f ? 1 : -1);
            }

            bool isDashLunge = !isDownPogo && !isUpAttack && _player.RecentlyDashed;
            int activeCombo = 1;
            int damage = 1;

            if (!isDownPogo && !isUpAttack)
            {
                if (isDashLunge)
                {
                    damage = 2;
                    _comboStep = 0;
                    _cooldownTimer = 0.22f;
                    _player.ApplyForwardLunge(_player.FacingDirection * 10.2f, 0.10f);
                    PixelVFX.SpawnAfterimage(_player.spriteRenderer, new Color(1f, 0.88f, 0.44f, 0.62f), 0.18f);
                }
                else
                {
                    _comboStep = (_comboStep % 3) + 1;
                    activeCombo = _comboStep;
                    _comboResetTimer = comboWindow;
                    damage = (activeCombo == 3) ? 2 : 1;
                    _cooldownTimer = (activeCombo == 3) ? finisherCooldown : attackCooldown;

                    // Dead Cells sticky forward combat lunge (keeps you glued in range for Combo 1 -> 2 -> 3!)
                    if (_player.IsGrounded)
                    {
                        float stepVel = activeCombo == 3 ? 6.4f : (activeCombo == 2 ? 4.4f : 3.4f);
                        _player.ApplyForwardLunge(_player.FacingDirection * stepVel, activeCombo == 3 ? 0.10f : 0.075f);
                    }
                }
            }
            else
            {
                _cooldownTimer = attackCooldown;
            }

            int animDirMode;
            if (isDownPogo) animDirMode = 2;
            else if (isUpAttack) animDirMode = 1;
            else if (isDashLunge) animDirMode = 5;
            else if (!_player.IsGrounded) animDirMode = 6;
            else if (activeCombo == 2) animDirMode = 3;
            else if (activeCombo == 3) animDirMode = 4;
            else animDirMode = 0;

            _player.TriggerAttackAnim(animDirMode);
            _player.ApplySquashStretch(animDirMode == 4 ? 1.18f : 1.09f, animDirMode == 4 ? 0.86f : 0.93f);

            bool isFinisher = !isDownPogo && !isUpAttack && (activeCombo == 3 || isDashLunge);
            HitWeight hitWeight = isFinisher ? HitWeight.Crit : (activeCombo == 2 ? HitWeight.Medium : HitWeight.Light);
            bool breaksGuard = isFinisher;
            bool isCritSwing = isFinisher;
            float pitch = isFinisher ? 0.84f : (activeCombo == 2 ? 1.15f : Random.Range(0.95f, 1.05f));
            _player.PlaySfx(attackSfx, isFinisher ? 0.90f : 0.74f, pitch);
            if (activeCombo == 3 && !isDownPogo && !isUpAttack)
            {
                _player.PlaySfx(bellFinisherSfx, 0.70f, 1.24f);
                _player.FlashStaffFlare(0.24f);
            }

            Vector2 localOffset;
            Vector2 boxSize;
            if (isDownPogo)
            {
                localOffset = new Vector2(0f, downOffset);
                boxSize = verticalBoxSize;
            }
            else if (isUpAttack)
            {
                localOffset = new Vector2(0f, upOffset);
                boxSize = verticalBoxSize;
            }
            else
            {
                float reachBoost = isDashLunge ? 0.55f : (activeCombo == 3 ? 0.34f : 0f);
                localOffset = new Vector2(_player.FacingDirection * (horizontalOffset + reachBoost), 0.92f);
                boxSize = isDashLunge
                    ? new Vector2(horizontalBoxSize.x * 1.50f, horizontalBoxSize.y * 1.08f)
                    : (activeCombo == 3
                        ? new Vector2(horizontalBoxSize.x * 1.38f, horizontalBoxSize.y * 1.40f)
                        : horizontalBoxSize);
            }

            Vector2 vfxCenter = (Vector2)transform.position + localOffset;
            SpawnDistinctSlashVisual(vfxCenter, animDirMode, _player.FacingDirection);
            if (activeCombo == 3 && !isDownPogo && !isUpAttack)
            {
                PixelVFX.SpawnRingWave(vfxCenter, new Color(1f, 0.86f, 0.38f, 0.95f), 2.8f, 0.24f);
                PixelVFX.SpawnSmokePuff(transform.position + new Vector3(_player.FacingDirection * 1.4f, 0.1f, 0f),
                    new Color(0.84f, 0.78f, 0.66f, 0.52f), 5, 2.4f, 0.30f, 0.4f, 1.3f, 0.5f);
            }

            // Launch multi-frame active hitbox sweep (0.075s) so hits sync with swing & fast enemies can't phase through!
            if (_activeSweep != null) StopCoroutine(_activeSweep);
            _activeSweep = StartCoroutine(ActiveHitboxSweep(
                localOffset, boxSize, _player.FacingDirection, damage,
                isDownPogo, isUpAttack, isFinisher, isCritSwing, breaksGuard, hitWeight, activeCombo));
        }

        private IEnumerator ActiveHitboxSweep(
            Vector2 localOffset, Vector2 boxSize, int swingDir, int damage,
            bool isDownPogo, bool isUpAttack, bool isFinisher, bool isCritSwing, bool breaksGuard,
            HitWeight hitWeight, int comboStep)
        {
            var hitRoots = new HashSet<GameObject>();
            bool cloudstepGranted = false;
            bool blockedHit = false;
            int queryMask = hitLayers | (1 << 0) | (1 << 9);

            // Brief 0.048s weighty Blasphemous anticipation before active cleave sweep
            yield return new WaitForSeconds(0.048f);

            float elapsed = 0f;
            const float sweepDuration = 0.095f;
            while (elapsed < sweepDuration)
            {
                if (_player.IsDashing || _player.IsDiveSlamming) break;

                Vector2 center = (Vector2)transform.position + localOffset;
                Collider2D[] hits = Physics2D.OverlapBoxAll(center, boxSize, 0f, queryMask);

                for (int i = 0; i < hits.Length; i++)
                {
                    Collider2D col = hits[i];
                    if (col == null) continue;
                    // Check direct child IPogoable sensors (Boss 1 Chime Orbs, Boss 2 Saw Gears, Boss 3 Sky Anchors, Censer Head)
                    // ANY aerial swing now activates Cloudstep Air-Jump Reset (no awkward S+X pogo required!)
                    IPogoable directPogo = col.GetComponent<IPogoable>();
                    if (directPogo != null && directPogo.CanBePogoed)
                    {
                        if (!_player.IsGrounded && !hitRoots.Contains(col.gameObject))
                        {
                            hitRoots.Add(col.gameObject);
                            directPogo.OnPogoed(col.ClosestPoint(center));
                            LastCloudstepPogoTime = Time.time;
                            _player.AddResonanceEnergy(16f);
                            if (!cloudstepGranted)
                            {
                                cloudstepGranted = true;
                                _player.GrantAirJump(true);
                            }
                        }
                        continue;
                    }

                    GameObject root = col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;
                    MonoBehaviour dmgComp = col.GetComponentInParent<IDamageable>() as MonoBehaviour;
                    if (dmgComp != null) root = dmgComp.gameObject;
                    if (root == gameObject || hitRoots.Contains(root)) continue;

                    IDamageable damageable = col.GetComponentInParent<IDamageable>();
                    if (damageable != null)
                    {
                        hitRoots.Add(root);
                        Vector3 contact = col.ClosestPoint(center);
                        HitResponse resp = damageable.ReceiveHit(new AttackHitInfo
                        {
                            damage = damage,
                            hitDir = swingDir,
                            isPogo = false,
                            isCrit = isCritSwing,
                            breaksGuard = breaksGuard,
                            isDiveSlam = false,
                            weight = hitWeight,
                            hitPoint = contact
                        });
                        if (resp != HitResponse.None)
                        {
                            if (resp == HitResponse.Blocked)
                            {
                                blockedHit = true;
                                _player.ApplyHorizontalRecoil(-swingDir * 5.6f, 0.10f);
                            }
                            else
                            {
                                _player.AddResonanceEnergy(isFinisher ? 26f : 18f);
                            }

                            // Hitting ANY enemy/boss mid-air grants 1 Cloudstep Air-Jump (press SPACE to jump again!)
                            bool isCombatTarget = !(damageable is BreakableProp) && !(damageable is TreasureChest);
                            if (!_player.IsGrounded && isCombatTarget && !cloudstepGranted)
                            {
                                cloudstepGranted = true;
                                LastCloudstepPogoTime = Time.time;
                                _player.GrantAirJump(true);
                            }
                        }
                        continue;
                    }

                    if (((1 << col.gameObject.layer) & hitLayers.value) == 0) continue;

                    BeetleEnemy beetle = col.GetComponentInParent<BeetleEnemy>();
                    if (beetle != null)
                    {
                        hitRoots.Add(root);
                        beetle.OnSideHit(swingDir);
                        CombatFeel.TriggerHitImpact(center, new Vector2(swingDir, 0.1f), hitWeight, isCritSwing, comboStep);
                        _player.AddResonanceEnergy(16f);
                        if (!_player.IsGrounded && !cloudstepGranted) { cloudstepGranted = true; _player.GrantAirJump(true); }
                        continue;
                    }

                    LanternMoth moth = col.GetComponentInParent<LanternMoth>();
                    if (moth != null)
                    {
                        hitRoots.Add(root);
                        moth.OnSideHit(swingDir);
                        CombatFeel.TriggerHitImpact(center, new Vector2(swingDir, 0.1f), hitWeight, isCritSwing, comboStep);
                        _player.AddResonanceEnergy(16f);
                        if (!_player.IsGrounded && !cloudstepGranted) { cloudstepGranted = true; _player.GrantAirJump(true); }
                        continue;
                    }

                    TrainingBellDummy dummy = col.GetComponentInParent<TrainingBellDummy>();
                    if (dummy != null)
                    {
                        hitRoots.Add(root);
                        dummy.OnStrike(swingDir, !_player.IsGrounded);
                        CombatFeel.TriggerHitImpact(center, new Vector2(swingDir, 0.1f), hitWeight, isCritSwing, comboStep);
                        if (!_player.IsGrounded && !cloudstepGranted) { cloudstepGranted = true; _player.GrantAirJump(true); }
                        continue;
                    }

                    ResonanceBell bell = col.GetComponentInParent<ResonanceBell>();
                    if (bell != null)
                    {
                        hitRoots.Add(root);
                        bell.Ring(swingDir);
                        if (!_player.IsGrounded && !cloudstepGranted) { cloudstepGranted = true; _player.GrantAirJump(true); }
                        continue;
                    }

                    DeflectableProjectile orb = col.GetComponentInParent<DeflectableProjectile>();
                    if (orb != null && !orb.IsDeflected)
                    {
                        hitRoots.Add(root);
                        Vector2 aimDir = isUpAttack ? Vector2.up : new Vector2(swingDir, 0.08f);
                        orb.Deflect(aimDir);
                        CombatFeel.TriggerPerfectParry(orb.transform.position);
                        if (!_player.IsGrounded && !cloudstepGranted) { cloudstepGranted = true; _player.GrantAirJump(true); }
                        continue;
                    }

                    IPogoable pogoable = col.GetComponentInParent<IPogoable>();
                    if (pogoable != null && !_player.IsGrounded && pogoable.CanBePogoed)
                    {
                        hitRoots.Add(root);
                        pogoable.OnPogoed(col.ClosestPoint(center));
                        LastCloudstepPogoTime = Time.time;
                        _player.AddResonanceEnergy(16f);
                        if (!cloudstepGranted) { cloudstepGranted = true; _player.GrantAirJump(true); }
                        continue;
                    }
                }

                if (blockedHit) break;

                elapsed += Time.deltaTime;
                yield return null;
            }

            _activeSweep = null;
        }

        private void SpawnDistinctSlashVisual(Vector2 pos, int animDirMode, int facing)
        {
            Sprite f0 = CombatFeel.SlashVfx0 != null ? CombatFeel.SlashVfx0 : slashSprite0;
            Sprite f1 = CombatFeel.SlashVfx1 != null ? CombatFeel.SlashVfx1 : (slashSprite1 != null ? slashSprite1 : f0);
            Sprite f2 = CombatFeel.SlashVfx2 != null ? CombatFeel.SlashVfx2 : (slashSprite2 != null ? slashSprite2 : f1);
            if (f0 == null) return;

            if (_unlitSlashMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                _unlitSlashMat = new Material(sh);
            }

            bool flipX = facing < 0;
            bool flipY = false;
            float rotZ = 0f;
            Vector3 scale = new Vector3(1.15f, 1.0f, 1f);
            Color tint = new Color(1f, 0.92f, 0.68f, 1f);
            float dur = 0.13f;

            switch (animDirMode)
            {
                case 0: // Combo 1: Wide heavy horizontal-angled cleave
                    rotZ = facing > 0 ? -12f : 12f;
                    scale = new Vector3(1.48f, 1.14f, 1f);
                    tint = new Color(1f, 0.94f, 0.72f, 1f);
                    dur = 0.12f;
                    break;
                case 3: // Combo 2: Rising reverse uppercut diagonal slash
                    rotZ = facing > 0 ? 28f : -28f;
                    flipY = true;
                    scale = new Vector3(1.22f, 0.96f, 1f);
                    tint = new Color(1f, 0.84f, 0.42f, 1f);
                    dur = 0.135f;
                    break;
                case 4: // Combo 3 Finisher: MASSIVE overhead golden-orange bell-cleave!
                    rotZ = facing > 0 ? -30f : 30f;
                    scale = new Vector3(1.62f, 1.48f, 1f);
                    tint = new Color(1f, 0.72f, 0.24f, 1f);
                    dur = 0.18f;
                    break;
                case 5: // Dash-Thrust: Piercing horizontal lance beam!
                    if (CombatFeel.LanceVfx != null) { f0 = CombatFeel.LanceVfx; f1 = CombatFeel.LanceVfx; f2 = CombatFeel.LanceVfx; }
                    rotZ = 0f;
                    scale = new Vector3(1.65f, 0.85f, 1f);
                    tint = new Color(1f, 0.88f, 0.36f, 1f);
                    dur = 0.15f;
                    break;
                case 6: // Air Slash: Wide sweeping crescent
                    rotZ = facing > 0 ? -18f : 18f;
                    scale = new Vector3(1.28f, 1.12f, 1f);
                    tint = new Color(1f, 0.92f, 0.58f, 1f);
                    dur = 0.14f;
                    break;
                case 1: // Up Slash
                    flipX = false;
                    rotZ = 90f;
                    scale = new Vector3(1.15f, 1.10f, 1f);
                    break;
                case 2: // Down Pogo Slash
                    flipX = false;
                    rotZ = -90f;
                    scale = new Vector3(1.22f, 1.12f, 1f);
                    tint = new Color(1f, 0.95f, 0.50f, 1f);
                    break;
            }

            GameObject slashObj = new GameObject("StaffSlashVFX");
            slashObj.transform.position = new Vector3(pos.x, pos.y, 0f);
            slashObj.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
            slashObj.transform.localScale = scale;

            SpriteRenderer sr = slashObj.AddComponent<SpriteRenderer>();
            sr.sprite = f0;
            sr.flipX = flipX;
            sr.flipY = flipY;
            sr.material = _unlitSlashMat;
            sr.color = tint;
            sr.sortingOrder = 22;

            PixelVFX.SpawnLightFlash(pos, animDirMode == 4 ? new Color(1f, 0.68f, 0.24f, 1f) : new Color(1f, 0.84f, 0.42f, 1f),
                animDirMode == 4 ? 2.6f : 1.5f, animDirMode == 4 ? 4.4f : 3.0f, 0.13f);

            var anim = slashObj.AddComponent<SlashVfxRunner>();
            anim.Init(f0, f1, f2, dur, scale);
        }
    }

    public class SlashVfxRunner : MonoBehaviour
    {
        private Sprite _f0;
        private Sprite _f1;
        private Sprite _f2;
        private float _duration;
        private Vector3 _baseScale;
        private float _age;
        private SpriteRenderer _sr;

        public void Init(Sprite f0, Sprite f1, Sprite f2, float duration, Vector3 baseScale)
        {
            _f0 = f0;
            _f1 = f1;
            _f2 = f2;
            _duration = Mathf.Max(0.05f, duration);
            _baseScale = baseScale;
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            // Run on UNSCALED time so blazing slash smears stay electric DURING hit-stop!
            _age += Time.unscaledDeltaTime;
            if (_age >= _duration)
            {
                Destroy(gameObject);
                return;
            }
            if (_sr != null)
            {
                float u = _age / _duration;
                _sr.sprite = u < 0.34f ? _f0 : (u < 0.68f ? _f1 : _f2);
                float grow = Mathf.Lerp(0.88f, 1.16f, 1f - Mathf.Pow(1f - u, 2f));
                transform.localScale = _baseScale * grow;
                Color c = _sr.color;
                c.a = 1f - u * 0.65f;
                _sr.color = c;
            }
        }
    }
}
