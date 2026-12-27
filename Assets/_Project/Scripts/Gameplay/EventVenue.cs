using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    public enum VenueKind { Conference, Kitchen, Lobby, LoadingDock }

    /// <summary>Место сбора на событие (переговорная, кухня, холл). Ставится в билдере на пол.</summary>
    public class EventVenue : MonoBehaviour
    {
        public static readonly List<EventVenue> All = new List<EventVenue>();

        [SerializeField] private VenueKind kind;
        [SerializeField] private float radius = 1.4f;

        public VenueKind Kind => kind;

        public void Configure(VenueKind venueKind, float spotRadius)
        {
            kind = venueKind;
            radius = spotRadius;
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        public static EventVenue Find(VenueKind kind)
        {
            foreach (EventVenue v in All)
                if (v.kind == kind) return v;
            return null;
        }

        /// <summary>Место для i-го участника: по кругу вокруг центра.</summary>
        public Vector3 Spot(int i, int count)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / Mathf.Max(1, count);
            return transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
        }
    }
}
