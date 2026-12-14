using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using RoadforHead.Core;
using RoadforHead.Player;
using RoadforHead.World;

namespace RoadforHead.Cutscene
{
    /// <summary>
    /// Wordless, emotional Final Ending Cutscene triggered automatically when "Başsızların Gölgesi" is defeated:
    /// 1. The Ancestor Statue Head falls gently to the summit altar, purged of shadow into warm gold;
    ///    the Traveler approaches and levitates it with golden staff resonance.
    /// 2. Smooth fade to black -> transitions seamlessly back to Room 0 Village Plaza.
    /// 3. Traveler ascends the statue plinth and restores the head onto the headless Ancestor Statue.
    /// 4. Massive golden Resonance Wave sweeps the village: all censers reignite, bleak sky transforms
    ///    into warm golden sunset, and kneeling villagers rise in awe.
    /// 5. Traveler strikes staff to the stone; camera ascends up the illuminated monument -> fade to black
    ///    -> minimalist gothic title card appears.
    /// </summary>
    public class EndingCutsceneManager : MonoBehaviour
    {
        [Header("Core References")]
        public PlayerController player;
        public CameraFollow cameraFollow;
        public Light2D globalLight;

        [Header("Village Restoration Targets (Room 0)")]
        public SpriteRenderer statueRenderer;
        public Sprite statueIntactSprite;
        public SpriteRenderer statueAuraRenderer;
        public Light2D statueAuraLight;
        public ParticleSystem statueMysticDust;
        public AmbientTorch[] villageCensers;
        public SpriteRenderer elderRenderer;
        public Sprite elderNormalSprite;
        public SpriteRenderer youngVillagerRenderer;
        public Sprite youngNormalSprite;

        [Header("Dropped Head & Audio")]
        public Sprite statueHeadSprite;
        public AudioSource audioSource;
        public AudioClip bellChimeSfx;
        public AudioClip shrineSfx;

        [Header("Lighting")]
        public Color restoredWarmSunsetColor = new Color(1.0f, 0.88f, 0.66f, 1f);
        public float restoredWarmSunsetIntensity = 1.12f;

        private bool _playing;

        public void PlayEndingSequence(Vector3 headDropPos)
        {
            if (_playing) return;
            _playing = true;
            StartCoroutine(EndingSequenceRoutine(headDropPos));
        }

        private IEnumerator EndingSequenceRoutine(Vector3 headDropPos)
        {
            if (player != null) player.ControlsEnabled = false;
            if (DiegeticHUD.Instance != null) DiegeticHUD.Instance.SetVisible(false);

            // Build clean runtime overlay for fade-to-black & minimalist gothic ending title
            GameObject fadeCanvasObj = CreateEndingOverlay(out Image fadeOverlay, out Text titleText, out Text subtitleText);

            // -----------------------------------------------------------------
            // ACT 1: PURGED ANCESTOR HEAD DROPS TO THE SUMMIT ALTAR
            // -----------------------------------------------------------------
            GameObject droppedHead = new GameObject("PurgedAncestorHead");
            droppedHead.transform.position = headDropPos + Vector3.up * 2.2f;
            SpriteRenderer headSr = droppedHead.AddComponent<SpriteRenderer>();
            headSr.sprite = statueHeadSprite;
            headSr.material = PixelVFX.GetUnlitMaterial();
            headSr.sortingOrder = 15;

            GameObject headLightObj = new GameObject("HeadGoldLight");
            headLightObj.transform.SetParent(droppedHead.transform, false);
            Light2D headLight = headLightObj.AddComponent<Light2D>();
            headLight.lightType = Light2D.LightType.Point;
            headLight.color = new Color(1f, 0.88f, 0.45f, 1f);
            headLight.intensity = 2.4f;
            headLight.pointLightOuterRadius = 5.2f;

            // Gentle descent onto the stone altar
            float dropT = 0f;
            Vector3 startH = droppedHead.transform.position;
            while (dropT < 0.85f)
            {
                dropT += Time.deltaTime;
                float u = Mathf.Clamp01(dropT / 0.85f);
                droppedHead.transform.position = Vector3.Lerp(startH, headDropPos, 1f - Mathf.Pow(1f - u, 2.5f));
                yield return null;
            }
            PixelVFX.SpawnRingWave(headDropPos, new Color(1f, 0.92f, 0.55f, 0.95f), 3.2f, 0.45f);
            if (audioSource != null && bellChimeSfx != null) audioSource.PlayOneShot(bellChimeSfx, 0.85f);

            if (cameraFollow != null) cameraFollow.SetCutsceneTarget(headDropPos + Vector3.up * 1.4f, 0.8f);
            CameraFollow.SetZoom(0.88f, 2.5f);
            yield return new WaitForSeconds(0.8f);

            // Traveler approaches & raises staff to levitate the purified head in golden resonance
            if (player != null)
            {
                Vector3 approachPos = new Vector3(headDropPos.x - 1.8f, headDropPos.y - 0.5f, 0f);
                player.SetFacing(1);
                float walkT = 0f;
                Vector3 pStart = player.transform.position;
                while (walkT < 1.1f)
                {
                    walkT += Time.deltaTime;
                    player.TeleportTo(Vector3.Lerp(pStart, approachPos, Mathf.Clamp01(walkT / 1.1f)));
                    yield return null;
                }
                player.PlayStaffRaiseCue();
            }

            // Head levitates gracefully skyward in golden sparkles
            float levT = 0f;
            while (levT < 1.4f)
            {
                levT += Time.deltaTime;
                float u = levT / 1.4f;
                droppedHead.transform.position = headDropPos + Vector3.up * (u * 2.1f);
                if (Random.value < 0.35f)
                    PixelVFX.SpawnBurst(droppedHead.transform.position, new Color(1f, 0.92f, 0.55f, 1f), 1, 2.2f, 0.42f, -0.5f, 0.85f);
                yield return null;
            }

            // -----------------------------------------------------------------
            // ACT 2: SMOOTH FADE BACK TO ROOM 0 VILLAGE PLAZA
            // -----------------------------------------------------------------
            yield return FadeOverlay(fadeOverlay, 0f, 1f, 1.1f);

            if (cameraFollow != null)
            {
                cameraFollow.TransitionToRoom(new Vector2(-4.5f, 3.0f), new Vector2(4.5f, 4.4f), 12f, true);
                cameraFollow.SetCutsceneTarget(new Vector2(0f, 3.6f), 0.5f, true);
            }
            CameraFollow.SetZoom(0.95f, 8f);

            if (player != null)
            {
                player.TeleportTo(new Vector3(-2.4f, 0.0f, 0f));
                player.SetFacing(1);
            }
            droppedHead.transform.position = new Vector3(-1.2f, 2.2f, 0f);

            yield return new WaitForSeconds(0.35f);
            yield return FadeOverlay(fadeOverlay, 1f, 0f, 1.1f);

            // -----------------------------------------------------------------
            // ACT 3: RESTORING THE HEAD & VILLAGE GOLDEN AWAKENING!
            // -----------------------------------------------------------------
            if (player != null) player.PlayStaffRaiseCue();
            Vector3 neckTarget = statueRenderer != null
                ? statueRenderer.transform.position + new Vector3(0f, 6.2f, 0f)
                : new Vector3(0f, 6.2f, 0f);

            float riseT = 0f;
            Vector3 hFrom = droppedHead.transform.position;
            while (riseT < 1.65f)
            {
                riseT += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, riseT / 1.65f);
                droppedHead.transform.position = Vector3.Lerp(hFrom, neckTarget, u);
                if (cameraFollow != null) cameraFollow.SetCutsceneTarget(Vector2.Lerp(new Vector2(0f, 3.6f), new Vector2(0f, 5.2f), u), 0.4f);
                yield return null;
            }

            // THE MOMENT OF RESTORATION!
            Destroy(droppedHead);
            if (statueRenderer != null && statueIntactSprite != null) statueRenderer.sprite = statueIntactSprite;
            if (statueAuraRenderer != null) statueAuraRenderer.enabled = true;
            if (statueAuraLight != null) statueAuraLight.intensity = 2.6f;
            if (statueMysticDust != null) statueMysticDust.Stop();

            if (audioSource != null && shrineSfx != null) audioSource.PlayOneShot(shrineSfx, 1.0f);
            CameraFollow.Shake(0.28f, 0.42f);
            PixelVFX.SpawnRingWave(neckTarget, new Color(1f, 0.94f, 0.56f, 1f), 11.5f, 1.15f);
            PixelVFX.SpawnRingWave(neckTarget, new Color(1f, 0.84f, 0.36f, 0.85f), 7.5f, 0.85f);
            PixelVFX.SpawnBurst(neckTarget, new Color(1f, 0.94f, 0.58f, 1f), 28, 6.2f, 0.85f, 1.2f, 1.15f);
            PixelVFX.SpawnLightFlash(neckTarget, new Color(1f, 0.92f, 0.55f, 1f), 5.0f, 14.0f, 0.85f);

            // Reignite all village censers & transition sky back to warm golden sunset!
            if (villageCensers != null)
            {
                foreach (var c in villageCensers)
                {
                    if (c == null) continue;
                    c.Ignite();
                    PixelVFX.SpawnLightFlash(c.transform.position + Vector3.up * 1.2f, new Color(1f, 0.78f, 0.36f, 1f), 2.4f, 4.0f, 0.35f);
                }
            }

            // Kneeling villagers rise in awe and face the restored Ancestor Statue!
            if (elderRenderer != null && elderNormalSprite != null) elderRenderer.sprite = elderNormalSprite;
            if (youngVillagerRenderer != null && youngNormalSprite != null) youngVillagerRenderer.sprite = youngNormalSprite;

            if (globalLight != null)
            {
                Color startCol = globalLight.color;
                float startInt = globalLight.intensity;
                float lt = 0f;
                while (lt < 2.0f)
                {
                    lt += Time.deltaTime;
                    float u = Mathf.SmoothStep(0f, 1f, lt / 2.0f);
                    globalLight.color = Color.Lerp(startCol, restoredWarmSunsetColor, u);
                    globalLight.intensity = Mathf.Lerp(startInt, restoredWarmSunsetIntensity, u);
                    yield return null;
                }
            }

            // Traveler strikes staff to stone, camera drifts reverently skyward -> Final Title!
            if (audioSource != null && bellChimeSfx != null) audioSource.PlayOneShot(bellChimeSfx, 0.9f);
            if (cameraFollow != null) cameraFollow.SetCutsceneTarget(new Vector2(0f, 6.6f), 2.2f);
            CameraFollow.SetZoom(0.92f, 0.8f);
            yield return new WaitForSeconds(2.4f);

            yield return FadeOverlay(fadeOverlay, 0f, 1f, 1.6f);

            // Minimalist gothic pixel final card
            float tt = 0f;
            while (tt < 1.4f)
            {
                tt += Time.deltaTime;
                float a = Mathf.Clamp01(tt / 1.4f);
                titleText.color = new Color(0.98f, 0.88f, 0.56f, a);
                subtitleText.color = new Color(0.84f, 0.78f, 0.72f, a * 0.85f);
                yield return null;
            }
        }

        private IEnumerator FadeOverlay(Image overlay, float fromA, float toA, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, duration));
                overlay.color = new Color(0.05f, 0.04f, 0.07f, Mathf.Lerp(fromA, toA, u));
                yield return null;
            }
            overlay.color = new Color(0.05f, 0.04f, 0.07f, toA);
        }

        private GameObject CreateEndingOverlay(out Image fadeImage, out Text titleText, out Text subtitleText)
        {
            GameObject canvasObj = new GameObject("EndingCutsceneOverlay");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            GameObject bgObj = new GameObject("FadeBlack");
            bgObj.transform.SetParent(canvasObj.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            fadeImage = bgObj.AddComponent<Image>();
            fadeImage.color = new Color(0.05f, 0.04f, 0.07f, 0f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject titleObj = new GameObject("EndingTitle");
            titleObj.transform.SetParent(canvasObj.transform, false);
            RectTransform tRt = titleObj.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 0.56f); tRt.anchorMax = new Vector2(0.5f, 0.56f);
            tRt.sizeDelta = new Vector2(920f, 120f);
            titleText = titleObj.AddComponent<Text>();
            titleText.font = font;
            titleText.fontSize = 54;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.text = "ROAD FOR HEAD";
            titleText.color = new Color(0.98f, 0.88f, 0.56f, 0f);

            GameObject subObj = new GameObject("EndingSubtitle");
            subObj.transform.SetParent(canvasObj.transform, false);
            RectTransform sRt = subObj.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.44f); sRt.anchorMax = new Vector2(0.5f, 0.44f);
            sRt.sizeDelta = new Vector2(820f, 64f);
            subtitleText = subObj.AddComponent<Text>();
            subtitleText.font = font;
            subtitleText.fontSize = 24;
            subtitleText.alignment = TextAnchor.MiddleCenter;
            subtitleText.text = "THE RESONANCE IS RESTORED";
            subtitleText.color = new Color(0.84f, 0.78f, 0.72f, 0f);

            return canvasObj;
        }
    }
}
