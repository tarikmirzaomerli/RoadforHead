using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    public interface IBossShowIntro
    {
        void TriggerFromChamberDoor(Vector2 chamberCenter, float chamberZoom);
        bool IsDefeated { get; }
    }

    /// <summary>
    /// Monumental interactive Boss Chamber Portal Door.
    /// Player presses [E] / [F] / [W] / [Up] at the closed gothic double-door to:
    ///   1. Open the ornate doors with heavy iron resonance SFX + rune burst.
    ///   2. Heroically walk inside the dedicated Boss Chamber under 2.39:1 cinema letterbox.
    ///   3. Seal the door behind them and isolate the camera cleanly to ONLY this Boss Chamber.
    ///   4. Launch the Boss's theatrical Show Intro before combat begins!
    /// Unlocks permanently once the Boss is defeated.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BossChamberDoor : MonoBehaviour
    {
        [Header("Boss Door Visuals")]
        public string bossDisplayName = "BOSS ODASI";
        public Sprite closedSprite;
        public Sprite openSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D portalLight;
        public AudioClip doorOpenSfx;
        public Color sealColor = new Color(1f, 0.78f, 0.34f, 1f);

        [Header("Chamber Geometry & Isolated Camera")]
        public Vector3 playerEnterTargetPos;
        public Vector2 isolatedChamberCenter;
        public float isolatedChamberZoom = 1.12f;
        public GameObject bossObject;
        public float interactRadius = 3.1f;

        private BoxCollider2D _blockingCol;
        private PlayerController _player;
        private IBossShowIntro _bossIntro;
        private bool _entering;
        private bool _sealedInside;
        private bool _permanentlyOpen;
        private GameObject _promptObj;
        private TextMesh _promptText;
        private float _promptAlpha;

        private void Awake()
        {
            _blockingCol = GetComponent<BoxCollider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (portalLight == null) portalLight = GetComponentInChildren<Light2D>();
            if (bossObject != null) _bossIntro = bossObject.GetComponent<IBossShowIntro>();
            SetDoorVisual(open: false, solid: true);
            BuildWorldPrompt();
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (_player != null) _player.OnPlayerRespawned += OnPlayerRespawn;
        }

        private void OnDestroy()
        {
            if (_player != null) _player.OnPlayerRespawned -= OnPlayerRespawn;
        }

        private void BuildWorldPrompt()
        {
            _promptObj = new GameObject("BossDoorPrompt");
            _promptObj.transform.SetParent(transform, false);
            _promptObj.transform.localPosition = new Vector3(-0.6f, 5.45f, 0f);
            _promptText = _promptObj.AddComponent<TextMesh>();
            _promptText.text = $"[E] / [W]  KAPIYI AÇ\n{bossDisplayName}";
            _promptText.characterSize = 0.085f;
            _promptText.fontSize = 36;
            _promptText.anchor = TextAnchor.MiddleCenter;
            _promptText.alignment = TextAlignment.Center;
            _promptText.fontStyle = FontStyle.Bold;
            _promptText.color = new Color(1f, 0.92f, 0.64f, 0f);
            MeshRenderer mr = _promptObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 32;
        }

        private void OnPlayerRespawn()
        {
            if (_permanentlyOpen) return;
            StopAllCoroutines();
            _entering = false;
            _sealedInside = false;
            SetDoorVisual(open: false, solid: true);
            CinematicLetterbox.SetActive(false);
            if (CameraFollow.Instance != null) CameraFollow.Instance.ReleaseIsolatedBossChamber();
        }

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_player == null) return;

            if (_bossIntro == null && bossObject != null)
                _bossIntro = bossObject.GetComponent<IBossShowIntro>();

            // Permanently open door & release camera lock once boss is vanquished!
            if (!_permanentlyOpen && _bossIntro != null && _bossIntro.IsDefeated)
            {
                _permanentlyOpen = true;
                _sealedInside = false;
                _entering = false;
                SetDoorVisual(open: true, solid: false);
                CinematicLetterbox.SetActive(false);
                if (CameraFollow.Instance != null) CameraFollow.Instance.ReleaseIsolatedBossChamber();
                UpdatePrompt(false);
                return;
            }

            if (_permanentlyOpen || _entering || _sealedInside)
            {
                UpdatePrompt(false);
                return;
            }

            // Player standing on the left (antechamber) side within interact range!
            Vector3 pPos = _player.transform.position;
            float dx = transform.position.x - pPos.x;
            float dy = Mathf.Abs(pPos.y - transform.position.y);
            bool inRange = _player.ControlsEnabled && dx > 0.2f && dx <= interactRadius && dy < 3.2f;

            UpdatePrompt(inRange);

            if (inRange && GameInput.InteractDown())
            {
                StartCoroutine(EnterBossChamberSequence());
            }
        }

        private void UpdatePrompt(bool visible)
        {
            if (_promptText == null) return;
            float target = visible ? 1f : 0f;
            _promptAlpha = Mathf.MoveTowards(_promptAlpha, target, Time.deltaTime * 5.5f);
            float bob = Mathf.Sin(Time.time * 3.4f) * 0.12f;
            _promptObj.transform.localPosition = new Vector3(-0.6f, 5.45f + bob, 0f);
            _promptText.color = new Color(1f, 0.92f, 0.64f, _promptAlpha);
        }

        private IEnumerator EnterBossChamberSequence()
        {
            _entering = true;
            UpdatePrompt(false);

            // 1. Lock controls & glide cinema letterbox bars in
            _player.ControlsEnabled = false;
            _player.SetFacing(1);
            Rigidbody2D prb = _player.GetComponent<Rigidbody2D>();
            if (prb != null) prb.linearVelocity = Vector2.zero;

            CinematicLetterbox.SetActive(true);

            // 2. Monumental Boss Door swings open with resonant thunder & rune flash!
            CombatFeel.PlaySfx(doorOpenSfx != null ? doorOpenSfx : RetroAudioGenerator.CreateGateOpenClip(),
                transform.position + Vector3.up * 2f, 0.95f, 0.80f);
            CameraFollow.DirectionalShake(Vector2.down, 0.18f, 0.24f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 2.4f, sealColor, 4.4f, 0.44f);
            PixelVFX.SpawnBurst(transform.position + Vector3.up * 2.4f, sealColor, 22, 5.2f, 0.45f, 4f, 1.15f);
            PixelVFX.SpawnLightFlash(transform.position + Vector3.up * 2.4f, sealColor, 3.8f, 7.5f, 0.35f);
            SetDoorVisual(open: true, solid: false);

            yield return new WaitForSeconds(0.28f);

            // 3. Isolate camera strictly onto the Boss Chamber (ONLY this room visible!)
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.SetIsolatedBossChamber(isolatedChamberCenter, isolatedChamberZoom);
            }

            // 4. Heroic walk-in through the open gothic portal!
            Vector3 startPos = _player.transform.position;
            Vector3 endPos = new Vector3(playerEnterTargetPos.x, startPos.y, 0f);
            float dist = Mathf.Abs(endPos.x - startPos.x);
            float walkDur = Mathf.Clamp(dist / 4.2f, 0.55f, 1.25f);
            float t = 0f;
            if (_player.animator != null)
            {
                _player.animator.SetFloat("Speed", 4.2f);
                _player.animator.SetBool("IsGrounded", true);
            }
            while (t < walkDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / walkDur);
                Vector3 next = Vector3.Lerp(startPos, endPos, u);
                _player.transform.position = new Vector3(next.x, _player.transform.position.y, 0f);
                yield return null;
            }
            if (_player.animator != null) _player.animator.SetFloat("Speed", 0f);

            // 5. Heavy Boss Door SLAMS SHUT behind the player!
            SetDoorVisual(open: false, solid: true);
            _sealedInside = true;
            _entering = false;
            CameraFollow.DirectionalShake(Vector2.right, 0.26f, 0.26f);
            CombatFeel.PlaySfx(CombatFeel.DiveSlamSfx != null ? CombatFeel.DiveSlamSfx : RetroAudioGenerator.CreateDiveSlamClip(),
                transform.position + Vector3.up * 2f, 0.92f, 0.72f);
            PixelVFX.SpawnSmokePuff(transform.position + Vector3.up * 0.6f, new Color(0.75f, 0.72f, 0.68f, 0.72f), 8, 2.8f, 0.45f, 0.5f, 1.5f);
            PixelVFX.SpawnRingWave(transform.position + Vector3.up * 2.2f, sealColor, 3.6f, 0.34f);

            yield return new WaitForSeconds(0.26f);

            // 6. Launch Boss Theatrical Show Intro!
            if (_bossIntro != null)
            {
                _bossIntro.TriggerFromChamberDoor(isolatedChamberCenter, isolatedChamberZoom);
            }
            else
            {
                CinematicLetterbox.SetActive(false);
                _player.ControlsEnabled = true;
            }
        }

        private void SetDoorVisual(bool open, bool solid)
        {
            if (_blockingCol != null) _blockingCol.enabled = solid;
            if (spriteRenderer != null)
            {
                Sprite target = open ? openSprite : closedSprite;
                if (target != null) spriteRenderer.sprite = target;
            }
            if (portalLight != null)
            {
                portalLight.color = sealColor;
                portalLight.intensity = open ? 2.6f : 1.45f;
            }
        }
    }
}
