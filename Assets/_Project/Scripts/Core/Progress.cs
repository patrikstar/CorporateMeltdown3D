using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Имена сцен (должны совпадать с именами файлов в Assets/_Project/Scenes).</summary>
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Tutorial = "Tutorial";
        public const string Office = "Office";
        public const string Warmup = "Warmup";
        public const string Apartment = "Apartment";
    }

    /// <summary>Прогресс игрока, который хранится между запусками.</summary>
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
