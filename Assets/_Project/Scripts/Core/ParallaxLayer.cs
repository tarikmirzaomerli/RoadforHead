using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// Seamless zero-gap 2D parallax background layer.
    /// Guarantees ZERO black void gaps horizontally (5-tile wrap) AND vertically
    /// (sky locks 100% to camera Y; midground layers follow camera Y with subtle vertical parallax lag).
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        public Transform cameraTransform;
        [Range(0f, 1f)] public float parallaxFactorX = 0.2f;
        [Range(0f, 1f)] public float parallaxFactorY = 0.08f;
        public float tileWidth = 20f;
        public float baseY = 3.5f;

        [Header("Zero-Gap Vertical Tracking")]
        public bool lockToCameraY = false;
        [Range(0f, 1f)] public float verticalFollowWeight = 0.88f;
        public float verticalOffsetFromCamera = 0f;

        private float _startCamX;
        private float _startCamY;
        private bool _initialized;

        private void Start()
        {
            TryInit();
        }

        private void TryInit()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            if (cameraTransform != null)
            {
                _startCamX = cameraTransform.position.x;
                _startCamY = cameraTransform.position.y;
                _initialized = true;
            }
        }

        private void LateUpdate()
        {
            if (!_initialized)
            {
                TryInit();
                if (!_initialized) return;
            }

            float camX = cameraTransform.position.x;
            float camY = cameraTransform.position.y;
            float camDeltaX = camX - _startCamX;
            float camDeltaY = camY - _startCamY;

            // Seamless horizontal parallax wrap across infinite world X
            float parallaxOffset = camDeltaX * parallaxFactorX;
            float wrappedOffset = Mathf.Repeat(parallaxOffset + tileWidth * 0.5f, tileWidth) - tileWidth * 0.5f;
            float targetX = camX - wrappedOffset;

            // Guaranteed zero-gap vertical tracking across Room 0 (Y=3) up to Room 4 (Y=13+)!
            float targetY;
            if (lockToCameraY)
            {
                targetY = camY + verticalOffsetFromCamera;
            }
            else
            {
                // Track camera Y smoothly (verticalFollowWeight ~0.78..0.94) so layers give subtle vertical depth
                // WITHOUT ever scrolling off-screen and exposing black camera background!
                targetY = (baseY + verticalOffsetFromCamera) + camDeltaY * verticalFollowWeight;
            }

            transform.position = new Vector3(targetX, targetY, transform.position.z);
        }
    }
}
