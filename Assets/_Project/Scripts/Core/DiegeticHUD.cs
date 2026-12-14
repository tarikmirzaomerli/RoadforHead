using UnityEngine;
using UnityEngine.UI;
using RoadforHead.World;

namespace RoadforHead.Core
{
    /// <summary>
    /// Upgraded Diegetic + Shovel Knight / Dead Cells HUD:
    /// - Ornate Hearts & Golden Resonance Bar (top-left)
    /// - Bouncing Shovel Knight Gold/Treasure Counter & Dead Cells Hit Combo Meter (top-right)
    /// - Stage Title Card Banner (upper-center, fades gracefully on biome entry)
    /// - Clear [SPACE / ESC] SKIP prompt during Opening Cutscene
    /// </summary>
    public class DiegeticHUD : MonoBehaviour
    {
        public static DiegeticHUD Instance { get; private set; }
        public static int TotalGold { get; private set; }

        public Image[] heartImages;
        public Sprite fullHeartSprite;
        public Sprite emptyHeartSprite;
        public Image resonanceBarFill;
        public CanvasGroup canvasGroup;

        private float _targetAlpha = 0f;
        private float _targetResonance = 0f;

        // Stage Title Card Banner
        private CanvasGroup _bannerCg;
        private Text _bannerTitle;
        private Text _bannerSub;
        private float _bannerTimer;

        // Cutscene Skip Prompt
        private GameObject _skipPromptObj;

        // Unified Gothic Bottom-Center Boss Health Bar (works for ALL 3 Bosses!)
        private CanvasGroup _bossBarCg;
        private Text _bossNameText;
        private Text _bossSubText;
        private Image _bossFillImg;
        private Image _bossTrailImg;
        private RectTransform _bossNotchesRoot;
        private float _bossTargetFill = 1f;
        private float _bossTrailFill = 1f;
        private bool _bossBarVisible;

        // Player Health Slider Bar (with smooth damage-drop trail, flash & shake!)
        private RectTransform _hpBarRootRt;
        private Vector2 _hpBarBasePos;
        private Slider _hpSlider;
        private Image _hpFillImg;
        private Image _hpTrailImg;
        private Text _hpValueText;
        private RectTransform _hpNotchesRoot;
        private float _hpTargetFill = 1f;
        private float _hpDisplayFill = 1f;
        private float _hpTrailFill = 1f;
        private float _hpTrailHoldTimer;
        private float _hpFlashTimer;
        private float _hpHealFlashTimer;
        private float _hpShakeTimer;
        private int _lastHp = -1;
        private int _lastMaxHp = -1;
        private bool _hpInitialized;

        // [Q] Echo Strike Ready Indicator & Contextual Tutorial Prompt
        private Text _echoReadyText;
        private CanvasGroup _tutPromptCg;
        private Text _tutPromptText;
        private string _activeTutBadge;
        private bool _tutPromptVisible;

        public float ComboGoldMultiplier => 1.0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            TotalGold = 0;
        }

        private void Awake()
        {
            Instance = this;
            TotalGold = 0;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
            BuildRuntimeWidgets();
        }

        private void BuildRuntimeWidgets()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Consolas", 24);

            // Stage Title Card Banner (Upper-Center) — Gold & Combo removed in V9 for pure dark-gothic focus!
            GameObject banRoot = new GameObject("StageTitleBanner");
            banRoot.transform.SetParent(transform, false);
            RectTransform brt = banRoot.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 1f); brt.anchorMax = new Vector2(0.5f, 1f); brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -68f);
            brt.sizeDelta = new Vector2(620f, 78f);
            _bannerCg = banRoot.AddComponent<CanvasGroup>();
            _bannerCg.alpha = 0f; _bannerCg.interactable = false; _bannerCg.blocksRaycasts = false;

            GameObject btObj = new GameObject("Title");
            btObj.transform.SetParent(banRoot.transform, false);
            RectTransform btRt = btObj.AddComponent<RectTransform>();
            btRt.anchorMin = new Vector2(0f, 0.45f); btRt.anchorMax = new Vector2(1f, 1f);
            btRt.offsetMin = Vector2.zero; btRt.offsetMax = Vector2.zero;
            _bannerTitle = btObj.AddComponent<Text>();
            _bannerTitle.font = font; _bannerTitle.fontSize = 20; _bannerTitle.fontStyle = FontStyle.Bold;
            _bannerTitle.alignment = TextAnchor.MiddleCenter;
            _bannerTitle.color = new Color(0.95f, 0.80f, 0.42f, 1f);
            btObj.AddComponent<Shadow>().effectColor = new Color(0.05f, 0.03f, 0.08f, 0.95f);

            GameObject bsObj = new GameObject("Subtitle");
            bsObj.transform.SetParent(banRoot.transform, false);
            RectTransform bsRt = bsObj.AddComponent<RectTransform>();
            bsRt.anchorMin = new Vector2(0f, 0f); bsRt.anchorMax = new Vector2(1f, 0.55f);
            bsRt.offsetMin = Vector2.zero; bsRt.offsetMax = Vector2.zero;
            _bannerSub = bsObj.AddComponent<Text>();
            _bannerSub.font = font; _bannerSub.fontSize = 28; _bannerSub.fontStyle = FontStyle.Bold;
            _bannerSub.alignment = TextAnchor.MiddleCenter;
            _bannerSub.color = new Color(0.98f, 0.95f, 0.86f, 1f);
            Shadow bss = bsObj.AddComponent<Shadow>();
            bss.effectColor = new Color(0.05f, 0.03f, 0.08f, 0.95f);
            bss.effectDistance = new Vector2(2f, -2f);

            // 4. Cutscene Skip Prompt (always visible on separate top canvas so canvasGroup=0 doesn't hide it!)
            GameObject skipCanvasObj = new GameObject("CutsceneSkipPrompt_Canvas");
            Canvas sc = skipCanvasObj.AddComponent<Canvas>();
            sc.renderMode = RenderMode.ScreenSpaceOverlay;
            sc.sortingOrder = 110;
            CanvasScaler scs = skipCanvasObj.AddComponent<CanvasScaler>();
            scs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scs.referenceResolution = new Vector2(1280f, 720f);

            GameObject pill = new GameObject("SkipPrompt");
            pill.transform.SetParent(skipCanvasObj.transform, false);
            RectTransform prt = pill.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(1f, 0f); prt.anchorMax = new Vector2(1f, 0f); prt.pivot = new Vector2(1f, 0f);
            prt.anchoredPosition = new Vector2(-26f, 22f);
            prt.sizeDelta = new Vector2(240f, 34f);
            Text st = pill.AddComponent<Text>();
            st.font = font; st.fontSize = 18; st.fontStyle = FontStyle.Bold;
            st.alignment = TextAnchor.MiddleRight;
            st.color = new Color(0.98f, 0.92f, 0.72f, 0.88f);
            st.text = "[SPACE / ESC] GEÇ";
            pill.AddComponent<Shadow>().effectColor = new Color(0.05f, 0.03f, 0.08f, 0.95f);
            _skipPromptObj = skipCanvasObj;
            _skipPromptObj.SetActive(false);

            // 5. Unified Gothic Bottom-Center Boss Health Bar (Blasphemous / Messenger style!)
            GameObject bossRoot = new GameObject("UnifiedBossBar");
            bossRoot.transform.SetParent(transform, false);
            RectTransform bossBarRt = bossRoot.AddComponent<RectTransform>();
            bossBarRt.anchorMin = new Vector2(0.5f, 0f); bossBarRt.anchorMax = new Vector2(0.5f, 0f); bossBarRt.pivot = new Vector2(0.5f, 0f);
            bossBarRt.anchoredPosition = new Vector2(0f, 26f);
            bossBarRt.sizeDelta = new Vector2(660f, 64f);
            _bossBarCg = bossRoot.AddComponent<CanvasGroup>();
            _bossBarCg.alpha = 0f;

            GameObject bTitle = new GameObject("BossName");
            bTitle.transform.SetParent(bossRoot.transform, false);
            RectTransform bossTitleRt = bTitle.AddComponent<RectTransform>();
            bossTitleRt.anchorMin = new Vector2(0f, 0.50f); bossTitleRt.anchorMax = new Vector2(0.65f, 1f);
            bossTitleRt.offsetMin = Vector2.zero; bossTitleRt.offsetMax = Vector2.zero;
            _bossNameText = bTitle.AddComponent<Text>();
            _bossNameText.font = font; _bossNameText.fontSize = 21; _bossNameText.fontStyle = FontStyle.Bold;
            _bossNameText.alignment = TextAnchor.LowerLeft;
            _bossNameText.color = new Color(0.98f, 0.88f, 0.54f, 1f);
            bTitle.AddComponent<Shadow>().effectColor = new Color(0.05f, 0.02f, 0.06f, 0.96f);

            GameObject bSub = new GameObject("BossSub");
            bSub.transform.SetParent(bossRoot.transform, false);
            RectTransform bs2Rt = bSub.AddComponent<RectTransform>();
            bs2Rt.anchorMin = new Vector2(0.50f, 0.50f); bs2Rt.anchorMax = new Vector2(1f, 1f);
            bs2Rt.offsetMin = Vector2.zero; bs2Rt.offsetMax = Vector2.zero;
            _bossSubText = bSub.AddComponent<Text>();
            _bossSubText.font = font; _bossSubText.fontSize = 15; _bossSubText.fontStyle = FontStyle.Italic;
            _bossSubText.alignment = TextAnchor.LowerRight;
            _bossSubText.color = new Color(0.84f, 0.78f, 0.88f, 0.92f);
            bSub.AddComponent<Shadow>().effectColor = new Color(0.05f, 0.02f, 0.06f, 0.96f);

            GameObject barBg = new GameObject("BarFrame");
            barBg.transform.SetParent(bossRoot.transform, false);
            RectTransform bgRt = barBg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.08f); bgRt.anchorMax = new Vector2(1f, 0.44f);
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            Image bgImg = barBg.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.05f, 0.10f, 0.92f);
            Outline bgOut = barBg.AddComponent<Outline>();
            bgOut.effectColor = new Color(0.76f, 0.60f, 0.28f, 0.95f);
            bgOut.effectDistance = new Vector2(2f, -2f);

            Sprite barWhiteSpr = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
            if (resonanceBarFill != null && resonanceBarFill.sprite == null) resonanceBarFill.sprite = barWhiteSpr;

            BuildPlayerHealthSlider(font, barWhiteSpr);

            GameObject trailObj = new GameObject("DelayedTrail");
            trailObj.transform.SetParent(barBg.transform, false);
            RectTransform trRt = trailObj.AddComponent<RectTransform>();
            trRt.anchorMin = Vector2.zero; trRt.anchorMax = Vector2.one;
            trRt.offsetMin = new Vector2(3f, 3f); trRt.offsetMax = new Vector2(-3f, -3f);
            _bossTrailImg = trailObj.AddComponent<Image>();
            _bossTrailImg.sprite = barWhiteSpr;
            _bossTrailImg.color = new Color(1f, 0.95f, 0.80f, 0.90f);
            _bossTrailImg.type = Image.Type.Filled;
            _bossTrailImg.fillMethod = Image.FillMethod.Horizontal;

            GameObject fillObj = new GameObject("HpFill");
            fillObj.transform.SetParent(barBg.transform, false);
            RectTransform flRt = fillObj.AddComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero; flRt.anchorMax = Vector2.one;
            flRt.offsetMin = new Vector2(3f, 3f); flRt.offsetMax = new Vector2(-3f, -3f);
            _bossFillImg = fillObj.AddComponent<Image>();
            _bossFillImg.sprite = barWhiteSpr;
            _bossFillImg.color = new Color(0.78f, 0.14f, 0.22f, 1f);
            _bossFillImg.type = Image.Type.Filled;
            _bossFillImg.fillMethod = Image.FillMethod.Horizontal;

            GameObject notches = new GameObject("PhaseNotches");
            notches.transform.SetParent(barBg.transform, false);
            _bossNotchesRoot = notches.AddComponent<RectTransform>();
            _bossNotchesRoot.anchorMin = Vector2.zero; _bossNotchesRoot.anchorMax = Vector2.one;
            _bossNotchesRoot.offsetMin = Vector2.zero; _bossNotchesRoot.offsetMax = Vector2.zero;

            // 6. [Q] YANKI HAZIR! Pulsing Indicator (top-left below Resonance bar)
            GameObject echoObj = new GameObject("EchoReadyHint");
            echoObj.transform.SetParent(transform, false);
            RectTransform ert = echoObj.AddComponent<RectTransform>();
            ert.anchorMin = new Vector2(0f, 1f); ert.anchorMax = new Vector2(0f, 1f); ert.pivot = new Vector2(0f, 1f);
            ert.anchoredPosition = new Vector2(24f, -96f);
            ert.sizeDelta = new Vector2(320f, 26f);
            _echoReadyText = echoObj.AddComponent<Text>();
            _echoReadyText.font = font; _echoReadyText.fontSize = 15; _echoReadyText.fontStyle = FontStyle.Bold;
            _echoReadyText.alignment = TextAnchor.MiddleLeft;
            _echoReadyText.color = new Color(1f, 0.90f, 0.36f, 0f);
            _echoReadyText.text = "[Q] YANKI HÜCUMU HAZIR!";
            echoObj.AddComponent<Shadow>().effectColor = new Color(0.05f, 0.02f, 0.06f, 0.96f);

            // 7. Contextual Tutorial Station Prompt Card (bottom-center above boss bar zone)
            GameObject tutObj = new GameObject("TutorialPromptCard");
            tutObj.transform.SetParent(transform, false);
            RectTransform trt = tutObj.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 0f); trt.anchorMax = new Vector2(0.5f, 0f); trt.pivot = new Vector2(0.5f, 0f);
            trt.anchoredPosition = new Vector2(0f, 32f);
            trt.sizeDelta = new Vector2(820f, 48f);
            _tutPromptCg = tutObj.AddComponent<CanvasGroup>();
            _tutPromptCg.alpha = 0f;
            Image tbg = tutObj.AddComponent<Image>();
            tbg.color = new Color(0.08f, 0.06f, 0.11f, 0.88f);
            Outline tout = tutObj.AddComponent<Outline>();
            tout.effectColor = new Color(0.84f, 0.68f, 0.32f, 0.92f);
            tout.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject tutTxtObj = new GameObject("TutorialPromptText");
            tutTxtObj.transform.SetParent(tutObj.transform, false);
            RectTransform ttrt = tutTxtObj.AddComponent<RectTransform>();
            ttrt.anchorMin = Vector2.zero; ttrt.anchorMax = Vector2.one;
            ttrt.offsetMin = new Vector2(18f, 4f); ttrt.offsetMax = new Vector2(-18f, -4f);
            _tutPromptText = tutTxtObj.AddComponent<Text>();
            _tutPromptText.font = font; _tutPromptText.fontSize = 18; _tutPromptText.fontStyle = FontStyle.Bold;
            _tutPromptText.resizeTextForBestFit = true;
            _tutPromptText.resizeTextMinSize = 13;
            _tutPromptText.resizeTextMaxSize = 19;
            _tutPromptText.alignment = TextAnchor.MiddleCenter;
            _tutPromptText.color = new Color(0.98f, 0.94f, 0.82f, 1f);
            tutTxtObj.AddComponent<Shadow>().effectColor = new Color(0.04f, 0.02f, 0.06f, 0.95f);
        }

        private void BuildPlayerHealthSlider(Font font, Sprite barWhiteSpr)
        {
            // Hide legacy heart icons so the animated Slider bar cleanly replaces them
            if (heartImages != null)
            {
                for (int i = 0; i < heartImages.Length; i++)
                {
                    if (heartImages[i] != null) heartImages[i].gameObject.SetActive(false);
                }
            }

            // Resize & align the gothic top-left backing frame and resonance gauge to fit the Slider cleanly
            Transform plateTr = transform.Find("HeartPlateFrame");
            if (plateTr != null)
            {
                RectTransform pRt = plateTr.GetComponent<RectTransform>();
                if (pRt != null)
                {
                    pRt.anchoredPosition = new Vector2(16f, -14f);
                    pRt.sizeDelta = new Vector2(292f, 76f);
                }
            }

            Transform resBgTr = transform.Find("ResonanceBarBG");
            if (resBgTr != null)
            {
                RectTransform rbgRt = resBgTr.GetComponent<RectTransform>();
                if (rbgRt != null)
                {
                    rbgRt.anchoredPosition = new Vector2(32f, -62f);
                    rbgRt.sizeDelta = new Vector2(260f, 10f);
                }
            }

            // Root container for health slider (supports micro-shake on damage)
            GameObject hpRoot = new GameObject("PlayerHealthSlider");
            hpRoot.transform.SetParent(transform, false);
            _hpBarRootRt = hpRoot.AddComponent<RectTransform>();
            _hpBarRootRt.anchorMin = new Vector2(0f, 1f);
            _hpBarRootRt.anchorMax = new Vector2(0f, 1f);
            _hpBarRootRt.pivot = new Vector2(0f, 1f);
            _hpBarBasePos = new Vector2(32f, -26f);
            _hpBarRootRt.anchoredPosition = _hpBarBasePos;
            _hpBarRootRt.sizeDelta = new Vector2(260f, 26f);

            // Recessed dark obsidian track with brass-gold outline
            Image trackBg = hpRoot.AddComponent<Image>();
            trackBg.sprite = barWhiteSpr;
            trackBg.color = new Color(0.09f, 0.05f, 0.08f, 0.96f);
            trackBg.raycastTarget = false;
            Outline trackOut = hpRoot.AddComponent<Outline>();
            trackOut.effectColor = new Color(0.78f, 0.62f, 0.30f, 0.95f);
            trackOut.effectDistance = new Vector2(1.5f, -1.5f);

            // Delayed damage-drop trail bar (smoothly drains after taking damage!)
            GameObject trailObj = new GameObject("DamageTrailFill");
            trailObj.transform.SetParent(hpRoot.transform, false);
            RectTransform trailRt = trailObj.AddComponent<RectTransform>();
            trailRt.anchorMin = Vector2.zero; trailRt.anchorMax = Vector2.one;
            trailRt.offsetMin = new Vector2(3f, 3f); trailRt.offsetMax = new Vector2(-3f, -3f);
            _hpTrailImg = trailObj.AddComponent<Image>();
            _hpTrailImg.sprite = barWhiteSpr;
            _hpTrailImg.color = new Color(1f, 0.86f, 0.48f, 0.95f);
            _hpTrailImg.type = Image.Type.Filled;
            _hpTrailImg.fillMethod = Image.FillMethod.Horizontal;
            _hpTrailImg.fillAmount = 1f;
            _hpTrailImg.raycastTarget = false;

            // Fill Area for Unity UI Slider
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(hpRoot.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero; fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = new Vector2(3f, 3f); fillAreaRt.offsetMax = new Vector2(-3f, -3f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
            _hpFillImg = fillObj.AddComponent<Image>();
            _hpFillImg.sprite = barWhiteSpr;
            _hpFillImg.color = new Color(0.82f, 0.14f, 0.20f, 1f);
            _hpFillImg.raycastTarget = false;

            // Subtle glossy top highlight strip inside the crimson fill
            GameObject glossObj = new GameObject("FillGloss");
            glossObj.transform.SetParent(fillObj.transform, false);
            RectTransform glossRt = glossObj.AddComponent<RectTransform>();
            glossRt.anchorMin = new Vector2(0f, 0.62f); glossRt.anchorMax = new Vector2(1f, 1f);
            glossRt.offsetMin = Vector2.zero; glossRt.offsetMax = Vector2.zero;
            Image glossImg = glossObj.AddComponent<Image>();
            glossImg.sprite = barWhiteSpr;
            glossImg.color = new Color(1f, 0.82f, 0.80f, 0.22f);
            glossImg.raycastTarget = false;

            // Unity UI Slider driving the Fill Rect smoothly
            _hpSlider = hpRoot.AddComponent<Slider>();
            _hpSlider.interactable = false;
            _hpSlider.transition = Selectable.Transition.None;
            _hpSlider.direction = Slider.Direction.LeftToRight;
            _hpSlider.minValue = 0f;
            _hpSlider.maxValue = 1f;
            _hpSlider.wholeNumbers = false;
            _hpSlider.fillRect = fillRt;
            _hpSlider.value = 1f;

            // Segment notches container (updates dynamically when maxHp changes: 3 -> 4 -> 5)
            GameObject notchesObj = new GameObject("HpSegmentNotches");
            notchesObj.transform.SetParent(hpRoot.transform, false);
            _hpNotchesRoot = notchesObj.AddComponent<RectTransform>();
            _hpNotchesRoot.anchorMin = Vector2.zero; _hpNotchesRoot.anchorMax = Vector2.one;
            _hpNotchesRoot.offsetMin = new Vector2(3f, 3f); _hpNotchesRoot.offsetMax = new Vector2(-3f, -3f);

            // Crisp numeric HP readout centered inside the bar
            GameObject txtObj = new GameObject("HpValueText");
            txtObj.transform.SetParent(hpRoot.transform, false);
            RectTransform txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero; txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(8f, 0f); txtRt.offsetMax = new Vector2(-8f, 0f);
            _hpValueText = txtObj.AddComponent<Text>();
            _hpValueText.font = font;
            _hpValueText.fontSize = 14;
            _hpValueText.fontStyle = FontStyle.Bold;
            _hpValueText.alignment = TextAnchor.MiddleRight;
            _hpValueText.color = new Color(0.98f, 0.94f, 0.86f, 0.96f);
            _hpValueText.raycastTarget = false;
            _hpValueText.text = "3 / 3";
            Shadow txtShadow = txtObj.AddComponent<Shadow>();
            txtShadow.effectColor = new Color(0.05f, 0.02f, 0.06f, 0.95f);
            txtShadow.effectDistance = new Vector2(1.2f, -1.2f);
        }

        private void RebuildHpNotches(int maxHp)
        {
            if (_hpNotchesRoot == null) return;
            for (int i = _hpNotchesRoot.childCount - 1; i >= 0; i--)
                Destroy(_hpNotchesRoot.GetChild(i).gameObject);

            if (maxHp <= 1) return;
            for (int i = 1; i < maxHp; i++)
            {
                float frac = (float)i / maxHp;
                GameObject n = new GameObject($"Notch_{i}");
                n.transform.SetParent(_hpNotchesRoot, false);
                RectTransform nrt = n.AddComponent<RectTransform>();
                nrt.anchorMin = new Vector2(frac, 0f);
                nrt.anchorMax = new Vector2(frac, 1f);
                nrt.sizeDelta = new Vector2(2f, 0f);
                nrt.anchoredPosition = Vector2.zero;
                Image ni = n.AddComponent<Image>();
                ni.color = new Color(0.14f, 0.08f, 0.12f, 0.72f);
                ni.raycastTarget = false;
            }
        }

        public static void ShowTutorialPrompt(string keyBadge, string promptText)
        {
            if (Instance == null) return;
            Instance._activeTutBadge = keyBadge;
            Instance._tutPromptVisible = true;
            if (Instance._tutPromptText != null)
                Instance._tutPromptText.text = $"<color=#F8D864>{keyBadge}</color>   {promptText}";
        }

        public static void HideTutorialPrompt(string keyBadge)
        {
            if (Instance == null) return;
            if (string.IsNullOrEmpty(keyBadge) || Instance._activeTutBadge == keyBadge)
                Instance._tutPromptVisible = false;
        }

        public static void ShowBossBar(string bossName, string subtitle, int maxHp, float[] phaseNotches = null, Color? barColor = null)
        {
            if (Instance == null) return;
            Instance._bossBarVisible = true;
            Instance._bossTargetFill = 1f;
            Instance._bossTrailFill = 1f;
            if (Instance._bossNameText != null) Instance._bossNameText.text = bossName;
            if (Instance._bossSubText != null) Instance._bossSubText.text = subtitle;
            if (Instance._bossFillImg != null)
            {
                Instance._bossFillImg.fillAmount = 1f;
                Instance._bossFillImg.color = barColor ?? new Color(0.78f, 0.14f, 0.22f, 1f);
            }
            if (Instance._bossTrailImg != null) Instance._bossTrailImg.fillAmount = 1f;
            if (Instance._bossNotchesRoot != null)
            {
                for (int i = Instance._bossNotchesRoot.childCount - 1; i >= 0; i--)
                    Destroy(Instance._bossNotchesRoot.GetChild(i).gameObject);
                if (phaseNotches != null)
                {
                    foreach (float frac in phaseNotches)
                    {
                        float f = Mathf.Clamp01(frac);
                        GameObject n = new GameObject("Notch");
                        n.transform.SetParent(Instance._bossNotchesRoot, false);
                        RectTransform nrt = n.AddComponent<RectTransform>();
                        nrt.anchorMin = new Vector2(f, 0f); nrt.anchorMax = new Vector2(f, 1f);
                        nrt.sizeDelta = new Vector2(3f, 4f);
                        nrt.anchoredPosition = Vector2.zero;
                        n.AddComponent<Image>().color = new Color(1f, 0.88f, 0.45f, 0.95f);
                    }
                }
            }
        }

        public static void UpdateBossHp(int currentHp, int maxHp)
        {
            if (Instance == null) return;
            float frac = maxHp > 0 ? Mathf.Clamp01((float)currentHp / maxHp) : 0f;
            Instance._bossTargetFill = frac;
            if (Instance._bossFillImg != null) Instance._bossFillImg.fillAmount = frac;
        }

        public static void HideBossBar()
        {
            if (Instance == null) return;
            Instance._bossBarVisible = false;
        }

        public static void AddGold(int amount)
        {
            // Gold system intentionally removed in V9.
        }

        public void ShowStageBanner(string title, string subtitle)
        {
            if (_bannerTitle != null) _bannerTitle.text = title;
            if (_bannerSub != null) _bannerSub.text = subtitle;
            _bannerTimer = 3.2f;
        }

        public void SetCutsceneSkipPrompt(bool visible)
        {
            if (_skipPromptObj != null) _skipPromptObj.SetActive(visible);
        }

        public void SetVisible(bool visible)
        {
            _targetAlpha = visible ? 1f : 0f;
        }

        public void UpdateHearts(int currentHp, int maxHp)
        {
            int safeMax = Mathf.Max(1, maxHp);
            int safeCur = Mathf.Clamp(currentHp, 0, safeMax);
            float frac = (float)safeCur / safeMax;

            if (safeMax != _lastMaxHp)
            {
                RebuildHpNotches(safeMax);
            }

            if (!_hpInitialized)
            {
                _hpInitialized = true;
                _hpTargetFill = frac;
                _hpDisplayFill = frac;
                _hpTrailFill = frac;
                if (_hpSlider != null) _hpSlider.value = frac;
                if (_hpTrailImg != null) _hpTrailImg.fillAmount = frac;
            }
            else if (safeCur < _lastHp)
            {
                // Health dropped: hold the golden-white damage trail briefly, flash crimson-white, and kick-shake the bar!
                _hpTrailFill = Mathf.Max(_hpTrailFill, _hpDisplayFill);
                _hpTargetFill = frac;
                _hpTrailHoldTimer = 0.24f;
                _hpFlashTimer = 0.20f;
                _hpShakeTimer = 0.26f;
            }
            else if (safeCur > _lastHp)
            {
                // Healed or upgraded: smooth rise + warm glow!
                _hpTargetFill = frac;
                _hpTrailFill = Mathf.Max(_hpTrailFill, frac);
                _hpHealFlashTimer = 0.32f;
            }
            else
            {
                _hpTargetFill = frac;
            }

            _lastHp = safeCur;
            _lastMaxHp = safeMax;

            if (_hpValueText != null)
            {
                _hpValueText.text = $"{safeCur} / {safeMax}";
            }
        }

        public void UpdateResonance(float normalized)
        {
            _targetResonance = Mathf.Clamp01(normalized);
        }

        private void Update()
        {
            float udt = Time.unscaledDeltaTime;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, _targetAlpha, udt * 2.4f);
            }
            if (resonanceBarFill != null)
            {
                resonanceBarFill.fillAmount = Mathf.Lerp(resonanceBarFill.fillAmount, _targetResonance, udt * 10f);
                resonanceBarFill.color = _targetResonance >= 0.749f
                    ? new Color(1f, 0.90f, 0.42f, 1f)
                    : new Color(0.72f, 0.58f, 0.34f, 0.85f);
            }

            // Animated Player Health Slider Bar + Damage-Drop Trail + Recoil Shake + Low-HP Pulse
            if (_hpSlider != null)
            {
                _hpDisplayFill = Mathf.MoveTowards(_hpDisplayFill, _hpTargetFill, udt * 3.8f);
                _hpSlider.value = _hpDisplayFill;

                if (_hpTrailImg != null)
                {
                    if (_hpTrailHoldTimer > 0f)
                    {
                        _hpTrailHoldTimer -= udt;
                    }
                    else
                    {
                        _hpTrailFill = Mathf.MoveTowards(_hpTrailFill, _hpTargetFill, udt * 0.62f);
                    }
                    _hpTrailImg.fillAmount = Mathf.Max(_hpDisplayFill, _hpTrailFill);
                    _hpTrailImg.color = _hpFlashTimer > 0f
                        ? new Color(1f, 0.96f, 0.82f, 1f)
                        : new Color(1f, 0.72f, 0.34f, 0.92f);
                }

                if (_hpFillImg != null)
                {
                    Color baseCol = new Color(0.82f, 0.14f, 0.20f, 1f);
                    if (_lastHp == 1 && _lastMaxHp > 1)
                    {
                        float lowPulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8.5f);
                        baseCol = Color.Lerp(new Color(0.68f, 0.08f, 0.14f, 1f), new Color(1f, 0.22f, 0.26f, 1f), lowPulse);
                    }

                    if (_hpFlashTimer > 0f)
                    {
                        _hpFlashTimer -= udt;
                        float t = Mathf.Clamp01(_hpFlashTimer / 0.20f);
                        _hpFillImg.color = Color.Lerp(baseCol, new Color(1f, 0.90f, 0.86f, 1f), t);
                    }
                    else if (_hpHealFlashTimer > 0f)
                    {
                        _hpHealFlashTimer -= udt;
                        float t = Mathf.Clamp01(_hpHealFlashTimer / 0.32f);
                        _hpFillImg.color = Color.Lerp(baseCol, new Color(1f, 0.84f, 0.42f, 1f), t * 0.75f);
                    }
                    else
                    {
                        _hpFillImg.color = baseCol;
                    }
                }

                if (_hpBarRootRt != null)
                {
                    if (_hpShakeTimer > 0f)
                    {
                        _hpShakeTimer -= udt;
                        float mag = (_hpShakeTimer / 0.26f) * 5.5f;
                        float ox = Mathf.Sin(Time.unscaledTime * 72f) * mag;
                        float oy = Mathf.Cos(Time.unscaledTime * 58f) * mag * 0.45f;
                        _hpBarRootRt.anchoredPosition = _hpBarBasePos + new Vector2(ox, oy);
                    }
                    else
                    {
                        _hpBarRootRt.anchoredPosition = _hpBarBasePos;
                    }
                }
            }

            if (_bannerTimer > 0f && _bannerCg != null)
            {
                _bannerTimer -= udt;
                float a = _bannerTimer > 2.6f
                    ? Mathf.Clamp01((3.2f - _bannerTimer) / 0.6f)
                    : (_bannerTimer < 0.7f ? Mathf.Clamp01(_bannerTimer / 0.7f) : 1f);
                _bannerCg.alpha = a;
            }

            if (_bossBarCg != null)
            {
                float targetA = _bossBarVisible ? 1f : 0f;
                _bossBarCg.alpha = Mathf.MoveTowards(_bossBarCg.alpha, targetA, udt * 3.5f);
                if (_bossTrailImg != null)
                {
                    _bossTrailFill = Mathf.MoveTowards(_bossTrailFill, _bossTargetFill, udt * 0.42f);
                    _bossTrailImg.fillAmount = _bossTrailFill;
                }
            }

            if (_echoReadyText != null)
            {
                bool ready = _targetResonance >= 0.749f;
                float pulse = ready ? (0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7.5f)) : 0f;
                _echoReadyText.color = new Color(1f, 0.90f, 0.36f, pulse);
            }

            if (_tutPromptCg != null)
            {
                float ta = (_tutPromptVisible && !_bossBarVisible) ? 1f : 0f;
                _tutPromptCg.alpha = Mathf.MoveTowards(_tutPromptCg.alpha, ta, udt * 5.0f);
            }
        }
    }
}
