using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RoadforHead.Core
{
    /// <summary>
    /// Smooth damping 2D camera controller with true facing look-ahead, room bounds,
    /// full-power directional screen punch, smooth ortho zoom pulses (zero PixelPerfectCamera refRes stutter!),
    /// and Reload-Domain-disabled static reset.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        [Header("Target")]
        public Transform target;
        public Vector2 offset = new Vector2(0f, 1.45f);
        public float smoothTime = 0.14f;
        public float lookAheadDistance = 0.85f;
        public float lookAheadSmooth = 5.0f;

        [Header("Room Bounds")]
        public bool useBounds = true;
        public Vector2 minBounds = new Vector2(-4f, 2.3f);
        public Vector2 maxBounds = new Vector2(83f, 12.2f);

        [Header("Pixel Perfect Zoom")]
        public PixelPerfectCamera pixelPerfectCamera;
        public int baseRefWidth = 1280;
        public int baseRefHeight = 720;
        public float defaultOrthoSize = 8.4375f;

        [Header("Biome Ambient Lighting")]
        public Light2D globalLight;
        private bool _hasBiomeLightTarget;
        private Color _targetBiomeColor = new Color(0.80f, 0.72f, 0.84f, 1f);
        private float _targetBiomeIntensity = 0.88f;

        private Camera _cam;
        private float _baseOrthoSize = 5.625f;
        private SpriteRenderer _targetSr;
        private Vector3 _velocity;
        private float _currentLookAheadX;
        private float _shakeTimer;
        private float _shakeDuration = 0.1f;
        private float _shakeIntensity;
        private Vector2 _directionalPunch;
        private float _punchTimer;
        private float _punchDuration = 0.1f;
        private Vector3 _basePosition;
        private Vector2 _activeMinBounds;
        private Vector2 _activeMaxBounds;
        private float _boundsBlendSpeed = 7f;
        private bool _lockToArenaCenter;
        private bool _isolatedBossChamber;
        private Vector2 _isolatedChamberCenter;
        private float _isolatedChamberZoom = 1.12f;
        private CameraRoomBounds _activeRoom;
        private RoadforHead.Player.PlayerController _cachedPlayer;
        public CameraRoomBounds ActiveRoom => _activeRoom;

        private bool _cutsceneOverride;
        private Vector2 _cutsceneTargetPos;
        private float _cutsceneSmoothTime = 0.5f;

        private float _currentZoom = 1f;
        private float _targetZoom = 1f;
        private float _zoomPulseTimer;
        private float _zoomSpeed = 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            _baseOrthoSize = defaultOrthoSize > 0.1f ? defaultOrthoSize : 8.4375f;
            _basePosition = transform.position;
            _activeMinBounds = minBounds;
            _activeMaxBounds = maxBounds;
            if (pixelPerfectCamera == null) pixelPerfectCamera = GetComponent<PixelPerfectCamera>();
            // Keep PixelPerfectCamera disabled so every resolution keeps the exact same wide 8.4375 framing
            // with ZERO sudden zoom jumps during tether or combat!
            if (pixelPerfectCamera != null) pixelPerfectCamera.enabled = false;
            if (_cam != null) _cam.orthographicSize = _baseOrthoSize;
        }

        public void TransitionToBiomeLight(Color color, float intensity)
        {
            _hasBiomeLightTarget = true;
            _targetBiomeColor = color;
            _targetBiomeIntensity = intensity;
        }

        public void SetActiveRoom(CameraRoomBounds room)
        {
            _activeRoom = room;
        }

        public void TransitionToRoom(Vector2 newMin, Vector2 newMax, float blendSpeed = 7f, bool snapImmediately = false, bool lockToCenter = false)
        {
            minBounds = newMin;
            maxBounds = newMax;
            _boundsBlendSpeed = Mathf.Max(1f, blendSpeed);
            _lockToArenaCenter = lockToCenter;
            if (snapImmediately)
            {
                _activeMinBounds = newMin;
                _activeMaxBounds = newMax;
            }
        }

        public void SetCutsceneTarget(Vector2 worldPos, float customSmoothTime = 0.6f, bool snapImmediately = false)
        {
            _cutsceneOverride = true;
            _cutsceneTargetPos = worldPos;
            _cutsceneSmoothTime = customSmoothTime;
            if (snapImmediately)
            {
                Vector3 clamped = ClampToBounds(new Vector3(worldPos.x, worldPos.y, transform.position.z));
                _basePosition = clamped;
                transform.position = clamped;
                _velocity = Vector3.zero;
            }
        }

        public void ReleaseCutsceneTarget()
        {
            _cutsceneOverride = false;
            SetZoom(1f, 5.5f);
        }

        public void SetIsolatedBossChamber(Vector2 chamberCenter, float zoomFactor = 1.12f)
        {
            _isolatedBossChamber = true;
            _isolatedChamberCenter = chamberCenter;
            _isolatedChamberZoom = zoomFactor;
            SetZoom(zoomFactor, 4.5f);
        }

        public void ReleaseIsolatedBossChamber()
        {
            _isolatedBossChamber = false;
            SetZoom(1.0f, 5.0f);
        }

        public static void SetZoom(float zoomFactor, float speed = 7f)
        {
            if (Instance == null) return;
            Instance._targetZoom = Mathf.Clamp(zoomFactor, 0.80f, 1.24f);
            Instance._zoomSpeed = speed;
            Instance._zoomPulseTimer = 0f;
        }

        public static void PulseZoom(float zoomFactor, float holdDuration, float speed = 15f)
        {
            // Disabled during gameplay so bell tether & combat hits never cause sudden camera zoom jumps.
            if (Instance == null || !Instance._cutsceneOverride) return;
            Instance._targetZoom = Mathf.Clamp(zoomFactor, 0.84f, 1.08f);
            Instance._zoomPulseTimer = holdDuration;
            Instance._zoomSpeed = speed;
        }

        public static void Shake(float intensity, float duration)
        {
            if (Instance == null) return;
            if (Instance._lockToArenaCenter) intensity = Mathf.Min(intensity, 0.22f);
            if (intensity >= Instance._shakeIntensity || Instance._shakeTimer <= 0f)
            {
                Instance._shakeIntensity = intensity;
                Instance._shakeDuration = Mathf.Max(0.04f, duration);
                Instance._shakeTimer = Mathf.Max(Instance._shakeTimer, duration);
            }
        }

        /// <summary>
        /// Full-power directional combat punch shake (Dead Cells / Katana ZERO impact feel).
        /// </summary>
        public static void DirectionalShake(Vector2 direction, float intensity = 0.24f, float duration = 0.14f)
        {
            if (Instance == null) return;
            if (Instance._lockToArenaCenter) intensity = Mathf.Min(intensity, 0.16f);
            Vector2 d = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            Instance._directionalPunch = d * intensity;
            Instance._punchDuration = Mathf.Max(0.04f, duration);
            Instance._punchTimer = Mathf.Max(Instance._punchTimer, duration);
            Shake(intensity * 0.65f, duration);
        }

        private void LateUpdate()
        {
            UpdateZoom();

            if (_hasBiomeLightTarget && !_cutsceneOverride && globalLight != null)
            {
                globalLight.color = Color.Lerp(globalLight.color, _targetBiomeColor, Time.unscaledDeltaTime * 2.4f);
                globalLight.intensity = Mathf.Lerp(globalLight.intensity, _targetBiomeIntensity, Time.unscaledDeltaTime * 2.4f);
            }

            Vector3 desiredPos;
            float activeSmooth = smoothTime;

            if (_cutsceneOverride)
            {
                desiredPos = new Vector3(_cutsceneTargetPos.x, _cutsceneTargetPos.y, transform.position.z);
                activeSmooth = _cutsceneSmoothTime;
            }
            else
            {
                if (target == null) return;

                // Continuously verify player's containing room — guarantees ZERO stuck room transitions!
                ResolveContainingRoom(target.position);

                if (_isolatedBossChamber)
                {
                    // Strictly isolate camera to ONLY this Boss Chamber — zero adjacent corridor bleed!
                    _currentLookAheadX = Mathf.Lerp(_currentLookAheadX, 0f, Time.deltaTime * 8f);
                    float subtleX = Mathf.Clamp((target.position.x - _isolatedChamberCenter.x) * 0.05f, -0.45f, 0.45f);
                    float subtleY = Mathf.Clamp((target.position.y + 1.2f - _isolatedChamberCenter.y) * 0.05f, -0.30f, 0.30f);
                    desiredPos = new Vector3(_isolatedChamberCenter.x + subtleX, _isolatedChamberCenter.y + subtleY, transform.position.z);
                    activeSmooth = 0.22f;
                }
                else if (_lockToArenaCenter)
                {
                    _currentLookAheadX = Mathf.Lerp(_currentLookAheadX, 0f, Time.deltaTime * 8f);
                    Vector2 arenaCenter = (minBounds + maxBounds) * 0.5f;
                    float subtleBiasX = Mathf.Clamp((target.position.x - arenaCenter.x) * 0.14f, -1.2f, 1.2f);
                    float subtleBiasY = Mathf.Clamp((target.position.y + offset.y - arenaCenter.y) * 0.12f, -0.7f, 0.7f);
                    desiredPos = new Vector3(arenaCenter.x + subtleBiasX, arenaCenter.y + subtleBiasY, transform.position.z);
                    activeSmooth = 0.20f;
                }
                else
                {
                    // PlayerController flips transform.localScale.x for facing direction!
                    float facingDir = target.localScale.x >= 0f ? 1f : -1f;
                    float targetLookAhead = facingDir * lookAheadDistance;
                    _currentLookAheadX = Mathf.Lerp(_currentLookAheadX, targetLookAhead, Time.deltaTime * lookAheadSmooth);

                    desiredPos = new Vector3(
                        target.position.x + offset.x + _currentLookAheadX,
                        target.position.y + offset.y,
                        transform.position.z
                    );
                }
            }

            if (!_isolatedBossChamber && !_cutsceneOverride)
                desiredPos = ClampToBounds(desiredPos);
            if (Time.deltaTime > 0.0001f)
            {
                _basePosition = Vector3.SmoothDamp(_basePosition, desiredPos, ref _velocity, activeSmooth);
            }

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                float dampen = Mathf.Clamp01(_shakeTimer / Mathf.Max(0.04f, _shakeDuration));
                float sx = Random.Range(-1f, 1f) * _shakeIntensity * dampen;
                float sy = Random.Range(-1f, 1f) * _shakeIntensity * dampen;
                shakeOffset = new Vector3(sx, sy, 0f);
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            if (_punchTimer > 0f)
            {
                _punchTimer -= Time.unscaledDeltaTime;
                float pDamp = Mathf.Clamp01(_punchTimer / Mathf.Max(0.04f, _punchDuration));
                shakeOffset += new Vector3(_directionalPunch.x * pDamp, _directionalPunch.y * pDamp, 0f);
                if (_punchTimer <= 0f) _directionalPunch = Vector2.zero;
            }

            transform.position = _basePosition + shakeOffset;
        }

        private void ResolveContainingRoom(Vector3 worldPos)
        {
            Vector2 p = new Vector2(worldPos.x, worldPos.y + 0.85f);
            if (_activeRoom != null && _activeRoom.ContainsPoint(p)) return;

            CameraRoomBounds best = null;
            float bestDistSq = float.MaxValue;
            var rooms = CameraRoomBounds.AllRooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                CameraRoomBounds r = rooms[i];
                if (r == null || !r.ContainsPoint(p)) continue;
                float dSq = (r.GetCenter() - p).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = r;
                }
            }

            // Fallback: if player jumped above a room ceiling or crossed a tight seam, bind to the closest room within 8 units
            if (best == null)
            {
                float nearestEdgeSq = 64f; // 8^2
                for (int i = 0; i < rooms.Count; i++)
                {
                    CameraRoomBounds r = rooms[i];
                    if (r == null) continue;
                    float edgeSq = r.SqrDistanceToBounds(p);
                    if (edgeSq < nearestEdgeSq)
                    {
                        nearestEdgeSq = edgeSq;
                        best = r;
                    }
                }
            }

            if (best != null && best != _activeRoom)
            {
                if (_cachedPlayer == null && target != null)
                    _cachedPlayer = target.GetComponentInParent<RoadforHead.Player.PlayerController>();
                best.ActivateFor(_cachedPlayer);
            }
        }

        private void UpdateZoom()
        {
            if (_zoomPulseTimer > 0f)
            {
                _zoomPulseTimer -= Time.unscaledDeltaTime;
                if (_zoomPulseTimer <= 0f)
                {
                    _targetZoom = 1f;
                    _zoomSpeed = 8f;
                }
            }

            if (Mathf.Abs(_currentZoom - _targetZoom) > 0.001f)
            {
                _currentZoom = Mathf.Lerp(_currentZoom, _targetZoom, Time.unscaledDeltaTime * _zoomSpeed);
                if (Mathf.Abs(_currentZoom - _targetZoom) < 0.003f) _currentZoom = _targetZoom;
            }

            if (_cam != null)
            {
                _cam.orthographicSize = _baseOrthoSize * _currentZoom;
            }
        }

        private Vector3 ClampToBounds(Vector3 pos)
        {
            if (!useBounds) return pos;
            _activeMinBounds = Vector2.Lerp(_activeMinBounds, minBounds, Time.unscaledDeltaTime * _boundsBlendSpeed);
            _activeMaxBounds = Vector2.Lerp(_activeMaxBounds, maxBounds, Time.unscaledDeltaTime * _boundsBlendSpeed);

            float minX = Mathf.Min(_activeMinBounds.x, _activeMaxBounds.x);
            float maxX = Mathf.Max(_activeMinBounds.x, _activeMaxBounds.x);
            float minY = Mathf.Min(_activeMinBounds.y, _activeMaxBounds.y);
            float maxY = Mathf.Max(_activeMinBounds.y, _activeMaxBounds.y);

            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
            return pos;
        }
    }
}
