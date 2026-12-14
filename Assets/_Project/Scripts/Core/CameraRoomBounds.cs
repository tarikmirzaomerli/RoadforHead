using System.Collections.Generic;
using UnityEngine;
using RoadforHead.Player;

namespace RoadforHead.Core
{
    /// <summary>
    /// Bulletproof Celeste-style room camera bounds trigger (V9 Overhaul).
    /// Registers into a static AllRooms list so CameraFollow continuously resolves
    /// the active room even across rapid dashes, teleports, or adjacent trigger seams —
    /// eliminating the "player crossed into next room but camera stayed stuck" bug permanently.
    /// Also supports lockToArenaCenter for rock-steady Boss Arena framing!
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CameraRoomBounds : MonoBehaviour
    {
        public static readonly List<CameraRoomBounds> AllRooms = new List<CameraRoomBounds>();

        public string roomName = "Room";
        public Vector2 minCameraBounds;
        public Vector2 maxCameraBounds;
        public float boundsBlendSpeed = 7f;
        public bool lockToArenaCenter = false;
        public bool updateCheckpointOnEnter = false;
        public Vector3 roomSpawnPoint;

        [Header("Biome Ambient Mood")]
        public bool overrideBiomeLight = false;
        public Color biomeLightColor = new Color(0.84f, 0.76f, 0.82f, 1f);
        public float biomeLightIntensity = 0.90f;

        private BoxCollider2D _box;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllRooms.Clear();
        }

        private void Awake()
        {
            _box = GetComponent<BoxCollider2D>();
        }

        private void OnEnable()
        {
            if (!AllRooms.Contains(this)) AllRooms.Add(this);
        }

        private void OnDisable()
        {
            AllRooms.Remove(this);
        }

        public bool ContainsPoint(Vector2 worldPos)
        {
            if (_box == null) _box = GetComponent<BoxCollider2D>();
            if (_box == null) return false;
            Bounds b = _box.bounds;
            return worldPos.x >= b.min.x && worldPos.x <= b.max.x &&
                   worldPos.y >= b.min.y && worldPos.y <= b.max.y;
        }

        public Vector2 GetCenter()
        {
            if (_box == null) _box = GetComponent<BoxCollider2D>();
            return _box != null ? (Vector2)_box.bounds.center : (Vector2)transform.position;
        }

        public float SqrDistanceToBounds(Vector2 worldPos)
        {
            if (_box == null) _box = GetComponent<BoxCollider2D>();
            if (_box == null) return float.MaxValue;
            Vector2 closest = _box.bounds.ClosestPoint(worldPos);
            return (closest - worldPos).sqrMagnitude;
        }

        public void ActivateFor(PlayerController player)
        {
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.SetActiveRoom(this);
                CameraFollow.Instance.TransitionToRoom(minCameraBounds, maxCameraBounds, boundsBlendSpeed, false, lockToArenaCenter);
                if (overrideBiomeLight)
                {
                    CameraFollow.Instance.TransitionToBiomeLight(biomeLightColor, biomeLightIntensity);
                }
            }

            if (updateCheckpointOnEnter && player != null)
            {
                player.SetCheckpoint(roomSpawnPoint);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;
            ActivateFor(player);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (CameraFollow.Instance == null || CameraFollow.Instance.ActiveRoom == this) return;
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;
            ActivateFor(player);
        }
    }
}
