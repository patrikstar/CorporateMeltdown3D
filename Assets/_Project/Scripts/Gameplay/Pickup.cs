using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Предмет, который можно подобрать тапом. Слегка вращается и покачивается, чтобы был заметен.
    /// Тап ловит триггерный коллайдер, поэтому он может быть больше самой модели.
    /// </summary>
    public class Pickup : MonoBehaviour
    {
        [SerializeField] private ItemKind kind = ItemKind.BananaPeel;
        [SerializeField] private Transform visual;
        [SerializeField] private float bobHeight = 0.08f;

        private Vector3 baseLocal;

        public ItemKind Kind => kind;

        public void Configure(ItemKind itemKind, Transform visualRoot)
        {
            kind = itemKind;
            visual = visualRoot;
        }

        private void Start()
        {
            if (visual != null) baseLocal = visual.localPosition;
        }

        private void Update()
        {
            if (visual == null) return;
            visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            visual.localPosition = baseLocal + Vector3.up * (Mathf.Sin(Time.time * 3f) * bobHeight);
        }
    }
}
