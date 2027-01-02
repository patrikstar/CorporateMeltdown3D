#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
#endif

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Переключатели дебаг-панели. Живут только в редакторе и Development Build и запоминаются между запусками.
    /// В релизной сборке всегда false, даже если на телефоне остались сохранённые значения.
    /// </summary>
    public static class DebugOptions
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private const string UnlockKey = "debug_unlock_levels";
        private const string NoCatchingKey = "debug_no_catching";

        // PlayerPrefs не читаем каждый кадр для каждого NPC: значения лежат здесь.
        private static bool loaded;
        private static bool unlockLevels;
        private static bool noCatching;

        /// <summary>Все уровни открыты. Сохранённый прогресс не меняется.</summary>
        public static bool UnlockLevels
        {
            get { Load(); return unlockLevels; }
            set { Load(); unlockLevels = value; Save(UnlockKey, value); }
        }

        /// <summary>Охрана видит игрока, но не ловит.</summary>
        public static bool NoCatching
        {
            get { Load(); return noCatching; }
            set { Load(); noCatching = value; Save(NoCatchingKey, value); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false;
        }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            unlockLevels = PlayerPrefs.GetInt(UnlockKey, 0) == 1;
            noCatching = PlayerPrefs.GetInt(NoCatchingKey, 0) == 1;
        }

        private static void Save(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
#else
        public static bool UnlockLevels => false;
        public static bool NoCatching => false;
#endif
    }
}
