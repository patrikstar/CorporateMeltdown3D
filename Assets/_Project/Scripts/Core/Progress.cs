using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Scene names. They must match the file names in Assets/_Project/Scenes.</summary>
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Tutorial = "Tutorial";
        public const string Office = "Office";
        public const string Warmup = "Warmup";
        public const string Warehouse = "Warehouse";
        public const string TvStudio = "TvStudio";
        public const string Airport = "Airport";
        public const string Apartment = "Apartment";
    }

    /// <summary>Player progress that is kept between runs.</summary>
    public static class Progress
    {
        private const string TutorialKey = "tutorial_seen";

        public static bool TutorialSeen
        {
            get => PlayerPrefs.GetInt(TutorialKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(TutorialKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public const int MaxFlashDrives = 3;

        /// <summary>
        /// How many finished virus flash drives are at home (made at the computer in the apartment).
        /// </summary>
        public static int FlashDrives => PlayerPrefs.GetInt("flash_drives", 0);

        public static bool AddFlashDrive()
        {
            if (FlashDrives >= MaxFlashDrives) return false;
            PlayerPrefs.SetInt("flash_drives", FlashDrives + 1);
            PlayerPrefs.Save();
            return true;
        }

        public static void UseFlashDrive()
        {
            PlayerPrefs.SetInt("flash_drives", Mathf.Max(0, FlashDrives - 1));
            PlayerPrefs.Save();
        }

        public static bool IsPrankDone(string id)
        {
            return PlayerPrefs.GetInt("prank_done_" + id, 0) == 1;
        }

        public static void SetPrankDone(string id)
        {
            if (IsPrankDone(id)) return;
            PlayerPrefs.SetInt("prank_done_" + id, 1);
            PlayerPrefs.Save();
        }

        public static bool IsCompanyDone(string id)
        {
            return PlayerPrefs.GetInt("company_done_" + id, 0) == 1;
        }

        public static void SetCompanyDone(string id)
        {
            if (IsCompanyDone(id)) return;
            PlayerPrefs.SetInt("company_done_" + id, 1);
            PlayerPrefs.Save();
        }
    }
}
