using UnityEngine;

namespace RoadforHead.World
{
    public class RotatingClockworkGear : MonoBehaviour
    {
        public float degreesPerSecond = 18f;

        private void Update()
        {
            transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime);
        }
    }
}
