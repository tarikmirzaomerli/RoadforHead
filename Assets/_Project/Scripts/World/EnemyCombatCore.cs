using System;
using System.Collections;
using UnityEngine;
using RoadforHead.Core;

namespace RoadforHead.World
{
    public struct AttackHitInfo
    {
        public int damage;
        public int hitDir;
        public bool isPogo;
        public bool isCrit;
        public bool breaksGuard;
        public bool isDiveSlam;
        public HitWeight weight;
        public Vector3 hitPoint;
        public string popupLabel;
    }

    public enum HitResponse
    {
        None,
        Damaged,
        Blocked,
        Killed
    }

    public interface IDamageable
    {
        HitResponse ReceiveHit(AttackHitInfo hit);
    }

    public interface IParryableAttacker
    {
        void OnParried(int playerFacingDir);
    }

    /// <summary>
    /// Shared Dead Cells / Hollow Knight combat juice component for EVERY enemy (v2):
    /// - Automatic VisualRoot child management so Hit-Stop Rattle & Squash/Stretch ALWAYS run cleanly without distorting colliders/HP bars!
    /// - Pure-white & golden silhouette impact flash + hitstun flinch timer for low-poise enemies
    /// - Fixed Stagger Bonus: ALWAYS adds +1 damage on staggered targets (even on heavy/crit swings!)
    /// - Grounded Knockback with Wall-Splat (+1 bonus dmg, WALL SPLAT! popup & stagger!)
    /// - Floating Damage / CRIT! / BACKSTAB! / WALL SPLAT! world popups
    /// - 0.32s Death Corpse Launch/Tumble/Shatter AFTER Hit-Stop (never vanishes into thin air during freeze-frame!)
    /// - Broadcasts OnEnemyKilledReward for Shovel Knight gem bursts & combo meter!
    /// </summary>
    public class EnemyCombatCore : MonoBehaviour
    {
        public static event Action<Vector3, int> OnEnemyKilledReward;
        public static event Action<int, bool> OnPlayerLandedHit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnEnemyKilledReward = null;
            OnPlayerLandedHit = null;
        }

        [Header("Core Stats")]
        public int maxHp = 4;
        public int gemReward = 35;
        public float hpBarHeight = 2.35f;
        public float alertHeight = 2.55f;
        public float bodyHalfWidth = 0.48f;
        public float knockbackResistance = 1.0f;
        public float hitstunDuration = 0.14f;
        public bool usesGroundedWallSplat = true;
        public LayerMask groundLayer;

        [Header("References")]
        public SpriteRenderer spriteRenderer;

        public int CurrentHp { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsStaggered => _staggerTimer > 0f;
        public bool IsHitStunned => _hitstunTimer > 0f;
        public float KnockbackVelX => _knockbackVelX;

        public event Action OnStaggerStarted;
        public event Action OnDied;

        private Material _origMat;
        private float _flashTimer;
        private bool _flashGold;
        private float _jitterTimer;
        private float _squashTimer;
        private float _staggerTimer;
        private float _hitstunTimer;
        private float _staggerStarTimer;
        private float _knockbackVelX;
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _visualBaseLocalPos;
        private Transform _visualTarget;

        // Diegetic World-Space HP Bar (with Dead Cells white trailing drain!)
        private GameObject _hpBarRoot;
        private Transform _hpFillTransform;
        private Transform _hpTrailTransform;
        private float _trailFraction = 1f;
        private float _hpBarVisibleTimer;
        private const float BarWidth = 1.15f;
        private const float BarHeight = 0.13f;

        private void Awake()
        {
            CurrentHp = maxHp;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            // Guarantee spriteRenderer lives on a dedicated child VisualRoot so Hit-Stop Rattle & Squash NEVER distort root colliders/HP bar!
            if (spriteRenderer != null && spriteRenderer.transform == transform)
            {
                GameObject vis = new GameObject("VisualRoot");
                vis.layer = gameObject.layer;
                vis.transform.SetParent(transform, false);
                SpriteRenderer childSr = vis.AddComponent<SpriteRenderer>();
                childSr.sprite = spriteRenderer.sprite;
                childSr.sharedMaterial = spriteRenderer.sharedMaterial;
                childSr.color = spriteRenderer.color;
                childSr.flipX = spriteRenderer.flipX;
                childSr.flipY = spriteRenderer.flipY;
                childSr.sortingLayerID = spriteRenderer.sortingLayerID;
                childSr.sortingOrder = spriteRenderer.sortingOrder;
                spriteRenderer.enabled = false;
                spriteRenderer = childSr;
            }

            if (spriteRenderer != null)
            {
                _origMat = spriteRenderer.sharedMaterial;
                _visualTarget = spriteRenderer.transform;
                _visualBaseLocalPos = _visualTarget.localPosition;
                _baseScale = _visualTarget.localScale;
            }
            else
            {
                _visualTarget = transform;
                _baseScale = transform.localScale;
            }

            if (groundLayer.value == 0)
            {
                int g = LayerMask.NameToLayer("Ground");
                groundLayer = g >= 0 ? (1 << g) : (1 << 9);
            }
        }

        public void InitHp(int hp, float barY = 2.35f, int gems = 35)
        {
            maxHp = Mathf.Max(1, hp);
            CurrentHp = maxHp;
            gemReward = gems;
            hpBarHeight = barY;
            alertHeight = barY + 0.24f;
            _trailFraction = 1f;
        }

        public void ShowTelegraphAlert(float duration = 0.42f)
        {
            CombatFeel.SpawnTelegraphAlert(transform, new Vector3(0f, alertHeight, 0f), duration);
        }

        public void ApplyStagger(float duration = 2.0f)
        {
            if (IsDead) return;
            _staggerTimer = Mathf.Max(_staggerTimer, duration);
            _flashTimer = 0.11f;
            _flashGold = true;
            _squashTimer = 1.0f;
            OnStaggerStarted?.Invoke();
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * (hpBarHeight * 0.55f),
                new Color(1f, 0.90f, 0.42f, 0.95f), 2.6f, 0.28f);
        }

        public HitResponse ApplyHit(AttackHitInfo hit, float minX = float.NegativeInfinity, float maxX = float.PositiveInfinity)
        {
            if (IsDead) return HitResponse.None;

            bool wasStaggered = IsStaggered;
            bool crit = hit.isCrit || wasStaggered;
            int finalDamage = Mathf.Max(1, hit.damage);
            if (wasStaggered)
            {
                // ALWAYS reward punishing staggered enemies (+1 bonus CRIT damage even on heavy strikes!)
                finalDamage += 1;
                _staggerTimer = Mathf.Min(_staggerTimer, 0.28f);
            }

            CurrentHp = Mathf.Max(0, CurrentHp - finalDamage);
            EntityFluidAnimator fluid = GetComponentInChildren<EntityFluidAnimator>();
            if (fluid != null) fluid.TriggerHitRecoil(hit.hitDir, crit || hit.weight >= HitWeight.Heavy);
            _flashTimer = crit ? 0.105f : 0.080f;
            _flashGold = crit;
            _jitterTimer = crit ? 0.115f : 0.080f;
            _squashTimer = crit ? 1.18f : 0.88f;
            if (hitstunDuration > 0f && !hit.isPogo)
                _hitstunTimer = Mathf.Max(_hitstunTimer, crit ? hitstunDuration * 1.45f : hitstunDuration);

            float kbForce = (hit.isDiveSlam ? 9.5f : (crit ? 8.4f : (hit.damage >= 2 ? 6.8f : 4.2f))) / Mathf.Max(0.35f, knockbackResistance);
            if (!hit.isPogo)
            {
                _knockbackVelX = hit.hitDir * kbForce;
            }

            if (hit.breaksGuard || hit.isDiveSlam)
            {
                if (!IsStaggered && CurrentHp > 0) ApplyStagger(hit.isDiveSlam ? 1.85f : 1.30f);
            }

            Vector3 fxPos = hit.hitPoint.sqrMagnitude > 0.01f ? hit.hitPoint : (transform.position + Vector3.up * 1.05f);
            bool killed = CurrentHp <= 0;
            HitWeight weight = killed ? HitWeight.Kill : (crit ? HitWeight.Crit : hit.weight);
            CombatFeel.TriggerHitImpact(fxPos, new Vector2(hit.hitDir, hit.isPogo ? -0.35f : 0.18f), weight, crit);

            // World-space floating damage / CRIT! / BACKSTAB! popup
            string label = !string.IsNullOrEmpty(hit.popupLabel)
                ? $"{hit.popupLabel} {finalDamage}"
                : (crit ? $"CRIT! {finalDamage}" : finalDamage.ToString());
            Color popColor = crit ? new Color(1f, 0.90f, 0.24f, 1f) : new Color(0.98f, 0.96f, 0.90f, 1f);
            CombatFeel.SpawnDamagePopup(transform.position + Vector3.up * (hpBarHeight * 0.72f), label, popColor, crit ? 1.18f : 0.92f, crit ? 3.1f : 2.5f);

            OnPlayerLandedHit?.Invoke(finalDamage, crit);
            ShowHpBar();

            if (killed)
            {
                TriggerDeath(hit.hitDir);
                return HitResponse.Killed;
            }
            return HitResponse.Damaged;
        }

        public void StepKnockback(float dt, float minX = float.NegativeInfinity, float maxX = float.PositiveInfinity)
        {
            if (Mathf.Abs(_knockbackVelX) <= 0.05f) return;

            float step = _knockbackVelX * dt;
            int dir = _knockbackVelX > 0f ? 1 : -1;

            if (usesGroundedWallSplat && Mathf.Abs(_knockbackVelX) > 4.0f)
            {
                RaycastHit2D wallHit = Physics2D.Raycast(transform.position + Vector3.up * 0.85f, Vector2.right * dir, bodyHalfWidth + Mathf.Abs(step) + 0.12f, groundLayer);
                if (wallHit.collider != null)
                {
                    _knockbackVelX = -dir * 2.2f;
                    if (!IsDead)
                    {
                        Vector3 splatPos = (Vector3)wallHit.point;
                        CombatFeel.TriggerHitImpact(splatPos, Vector2.left * dir, HitWeight.Heavy, true);
                        CombatFeel.SpawnDamagePopup(splatPos + Vector3.up * 0.6f, "WALL SPLAT! +1", new Color(1f, 0.72f, 0.26f, 1f), 1.10f, 3.0f);
                        PixelVFX.SpawnSmokePuff(splatPos, new Color(0.75f, 0.70f, 0.62f, 0.65f), 5, 2.4f, 0.36f, 0.35f, 1.25f);
                        CurrentHp = Mathf.Max(0, CurrentHp - 1);
                        ShowHpBar();
                        if (CurrentHp <= 0)
                        {
                            TriggerDeath(dir);
                        }
                        else
                        {
                            ApplyStagger(1.45f);
                        }
                    }
                    return;
                }
            }

            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x + step, minX, maxX);
            transform.position = pos;
            _knockbackVelX = Mathf.MoveTowards(_knockbackVelX, 0f, 22f * dt);
        }

        private void LateUpdate()
        {
            float udt = Time.unscaledDeltaTime;
            float dt = Time.deltaTime;

            // Keep hit-rattle running EVEN on death during the Hit-Stop freeze!
            if (_jitterTimer > 0f && _visualTarget != null)
            {
                _jitterTimer -= udt;
                if (_visualTarget != transform)
                {
                    float jx = _jitterTimer > 0f ? UnityEngine.Random.Range(-0.10f, 0.10f) : 0f;
                    float jy = _jitterTimer > 0f ? UnityEngine.Random.Range(-0.055f, 0.055f) : 0f;
                    _visualTarget.localPosition = _visualBaseLocalPos + new Vector3(jx, jy, 0f);
                }
            }

            if (IsDead) return;

            if (_flashTimer > 0f)
            {
                _flashTimer -= udt;
                if (spriteRenderer != null)
                {
                    Material flashMat = _flashGold ? CombatFeel.GetGoldFlashMaterial() : CombatFeel.GetWhiteFlashMaterial();
                    if (spriteRenderer.sharedMaterial != flashMat) spriteRenderer.sharedMaterial = flashMat;
                }
                if (_flashTimer <= 0f && spriteRenderer != null && _origMat != null)
                {
                    spriteRenderer.sharedMaterial = _origMat;
                }
            }

            if (_squashTimer > 0f && _visualTarget != null)
            {
                _squashTimer = Mathf.MoveTowards(_squashTimer, 0f, udt * 6.5f);
                float sx = 1f + _squashTimer * 0.24f;
                float sy = 1f - _squashTimer * 0.19f;
                _visualTarget.localScale = new Vector3(_baseScale.x * sx, _baseScale.y * sy, _baseScale.z);
            }
            else if (_visualTarget != null && _visualTarget != transform)
            {
                _visualTarget.localScale = _baseScale;
            }

            if (_hitstunTimer > 0f) _hitstunTimer -= dt;

            if (_staggerTimer > 0f)
            {
                _staggerTimer -= dt;
                _staggerStarTimer -= dt;
                if (_staggerStarTimer <= 0f)
                {
                    _staggerStarTimer = 0.20f;
                    Vector3 head = transform.position + new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), hpBarHeight - 0.15f, 0f);
                    PixelVFX.SpawnBurst(head, new Color(1f, 0.92f, 0.42f, 0.95f), 2, 1.5f, 0.26f, -0.5f, 0.72f);
                }
            }

            UpdateHpBar(dt);
        }

        private void TriggerDeath(int hitDir)
        {
            if (IsDead) return;
            IsDead = true;
            _jitterTimer = 0.12f;

            // Disable colliders immediately so dead enemy never blocks or damages player
            foreach (var col in GetComponentsInChildren<Collider2D>()) col.enabled = false;
            if (_hpBarRoot != null) Destroy(_hpBarRoot);

            // Lock pure-white flash silhouette DURING the killing-blow hit-stop (never vanish on frame 0!)
            if (spriteRenderer != null) spriteRenderer.sharedMaterial = CombatFeel.GetWhiteFlashMaterial();

            Vector3 c = transform.position + Vector3.up * (hpBarHeight * 0.48f);
            OnEnemyKilledReward?.Invoke(c, gemReward);
            OnDied?.Invoke();

            StartCoroutine(DeathCorpseRoutine(hitDir));
        }

        private IEnumerator DeathCorpseRoutine(int hitDir)
        {
            // Wait for hit-stop freeze to finish (scaled yield waits automatically until Time.timeScale resumes!)
            yield return null;
            if (spriteRenderer != null && _origMat != null)
            {
                spriteRenderer.sharedMaterial = _origMat;
            }

            // Dead Cells dramatic corpse launch, spin & ash shatter over 0.30s!
            Vector2 vel = new Vector2((hitDir != 0 ? hitDir : 1) * 8.2f, 5.4f);
            float spinSpeed = -(hitDir != 0 ? hitDir : 1) * 440f;
            float age = 0f;
            const float dur = 0.28f;
            while (age < dur)
            {
                float dt = Time.deltaTime;
                age += dt;
                vel.y -= 26f * dt;
                transform.position += (Vector3)(vel * dt);
                if (_visualTarget != null && _visualTarget != transform)
                {
                    _visualTarget.Rotate(0f, 0f, spinSpeed * dt);
                }
                if (spriteRenderer != null)
                {
                    float t = age / dur;
                    spriteRenderer.color = Color.Lerp(new Color(1f, 0.85f, 0.72f, 1f), new Color(0.25f, 0.16f, 0.24f, 0f), t);
                }
                yield return null;
            }

            Vector3 c = transform.position + Vector3.up * (hpBarHeight * 0.42f);
            PixelVFX.SpawnBloodSplatter(c, new Vector2(hitDir != 0 ? hitDir : 1, 0.35f), 28, true);
            PixelVFX.SpawnSmokePuff(c, new Color(0.28f, 0.06f, 0.10f, 0.86f), 8, 2.6f, 0.50f, 0.45f, 1.75f);
            PixelVFX.SpawnDirectionalBurst(c, new Vector2(hitDir, 0.45f), 60f, new Color(0.86f, 0.10f, 0.14f, 1f), 16, 6.2f, 0.42f, 12f, 1.18f);
            PixelVFX.SpawnRingWave(c, new Color(0.92f, 0.22f, 0.20f, 0.92f), 3.0f, 0.30f);

            gameObject.SetActive(false);
        }

        private void ShowHpBar()
        {
            _hpBarVisibleTimer = 4.5f;
            if (_hpBarRoot == null)
            {
                _hpBarRoot = new GameObject("EnemyHpBar");
                _hpBarRoot.transform.SetParent(transform, false);
                _hpBarRoot.transform.localPosition = new Vector3(-BarWidth * 0.5f, hpBarHeight, 0f);

                Sprite px = CombatFeel.GetBarPixelSprite();
                Material unlit = PixelVFX.GetUnlitMaterial();

                GameObject bg = new GameObject("Bg");
                bg.transform.SetParent(_hpBarRoot.transform, false);
                bg.transform.localPosition = new Vector3(-0.04f, 0f, 0f);
                bg.transform.localScale = new Vector3(BarWidth + 0.08f, BarHeight + 0.08f, 1f);
                SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
                bgSr.sprite = px; bgSr.material = unlit; bgSr.color = new Color(0.08f, 0.05f, 0.10f, 0.92f); bgSr.sortingOrder = 25;

                GameObject trail = new GameObject("Trail");
                trail.transform.SetParent(_hpBarRoot.transform, false);
                trail.transform.localScale = new Vector3(BarWidth, BarHeight, 1f);
                SpriteRenderer trSr = trail.AddComponent<SpriteRenderer>();
                trSr.sprite = px; trSr.material = unlit; trSr.color = new Color(1f, 0.92f, 0.58f, 0.96f); trSr.sortingOrder = 26;
                _hpTrailTransform = trail.transform;

                GameObject fill = new GameObject("Fill");
                fill.transform.SetParent(_hpBarRoot.transform, false);
                fill.transform.localScale = new Vector3(BarWidth, BarHeight, 1f);
                SpriteRenderer flSr = fill.AddComponent<SpriteRenderer>();
                flSr.sprite = px; flSr.material = unlit; flSr.color = new Color(0.92f, 0.22f, 0.24f, 1f); flSr.sortingOrder = 27;
                _hpFillTransform = fill.transform;
            }
            _hpBarRoot.SetActive(true);
            float frac = Mathf.Clamp01(CurrentHp / (float)Mathf.Max(1, maxHp));
            if (_hpFillTransform != null) _hpFillTransform.localScale = new Vector3(BarWidth * frac, BarHeight, 1f);
        }

        private void UpdateHpBar(float dt)
        {
            if (_hpBarRoot == null || !_hpBarRoot.activeSelf) return;
            float frac = Mathf.Clamp01(CurrentHp / (float)Mathf.Max(1, maxHp));
            _trailFraction = Mathf.MoveTowards(_trailFraction, frac, dt * 1.45f);
            if (_hpTrailTransform != null) _hpTrailTransform.localScale = new Vector3(BarWidth * _trailFraction, BarHeight, 1f);
            if (_hpFillTransform != null) _hpFillTransform.localScale = new Vector3(BarWidth * frac, BarHeight, 1f);

            float parentSignX = transform.lossyScale.x < 0f ? -1f : 1f;
            _hpBarRoot.transform.localScale = new Vector3(parentSignX, 1f, 1f);
            _hpBarRoot.transform.localPosition = new Vector3(-BarWidth * 0.5f * parentSignX, hpBarHeight, 0f);

            _hpBarVisibleTimer -= dt;
            if (_hpBarVisibleTimer <= 0f) _hpBarRoot.SetActive(false);
        }
    }
}
