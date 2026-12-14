using UnityEngine;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Subtle diegetic carved-in-stone pixel key glyph ([SPACE], [SHIFT], [DOWN+J], [K]).
    /// Fades in softly on ancient masonry only when the Traveler approaches the matching obstacle.
    /// </summary>
    public class DiegeticStoneHint : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public Transform playerTransform;
        public float revealRadius = 5.5f;
        public float maxAlpha = 0.88f;
        public Color glyphTint = new Color(0.95f, 0.86f, 0.64f, 1f);

        private float _currentAlpha;
        private PlayerController _playerController;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                Color c = glyphTint;
                c.a = 0f;
                spriteRenderer.color = c;
            }
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                _playerController = FindAnyObjectByType<PlayerController>();
                if (_playerController != null) playerTransform = _playerController.transform;
                else return;
            }
            else if (_playerController == null)
            {
                _playerController = playerTransform.GetComponent<PlayerController>();
            }

            bool controlsReady = _playerController == null || _playerController.ControlsEnabled;
            float dist = Vector2.Distance(transform.position, playerTransform.position + Vector3.up * 0.9f);
            float target = (controlsReady && dist <= revealRadius) ? maxAlpha : 0f;

            _currentAlpha = Mathf.MoveTowards(_currentAlpha, target, Time.deltaTime * 2.4f);
            if (spriteRenderer != null)
            {
                float breath = _currentAlpha > 0.05f ? (0.92f + 0.08f * Mathf.Sin(Time.time * 3.2f)) : 1f;
                Color c = glyphTint;
                c.a = _currentAlpha * breath;
                spriteRenderer.color = c;
            }
        }
    }
}
