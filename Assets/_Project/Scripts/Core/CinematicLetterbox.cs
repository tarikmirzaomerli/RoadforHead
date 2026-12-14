using UnityEngine;
using UnityEngine.UI;

namespace RoadforHead.Core
{
    /// <summary>
    /// REPLACED-caliber smooth 2.39:1 cinematic letterbox bars for Boss Door entries,
    /// Boss Show Intros, and story cutscenes. Auto-bootstraps on first use.
    /// </summary>
    public class CinematicLetterbox : MonoBehaviour
    {
        public static CinematicLetterbox Instance { get; private set; }

        private RectTransform _topBar;
        private RectTransform _bottomBar;
        private float _targetOpen; // 0 = hidden, 1 = visible
        private float _currentOpen;
        private const float BarHeightPx = 76f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public static void SetActive(bool show)
        {
            EnsureInstance();
            if (Instance != null) Instance._targetOpen = show ? 1f : 0f;
        }

        private static void EnsureInstance()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("CinematicLetterbox_Canvas");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<CinematicLetterbox>();
            Instance.BuildUI();
        }

        private void BuildUI()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 85;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            _topBar = CreateBar("TopCinemaBar", true);
            _bottomBar = CreateBar("BottomCinemaBar", false);
            ApplyHeight(0f);
        }

        private RectTransform CreateBar(string name, bool isTop)
        {
            GameObject bar = new GameObject(name);
            bar.transform.SetParent(transform, false);
            RectTransform rt = bar.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, isTop ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, isTop ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 0f);
            Image img = bar.AddComponent<Image>();
            img.color = new Color(0.02f, 0.02f, 0.04f, 0.98f);
            img.raycastTarget = false;
            return rt;
        }

        private void Update()
        {
            if (Mathf.Abs(_currentOpen - _targetOpen) < 0.001f) return;
            _currentOpen = Mathf.MoveTowards(_currentOpen, _targetOpen, Time.unscaledDeltaTime * 3.4f);
            float eased = _currentOpen * _currentOpen * (3f - 2f * _currentOpen);
            ApplyHeight(eased * BarHeightPx);
        }

        private void ApplyHeight(float px)
        {
            if (_topBar != null) _topBar.sizeDelta = new Vector2(0f, px);
            if (_bottomBar != null) _bottomBar.sizeDelta = new Vector2(0f, px);
        }
    }
}
