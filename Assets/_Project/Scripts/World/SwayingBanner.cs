using UnityEngine;

namespace RoadforHead.World
{
    /// <summary>
    /// Weathered tattered crimson ritual banner gently billowing in the monastery breeze.
    /// </summary>
    public class SwayingBanner : MonoBehaviour
    {
        public Sprite[] frames;
        public SpriteRenderer spriteRenderer;
        public float frameRate = 7.5f;

        private float _timer;
        private int _index;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            _timer = (transform.position.x * 0.13f) % 1f;
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0 || spriteRenderer == null) return;
            _timer += Time.deltaTime * frameRate;
            int next = Mathf.FloorToInt(_timer) % frames.Length;
            if (next != _index)
            {
                _index = next;
                spriteRenderer.sprite = frames[_index];
            }
        }
    }
}
