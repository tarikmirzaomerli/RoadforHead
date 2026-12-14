using UnityEngine;
using RoadforHead.Core;
using RoadforHead.World;

namespace RoadforHead.Player
{
    /// <summary>
    /// Upgraded Signature Gimmick: Echo Tether (Yankı İpi) with rotating golden diegetic reticle,
    /// 0.08s slingshot wind-up focus (zoom-in + beam tension), directional slingshot launch boost,
    /// and expanding Bell Resonance Wave activation of IResonanceReceiver mechanisms!
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class EchoTether : MonoBehaviour
    {
        [Header("Tether & Slingshot Tuning")]
        public float tetherRange = 10.4f;
        public float coyoteTetherBuffer = 0.10f;
        public float windupFocusDuration = 0.07f;
        public float pullSpeed = 25.0f;
        public float arrivalDistance = 0.80f;
        public float maxPullDuration = 0.55f;
        public float tetherCooldown = 0.22f;
        public float launchUpVelocity = 13.4f;
        public float launchForwardVelocity = 8.2f;
        public float slingshotBoost = 4.5f;

        [Header("Layers")]
        public LayerMask resonanceLayer;

        [Header("Visuals & Audio")]
        public LineRenderer tetherLine;
        public Sprite reticleSprite;
        public AudioClip tetherSfx;

        private PlayerController _player;
        private ResonanceBell _highlightedBell;
        private ResonanceBell _activeTarget;
        private Vector3 _pullDir;
        private float _windupTimer;
        private bool _inWindup;
        private float _pullTimer;
        private float _cooldownTimer;
        private float _coyoteTetherTimer;
        private float _afterimageTimer;

        public void UpgradeRange(float multiplier)
        {
            tetherRange = Mathf.Clamp(tetherRange * multiplier, 10f, 20f);
        }
        private GameObject _reticleObj;
        private SpriteRenderer _reticleSr;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();

            if (resonanceLayer.value == 0)
            {
                int resIdx = LayerMask.NameToLayer("Resonance");
                resonanceLayer = resIdx >= 0 ? (1 << resIdx) : (1 << 10);
            }

            if (tetherSfx == null) tetherSfx = RetroAudioGenerator.CreateTetherClip();

            EnsureLineRenderer();
            EnsureReticle();
        }

        private void EnsureLineRenderer()
        {
            if (tetherLine == null)
            {
                tetherLine = GetComponent<LineRenderer>();
                if (tetherLine == null)
                {
                    tetherLine = gameObject.AddComponent<LineRenderer>();
                }
            }

            tetherLine.positionCount = 14;
            tetherLine.startWidth = 0.14f;
            tetherLine.endWidth = 0.08f;
            tetherLine.useWorldSpace = true;
            tetherLine.sortingOrder = 21;
            tetherLine.textureMode = LineTextureMode.Tile;
            tetherLine.numCapVertices = 4;

            Texture2D pixelLineTex = new Texture2D(16, 4, TextureFormat.RGBA32, false);
            pixelLineTex.filterMode = FilterMode.Bilinear;
            pixelLineTex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 4; y++)
            {
                float edge = (y == 0 || y == 3) ? 0.35f : 1.0f;
                for (int x = 0; x < 16; x++)
                {
                    float pulse = 0.72f + 0.28f * Mathf.Sin(x * Mathf.PI * 0.25f);
                    Color c = new Color(1f, Mathf.Lerp(0.80f, 0.98f, pulse), Mathf.Lerp(0.32f, 0.78f, pulse), edge);
                    pixelLineTex.SetPixel(x, y, c);
                }
            }
            pixelLineTex.Apply();

            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            Material mat = new Material(sh);
            mat.mainTexture = pixelLineTex;
            tetherLine.material = mat;
            tetherLine.startColor = new Color(1f, 0.95f, 0.58f, 1f);
            tetherLine.endColor = new Color(1f, 0.80f, 0.28f, 1f);
            tetherLine.enabled = false;
        }

        private void EnsureReticle()
        {
            _reticleObj = new GameObject("TetherTargetReticle");
            _reticleSr = _reticleObj.AddComponent<SpriteRenderer>();
            _reticleSr.sprite = reticleSprite != null ? reticleSprite : CreateFallbackReticleSprite();

            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _reticleSr.material = new Material(sh);
            _reticleSr.color = new Color(1f, 0.94f, 0.52f, 0.95f);
            _reticleSr.sortingOrder = 24;
            _reticleObj.SetActive(false);
        }

        private Sprite CreateFallbackReticleSprite()
        {
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color clear = new Color(0, 0, 0, 0);
            Color gold = new Color(1f, 0.92f, 0.45f, 1f);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    int dx = Mathf.Abs(x - 7);
                    int dy = Mathf.Abs(y - 7);
                    bool ring = (dx + dy == 6) || (dx + dy == 7 && (dx == 0 || dy == 0));
                    tex.SetPixel(x, y, ring ? gold : clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }

        private void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;

            if (!_player.ControlsEnabled)
            {
                if (_reticleObj != null) _reticleObj.SetActive(false);
                if (tetherLine != null) tetherLine.enabled = false;
                return;
            }

            if (_player.IsTethering && _activeTarget != null)
            {
                UpdateActiveTether();
                return;
            }

            UpdateTargetHighlight();

            if (GameInput.TetherDown())
            {
                _coyoteTetherTimer = coyoteTetherBuffer;
            }
            else if (_coyoteTetherTimer > 0f)
            {
                _coyoteTetherTimer -= Time.deltaTime;
            }

            if (_coyoteTetherTimer > 0f && _cooldownTimer <= 0f && _highlightedBell != null)
            {
                _coyoteTetherTimer = 0f;
                BeginTether(_highlightedBell);
            }
        }

        private void UpdateTargetHighlight()
        {
            _highlightedBell = FindBestResonanceTarget();

            if (_highlightedBell != null && _reticleObj != null)
            {
                _reticleObj.SetActive(true);
                _reticleObj.transform.position = _highlightedBell.GetAnchorPosition();
                float pulse = 1.05f + 0.14f * Mathf.Sin(Time.time * 8.5f);
                _reticleObj.transform.localScale = Vector3.one * pulse;
                // Crisp diegetic rotating golden target ring!
                _reticleObj.transform.Rotate(0f, 0f, -95f * Time.deltaTime);
            }
            else if (_reticleObj != null)
            {
                _reticleObj.SetActive(false);
            }
        }

        private ResonanceBell FindBestResonanceTarget()
        {
            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.75f;
            Collider2D[] cols = Physics2D.OverlapCircleAll(origin, tetherRange, resonanceLayer);
            ResonanceBell best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < cols.Length; i++)
            {
                ResonanceBell bell = cols[i].GetComponentInParent<ResonanceBell>();
                if (bell == null || !bell.CanBeTargeted) continue;

                Vector2 toBell = (Vector2)bell.GetAnchorPosition() - origin;
                float dist = toBell.magnitude;
                if (dist < 0.85f || dist > tetherRange) continue;

                float facingBonus = (Mathf.Sign(toBell.x) == _player.FacingDirection) ? -1.6f : 0f;
                float score = dist + facingBonus;

                if (score < bestScore)
                {
                    bestScore = score;
                    best = bell;
                }
            }
            return best;
        }

        private void BeginTether(ResonanceBell target)
        {
            _activeTarget = target;
            _inWindup = true;
            _windupTimer = windupFocusDuration;
            _pullTimer = 0f;
            _afterimageTimer = 0f;

            Vector3 anchor = _activeTarget.GetAnchorPosition();
            Vector3 playerCenter = transform.position + Vector3.up * 0.8f;
            _pullDir = (anchor - playerCenter).normalized;

            if (Mathf.Abs(_pullDir.x) > 0.1f)
            {
                _player.SetFacing(_pullDir.x > 0f ? 1 : -1);
            }

            // 0.08s focus wind-up: tether locks taut, subtle camera zoom-in, bell chimes & broadcasts Resonance Wave!
            _activeTarget.Ring(_player.FacingDirection);
            _player.PlaySfx(tetherSfx, 0.76f, 1.02f);
            _player.SetTetherVelocity(Vector2.zero);
            _player.ApplySquashStretch(1.16f, 0.86f);

            CameraFollow.Shake(0.11f, 0.10f);

            tetherLine.enabled = true;
            tetherLine.startWidth = 0.09f;
            tetherLine.endWidth = 0.07f;
            UpdateLinePositions(0.25f);

            if (_reticleObj != null) _reticleObj.SetActive(false);

            PixelVFX.SpawnBurst(anchor, new Color(1f, 0.94f, 0.52f, 1f), 11, 4.6f, 0.32f, 2f, 1.05f);
            PixelVFX.SpawnLightFlash(anchor, new Color(1f, 0.86f, 0.36f, 1f), 2.8f, 4.4f, 0.22f);
            PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.65f, new Color(0.95f, 0.85f, 0.58f, 0.42f), 4, 1.6f, 0.35f, 0.45f, 1.25f);
        }

        private void UpdateActiveTether()
        {
            Vector3 anchor = _activeTarget.GetAnchorPosition();
            Vector3 playerCenter = transform.position + Vector3.up * 0.8f;
            Vector3 toAnchor = anchor - playerCenter;
            float dist = toAnchor.magnitude;

            if (_inWindup)
            {
                _windupTimer -= Time.deltaTime;
                float u = 1f - Mathf.Clamp01(_windupTimer / Mathf.Max(0.01f, windupFocusDuration));
                tetherLine.startWidth = Mathf.Lerp(0.08f, 0.18f, u);
                tetherLine.endWidth = Mathf.Lerp(0.06f, 0.13f, u);
                UpdateLinePositions(Mathf.Lerp(0.45f, 1f, u));
                _player.SetTetherVelocity(Vector2.zero);

                if (_windupTimer <= 0f)
                {
                    _inWindup = false;
                    _pullDir = toAnchor.normalized;
                    _player.SetTetherVelocity(_pullDir * pullSpeed);
                    _player.ApplySquashStretch(1.24f, 0.80f);
                }
                return;
            }

            _pullTimer += Time.deltaTime;
            _afterimageTimer -= Time.deltaTime;

            if (dist > 0.05f)
            {
                _pullDir = toAnchor.normalized;
                _player.SetTetherVelocity(_pullDir * pullSpeed);
            }

            UpdateLinePositions(1f);

            if (_afterimageTimer <= 0f)
            {
                _afterimageTimer = 0.036f;
                PixelVFX.SpawnAfterimage(_player.spriteRenderer, new Color(1f, 0.92f, 0.48f, 0.58f), 0.18f);
            }

            bool arrived = dist <= arrivalDistance;
            bool timedOut = _pullTimer >= maxPullDuration;
            bool manualRelease = _pullTimer > 0.08f && GameInput.JumpDown();

            if (arrived || timedOut || manualRelease)
            {
                FinishTetherSlingshot();
            }
        }

        private void FinishTetherSlingshot()
        {
            float inputX = GameInput.Horizontal();
            float inputY = GameInput.Vertical();

            float forwardDir = Mathf.Abs(inputX) > 0.1f
                ? Mathf.Sign(inputX)
                : (Mathf.Abs(_pullDir.x) > 0.15f ? Mathf.Sign(_pullDir.x) : _player.FacingDirection);

            Vector2 launchVel = new Vector2(forwardDir * launchForwardVelocity, launchUpVelocity);

            // Slingshot directional boost if player holds direction keys at release!
            Vector2 heldDir = new Vector2(inputX, inputY);
            if (heldDir.sqrMagnitude > 0.05f)
            {
                Vector2 normDir = heldDir.normalized;
                launchVel += new Vector2(normDir.x * slingshotBoost, Mathf.Max(0f, normDir.y) * (slingshotBoost * 0.72f));
            }

            // SwingingBell Pendulum 2x Momentum Boost in the bell's swing direction!
            SwingingBell swingBell = _activeTarget as SwingingBell;
            if (swingBell != null)
            {
                Vector2 swingVel = swingBell.GetSwingVelocityBoost();
                launchVel += swingVel;
            }

            _player.EndTetherLaunch(launchVel);

            Vector3 burstPos = _activeTarget != null ? _activeTarget.GetAnchorPosition() : transform.position + Vector3.up * 0.75f;
            PixelVFX.SpawnRingWave(burstPos, new Color(1f, 0.95f, 0.55f, 1f), 3.0f, 0.36f);
            PixelVFX.SpawnBurst(burstPos, new Color(1f, 0.90f, 0.44f, 1f), 12, 5.0f, 0.32f, 2f, 1.05f);
            PixelVFX.SpawnLightFlash(burstPos, new Color(1f, 0.88f, 0.42f, 1f), 3.2f, 5.2f, 0.24f);
            CameraFollow.Shake(0.14f, 0.12f);

            tetherLine.enabled = false;
            _activeTarget = null;
            _cooldownTimer = tetherCooldown;
        }

        private void UpdateLinePositions(float extendFrac)
        {
            if (tetherLine == null || _activeTarget == null) return;
            Vector3 staffOrigin = transform.position + new Vector3(_player.FacingDirection * 0.42f, 0.95f, 0f);
            Vector3 anchor = _activeTarget.GetAnchorPosition();
            Vector3 endPos = Vector3.Lerp(staffOrigin, anchor, extendFrac);
            Vector3 dir = (endPos - staffOrigin);
            Vector3 perp = dir.sqrMagnitude > 0.001f ? new Vector3(-dir.y, dir.x, 0f).normalized : Vector3.up;

            int count = tetherLine.positionCount;
            float waveAmp = _inWindup ? 0.14f : 0.05f;
            float timePhase = Time.time * 42f;
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)(count - 1);
                Vector3 pt = Vector3.Lerp(staffOrigin, endPos, u);
                float env = Mathf.Sin(u * Mathf.PI);
                float ripple = Mathf.Sin(u * 14f - timePhase) * waveAmp * env;
                tetherLine.SetPosition(i, pt + perp * ripple);
            }
        }
    }
}
