using UnityEngine;
using RoadforHead.Core;

namespace RoadforHead.Player
{
    /// <summary>
    /// Fluid secondary animation & Blasphemous visual polish for the Traveler (V9 Overhaul):
    /// - Gravity-draped penitent crimson scarf: hangs naturally downward along the back when idle,
    ///   and billows organically backward ONLY when running, jumping, or dodging!
    /// - Smooth breathing cadence + rhythmic stride bob + forward sprint lean so movement never feels stiff!
    /// - Diegetic golden Cloudstep Air-Jump Halo beneath the player's boots whenever an aerial hit refreshes SPACE!
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerVisualPolish : MonoBehaviour
    {
        public Color scarfColorStart = new Color(0.68f, 0.12f, 0.16f, 0.94f);
        public Color scarfColorEnd = new Color(0.36f, 0.05f, 0.08f, 0.72f);

        private PlayerController _player;
        private Rigidbody2D _rb;
        private LineRenderer _scarf;
        private SpriteRenderer _cloudstepHalo;
        private readonly Vector3[] _scarfPts = new Vector3[7];
        private Vector3 _baseSpriteLocalPos;
        private float _stepDustTimer;
        private bool _wasGrounded = true;
        private float _peakFallSpeed;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _rb = GetComponent<Rigidbody2D>();
            if (_player != null && _player.spriteRenderer != null)
                _baseSpriteLocalPos = _player.spriteRenderer.transform.localPosition;
            BuildScarfRibbon();
            BuildCloudstepHalo();
        }

        private void BuildScarfRibbon()
        {
            GameObject go = new GameObject("PenitentCrimsonScarf");
            go.transform.SetParent(transform, false);
            _scarf = go.AddComponent<LineRenderer>();
            _scarf.positionCount = _scarfPts.Length;
            _scarf.useWorldSpace = true;
            _scarf.startWidth = 0.15f;
            _scarf.endWidth = 0.04f;
            _scarf.numCapVertices = 3;
            _scarf.sortingOrder = 9; // Behind player sprite (sortingOrder 10)
            _scarf.sharedMaterial = PixelVFX.GetUnlitMaterial();
            _scarf.startColor = scarfColorStart;
            _scarf.endColor = scarfColorEnd;

            ResetScarfPoints();
        }

        private void BuildCloudstepHalo()
        {
            GameObject halo = new GameObject("CloudstepReadyHalo");
            halo.transform.SetParent(transform, false);
            halo.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            halo.transform.localScale = new Vector3(0.95f, 0.30f, 1f);
            _cloudstepHalo = halo.AddComponent<SpriteRenderer>();
            _cloudstepHalo.sprite = PixelVFX.GetRingSprite();
            _cloudstepHalo.material = PixelVFX.GetUnlitMaterial();
            _cloudstepHalo.color = new Color(1f, 0.90f, 0.44f, 0f);
            _cloudstepHalo.sortingOrder = 12;
        }

        private void ResetScarfPoints()
        {
            Vector3 anchor = GetScarfAnchor();
            for (int i = 0; i < _scarfPts.Length; i++)
                _scarfPts[i] = anchor + new Vector3(0f, -i * 0.11f, 0f);
            if (_scarf != null) _scarf.SetPositions(_scarfPts);
        }

        private Vector3 GetScarfAnchor()
        {
            int f = _player != null ? _player.FacingDirection : 1;
            return transform.position + new Vector3(-f * 0.12f, 1.34f, 0f);
        }

        private void LateUpdate()
        {
            if (_player == null) return;
            float dt = Time.deltaTime;
            int facing = _player.FacingDirection;
            float vx = _rb != null ? _rb.linearVelocity.x : 0f;
            float vy = _rb != null ? _rb.linearVelocity.y : 0f;
            float speed01 = Mathf.Clamp01(Mathf.Abs(vx) / 5.8f);

            // 1. Procedural scarf disabled (brand-new player_sheet.png already renders crisp animated crimson scarf!)
            if (_scarf != null) _scarf.enabled = false;
            if (false)
            {
                bool showScarf = _player.spriteRenderer != null && _player.spriteRenderer.enabled && !_player.IsRolling;
                _scarf.enabled = showScarf;
                if (showScarf)
                {
                    Vector3 anchor = GetScarfAnchor();
                    if (Vector3.Distance(_scarfPts[0], anchor) > 3.5f)
                        ResetScarfPoints();

                    _scarfPts[0] = anchor;
                    float segLen = 0.125f;
                    // Idle: hang naturally down along the back with gentle breeze; Moving: trail dynamically behind velocity!
                    float moveTrailX = speed01 > 0.08f
                        ? -Mathf.Sign(vx) * Mathf.Lerp(0.03f, segLen * 0.92f, speed01)
                        : -facing * 0.025f;
                    float airLiftY = Mathf.Clamp(-vy * 0.015f, -0.06f, 0.10f);

                    for (int i = 1; i < _scarfPts.Length; i++)
                    {
                        float swayFreq = Mathf.Lerp(2.4f, 10.5f, speed01);
                        float swayAmp = Mathf.Lerp(0.018f, 0.048f, speed01);
                        float wave = Mathf.Sin(Time.time * swayFreq - i * 0.72f) * swayAmp;

                        float targetDx = moveTrailX + wave * (1f - speed01 * 0.5f);
                        float targetDy = Mathf.Lerp(-segLen * 0.88f, -0.018f + wave * 0.85f, speed01) + airLiftY * (i * 0.16f);

                        Vector3 desired = _scarfPts[i - 1] + new Vector3(targetDx, targetDy, 0f);
                        _scarfPts[i] = Vector3.Lerp(_scarfPts[i], desired, Mathf.Clamp01(dt * 18f));
                        Vector3 diff = _scarfPts[i] - _scarfPts[i - 1];
                        if (diff.magnitude > segLen) _scarfPts[i] = _scarfPts[i - 1] + diff.normalized * segLen;
                    }
                    _scarf.SetPositions(_scarfPts);
                }
            }

            // 2. Fluid breathing + stride vertical bob on visual sprite (eliminates stiff "log" posture!)
            if (_player.spriteRenderer != null && _rb != null)
            {
                Transform vis = _player.spriteRenderer.transform;
                float bobY = 0f;
                if (_player.IsGrounded && !_player.IsDashing && !_player.IsRolling)
                {
                    if (speed01 > 0.15f)
                        bobY = Mathf.Abs(Mathf.Sin(Time.time * 12.5f)) * 0.055f * speed01;
                    else
                        bobY = Mathf.Sin(Time.time * 2.8f) * 0.022f;
                }
                vis.localPosition = Vector3.Lerp(vis.localPosition, _baseSpriteLocalPos + new Vector3(0f, bobY, 0f), Mathf.Clamp01(dt * 18f));
            }

            // 3. Diegetic golden Cloudstep Air-Jump Ready Halo under boots!
            if (_cloudstepHalo != null)
            {
                bool ready = _player.HasCloudstepJump && !_player.IsGrounded;
                float targetA = ready ? (0.72f + 0.22f * Mathf.Sin(Time.time * 14f)) : 0f;
                Color c = _cloudstepHalo.color;
                c.a = Mathf.MoveTowards(c.a, targetA, dt * 8f);
                _cloudstepHalo.color = c;
                if (ready)
                {
                    float pulse = 0.92f + 0.12f * Mathf.Sin(Time.time * 12f);
                    _cloudstepHalo.transform.localScale = new Vector3(1.05f * pulse, 0.32f * pulse, 1f);
                }
            }

            // 4. Rhythmic run footstep dust puffs & heavy landing puff!
            if (_rb != null)
            {
                bool grounded = _player.IsGrounded;
                if (!grounded)
                {
                    _peakFallSpeed = Mathf.Min(_peakFallSpeed, _rb.linearVelocity.y);
                }
                else if (!_wasGrounded)
                {
                    if (_peakFallSpeed < -9.5f)
                        PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.08f, new Color(0.76f, 0.72f, 0.66f, 0.55f), 4, 2.6f, 0.34f, 0.4f, 1.15f);
                    _peakFallSpeed = 0f;
                }
                _wasGrounded = grounded;

                if (grounded && Mathf.Abs(vx) > 2.8f)
                {
                    _stepDustTimer -= dt;
                    if (_stepDustTimer <= 0f)
                    {
                        _stepDustTimer = 0.24f;
                        PixelVFX.SpawnSmokePuff(transform.position + new Vector3(-facing * 0.22f, 0.06f, 0f),
                            new Color(0.72f, 0.68f, 0.62f, 0.42f), 1, 1.1f, 0.26f, 0.2f, 0.60f);
                    }
                }
            }
        }
    }
}
