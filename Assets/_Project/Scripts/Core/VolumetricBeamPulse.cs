using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// Subtle organic breathing shimmer for REPLACED-style angled volumetric god-ray shafts
    /// and wet-stone ground reflections.
    /// </summary>
    public class VolumetricBeamPulse : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public float baseAlpha = 0.24f;
        public float pulseAmplitude = 0.06f;
        public float pulseSpeed = 1.35f;
        public float swayDegrees = 0.8f;

        private float _phase;
        private float _baseAngle;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            _phase = (transform.position.x * 0.37f + transform.position.y * 0.19f) % 6.283f;
            _baseAngle = transform.localEulerAngles.z;
        }

        private void Update()
        {
            float t = Time.time * pulseSpeed + _phase;
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = Mathf.Clamp01(baseAlpha + Mathf.Sin(t) * pulseAmplitude);
                spriteRenderer.color = c;
            }
            if (swayDegrees > 0.01f)
            {
                transform.localRotation = Quaternion.Euler(0f, 0f, _baseAngle + Mathf.Sin(t * 0.55f) * swayDegrees);
            }
        }
    }
}
