using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Дверь туалетной кабинки: закрывается, когда внутри кто-то есть (NPC или игрок), и приоткрывается, когда кабинка пуста.
    /// Дверь без коллайдера, поэтому проход не блокирует.
    /// </summary>
    public class StallDoor : MonoBehaviour
    {
        [SerializeField] private float openYaw;
        [SerializeField] private float closedYaw;
        [SerializeField] private Vector2 min;
        [SerializeField] private Vector2 max;
        [SerializeField] private float turnSpeed = 220f;

        private float nextCheck;
        private bool occupied;

        public void Configure(float open, float closed, Vector2 interiorMin, Vector2 interiorMax)
        {
            openYaw = open;
            closedYaw = closed;
            min = interiorMin;
            max = interiorMax;
            transform.rotation = Quaternion.Euler(0f, openYaw, 0f);
        }

        private bool Inside(Vector3 p)
        {
            return p.x >= min.x && p.x <= max.x && p.z >= min.y && p.z <= max.y;
        }

        private void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.15f;
                occupied = false;

                for (int i = 0; i < NpcController.All.Count && !occupied; i++)
                    occupied = Inside(NpcController.All[i].transform.position);

                if (!occupied && PlayerController.Instance != null)
                    occupied = Inside(PlayerController.Instance.transform.position);
            }

            float target = occupied ? closedYaw : openYaw;
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, target, turnSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
