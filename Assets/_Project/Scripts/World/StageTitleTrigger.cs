using UnityEngine;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class StageTitleTrigger : MonoBehaviour
    {
        public string stageTitle = "AŞAMA I";
        public string stageSubtitle = "BATIK ÇAN OVALARI";
        private bool _shown;

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_shown) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            _shown = true;
            DiegeticHUD.Instance?.ShowStageBanner(stageTitle, stageSubtitle);
        }
    }
}
