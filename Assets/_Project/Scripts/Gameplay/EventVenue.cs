using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CorporateMeltdown.Gameplay
{
    public enum VenueKind { Conference, Kitchen, Lobby, LoadingDock, Studio, Gate }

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

        /// <summary>
        /// Места для участников вокруг центра: на NavMesh, в прямой видимости центра (не за перегородкой кубикла),
        /// не на стульях и не вплотную друг к другу. Если мест не хватило, остаток встаёт по обычному кругу.
        /// </summary>
        public List<Vector3> Spots(int count)
        {
            const int Angles = 16;
            const float Height = 0.95f;     // выше столов, ниже перегородок
            const float MinGap = 0.95f;
            float[] rings = { 1f, 0.75f, 1.3f, 1.8f };

            var candidates = new List<Vector4>(); // xyz: точка, w: штраф за отклонение от радиуса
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

        /// <summary>Место для i-го участника: по кругу вокруг центра.</summary>
        public Vector3 Spot(int i, int count)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / Mathf.Max(1, count);
            return transform.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
        }
    }
}
