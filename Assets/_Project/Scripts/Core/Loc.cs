using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    public enum Language { English, Ukrainian, Polish, Spanish }

    /// <summary>
    /// Перевод текстов. Ключ: сама английская фраза, поэтому код, ассеты и сцены хранят английский текст,
    /// а перевод подставляется при показе и сцены пересобирать не нужно. Таблица: Resources/Strings.txt,
    /// колонки через табуляцию (en, uk, pl, es), перенос строки пишется как \n. Фраза без перевода остаётся английской.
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

        /// <summary>Язык игры. Пока игрок не выбрал сам, берётся язык телефона, а если его нет в списке, английский.</summary>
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

        /// <summary>Название языка на нём самом.</summary>
        public static string NameOf(Language language)
        {
            return Names[(int)language];
        }

        public static string CodeOf(Language language)
        {
            return Codes[(int)language];
        }

        /// <summary>Включает язык до конца запуска, не меняя выбор игрока (например, для скриншотов README).</summary>
        public static void UseForThisRun(Language language)
        {
            Load(language);
        }

        /// <summary>Перевод фразы на текущий язык.</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english) || Current == Language.English) return english;
            return table.TryGetValue(english, out string translated) ? translated : english;
        }

        /// <summary>Перевод шаблона с подстановками {0}, {1}... Сами значения, если это фразы, переводит вызывающий.</summary>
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
                Debug.LogError("Нет таблицы переводов Resources/" + TableName + ".txt");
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
