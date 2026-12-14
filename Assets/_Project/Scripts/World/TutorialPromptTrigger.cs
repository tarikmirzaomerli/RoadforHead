using UnityEngine;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Clean diegetic Tutorial Station trigger: displays crisp Turkish key-prompt + tip
    /// on DiegeticHUD while the Traveler stands inside the tutorial station zone!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class TutorialPromptTrigger : MonoBehaviour
    {
        public string keyBadge = "[SOL TIK / J]";
        public string promptText = "3'lü Saldırı Kombosu  •  Basılı Tut: Yüklü Yankı Dalgası";

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null)
                DiegeticHUD.ShowTutorialPrompt(keyBadge, promptText);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null)
                DiegeticHUD.ShowTutorialPrompt(keyBadge, promptText);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null)
                DiegeticHUD.HideTutorialPrompt(keyBadge);
        }
    }
}
