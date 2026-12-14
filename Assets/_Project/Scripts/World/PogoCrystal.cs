using UnityEngine;
using UnityEngine.Rendering.Universal;
using RoadforHead.Core;

namespace RoadforHead.World
{
    /// <summary>
    /// Optional resonance crystal that can also be pogoed (Layer 10: Resonance).
    /// </summary>
    public class PogoCrystal : MonoBehaviour
    {
        public Light2D crystalLight;
        private float _pulse;
        private Vector3 _basePos;

        private void Awake()
        {
            _basePos = transform.position;
            if (crystalLight == null) crystalLight = GetComponentInChildren<Light2D>();
        }

        public void OnStrike()
        {
            _pulse = 1f;
            PixelVFX.SpawnRingWave(transform.position, new Color(1f, 0.9f, 0.45f, 1f), 1.8f, 0.25f);
        }

        private void Update()
        {
            float bob = Mathf.Sin(Time.time * 3f + _basePos.x) * 0.08f;
            transform.position = _basePos + Vector3.up * bob;

            if (_pulse > 0f)
            {
                _pulse = Mathf.MoveTowards(_pulse, 0f, Time.deltaTime * 4f);
            }
            if (crystalLight != null)
            {
                crystalLight.intensity = 1.0f + _pulse * 2.0f;
            }
        }
    }
}
