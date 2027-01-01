using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Столкновения транспорта и катящихся тележек с людьми: сбивает, считает очки и серии («страйк»).
    /// Общий для всех машин: одного человека нельзя сбить два раза подряд.
    /// </summary>
    public static class Crash
    {
        /// <summary>Медленнее этого (м/с) люди просто отходят.</summary>
        public const float MinSpeed = 1.8f;

        private const float StunSeconds = 3.5f;
        private const float SameVictimPause = 9f;
        private const float DamageShare = 0.5f;  // сбить проще, чем подстроить ловушку, поэтому и стоит вдвое меньше
        private const float BodyRadius = 0.3f;
        private const float ForkliftRadius = 0.75f;
        private const float ComboSeconds = 2.5f;
        private const int ComboSize = 3;
        private const float ComboDelta = -2f;
        private const float AlarmPause = 3f;

        private static readonly Dictionary<NpcController, float> lastHit = new Dictionary<NpcController, float>();
        private static readonly Dictionary<NpcController, int> timesHit = new Dictionary<NpcController, int>();
        private static int combo;
        private static float comboUntil;
        private static float nextAlarm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            lastHit.Clear();
            timesHit.Clear();
            combo = 0;
            comboUntil = 0f;
            nextAlarm = 0f;
        }

        /// <summary>
        /// Сбивает всех внутри прямоугольника half (x, z) вокруг body. Возвращает, сколько человек упало.
        /// front: что ещё торчит перед носом, половина ширины и длина.
        /// </summary>
        public static int Knock(Transform body, Vector2 half, string prankId, string label, Vector2 front = default)
        {
            int hits = 0;
            for (int i = NpcController.All.Count - 1; i >= 0; i--)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted) continue;
                if (lastHit.TryGetValue(npc, out float t) && Time.time < t + SameVictimPause) continue;

                Vector3 d = Quaternion.Inverse(body.rotation) * (npc.transform.position - body.position);
                float radius = npc.Role == NpcRole.Driver ? ForkliftRadius : BodyRadius;
                bool byBody = Mathf.Abs(d.x) <= half.x + radius && Mathf.Abs(d.z) <= half.y + radius;
                bool byFront = front.y > 0f && Mathf.Abs(d.x) <= front.x + radius && d.z > 0f && d.z <= half.y + front.y + radius;
                if (!byBody && !byFront) continue;

                npc.Slip(StunSeconds);
                if (npc.State != NpcState.Stunned) continue; // ещё не готов к падению

                lastHit[npc] = Time.time;
                hits++;
                Score(npc, prankId, label);
            }
            return hits;
        }

        private static void Score(NpcController npc, string prankId, string label)
        {
            combo = Time.time < comboUntil ? combo + 1 : 1;
            comboUntil = Time.time + ComboSeconds;

            // Того же человека сбивать снова всё менее выгодно: второй раз вдвое, третий втрое.
            timesHit.TryGetValue(npc, out int before);
            timesHit[npc] = before + 1;
            float delta = npc.SlipStockDelta * DamageShare / (before + 1);
            string text = npc.Role == NpcRole.Boss ? "BOSS FLATTENED!" : npc.Role == NpcRole.Driver ? npc.SlipLabel : label;
            if (combo == ComboSize)
            {
                delta += ComboDelta;
                text = "STRIKE!";
            }

            GameEvents.RaisePrankPerformed(prankId);
            Noise(npc.transform.position);
            GameEvents.RaisePrankScored(delta, text);
        }

        /// <summary>Грохот на весь уровень: бежит вся охрана. Не чаще раза в несколько секунд.</summary>
        public static void Noise(Vector3 position)
        {
            if (Time.time < nextAlarm) return;
            nextAlarm = Time.time + AlarmPause;
            GameEvents.RaiseAlarm(position);
        }
    }
}
