using System.Collections.Generic;
using UnityEngine;
using RoadforHead.Core;
using RoadforHead.Player;

namespace RoadforHead.World
{
    /// <summary>
    /// Act 2 Room 2.7-2.8 Storm Temple 3-Wave Survival Arena!
    /// Activates when the Traveler enters, spawns 3 escalating waves of StonePriests & enemies,
    /// and unlocks the exit ResonanceGate once all 3 waves are cleared!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ArenaWaveEncounter : MonoBehaviour
    {
        public GameObject[] wave1Enemies;
        public GameObject[] wave2Enemies;
        public GameObject[] wave3Enemies;
        public ResonanceGate exitGate;
        public AudioClip waveStartSfx;

        private int _currentWave = 0; // 0 = idle, 1..3 = active, 4 = cleared
        private bool _started;

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            SetGroupActive(wave1Enemies, false);
            SetGroupActive(wave2Enemies, false);
            SetGroupActive(wave3Enemies, false);
            if (waveStartSfx == null) waveStartSfx = RetroAudioGenerator.CreateBellClip();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_started) return;
            if (other.GetComponentInParent<PlayerController>() != null)
            {
                _started = true;
                StartWave(1);
            }
        }

        private void StartWave(int waveIdx)
        {
            _currentWave = waveIdx;
            GameObject[] grp = waveIdx == 1 ? wave1Enemies : (waveIdx == 2 ? wave2Enemies : wave3Enemies);
            SetGroupActive(grp, true);
            if (waveStartSfx != null) AudioSource.PlayClipAtPoint(waveStartSfx, transform.position, 0.85f);
            CameraFollow.Shake(0.16f, 0.22f);
            if (grp != null)
            {
                foreach (var go in grp)
                {
                    if (go == null) continue;
                    PixelVFX.SpawnRingWave(go.transform.position + Vector3.up * 1.1f, new Color(0.76f, 0.40f, 1f, 0.95f), 2.5f, 0.36f);
                    PixelVFX.SpawnSmokePuff(go.transform.position + Vector3.up * 1.0f, new Color(0.28f, 0.12f, 0.44f, 0.7f), 5, 1.8f, 0.45f, 0.5f, 1.5f);
                }
            }
        }

        private void Update()
        {
            if (!_started || _currentWave <= 0 || _currentWave > 3) return;
            GameObject[] grp = _currentWave == 1 ? wave1Enemies : (_currentWave == 2 ? wave2Enemies : wave3Enemies);
            if (IsGroupCleared(grp))
            {
                if (_currentWave < 3)
                {
                    StartWave(_currentWave + 1);
                }
                else
                {
                    _currentWave = 4;
                    Vector3 c = transform.position + Vector3.up * 2.0f;
                    PixelVFX.SpawnRingWave(c, new Color(1f, 0.92f, 0.52f, 1f), 6.0f, 0.55f);
                    PixelVFX.SpawnLightFlash(c, new Color(1f, 0.88f, 0.44f, 1f), 3.6f, 8.0f, 0.40f);
                    if (exitGate != null) exitGate.OnResonancePulse(c, 999f);
                }
            }
        }

        private void SetGroupActive(GameObject[] grp, bool active)
        {
            if (grp == null) return;
            for (int i = 0; i < grp.Length; i++)
                if (grp[i] != null) grp[i].SetActive(active);
        }

        private bool IsGroupCleared(GameObject[] grp)
        {
            if (grp == null || grp.Length == 0) return true;
            for (int i = 0; i < grp.Length; i++)
                if (grp[i] != null && grp[i].activeInHierarchy) return false;
            return true;
        }
    }
}
