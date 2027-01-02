using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    public enum RoutineKind { Water, Coffee, Restroom }

    /// <summary>
    /// A place the staff go to on errands: cooler, coffee machine, toilet. The builder puts it on the floor
    /// next to the object.
    /// </summary>
    public class RoutinePoint : MonoBehaviour
    {
        public static readonly List<RoutinePoint> All = new List<RoutinePoint>();

        [SerializeField] private RoutineKind kind;
        [SerializeField] private float waitMin = 6f;
        [SerializeField] private float waitMax = 10f;
        [SerializeField] private string[] lines = new string[0];

        public float BusyUntil { get; set; }

        public RoutineKind Kind => kind;
        public float RandomWait => Random.Range(waitMin, waitMax);
        public string RandomLine => lines != null && lines.Length > 0 ? lines[Random.Range(0, lines.Length)] : null;

        public void Configure(RoutineKind routineKind, float min, float max, string[] phrases)
        {
            kind = routineKind;
            waitMin = min;
            waitMax = max;
            lines = phrases;
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }
    }
}
