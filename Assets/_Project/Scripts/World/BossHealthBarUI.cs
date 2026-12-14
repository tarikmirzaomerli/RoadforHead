using UnityEngine;
using UnityEngine.UI;

namespace RoadforHead.World
{
    /// <summary>
    /// Minimalist ornate gothic Boss Health Bar positioned cleanly at the top of the screen
    /// ONLY while fighting "Başsızların Gölgesi".
    /// </summary>
    public class BossHealthBarUI : MonoBehaviour
    {
        public CanvasGroup canvasGroup;
        public Image fillImage;

        private float _targetAlpha;
        private float _targetFill = 1f;

        public void Show(bool visible)
        {
            _targetAlpha = visible ? 1f : 0f;
        }

        public void SetHealthNormalized(float frac)
        {
            _targetFill = Mathf.Clamp01(frac);
        }

        private void Update()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, _targetAlpha, Time.unscaledDeltaTime * 2.5f);
            }
            if (fillImage != null)
            {
                fillImage.fillAmount = Mathf.Lerp(fillImage.fillAmount, _targetFill, Time.unscaledDeltaTime * 9f);
            }
        }
    }
}
