using UnityEngine;
using RoadforHead.Player;

namespace RoadforHead.Core
{
    /// <summary>
    /// Developer quick-test teleport hotkeys:
    /// F1 -> Act 1 (Room 1.1)
    /// F2 -> Act 2 (Room 2.1)
    /// F3 -> Act 3 (Room 3.1 Tower Base)
    /// F4 -> Act 3 Room 3.7 Summit Preparation Altar / Final Boss Arena
    /// Automatically skips cutscene if still running, unlocks controls & snaps camera cleanly!
    /// </summary>
    public class DevTeleportHotkeys : MonoBehaviour
    {
        public PlayerController player;
        public CameraFollow cameraFollow;

        public Vector3 act1Pos = new Vector3(137f, 10.2f, 0f);
        public Vector2 act1CamMin = new Vector2(143f, 12.2f);
        public Vector2 act1CamMax = new Vector2(159f, 14.5f);

        public Vector3 act2Pos = new Vector3(394f, 14.2f, 0f);
        public Vector2 act2CamMin = new Vector2(400f, 15.8f);
        public Vector2 act2CamMax = new Vector2(416f, 18.0f);

        public Vector3 act3Pos = new Vector3(688f, 12.2f, 0f);
        public Vector2 act3CamMin = new Vector2(694f, 16.0f);
        public Vector2 act3CamMax = new Vector2(704f, 118.0f);

        public Vector3 bossPrepPos = new Vector3(726f, 112.2f, 0f);
        public Vector2 bossCamMin = new Vector2(732f, 115.0f);
        public Vector2 bossCamMax = new Vector2(760f, 118.5f);

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            int key = GameInput.DevTeleportKeyDown();
            if (key == 0) return;

            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow>();
            if (player == null) return;

            // Ensure controls & HUD are active immediately when using dev teleport!
            player.ControlsEnabled = true;
            if (DiegeticHUD.Instance != null) DiegeticHUD.Instance.SetVisible(true);
            if (cameraFollow != null) cameraFollow.ReleaseCutsceneTarget();

            Vector3 targetPos;
            Vector2 cMin, cMax;
            switch (key)
            {
                case 1: targetPos = act1Pos; cMin = act1CamMin; cMax = act1CamMax; break;
                case 2: targetPos = act2Pos; cMin = act2CamMin; cMax = act2CamMax; break;
                case 3: targetPos = act3Pos; cMin = act3CamMin; cMax = act3CamMax; break;
                default: targetPos = bossPrepPos; cMin = bossCamMin; cMax = bossCamMax; break;
            }

            player.TeleportTo(targetPos);
            player.SetCheckpoint(targetPos);
            player.HealFull();

            if (cameraFollow != null)
            {
                cameraFollow.TransitionToRoom(cMin, cMax, 15f, true);
                cameraFollow.transform.position = new Vector3(targetPos.x, targetPos.y + 1.8f, cameraFollow.transform.position.z);
            }

            PixelVFX.SpawnRingWave(targetPos + Vector3.up * 1.0f, new Color(1f, 0.92f, 0.52f, 1f), 3.4f, 0.42f);
            PixelVFX.SpawnLightFlash(targetPos + Vector3.up * 1.0f, new Color(1f, 0.90f, 0.48f, 1f), 3.2f, 6.0f, 0.30f);
            Debug.Log($"[DevTeleportHotkeys] F{key} Teleported Traveler to {targetPos}");
#endif
        }
    }
}
