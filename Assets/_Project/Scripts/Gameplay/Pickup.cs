using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Предмет, который можно подобрать тапом. Слегка вращается и покачивается, чтобы был заметен.
    /// После подбора через несколько секунд появляется снова (запас бананов не заканчивается).
    /// Тап ловит триггерный коллайдер, поэтому он может быть больше самой модели.
    /// </summary>
    public class Pickup : MonoBehaviour
    {
        [SerializeField] private ItemKind kind = ItemKind.BananaPeel;
        [SerializeField] private Transform visual;
        [SerializeField] private float bobHeight = 0.08f;
        [SerializeField] private float respawnSeconds = 8f;

        private Collider hitCollider;
        private Vector3 baseLocal;
        private float respawnAt;

        public ItemKind Kind => kind;
        public bool IsAvailable { get; private set; } = true;

        public void Configure(ItemKind itemKind, Transform visualRoot)
        {
            kind = itemKind;
            visual = visualRoot;
        }

        private void Awake()
        {
            hitCollider = GetComponent<Collider>();
        }

        private void Start()
        {
            if (visual != null) baseLocal = visual.localPosition;
        }

        /// <summary>Игрок забрал предмет: прячем его и запускаем таймер появления.</summary>
        public void Collect()
        {
            IsAvailable = false;
            respawnAt = Time.time + respawnSeconds;
            if (visual != null) visual.gameObject.SetActive(false);
            if (hitCollider != null) hitCollider.enabled = false;
        }

        private void Update()
        {
            if (!IsAvailable)
            {
                if (Time.time >= respawnAt)
                {
                    IsAvailable = true;
                    if (visual != null) visual.gameObject.SetActive(true);
                    if (hitCollider != null) hitCollider.enabled = true;
                }
                return;
            }

            if (visual == null) return;
            visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            visual.localPosition = baseLocal + Vector3.up * (Mathf.Sin(Time.time * 3f) * bobHeight);
        }
    }
}
