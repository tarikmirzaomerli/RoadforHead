using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;
using RoadforHead.World;

namespace RoadforHead.Cutscene
{
    /// <summary>
    /// Phase 3 Blasphemous-inspired Wordless Opening Cutscene (0–11s):
    /// Scene 1 (0–3.5s): Illuminated peaceful village under the Ancestor Statue's warm golden Protection Aura.
    /// Scene 2 (3.5–7.5s): Shadow lightning strike severs the statue's head -> Golden Aura extinguishes,
    ///   all village censers go out, light falls into cold bleak blue-grey, villagers collapse to their knees,
    ///   and the Shadow Thief glides eastward carrying the glowing head.
    /// Scene 3 (7.5–11.0s): Traveler gazes upon the kneeling villagers and headless statue, raises the bell-staff
    ///   skyward (Cutscene_RaiseStaff), piercing the gloom with golden bell light as gameplay seamlessly begins.
    /// </summary>
    public class OpeningCutsceneManager : MonoBehaviour
    {
        [Header("Scene References")]
        public PlayerController player;
        public CameraFollow cameraFollow;
        public Light2D globalLight;

        [Header("Ancestor Statue (80x112) & Golden Protection Aura")]
        public SpriteRenderer statueRenderer;
        public Sprite statueIntactSprite;
        public Sprite statueHeadlessSprite;
        public SpriteRenderer statueAuraRenderer;
        public Light2D statueAuraLight;
        public ParticleSystem statueMysticDust;

        [Header("Village Censers (Extinguished Upon Theft)")]
        public AmbientTorch[] villageCensers;

        [Header("Shadow Thief & Stolen Head (12-Frame Fluid Cloak)")]
        public Transform shadowThiefTransform;
        public SpriteRenderer shadowThiefRenderer;
        public Sprite[] thiefFrames;
        public Sprite thiefFrame0;
        public Sprite thiefFrame1;
        public SpriteRenderer carriedHeadRenderer;
        public Light2D stolenHeadLight;

        [Header("Villagers (Peaceful -> Kneeling in Despair)")]
        public Transform elderTransform;
        public SpriteRenderer elderRenderer;
        public Sprite elderNormalSprite;
        public Sprite elderKneelSprite;

        public Transform youngVillagerTransform;
        public SpriteRenderer youngVillagerRenderer;
        public Sprite youngNormalSprite;
        public Sprite youngKneelSprite;

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip thiefStealSfx;
        public AudioClip bellChimeSfx;

        [Header("Atmospheric Lighting States")]
        public Color warmAuraDayColor = new Color(1f, 0.90f, 0.72f, 1f);
        public float warmAuraDayIntensity = 0.94f;
        public Color shadowStrikeColor = new Color(0.32f, 0.22f, 0.48f, 1f);
        public float shadowStrikeIntensity = 0.42f;
        public Color cursedVillageColor = new Color(0.76f, 0.82f, 0.94f, 1f); // Bright readable twilight so local warm lights pop!
        public float cursedVillageIntensity = 0.76f;

        private bool _cutsceneFinished;
        private Coroutine _cutsceneCoroutine;
        private float _thiefAnimTimer;
        private int _thiefFrameIndex;

        private void Awake()
        {
            if (thiefStealSfx == null) thiefStealSfx = RetroAudioGenerator.CreateThiefStealClip();
            if (bellChimeSfx == null) bellChimeSfx = RetroAudioGenerator.CreateBellClip();
        }

        private void Start()
        {
            DiegeticHUD.Instance?.SetCutsceneSkipPrompt(true);
            _cutsceneCoroutine = StartCoroutine(PlayOpeningSequence());
        }

        private void Update()
        {
            if (!_cutsceneFinished && GameInput.SkipCutsceneDown())
            {
                SkipCutscene();
            }

            if (statueAuraRenderer != null && statueAuraRenderer.enabled)
            {
                float pulse = 1.0f + 0.06f * Mathf.Sin(Time.time * 2.4f);
                statueAuraRenderer.transform.localScale = Vector3.one * pulse;
            }

            if (shadowThiefRenderer != null && shadowThiefRenderer.gameObject.activeSelf)
            {
                if (thiefFrames != null && thiefFrames.Length > 0)
                {
                    _thiefAnimTimer += Time.deltaTime;
                    if (_thiefAnimTimer >= 0.08f)
                    {
                        _thiefAnimTimer = 0f;
                        _thiefFrameIndex = (_thiefFrameIndex + 1) % thiefFrames.Length;
                        shadowThiefRenderer.sprite = thiefFrames[_thiefFrameIndex];
                    }
                }
                else if (thiefFrame0 != null && thiefFrame1 != null)
                {
                    _thiefAnimTimer += Time.deltaTime;
                    if (_thiefAnimTimer >= 0.13f)
                    {
                        _thiefAnimTimer = 0f;
                        _thiefFrameIndex = 1 - _thiefFrameIndex;
                        shadowThiefRenderer.sprite = _thiefFrameIndex == 0 ? thiefFrame0 : thiefFrame1;
                    }
                }
            }
        }

        private IEnumerator PlayOpeningSequence()
        {
            // Initial setup: Warm illuminated village protected by the Ancestor Statue's golden aura
            if (player != null)
            {
                player.ControlsEnabled = false;
                player.SetFacing(1);
            }
            if (DiegeticHUD.Instance != null) DiegeticHUD.Instance.SetVisible(false);

            if (statueRenderer != null && statueIntactSprite != null) statueRenderer.sprite = statueIntactSprite;
            if (statueAuraRenderer != null) statueAuraRenderer.enabled = true;
            if (statueAuraLight != null) statueAuraLight.intensity = 2.1f;
            if (statueMysticDust != null) statueMysticDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            if (villageCensers != null)
            {
                foreach (var c in villageCensers)
                    if (c != null) c.Ignite();
            }

            if (elderRenderer != null && elderNormalSprite != null)
            {
                elderRenderer.sprite = elderNormalSprite;
                elderRenderer.flipX = false;
            }
            if (youngVillagerRenderer != null && youngNormalSprite != null)
            {
                youngVillagerRenderer.sprite = youngNormalSprite;
                youngVillagerRenderer.flipX = true;
            }
            if (shadowThiefTransform != null) shadowThiefTransform.gameObject.SetActive(false);
            if (carriedHeadRenderer != null) carriedHeadRenderer.enabled = false;
            if (stolenHeadLight != null) stolenHeadLight.enabled = false;

            if (globalLight != null)
            {
                globalLight.color = warmAuraDayColor;
                globalLight.intensity = warmAuraDayIntensity;
            }

            // =================================================================
            // SCENE 1 (0.0 – 3.5s): ILLUMINATED, PEACEFUL VILLAGE & STATUE AURA
            // =================================================================
            Vector2 statueFocus = statueRenderer != null
                ? (Vector2)statueRenderer.transform.position + new Vector2(0f, 3.6f)
                : new Vector2(0f, 3.6f);

            if (cameraFollow != null)
            {
                cameraFollow.SetCutsceneTarget(statueFocus, 0.8f, snapImmediately: true);
            }
            CameraFollow.SetZoom(0.96f, 6f);
            yield return new WaitForSeconds(1.2f);

            // Slow, reverent upward drift toward the glowing golden eyes & forehead symbol
            if (cameraFollow != null)
            {
                cameraFollow.SetCutsceneTarget(statueFocus + new Vector2(0f, 0.85f), 1.6f);
            }
            CameraFollow.SetZoom(0.90f, 1.5f);
            yield return new WaitForSeconds(2.3f);

            // =================================================================
            // SCENE 2 (3.5 – 7.5s): SHADOW STRIKE, HEAD STOLEN, LIGHTS DIE!
            // =================================================================
            // Sudden dark purple eclipse + ominous rumble
            StartCoroutine(LerpGlobalLight(warmAuraDayColor, warmAuraDayIntensity, shadowStrikeColor, shadowStrikeIntensity, 0.48f));
            CameraFollow.Shake(0.11f, 0.45f);
            yield return new WaitForSeconds(0.45f);

            Vector3 statueHeadPos = statueRenderer != null
                ? statueRenderer.transform.position + new Vector3(0f, 6.2f, 0f)
                : new Vector3(0f, 6.2f, 0f);

            // Shadow Thief dives down onto the Ancestor Statue's head
            if (shadowThiefTransform != null)
            {
                shadowThiefTransform.gameObject.SetActive(true);
                Vector3 swoopStart = statueHeadPos + new Vector3(11.5f, 3.8f, 0f);
                shadowThiefTransform.position = swoopStart;
                if (shadowThiefRenderer != null) shadowThiefRenderer.flipX = true;

                float swoopDur = 0.65f;
                float t = 0f;
                while (t < swoopDur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / swoopDur);
                    float ease = 1f - Mathf.Pow(1f - u, 2.5f);
                    Vector3 pos = Vector3.Lerp(swoopStart, statueHeadPos + new Vector3(0.3f, 0.1f, 0f), ease);
                    pos.y -= Mathf.Sin(u * Mathf.PI) * 0.9f;
                    shadowThiefTransform.position = pos;

                    if (Random.value < 0.60f)
                    {
                        PixelVFX.SpawnSmokePuff(pos, new Color(0.16f, 0.08f, 0.26f, 0.62f), 1, 1.2f, 0.48f, 0.55f, 1.55f, 0.3f);
                        PixelVFX.SpawnBurst(pos, new Color(0.42f, 0.24f, 0.65f, 0.90f), 2, 2.0f, 0.34f, 0.4f, 0.95f);
                    }
                    yield return null;
                }
            }

            // LIGHTNING / SHADOW SEVERING STRIKE!
            if (audioSource != null && thiefStealSfx != null) audioSource.PlayOneShot(thiefStealSfx, 1.0f);
            if (globalLight != null)
            {
                globalLight.color = new Color(0.95f, 0.88f, 1f, 1f);
                globalLight.intensity = 2.0f; // Stark 0.08s lightning flash!
            }
            CameraFollow.PulseZoom(0.82f, 0.35f, 16f);
            CameraFollow.Shake(0.42f, 0.48f);
            HitStopManager.Trigger(0.06f);

            // Swap to headless statue & shatter stone debris + shadow ring
            if (statueRenderer != null && statueHeadlessSprite != null) statueRenderer.sprite = statueHeadlessSprite;
            if (statueAuraRenderer != null) statueAuraRenderer.enabled = false;
            if (statueAuraLight != null) statueAuraLight.intensity = 0f;
            if (statueMysticDust != null) statueMysticDust.Play();

            if (carriedHeadRenderer != null) carriedHeadRenderer.enabled = true;
            if (stolenHeadLight != null) stolenHeadLight.enabled = true;

            PixelVFX.SpawnBurst(statueHeadPos, new Color(0.68f, 0.64f, 0.58f, 1f), 22, 5.8f, 0.72f, 10f, 1.15f);
            PixelVFX.SpawnBurst(statueHeadPos, new Color(0.58f, 0.32f, 0.85f, 0.95f), 16, 4.8f, 0.54f, 2f, 1.05f);
            PixelVFX.SpawnSmokePuff(statueHeadPos, new Color(0.18f, 0.10f, 0.28f, 0.72f), 7, 2.4f, 0.75f, 0.65f, 2.2f, 0.5f);
            PixelVFX.SpawnRingWave(statueHeadPos, new Color(0.78f, 0.58f, 0.98f, 0.98f), 4.6f, 0.48f);
            PixelVFX.SpawnLightFlash(statueHeadPos, new Color(0.75f, 0.55f, 1f, 1f), 4.5f, 9.5f, 0.38f);

            yield return new WaitForSeconds(0.10f);

            // CRITICAL STORY BEAT: Village Censers Extinguish & World Plunges Into Cold Bleak Blue-Grey!
            if (villageCensers != null)
            {
                foreach (var c in villageCensers)
                    if (c != null) c.Extinguish();
            }
            StartCoroutine(LerpGlobalLight(shadowStrikeColor, shadowStrikeIntensity, cursedVillageColor, cursedVillageIntensity, 1.1f));

            // Villagers collapse onto their knees in despair!
            if (elderRenderer != null && elderKneelSprite != null) elderRenderer.sprite = elderKneelSprite;
            if (youngVillagerRenderer != null && youngKneelSprite != null) youngVillagerRenderer.sprite = youngKneelSprite;

            yield return new WaitForSeconds(0.28f);

            // Shadow Thief glides swiftly eastward carrying the glowing head toward the Ancient Eastern Gate
            if (shadowThiefTransform != null)
            {
                if (shadowThiefRenderer != null) shadowThiefRenderer.flipX = false;
                Vector3 fleeStart = shadowThiefTransform.position;
                Vector3 fleeEnd = statueHeadPos + new Vector3(17.5f, -0.6f, 0f);

                if (cameraFollow != null)
                {
                    cameraFollow.SetCutsceneTarget(statueFocus + new Vector2(3.8f, 0.2f), 0.7f);
                }

                float fleeDur = 1.45f;
                float t = 0f;
                while (t < fleeDur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / fleeDur);
                    float ease = u * u * 0.65f + u * 0.35f;
                    Vector3 pos = Vector3.Lerp(fleeStart, fleeEnd, ease);
                    pos.y += Mathf.Sin(u * Mathf.PI * 2.2f) * 0.38f;
                    shadowThiefTransform.position = pos;

                    if (Random.value < 0.55f)
                        PixelVFX.SpawnBurst(pos, new Color(0.24f, 0.14f, 0.36f, 0.85f), 2, 1.8f, 0.35f, 0.3f, 0.9f);
                    yield return null;
                }
                shadowThiefTransform.gameObject.SetActive(false);
            }

            yield return new WaitForSeconds(0.45f);

            // =================================================================
            // SCENE 3 (7.5 – 11.0s): THE OATH & DEPARTURE
            // =================================================================
            // Camera glides to our tall Traveler standing in the cold cursed twilight
            if (cameraFollow != null && player != null)
            {
                cameraFollow.SetCutsceneTarget((Vector2)player.transform.position + new Vector2(1.4f, 1.85f), 0.75f);
            }
            CameraFollow.SetZoom(0.88f, 2.5f);
            yield return new WaitForSeconds(0.95f);

            // Brief beat looking at the kneeling Elder & headless Ancestor Statue
            if (player != null) player.SetFacing(1);
            yield return new WaitForSeconds(0.45f);

            // Traveler grips the wooden staff with both hands and raises it skyward — bell flares warm gold piercing the darkness!
            if (player != null)
            {
                player.PlayStaffRaiseCue();
                if (player.staffLight != null)
                {
                    player.staffLight.pointLightOuterRadius = 5.4f;
                }
            }
            CameraFollow.PulseZoom(0.85f, 0.45f, 8f);
            yield return new WaitForSeconds(1.25f);

            if (player != null && player.staffLight != null)
            {
                player.staffLight.pointLightOuterRadius = 3.4f;
            }

            FinishCutscene();
        }

        private IEnumerator LerpGlobalLight(Color fromColor, float fromInt, Color toColor, float toInt, float duration)
        {
            if (globalLight == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                globalLight.color = Color.Lerp(fromColor, toColor, u);
                globalLight.intensity = Mathf.Lerp(fromInt, toInt, u);
                yield return null;
            }
            globalLight.color = toColor;
            globalLight.intensity = toInt;
        }

        private void SkipCutscene()
        {
            // Stop ALL running coroutines (including any in-progress dark LerpGlobalLight!)
            StopAllCoroutines();
            _cutsceneCoroutine = null;
            if (statueRenderer != null && statueHeadlessSprite != null) statueRenderer.sprite = statueHeadlessSprite;
            if (statueAuraRenderer != null) statueAuraRenderer.enabled = false;
            if (statueAuraLight != null) statueAuraLight.intensity = 0f;
            if (statueMysticDust != null) statueMysticDust.Play();
            if (villageCensers != null)
            {
                foreach (var c in villageCensers)
                    if (c != null) c.Extinguish();
            }
            if (shadowThiefTransform != null) shadowThiefTransform.gameObject.SetActive(false);
            if (elderRenderer != null && elderKneelSprite != null) elderRenderer.sprite = elderKneelSprite;
            if (youngVillagerRenderer != null && youngKneelSprite != null) youngVillagerRenderer.sprite = youngKneelSprite;
            if (globalLight != null)
            {
                globalLight.color = cursedVillageColor;
                globalLight.intensity = cursedVillageIntensity;
            }
            FinishCutscene();
        }

        private void FinishCutscene()
        {
            if (_cutsceneFinished) return;
            _cutsceneFinished = true;
            DiegeticHUD.Instance?.SetCutsceneSkipPrompt(false);

            if (cameraFollow != null) cameraFollow.ReleaseCutsceneTarget();
            CameraFollow.SetZoom(1.0f, 4.5f);
            if (DiegeticHUD.Instance != null) DiegeticHUD.Instance.SetVisible(true);
            if (player != null) player.ControlsEnabled = true;
        }
    }
}
