using System.Collections;
using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// Dead Cells-tuned micro hit-stop controller with AoE debounce and Reload-Domain-disabled safety.
    /// Freezes gameplay physics briefly while unscaled VFX (sparks, rings, slashes, popups, camera punch) explode!
    /// </summary>
    public class HitStopManager : MonoBehaviour
    {
        public static HitStopManager Instance { get; private set; }
        public static bool IsFrozen => Instance != null && Instance._activeRoutine != null;

        private Coroutine _activeRoutine;
        private float _restoreTimeScale = 1f;
        private float _remainingUnscaled;
        private float _lastTriggerTime = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            Time.timeScale = 1f;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static void Trigger(float duration)
        {
            if (duration <= 0f) return;
            if (Instance == null)
            {
                var go = new GameObject("HitStopManager");
                Instance = go.AddComponent<HitStopManager>();
            }
            Instance.DoHitStop(duration);
        }

        private void DoHitStop(float duration)
        {
            float now = Time.unscaledTime;
            // Debounce multi-target AoE hits: extend only if stronger, never stack back-to-back freezes!
            if (_activeRoutine != null)
            {
                _remainingUnscaled = Mathf.Max(_remainingUnscaled, duration);
                return;
            }
            if (now - _lastTriggerTime < 0.055f && duration < 0.065f)
            {
                return;
            }

            _lastTriggerTime = now;
            _restoreTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            _remainingUnscaled = duration;
            _activeRoutine = StartCoroutine(HitStopRoutine());
        }

        private IEnumerator HitStopRoutine()
        {
            Time.timeScale = 0f;
            while (_remainingUnscaled > 0f)
            {
                _remainingUnscaled -= Time.unscaledDeltaTime;
                yield return null;
            }
            Time.timeScale = _restoreTimeScale;
            _activeRoutine = null;
        }

        private void OnDisable()
        {
            if (_activeRoutine != null)
            {
                Time.timeScale = 1f;
                _activeRoutine = null;
                _remainingUnscaled = 0f;
            }
        }
    }
}
