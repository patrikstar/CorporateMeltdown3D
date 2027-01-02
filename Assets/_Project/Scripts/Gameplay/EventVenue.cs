using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CorporateMeltdown.Gameplay
{
    public enum VenueKind { Conference, Kitchen, Lobby, LoadingDock, Studio, Gate }

    /// <summary>Venue of an event (meeting room, kitchen, hall). The builder puts it on the floor.</summary>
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

        /// <summary>
        /// Spots for the participants around the centre: on the NavMesh, in direct sight of the centre (not
        /// behind a cubicle wall), not on chairs and not too close to each other. If there are not enough
        /// spots, the rest stand in a plain circle.
        /// </summary>
        public List<Vector3> Spots(int count)
        {
            const int Angles = 16;
            const float Height = 0.95f;     // above desks, below partitions
            const float MinGap = 0.95f;
            float[] rings = { 1f, 0.75f, 1.3f, 1.8f };

            var candidates = new List<Vector4>(); // xyz: the point, w: penalty for being off the radius
            Vector3 center = transform.position;
            foreach (float ring in rings)
            {
                for (int i = 0; i < Angles; i++)
                {
                    float a = i * Mathf.PI * 2f / Angles;
                    Vector3 p = center + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (radius * ring);
                    if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 0.4f, NavMesh.AllAreas)) continue;
                    if (NearSeat(hit.position)) continue;
                    if (Physics.Linecast(center + Vector3.up * Height, hit.position + Vector3.up * Height, ~0, QueryTriggerInteraction.Ignore)) continue;
                    candidates.Add(new Vector4(hit.position.x, hit.position.y, hit.position.z, Mathf.Abs(ring - 1f) * radius));
                }
            }

            var result = new List<Vector3>();
            while (result.Count < count)
            {
                float bestScore = float.MinValue;
                Vector3 best = Vector3.zero;
                foreach (Vector4 c in candidates)
                {
                    float gap = 2.5f;
                    foreach (Vector3 taken in result) gap = Mathf.Min(gap, Vector3.Distance(taken, c));
                    if (gap < MinGap) continue;

                    float score = gap - c.w + Random.value * 0.2f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = c;
                    }
                }
                if (bestScore == float.MinValue) break;
                result.Add(best);
            }

            for (int i = result.Count; i < count; i++) result.Add(Spot(i, count));
            return result;
        }

        private static bool NearSeat(Vector3 p)
        {
            foreach (Seat s in Seat.All)
            {
                Vector3 d = s.transform.position - p;
                d.y = 0f;
                if (d.sqrMagnitude < 0.7f * 0.7f) return true;
            }
            return false;
        }

        /// <summary>The spot of participant i: in a circle around the centre.</summary>
        public Vector3 Spot(int i, int count)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / Mathf.Max(1, count);
            return transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
        }
    }
}
