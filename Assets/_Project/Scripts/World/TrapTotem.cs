using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Rhythmic Gothic Temple Trap Totem firing deflectable purple energy orbs (which can be
    /// parried OR pogoed!) with a clear 0.5s pre-fire amber-violet glow telegraph!
    /// </summary>
    public class TrapTotem : MonoBehaviour
    {
        public Sprite idleSprite;
        public Sprite chargedSprite;
        public SpriteRenderer spriteRenderer;
        public Light2D totemLight;

        public Sprite orbShadow0;
        public Sprite orbShadow1;
        public Sprite orbGold0;
        public Sprite orbGold1;
        public AudioClip deflectSfx;

        public Vector2 fireDirection = Vector2.left;
        public float fireInterval = 2.6f;
        public float telegraphDuration = 0.52f;
        public float orbSpeed = 7.6f;
        public float activeRange = 22f;
        public Vector3 fireOffset = new Vector3(0f, 1.55f, 0f);

        private float _timer;
        private bool _charging;
        private PlayerController _player;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (totemLight == null) totemLight = GetComponentInChildren<Light2D>();
            _timer = Random.Range(0.4f, fireInterval * 0.8f);
        }

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_player == null || !_player.ControlsEnabled) return;
            if (Vector2.Distance(_player.transform.position, transform.position) > activeRange) return;

            _timer -= Time.deltaTime;
            if (!_charging && _timer <= telegraphDuration)
            {
                _charging = true;
                if (spriteRenderer != null && chargedSprite != null) spriteRenderer.sprite = chargedSprite;
                if (totemLight != null) totemLight.intensity = 2.3f;
                PixelVFX.SpawnBurst(transform.position + fireOffset, new Color(0.82f, 0.42f, 1f, 0.9f), 5, 2.0f, 0.28f, 0f, 0.8f);
            }

            if (_timer <= 0f)
            {
                _timer = fireInterval;
                _charging = false;
                if (spriteRenderer != null && idleSprite != null) spriteRenderer.sprite = idleSprite;
                if (totemLight != null) totemLight.intensity = 0.8f;

                Vector3 origin = transform.position + fireOffset;
                GameObject orbObj = new GameObject("TrapTotem_Orb");
                orbObj.transform.position = origin;
                DeflectableProjectile orb = orbObj.AddComponent<DeflectableProjectile>();
                orb.Launch(fireDirection.normalized, orbSpeed, gameObject, orbShadow0, orbShadow1, orbGold0, orbGold1, deflectSfx);
                PixelVFX.SpawnLightFlash(origin, new Color(0.75f, 0.34f, 1f, 1f), 2.2f, 3.6f, 0.16f);
            }
        }
    }
}
