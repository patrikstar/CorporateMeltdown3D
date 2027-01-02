using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    public enum Language { English, Ukrainian, Polish, Spanish }

    /// <summary>
    /// Text translation. The key is the English phrase itself, so code, assets and scenes keep English text,
    /// the translation is substituted when it is shown, and scenes do not need to be rebuilt. The table is
    /// Resources/Strings.txt with tab-separated columns (en, uk, pl, es); a line break is written as \n. A
    /// phrase without a translation stays in English.
    /// </summary>
    public static class Loc
    {
        private const string Key = "language";
        private const string TableName = "Strings";

        public static readonly Language[] All = { Language.English, Language.Ukrainian, Language.Polish, Language.Spanish };
        private static readonly string[] Names = { "English", "Українська", "Polski", "Español" };
        private static readonly string[] Codes = { "en", "uk", "pl", "es" };

        private static readonly Dictionary<string, string> table = new Dictionary<string, string>();
        private static bool loaded;
        private static Language current;

        /// <summary>
        /// Game language. Until the player picks one, it is the phone's language, or English if that one is not
        /// in the list.
        /// </summary>
        public static Language Current
        {
            get
            {
                if (!loaded) Load(Saved());
                return current;
            }
            set
            {
                PlayerPrefs.SetString(Key, Codes[(int)value]);
                PlayerPrefs.Save();
                Load(value);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false;
            table.Clear();
        }

        /// <summary>The name of the language in that language.</summary>
        public static string NameOf(Language language)
        {
            return Names[(int)language];
        }

        public static string CodeOf(Language language)
        {
            return Codes[(int)language];
        }

        /// <summary>
        /// Sets the language until the end of this run without changing the player's choice (for example, for
        /// README screenshots).
        /// </summary>
        public static void UseForThisRun(Language language)
        {
            Load(language);
        }

        /// <summary>Translates a phrase into the current language.</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english) || Current == Language.English) return english;
            return table.TryGetValue(english, out string translated) ? translated : english;
        }

        /// <summary>
        /// Translates a template with {0}, {1}... If the values are phrases, the caller translates them.
        /// </summary>
        public static string F(string english, params object[] args)
        {
            return string.Format(T(english), args);
        }

        private static Language Saved()
        {
            int i = System.Array.IndexOf(Codes, PlayerPrefs.GetString(Key, ""));
            if (i >= 0) return (Language)i;

            switch (Application.systemLanguage)
            {
                case SystemLanguage.Ukrainian: return Language.Ukrainian;
                case SystemLanguage.Polish: return Language.Polish;
                case SystemLanguage.Spanish: return Language.Spanish;
                default: return Language.English;
            }
        }

        private static void Load(Language language)
        {
            loaded = true;
            current = language;
            table.Clear();
            if (language == Language.English) return;

            var asset = Resources.Load<TextAsset>(TableName);
            if (asset == null)
            {
                Debug.LogError("Missing translation table Resources/" + TableName + ".txt");
                return;
            }

            foreach (string raw in asset.text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                string[] cells = line.Split('\t');
                if (cells.Length <= (int)language || cells[(int)language].Length == 0) continue;
                table[Unescape(cells[0])] = Unescape(cells[(int)language]);
            }
        }

        private static string Unescape(string cell)
        {
            return cell.Replace("\\n", "\n");
        }
    }
}
