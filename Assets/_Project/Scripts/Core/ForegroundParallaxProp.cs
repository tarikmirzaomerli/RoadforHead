using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// REPLACED-style 2.5D close-camera foreground parallax depth silhouette.
    /// Shifts opposite camera motion (factor > 0) so foreground pillars, chains, arches & railings
    /// sweep dramatically in front of the playfield, creating rich theatrical depth!
    /// </summary>
    public class ForegroundParallaxProp : MonoBehaviour
    {
        [Range(0.08f, 0.45f)] public float foregroundParallaxStrength = 0.22f;
        public float verticalStrength = 0.08f;

        private Vector3 _anchorPos;
        private Camera _cam;

        private void Awake()
        {
            _anchorPos = transform.position;
            // Disabled: low-res foreground silhouette columns/fences/chains caused visual artifacts over the playfield.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector3 camPos = _cam.transform.position;
            float dx = camPos.x - _anchorPos.x;
            // Only apply parallax when reasonably close to camera so props never wander into distant rooms
            if (Mathf.Abs(dx) > 28f)
            {
                transform.position = _anchorPos;
                return;
            }

            float dy = camPos.y - _anchorPos.y;
            float offX = -dx * foregroundParallaxStrength;
            float offY = -dy * verticalStrength;
            transform.position = new Vector3(_anchorPos.x + offX, _anchorPos.y + offY, _anchorPos.z);
        }
    }
}
