#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
#endif

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Debug panel switches. They exist only in the editor and in a Development Build, and are remembered
    /// between runs. In a release build they are always false, even if the phone still has saved values.
    /// </summary>
    public static class DebugOptions
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private const string UnlockKey = "debug_unlock_levels";
        private const string NoCatchingKey = "debug_no_catching";

        // Cached here so that PlayerPrefs is not read every frame for every NPC.
        private static bool loaded;
        private static bool unlockLevels;
        private static bool noCatching;

        /// <summary>All levels are open. Saved progress does not change.</summary>
        public static bool UnlockLevels
        {
            get { Load(); return unlockLevels; }
            set { Load(); unlockLevels = value; Save(UnlockKey, value); }
        }

        /// <summary>Guards see the player but do not catch them.</summary>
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
