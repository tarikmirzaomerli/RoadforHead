using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Act 1 Room 1.8 Mini-Boss: "Yosunlu Taş Muhafız" (Mossy Stone Guardian).
    /// Guards the Canyon Gate. Unleashes jumpable/pogoable ground shockwaves and purple deflectable orbs.
    /// Protected by an ancient crystal-stone shield shattered ONLY by deflected golden orbs OR arena ResonanceBell pulses!
    /// Defeating it unlocks the Canyon ResonanceGate!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class MossyStoneGuardian : MonoBehaviour, IResonanceReceiver, IDamageable
    {
        public Sprite idleSprite;
        public Sprite slashSprite;
        public Sprite kneelSprite;
        public Sprite shockwaveSprite;
        public Sprite orbShadow0;
        public Sprite orbShadow1;
        public Sprite orbGold0;
        public Sprite orbGold1;
        public SpriteRenderer spriteRenderer;
        public Light2D guardianLight;
        public ResonanceGate unlockGateOnDefeat;

        public AudioClip roarSfx;
        public AudioClip deflectSfx;
        public AudioClip defeatSfx;

        public int maxHp = 8;
        public float aggroRange = 17f;

        private PlayerController _player;
        private int _hp;
        private bool _shieldActive = true;
        private bool _kneeling;
        private bool _defeated;
        private float _kneelTimer;
        private float _attackCooldown = 1.6f;
        private float _flashTimer;
        private Coroutine _attackRoutine;

        private Material _origGuardianMat;

        private void Awake()
        {
            _hp = maxHp;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null) _origGuardianMat = spriteRenderer.sharedMaterial;
            if (guardianLight == null) guardianLight = GetComponentInChildren<Light2D>();
            if (roarSfx == null) roarSfx = RetroAudioGenerator.CreateBossRoarClip();
            if (deflectSfx == null) deflectSfx = RetroAudioGenerator.CreateDeflectClip();
            if (defeatSfx == null) defeatSfx = RetroAudioGenerator.CreateGateOpenClip();
        }

        public Vector3 GetReceiverPosition() => transform.position + Vector3.up * 1.8f;

        public void OnResonancePulse(Vector3 pulseOrigin, float pulseRadius)
        {
            if (_defeated || !_shieldActive) return;
            BreakShieldAndKneel(4.2f);
        }

        public void OnDeflectedOrbHit(Vector3 hitPos)
        {
            if (_defeated) return;
            _shieldActive = false;
            ApplyDamage(2, hitPos);
            if (!_defeated) BreakShieldAndKneel(3.4f);
        }

        public void OnChargedWaveHit(Vector3 hitPos)
        {
            if (_defeated) return;
            _shieldActive = false;
            ApplyDamage(3, hitPos);
            if (!_defeated) BreakShieldAndKneel(3.4f);
        }

        public HitResponse ReceiveHit(AttackHitInfo info)
        {
            if (_defeated) return HitResponse.None;
            if (_shieldActive && !info.breaksGuard && !info.isDiveSlam)
            {
                Vector3 c = transform.position + Vector3.up * 1.8f;
                CombatFeel.TriggerShieldClang(c, info.hitDir);
                PixelVFX.SpawnRingWave(c, new Color(0.65f, 0.95f, 0.72f, 0.85f), 2.2f, 0.25f);
                return HitResponse.Blocked;
            }
            if (_shieldActive && (info.breaksGuard || info.isDiveSlam))
            {
                BreakShieldAndKneel(3.2f);
            }
            int dmg = info.isPogo ? Mathf.Max(2, info.damage) : info.damage;
            ApplyDamage(dmg, info.hitPoint.sqrMagnitude > 0.01f ? info.hitPoint : transform.position + Vector3.up * 1.6f);
            return _defeated ? HitResponse.Killed : HitResponse.Damaged;
        }

        public void OnMeleeHit(int hitDir, bool isPogo, int damage = 1)
        {
            ReceiveHit(new AttackHitInfo
            {
                damage = damage,
                hitDir = hitDir,
                hitPoint = transform.position + Vector3.up * 1.6f,
                isPogo = isPogo,
                isCrit = isPogo || damage >= 2,
                breaksGuard = false,
                weight = isPogo ? HitWeight.Heavy : HitWeight.Medium
            });
        }

        private void BreakShieldAndKneel(float duration)
        {
            if (_attackRoutine != null) { StopCoroutine(_attackRoutine); _attackRoutine = null; }
            _shieldActive = false;
            _kneeling = true;
            _kneelTimer = duration;
            if (spriteRenderer != null && kneelSprite != null) spriteRenderer.sprite = kneelSprite;
            Vector3 c = transform.position + Vector3.up * 1.8f;
            HitStopManager.Trigger(0.07f);
            CameraFollow.DirectionalShake(Vector2.down, 0.25f, 0.16f);
            PixelVFX.SpawnRingWave(c, new Color(1f, 0.90f, 0.48f, 1f), 3.6f, 0.38f);
            PixelVFX.SpawnLightFlash(c, new Color(1f, 0.88f, 0.42f, 1f), 3.2f, 6.0f, 0.28f);
        }

        private void ApplyDamage(int dmg, Vector3 fxPos)
        {
            _hp = Mathf.Max(0, _hp - dmg);
            _flashTimer = 0.10f;
            if (spriteRenderer != null) spriteRenderer.sharedMaterial = CombatFeel.GetWhiteFlashMaterial();
            CombatFeel.TriggerHitImpact(fxPos, Vector2.right, _hp <= 0 ? HitWeight.Kill : (dmg >= 2 ? HitWeight.Crit : HitWeight.Heavy), dmg >= 2);
            if (_hp <= 0) Defeat();
        }

        private void Update()
        {
            if (_defeated) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_player == null || !_player.ControlsEnabled) return;

            float dt = Time.deltaTime;
            // Living stone breathing & heavy poise motion (never a frozen statue!)
            if (!_kneeling && _attackRoutine == null)
            {
                float breath = Mathf.Sin(Time.time * 2.6f) * 0.03f;
                transform.localScale = new Vector3(1f - breath * 0.6f, 1f + breath, 1f);
            }
            else if (_kneeling)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, new Vector3(1.06f, 0.92f, 1f), dt * 8f);
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.unscaledDeltaTime;
                if (_flashTimer <= 0f && spriteRenderer != null && _origGuardianMat != null)
                    spriteRenderer.sharedMaterial = _origGuardianMat;
            }
            else if (spriteRenderer != null)
            {
                spriteRenderer.color = _shieldActive ? new Color(0.84f, 1f, 0.88f, 1f) : Color.white;
            }

            if (_kneeling)
            {
                _kneelTimer -= dt;
                if (_kneelTimer <= 0f)
                {
                    _kneeling = false;
                    _shieldActive = true;
                    if (spriteRenderer != null && idleSprite != null) spriteRenderer.sprite = idleSprite;
                    _attackCooldown = 1.0f;
                }
                return;
            }

            if (Vector2.Distance(_player.transform.position, transform.position) > aggroRange) return;

            if (spriteRenderer != null && _attackRoutine == null)
            {
                spriteRenderer.flipX = _player.transform.position.x < transform.position.x;
            }

            if (_attackRoutine == null)
            {
                _attackCooldown -= dt;
                if (_attackCooldown <= 0f)
                {
                    _attackRoutine = StartCoroutine(Random.value < 0.52f ? GroundSlamWave() : FireOrbVolley());
                }
            }
        }

        private IEnumerator GroundSlamWave()
        {
            if (spriteRenderer != null && slashSprite != null) spriteRenderer.sprite = slashSprite;
            float dirX = _player != null && _player.transform.position.x < transform.position.x ? -1f : 1f;
            if (spriteRenderer != null) spriteRenderer.flipX = dirX < 0f;

            // Clear visual telegraph flash + Dead Cells '!' alert before slam!
            CombatFeel.SpawnTelegraphAlert(transform, new Vector3(0f, 3.3f, 0f), 0.48f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 1.9f, new Color(0.76f, 0.96f, 0.62f, 0.9f), 2.4f, 0.35f);
            yield return new WaitForSeconds(0.50f);
            if (_kneeling || _defeated) { _attackRoutine = null; yield break; }

            CameraFollow.DirectionalShake(Vector2.down, 0.24f, 0.16f);
            GameObject swObj = new GameObject("GuardianShockwave");
            swObj.transform.position = new Vector3(transform.position.x + dirX * 1.2f, transform.position.y + 0.12f, 0f);
            BossShockwave sw = swObj.AddComponent<BossShockwave>();
            sw.Launch(dirX, 9.2f, shockwaveSprite);

            yield return new WaitForSeconds(0.45f);
            if (spriteRenderer != null && idleSprite != null && !_kneeling) spriteRenderer.sprite = idleSprite;
            _attackCooldown = 1.95f;
            _attackRoutine = null;
        }

        private IEnumerator FireOrbVolley()
        {
            if (spriteRenderer != null && slashSprite != null) spriteRenderer.sprite = slashSprite;
            Vector3 origin = transform.position + Vector3.up * 2.1f;
            PixelVFX.SpawnBurst(origin, new Color(0.78f, 0.42f, 1f, 0.95f), 7, 2.5f, 0.32f, 0f, 0.9f);
            yield return new WaitForSeconds(0.48f);
            if (_kneeling || _defeated) { _attackRoutine = null; yield break; }

            Vector2 toP = _player != null
                ? ((Vector2)_player.transform.position + Vector2.up * 0.95f - (Vector2)origin).normalized
                : Vector2.left;

            GameObject orbObj = new GameObject("GuardianOrb");
            orbObj.transform.position = origin;
            DeflectableProjectile orb = orbObj.AddComponent<DeflectableProjectile>();
            orb.Launch(toP, 7.6f, gameObject, orbShadow0, orbShadow1, orbGold0, orbGold1, deflectSfx);

            yield return new WaitForSeconds(0.45f);
            if (spriteRenderer != null && idleSprite != null && !_kneeling) spriteRenderer.sprite = idleSprite;
            _attackCooldown = 2.0f;
            _attackRoutine = null;
        }

        private void Defeat()
        {
            _defeated = true;
            if (_attackRoutine != null) { StopCoroutine(_attackRoutine); _attackRoutine = null; }
            Vector3 c = transform.position + Vector3.up * 1.9f;
            if (defeatSfx != null) AudioSource.PlayClipAtPoint(defeatSfx, c, 0.95f);
            HitStopManager.Trigger(0.09f);
            CameraFollow.Shake(0.32f, 0.35f);
            PixelVFX.SpawnRingWave(c, new Color(1f, 0.92f, 0.52f, 1f), 5.2f, 0.52f);
            PixelVFX.SpawnBurst(c, new Color(0.75f, 0.88f, 0.65f, 1f), 20, 6.0f, 0.60f, 8f, 1.15f);
            PixelVFX.SpawnLightFlash(c, new Color(1f, 0.90f, 0.48f, 1f), 4.0f, 8.0f, 0.42f);

            if (unlockGateOnDefeat != null) unlockGateOnDefeat.ForceOpen();
            TreasureManager.SpawnGemFountain(c, 220);
            gameObject.SetActive(false);
        }
    }
}
