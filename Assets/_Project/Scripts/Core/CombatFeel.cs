using UnityEngine;
using UnityEngine.UI;

namespace RoadforHead.Core
{
    public enum HitWeight
    {
        Light = 0,
        Medium = 1,
        Heavy = 2,
        Crit = 3,
        Kill = 4
    }

    /// <summary>
    /// Dead Cells-caliber Combat Game-Feel Engine (v2):
    /// - Pure-white & golden silhouette flash materials (with Reload-Domain-disabled safety)
    /// - Persistent 2D AudioSource pool with organic pitch variation & combo escalation
    /// - Tightened Dead Cells hit-stop, directional camera punch, smooth zoom pulse & screen-flash pulse
    /// - Unscaled impact stars, directional sparks/ash & shockwaves that explode DURING hit-stop!
    /// - World-space Floating Combat Popups (damage numbers, CRIT!, BACKSTAB!, PARRY!, WALL SPLAT!, GUARD!)
    /// - Dedicated Enemy Attack SFX + Dead Cells yellow '!' telegraph alert popups
    /// </summary>
    public static class CombatFeel
    {
        private static Material _whiteFlashMat;
        private static Material _goldFlashMat;
        private static Sprite _exclaimSprite;
        private static Sprite _impactStarSprite;
        private static Sprite _barPixelSprite;
        private static Font _popupFont;

        // Shared Shovel Knight gem & blazing slash sprites bound via VfxAssetBinder
        public static Sprite GemAmberSprite { get; private set; }
        public static Sprite GemRubySprite { get; private set; }
        public static Sprite GemSapphireSprite { get; private set; }
        public static Sprite SlashVfx0 { get; private set; }
        public static Sprite SlashVfx1 { get; private set; }
        public static Sprite SlashVfx2 { get; private set; }
        public static Sprite LanceVfx { get; private set; }

        // Persistent 2D audio pool (zero PlayClipAtPoint GameObject spam, organic pitch variation!)
        private static AudioSource[] _audioPool;
        private static int _audioPoolIndex;
        private static GameObject _audioPoolRoot;

        // Subtle screen impact flash overlay (Crit / Parry / Kill)
        private static ScreenFlashRunner _screenFlash;

        private static AudioClip _hitLightSfx;
        private static AudioClip _hitHeavySfx;
        private static AudioClip _hitCritSfx;
        private static AudioClip _shieldClangSfx;
        private static AudioClip _parrySfx;
        private static AudioClip _diveSlamSfx;
        private static AudioClip _telegraphSfx;
        private static AudioClip _enemyDeathSfx;
        private static AudioClip _propBreakSfx;
        private static AudioClip _bellChimeSfx;
        private static AudioClip _cloudstepSfx;
        private static AudioClip _echoStrikeSfx;
        private static float _lastBellPlayTime = -10f;
        private const float BellGlobalCooldown = 1.35f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _whiteFlashMat = null;
            _goldFlashMat = null;
            _exclaimSprite = null;
            _impactStarSprite = null;
            _barPixelSprite = null;
            _popupFont = null;
            GemAmberSprite = null;
            GemRubySprite = null;
            GemSapphireSprite = null;
            SlashVfx0 = null;
            SlashVfx1 = null;
            SlashVfx2 = null;
            LanceVfx = null;
            _audioPool = null;
            _audioPoolIndex = 0;
            _audioPoolRoot = null;
            _screenFlash = null;
            _hitLightSfx = null;
            _hitHeavySfx = null;
            _hitCritSfx = null;
            _shieldClangSfx = null;
            _parrySfx = null;
            _diveSlamSfx = null;
            _telegraphSfx = null;
            _enemyDeathSfx = null;
            _propBreakSfx = null;
            _bellChimeSfx = null;
            _cloudstepSfx = null;
            _echoStrikeSfx = null;
            _lastBellPlayTime = -10f;
        }

        public static void ConfigureExclaimSprite(Sprite exclaim)
        {
            if (exclaim != null) _exclaimSprite = exclaim;
        }

        public static void ConfigureCombatSprites(Sprite gemAmber, Sprite gemRuby, Sprite gemSapphire,
            Sprite slash0, Sprite slash1, Sprite slash2, Sprite lance)
        {
            if (gemAmber != null) GemAmberSprite = gemAmber;
            if (gemRuby != null) GemRubySprite = gemRuby;
            if (gemSapphire != null) GemSapphireSprite = gemSapphire;
            if (slash0 != null) SlashVfx0 = slash0;
            if (slash1 != null) SlashVfx1 = slash1;
            if (slash2 != null) SlashVfx2 = slash2;
            if (lance != null) LanceVfx = lance;
        }

        public static Material GetWhiteFlashMaterial()
        {
            if (_whiteFlashMat == null)
            {
                Shader sh = Shader.Find("RoadforHead/SpriteHitFlash2D");
                if (sh == null) sh = Shader.Find("GUI/Text Shader");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                _whiteFlashMat = new Material(sh);
                if (_whiteFlashMat.HasProperty("_FlashColor"))
                    _whiteFlashMat.SetColor("_FlashColor", new Color(1f, 0.99f, 0.95f, 1f));
                if (_whiteFlashMat.HasProperty("_FlashAmount"))
                    _whiteFlashMat.SetFloat("_FlashAmount", 1f);
                if (_whiteFlashMat.HasProperty("_Color"))
                    _whiteFlashMat.SetColor("_Color", new Color(1f, 0.99f, 0.95f, 1f));
            }
            return _whiteFlashMat;
        }

        public static Material GetGoldFlashMaterial()
        {
            if (_goldFlashMat == null)
            {
                Shader sh = Shader.Find("RoadforHead/SpriteHitFlash2D");
                if (sh == null) sh = Shader.Find("GUI/Text Shader");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                _goldFlashMat = new Material(sh);
                if (_goldFlashMat.HasProperty("_FlashColor"))
                    _goldFlashMat.SetColor("_FlashColor", new Color(1f, 0.88f, 0.34f, 1f));
                if (_goldFlashMat.HasProperty("_FlashAmount"))
                    _goldFlashMat.SetFloat("_FlashAmount", 1f);
                if (_goldFlashMat.HasProperty("_Color"))
                    _goldFlashMat.SetColor("_Color", new Color(1f, 0.88f, 0.34f, 1f));
            }
            return _goldFlashMat;
        }

        public static Sprite GetBarPixelSprite()
        {
            if (_barPixelSprite == null)
            {
                Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                Color[] cols = new Color[16];
                for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
                tex.SetPixels(cols);
                tex.Apply();
                _barPixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4f);
            }
            return _barPixelSprite;
        }

        public static Sprite GetImpactStarSprite()
        {
            if (_impactStarSprite == null)
            {
                const int sz = 48;
                Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                float c = (sz - 1) * 0.5f;
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = Mathf.Abs(x - c);
                        float dy = Mathf.Abs(y - c);
                        float horiz = Mathf.Clamp01(1f - dx / 22f) * Mathf.Clamp01(1f - dy / 3.4f);
                        float vert = Mathf.Clamp01(1f - dy / 22f) * Mathf.Clamp01(1f - dx / 3.4f);
                        float diag1 = Mathf.Clamp01(1f - Mathf.Abs((x - c) - (y - c)) / 2.8f) * Mathf.Clamp01(1f - Mathf.Max(dx, dy) / 14f);
                        float diag2 = Mathf.Clamp01(1f - Mathf.Abs((x - c) + (y - c)) / 2.8f) * Mathf.Clamp01(1f - Mathf.Max(dx, dy) / 14f);
                        float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 7.5f);
                        float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(horiz, vert), Mathf.Max(Mathf.Max(diag1, diag2) * 0.85f, core)));
                        tex.SetPixel(x, y, a > 0.08f ? new Color(1f, 0.99f, 0.92f, a) : Color.clear);
                    }
                }
                tex.Apply();
                _impactStarSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 48f);
            }
            return _impactStarSprite;
        }

        private static Sprite GetExclaimSprite()
        {
            if (_exclaimSprite != null) return _exclaimSprite;
            const int sz = 32;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color clear = Color.clear;
            Color outline = new Color(0.10f, 0.04f, 0.06f, 1f);
            Color yellow = new Color(1f, 0.88f, 0.18f, 1f);
            Color core = new Color(1f, 0.99f, 0.84f, 1f);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    bool bar = x >= 13 && x <= 18 && y >= 11 && y <= 28;
                    bool dot = x >= 13 && x <= 18 && y >= 3 && y <= 8;
                    bool barO = x >= 12 && x <= 19 && y >= 10 && y <= 29;
                    bool dotO = x >= 12 && x <= 19 && y >= 2 && y <= 9;
                    if (bar || dot)
                        tex.SetPixel(x, y, (x >= 15 && x <= 16 && y >= 13 && y <= 26) ? core : yellow);
                    else if (barO || dotO)
                        tex.SetPixel(x, y, outline);
                    else
                        tex.SetPixel(x, y, clear);
                }
            }
            tex.Apply();
            _exclaimSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 32f);
            return _exclaimSprite;
        }

        public static AudioClip HitLightSfx => _hitLightSfx ?? (_hitLightSfx = RetroAudioGenerator.CreateHitLightClip());
        public static AudioClip HitHeavySfx => _hitHeavySfx ?? (_hitHeavySfx = RetroAudioGenerator.CreateHitHeavyClip());
        public static AudioClip HitCritSfx => _hitCritSfx ?? (_hitCritSfx = RetroAudioGenerator.CreateHitCritClip());
        public static AudioClip ShieldClangSfx => _shieldClangSfx ?? (_shieldClangSfx = RetroAudioGenerator.CreateShieldClangClip());
        public static AudioClip ParrySfx => _parrySfx ?? (_parrySfx = RetroAudioGenerator.CreateParryClip());
        public static AudioClip DiveSlamSfx => _diveSlamSfx ?? (_diveSlamSfx = RetroAudioGenerator.CreateDiveSlamClip());
        public static AudioClip TelegraphSfx => _telegraphSfx ?? (_telegraphSfx = RetroAudioGenerator.CreateTelegraphClip());
        public static AudioClip EnemyDeathSfx => _enemyDeathSfx ?? (_enemyDeathSfx = RetroAudioGenerator.CreateEnemyDeathClip());
        public static AudioClip PropBreakSfx => _propBreakSfx ?? (_propBreakSfx = RetroAudioGenerator.CreatePropBreakClip());
        public static AudioClip BellChimeSfx => _bellChimeSfx ?? (_bellChimeSfx = RetroAudioGenerator.CreateBellClip());
        public static AudioClip CloudstepSfx => _cloudstepSfx ?? (_cloudstepSfx = RetroAudioGenerator.CreateCloudstepClip());
        public static AudioClip EchoStrikeSfx => _echoStrikeSfx ?? (_echoStrikeSfx = RetroAudioGenerator.CreateEchoStrikeClip());

        private static void EnsureAudioPool()
        {
            if (_audioPool != null && _audioPoolRoot != null) return;
            _audioPoolRoot = new GameObject("CombatAudioPool2D");
            _audioPool = new AudioSource[10];
            for (int i = 0; i < _audioPool.Length; i++)
            {
                AudioSource src = _audioPoolRoot.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f; // Crisp 2D punchy combat audio!
                _audioPool[i] = src;
            }
            _audioPoolIndex = 0;
        }

        public static void PlaySfx(AudioClip clip, Vector3 pos, float volume = 0.85f, float pitchBase = 1f, float pitchJitter = 0.06f)
        {
            if (clip == null) return;
            bool isBell = clip == _bellChimeSfx || (!string.IsNullOrEmpty(clip.name) && clip.name.IndexOf("bell", System.StringComparison.OrdinalIgnoreCase) >= 0 && clip.name.IndexOf("crack", System.StringComparison.OrdinalIgnoreCase) < 0);
            if (isBell)
            {
                if (Time.unscaledTime - _lastBellPlayTime < BellGlobalCooldown) return;
                _lastBellPlayTime = Time.unscaledTime;
                volume *= 0.62f;
            }
            EnsureAudioPool();
            AudioSource src = _audioPool[_audioPoolIndex];
            _audioPoolIndex = (_audioPoolIndex + 1) % _audioPool.Length;
            src.pitch = Mathf.Clamp(pitchBase + Random.Range(-pitchJitter, pitchJitter), 0.55f, 1.85f);
            src.PlayOneShot(clip, volume);
        }

        /// <summary>Rate-limited warm cathedral bell toll — never spams on repeated strikes.</summary>
        public static void PlayBellSfx(AudioClip clip, Vector3 pos, float volume = 0.65f, float pitchBase = 0.98f)
        {
            AudioClip target = clip != null ? clip : BellChimeSfx;
            if (target == null) return;
            if (Time.unscaledTime - _lastBellPlayTime < BellGlobalCooldown) return;
            _lastBellPlayTime = Time.unscaledTime;
            EnsureAudioPool();
            AudioSource src = _audioPool[_audioPoolIndex];
            _audioPoolIndex = (_audioPoolIndex + 1) % _audioPool.Length;
            src.pitch = Mathf.Clamp(pitchBase + Random.Range(-0.04f, 0.04f), 0.65f, 1.35f);
            src.PlayOneShot(target, volume * 0.68f);
        }

        /// <summary>
        /// Dedicated enemy swing/snarl/cast SFX so enemy actions sound weighty and readable!
        /// </summary>
        public static void PlayEnemyAttackSfx(Vector3 pos, bool isHeavy = false, float pitch = 1f)
        {
            AudioClip clip = isHeavy ? DiveSlamSfx : HitLightSfx;
            PlaySfx(clip, pos, isHeavy ? 0.62f : 0.48f, isHeavy ? 0.72f * pitch : 0.82f * pitch, 0.05f);
        }

        public static void TriggerScreenFlash(Color color, float alpha = 0.22f, float duration = 0.12f)
        {
            if (_screenFlash == null)
            {
                GameObject canvasObj = new GameObject("CombatScreenFlash_Canvas");
                Canvas canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 120;
                GameObject imgObj = new GameObject("FlashOverlay");
                imgObj.transform.SetParent(canvasObj.transform, false);
                RectTransform rt = imgObj.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                Image img = imgObj.AddComponent<Image>();
                img.raycastTarget = false;
                img.color = Color.clear;
                _screenFlash = canvasObj.AddComponent<ScreenFlashRunner>();
                _screenFlash.overlay = img;
            }
            _screenFlash.Flash(color, alpha, duration);
        }

        /// <summary>
        /// Dead Cells-style punchy world-space floating damage / CRIT! / PARRY! / WALL SPLAT! popup!
        /// </summary>
        public static void SpawnDamagePopup(Vector3 worldPos, string text, Color color, float scale = 1.0f, float riseSpeed = 2.6f)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_popupFont == null)
            {
                _popupFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_popupFont == null) _popupFont = Font.CreateDynamicFontFromOSFont("Consolas", 28);
            }

            GameObject go = new GameObject($"Popup_{text}");
            go.transform.position = worldPos + new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.05f, 0.22f), 0f);

            // Crisp dark drop-shadow child for 100% contrast over bright flashes or dark caves
            GameObject shadowObj = new GameObject("Shadow");
            shadowObj.transform.SetParent(go.transform, false);
            shadowObj.transform.localPosition = new Vector3(0.045f, -0.045f, 0.01f);
            TextMesh shadowTm = shadowObj.AddComponent<TextMesh>();
            shadowTm.text = text;
            shadowTm.font = _popupFont;
            shadowTm.fontSize = 36;
            shadowTm.fontStyle = FontStyle.Bold;
            shadowTm.characterSize = 0.11f;
            shadowTm.anchor = TextAnchor.MiddleCenter;
            shadowTm.alignment = TextAlignment.Center;
            shadowTm.color = new Color(0.06f, 0.03f, 0.08f, 0.96f);
            MeshRenderer shadowMr = shadowObj.GetComponent<MeshRenderer>();
            if (shadowMr != null) shadowMr.sortingOrder = 33;

            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = _popupFont;
            tm.fontSize = 36;
            tm.fontStyle = FontStyle.Bold;
            tm.characterSize = 0.11f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 34;

            var runner = go.AddComponent<DamagePopupRunner>();
            runner.Init(tm, shadowTm, color, scale, riseSpeed);
        }

        public static void TriggerHitImpact(Vector3 pos, Vector2 hitDir, HitWeight weight, bool isCrit = false, int comboStep = 0)
        {
            Vector2 d = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector2.right;

            float hitStop;
            float shakeAmp;
            float shakeDur;
            float starScale;
            int sparkCount;
            Color primary;
            AudioClip clip;
            float pitchBase = 1f + Mathf.Clamp(comboStep, 0, 4) * 0.06f;

            switch (weight)
            {
                case HitWeight.Kill:
                    hitStop = 0.112f;
                    shakeAmp = 0.44f;
                    shakeDur = 0.19f;
                    starScale = 2.65f;
                    sparkCount = 24;
                    primary = new Color(1f, 0.84f, 0.34f, 1f);
                    clip = EnemyDeathSfx;
                    TriggerScreenFlash(new Color(0.86f, 0.14f, 0.18f), 0.16f, 0.12f);
                    PixelVFX.SpawnRingWave(pos, new Color(1f, 0.88f, 0.44f, 1f), 4.0f, 0.32f);
                    break;
                case HitWeight.Crit:
                    hitStop = 0.092f;
                    shakeAmp = 0.38f;
                    shakeDur = 0.16f;
                    starScale = 2.35f;
                    sparkCount = 20;
                    primary = new Color(1f, 0.90f, 0.28f, 1f);
                    clip = HitCritSfx;
                    TriggerScreenFlash(new Color(1f, 0.88f, 0.42f), 0.14f, 0.10f);
                    PixelVFX.SpawnRingWave(pos, new Color(1f, 0.92f, 0.42f, 1f), 3.3f, 0.28f);
                    break;
                case HitWeight.Heavy:
                    hitStop = 0.074f;
                    shakeAmp = 0.32f;
                    shakeDur = 0.14f;
                    starScale = 2.00f;
                    sparkCount = 16;
                    primary = new Color(1f, 0.78f, 0.38f, 1f);
                    clip = HitHeavySfx;
                    PixelVFX.SpawnRingWave(pos, new Color(1f, 0.82f, 0.42f, 0.92f), 2.7f, 0.24f);
                    break;
                case HitWeight.Medium:
                    hitStop = 0.056f;
                    shakeAmp = 0.24f;
                    shakeDur = 0.12f;
                    starScale = 1.62f;
                    sparkCount = 13;
                    primary = new Color(1f, 0.88f, 0.52f, 1f);
                    clip = HitHeavySfx;
                    break;
                default:
                    hitStop = 0.048f;
                    shakeAmp = 0.20f;
                    shakeDur = 0.10f;
                    starScale = 1.42f;
                    sparkCount = 11;
                    primary = new Color(1f, 0.92f, 0.62f, 1f);
                    clip = HitLightSfx;
                    break;
            }

            HitStopManager.Trigger(hitStop);
            CameraFollow.DirectionalShake(d, shakeAmp, shakeDur);
            PlaySfx(clip, pos, weight >= HitWeight.Crit ? 0.98f : 0.90f, pitchBase * 0.92f, 0.05f);
            // Layered bass flesh-thud underneath sharp metallic cleave so hits NEVER sound like cutting air!
            if (weight >= HitWeight.Medium)
                PlaySfx(PropBreakSfx, pos, 0.44f, 0.66f, 0.06f);

            SpawnImpactStar(pos, primary, starScale, isCrit ? 0.16f : 0.12f);
            PixelVFX.SpawnDirectionalBurst(pos, d, 38f, primary, sparkCount, weight >= HitWeight.Heavy ? 7.6f : 5.8f, 0.28f, 6.5f, weight >= HitWeight.Heavy ? 1.24f : 1.0f);
            // Rich Blasphemous arterial crimson blood ribbons, droplets & persistent floor stains!
            int bloodDrops = weight == HitWeight.Kill ? 34 : (weight >= HitWeight.Crit ? 26 : (weight >= HitWeight.Heavy ? 20 : 14));
            PixelVFX.SpawnBloodSplatter(pos, d, bloodDrops, weight >= HitWeight.Heavy || isCrit);
            PixelVFX.SpawnLightFlash(pos, primary, weight >= HitWeight.Heavy ? 3.8f : 2.8f, weight >= HitWeight.Heavy ? 5.6f : 4.2f, 0.16f);
        }

        public static void TriggerShieldClang(Vector3 pos, int hitDir)
        {
            HitStopManager.Trigger(0.044f);
            CameraFollow.DirectionalShake(new Vector2(-hitDir, 0.15f), 0.18f, 0.10f);
            PlaySfx(ShieldClangSfx, pos, 0.94f, 1.0f, 0.07f);
            SpawnImpactStar(pos, new Color(0.84f, 0.92f, 1f, 1f), 1.50f, 0.11f);
            SpawnDamagePopup(pos + Vector3.up * 0.55f, "GUARD!", new Color(0.76f, 0.90f, 1f, 1f), 0.86f, 2.2f);
            PixelVFX.SpawnDirectionalBurst(pos, new Vector2(-hitDir, 0.45f), 65f, new Color(0.86f, 0.94f, 1f, 1f), 12, 5.8f, 0.24f, 9f, 0.95f);
            PixelVFX.SpawnRingWave(pos, new Color(0.76f, 0.88f, 1f, 0.92f), 1.9f, 0.20f);
            PixelVFX.SpawnLightFlash(pos, new Color(0.82f, 0.92f, 1f, 1f), 2.8f, 4.0f, 0.14f);
        }

        public static void TriggerPerfectParry(Vector3 pos)
        {
            HitStopManager.Trigger(0.095f);
            CameraFollow.Shake(0.32f, 0.16f);
            TriggerScreenFlash(new Color(1f, 0.95f, 0.52f), 0.26f, 0.15f);
            PlaySfx(ParrySfx, pos, 1.0f, 1.0f, 0.03f);
            SpawnImpactStar(pos, new Color(1f, 0.95f, 0.45f, 1f), 2.75f, 0.18f);
            SpawnDamagePopup(pos + Vector3.up * 0.85f, "PARRY!", new Color(1f, 0.94f, 0.32f, 1f), 1.28f, 3.0f);
            PixelVFX.SpawnRingWave(pos, new Color(1f, 0.94f, 0.48f, 1f), 4.6f, 0.34f);
            PixelVFX.SpawnRingWave(pos, new Color(1f, 1f, 0.88f, 0.95f), 2.8f, 0.20f);
            PixelVFX.SpawnBurst(pos, new Color(1f, 0.94f, 0.48f, 1f), 24, 7.2f, 0.34f, 3.5f, 1.15f);
            PixelVFX.SpawnLightFlash(pos, new Color(1f, 0.92f, 0.44f, 1f), 4.6f, 7.4f, 0.24f);
        }

        public static void TriggerDiveSlamImpact(Vector3 groundPos)
        {
            HitStopManager.Trigger(0.064f);
            CameraFollow.DirectionalShake(Vector2.down, 0.40f, 0.20f);
            TriggerScreenFlash(new Color(1f, 0.84f, 0.42f), 0.18f, 0.12f);
            PlaySfx(DiveSlamSfx, groundPos, 0.98f, 1.0f, 0.04f);
            SpawnImpactStar(groundPos + Vector3.up * 0.35f, new Color(1f, 0.86f, 0.36f, 1f), 2.55f, 0.16f);
            PixelVFX.SpawnRingWave(groundPos + Vector3.up * 0.25f, new Color(1f, 0.86f, 0.38f, 1f), 5.0f, 0.34f);
            PixelVFX.SpawnDirectionalBurst(groundPos + Vector3.up * 0.15f, Vector2.left + Vector2.up * 0.35f, 28f, new Color(1f, 0.84f, 0.42f, 1f), 12, 7.2f, 0.32f, 12f, 1.1f);
            PixelVFX.SpawnDirectionalBurst(groundPos + Vector3.up * 0.15f, Vector2.right + Vector2.up * 0.35f, 28f, new Color(1f, 0.84f, 0.42f, 1f), 12, 7.2f, 0.32f, 12f, 1.1f);
            PixelVFX.SpawnSmokePuff(groundPos + Vector3.up * 0.2f, new Color(0.82f, 0.76f, 0.66f, 0.65f), 8, 3.2f, 0.42f, 0.55f, 1.85f, 0.8f);
            PixelVFX.SpawnLightFlash(groundPos + Vector3.up * 0.5f, new Color(1f, 0.86f, 0.40f, 1f), 4.2f, 6.8f, 0.24f);
        }

        public static void SpawnTelegraphAlert(Transform target, Vector3 localOffset, float duration = 0.34f)
        {
            if (target == null) return;
            GameObject go = new GameObject("TelegraphExclaim");
            go.transform.SetParent(target, false);
            go.transform.localPosition = localOffset;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetExclaimSprite();
            sr.material = PixelVFX.GetUnlitMaterial();
            sr.sortingOrder = 30;
            sr.color = new Color(1f, 0.94f, 0.36f, 1f);

            var runner = go.AddComponent<TelegraphAlertRunner>();
            runner.Init(sr, duration);
            PlaySfx(TelegraphSfx, target.position + localOffset, 0.62f, 1.0f, 0.05f);
        }

        public static void SpawnImpactStar(Vector3 pos, Color color, float maxScale = 1.5f, float duration = 0.11f)
        {
            GameObject go = new GameObject("ImpactStar");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 45f));
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetImpactStarSprite();
            sr.material = PixelVFX.GetUnlitMaterial();
            sr.color = color;
            sr.sortingOrder = 29;
            var runner = go.AddComponent<ImpactStarRunner>();
            runner.Init(sr, maxScale, duration, color);
        }
    }

    public class ScreenFlashRunner : MonoBehaviour
    {
        public Image overlay;
        private Color _col;
        private float _peakAlpha;
        private float _dur;
        private float _age;
        private bool _active;

        public void Flash(Color c, float alpha, float duration)
        {
            _col = c;
            _peakAlpha = Mathf.Clamp(alpha, 0f, 0.45f);
            _dur = Mathf.Max(0.04f, duration);
            _age = 0f;
            _active = true;
            if (overlay != null) overlay.color = new Color(_col.r, _col.g, _col.b, _peakAlpha);
        }

        private void Update()
        {
            if (!_active || overlay == null) return;
            _age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_age / _dur);
            overlay.color = new Color(_col.r, _col.g, _col.b, _peakAlpha * (1f - t * t));
            if (t >= 1f)
            {
                _active = false;
                overlay.color = Color.clear;
            }
        }
    }

    public class DamagePopupRunner : MonoBehaviour
    {
        private TextMesh _tm;
        private TextMesh _shadow;
        private Color _col;
        private float _baseScale;
        private Vector3 _vel;
        private float _age;
        private const float Lifetime = 0.68f;

        public void Init(TextMesh tm, TextMesh shadow, Color color, float scale, float riseSpeed)
        {
            _tm = tm;
            _shadow = shadow;
            _col = color;
            _baseScale = Mathf.Max(0.5f, scale);
            _vel = new Vector3(Random.Range(-0.75f, 0.75f), riseSpeed, 0f);
            transform.localScale = Vector3.one * (_baseScale * 0.45f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            if (_age >= Lifetime)
            {
                Destroy(gameObject);
                return;
            }

            _vel.y -= 5.2f * dt;
            _vel.x *= Mathf.Clamp01(1f - 3.5f * dt);
            transform.position += _vel * dt;

            float t = _age / Lifetime;
            // Elastic Dead Cells punch-pop in first 18%, then settle & fade
            float pop = t < 0.18f
                ? Mathf.Lerp(0.45f, 1.32f, t / 0.18f)
                : Mathf.Lerp(1.32f, 0.92f, Mathf.Clamp01((t - 0.18f) / 0.25f));
            transform.localScale = Vector3.one * (_baseScale * pop);

            float alpha = t < 0.55f ? 1f : Mathf.Clamp01(1f - (t - 0.55f) / 0.45f);
            if (_tm != null) _tm.color = new Color(_col.r, _col.g, _col.b, alpha);
            if (_shadow != null) _shadow.color = new Color(0.06f, 0.03f, 0.08f, alpha * 0.95f);
        }
    }

    public class ImpactStarRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _maxScale;
        private float _dur;
        private float _age;
        private Color _col;

        public void Init(SpriteRenderer sr, float maxScale, float duration, Color color)
        {
            _sr = sr;
            _maxScale = maxScale;
            _dur = Mathf.Max(0.04f, duration);
            _col = color;
            transform.localScale = Vector3.one * (_maxScale * 0.35f);
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            if (_age >= _dur)
            {
                Destroy(gameObject);
                return;
            }
            float t = _age / _dur;
            float s = t < 0.35f
                ? Mathf.Lerp(_maxScale * 0.35f, _maxScale, t / 0.35f)
                : Mathf.Lerp(_maxScale, _maxScale * 0.15f, (t - 0.35f) / 0.65f);
            transform.localScale = Vector3.one * s;
            if (_sr != null)
            {
                Color c = _col;
                c.a = Mathf.Clamp01(1f - t * t);
                _sr.color = c;
            }
        }
    }

    public class TelegraphAlertRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _dur;
        private float _age;
        private Vector3 _baseLocalPos;

        public void Init(SpriteRenderer sr, float duration)
        {
            _sr = sr;
            _dur = Mathf.Max(0.16f, duration);
            _baseLocalPos = transform.localPosition;
            transform.localScale = Vector3.one * 0.25f;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _dur)
            {
                Destroy(gameObject);
                return;
            }
            float t = _age / _dur;
            float pop = t < 0.22f
                ? Mathf.Lerp(0.25f, 1.38f, t / 0.22f)
                : Mathf.Lerp(1.38f, 0.92f, Mathf.Clamp01((t - 0.22f) / 0.35f));
            transform.localScale = Vector3.one * pop;
            transform.localPosition = _baseLocalPos + new Vector3(0f, Mathf.Sin(t * Mathf.PI) * 0.28f, 0f);
            if (_sr != null)
            {
                float alpha = t > 0.72f ? Mathf.Clamp01((1f - t) / 0.28f) : 1f;
                _sr.color = t < 0.25f ? new Color(1f, 0.98f, 0.72f, alpha) : new Color(1f, 0.85f, 0.18f, alpha);
            }
        }
    }
}
