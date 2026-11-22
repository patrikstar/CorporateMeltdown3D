using System;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Игровое время уровня. День 9:00-18:00 идёт 12 реальных минут, ночь течёт в 4 раза быстрее.
    /// Ночью сотрудников нет, а перемоткой можно сразу перейти к утру следующего дня.
    /// Время стоит, когда игра не в состоянии Playing.
    /// </summary>
    public class GameClock : MonoBehaviour
    {
        public const float DayStart = 540f;      // 9:00
        public const float DayEnd = 1080f;       // 18:00
        public const float DayRealSeconds = 720f;
        public const float NightSpeedFactor = 4f;

        public static GameClock Instance { get; private set; }

        public static event Action NightFell;
        public static event Action MorningCame;

        private float absolute = DayStart;       // минуты с полуночи первого дня

        /// <summary>Игровых минут в реальную секунду днём.</summary>
        public static float DayRate => (DayEnd - DayStart) / DayRealSeconds;

        public float Absolute => absolute;
        public int Day => Mathf.FloorToInt(absolute / 1440f) + 1;
        public float MinuteOfDay => absolute % 1440f;
        public bool IsNight => MinuteOfDay >= DayEnd || MinuteOfDay < DayStart;
        public float Rate => IsNight ? DayRate * NightSpeedFactor : DayRate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            NightFell = null;
            MorningCame = null;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            Advance(Rate * Time.deltaTime);
        }

        private void Advance(float minutes)
        {
            float before = absolute;
            absolute += minutes;

            float baseDay = Mathf.Floor(before / 1440f) * 1440f;
            float evening = baseDay + DayEnd;
            float morningSame = baseDay + DayStart;
            float morningNext = baseDay + 1440f + DayStart;

            if (before < evening && absolute >= evening && NightFell != null) NightFell();

            bool morning = (before < morningSame && absolute >= morningSame) || (before < morningNext && absolute >= morningNext);
            if (morning && MorningCame != null) MorningCame();
        }

        /// <summary>Ночью: сразу к 9:00 следующего дня.</summary>
        public void SkipToMorning()
        {
            if (!IsNight) return;

            float morning = (MinuteOfDay >= DayEnd ? Mathf.Floor(absolute / 1440f) + 1f : Mathf.Floor(absolute / 1440f)) * 1440f + DayStart;
            absolute = morning - 0.01f;
            Advance(0.02f);
        }

        public static string Format(float minuteOfDay)
        {
            int m = Mathf.FloorToInt(minuteOfDay) % 1440;
            return (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
        }

        /// <summary>Степень «ночи» для освещения: 0 день, 1 глубокая ночь, плавные сумерки и рассвет.</summary>
        public float Darkness
        {
            get
            {
                float t = MinuteOfDay;
                if (t >= 1050f && t < 1110f) return Mathf.InverseLerp(1050f, 1110f, t);   // 17:30-18:30
                if (t >= 1110f || t < 360f) return 1f;
                if (t < DayStart) return 1f - Mathf.InverseLerp(360f, DayStart, t);       // 6:00-9:00
                return 0f;
            }
        }
    }
}
