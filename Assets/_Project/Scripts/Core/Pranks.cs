using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Идентификаторы пранков. Совпадают с id в ассетах PrankDefinition.</summary>
    public static class PrankIds
    {
        public const string Banana = "banana";
        public const string WetFloor = "wet";
        public const string SaltCoffee = "salt";
        public const string ServerCable = "cable";
        public const string FireAlarm = "alarm";
    }

    /// <summary>Описание пранка для списка: название, подсказка и цвет акцента. Ассеты в Assets/_Project/Data/Pranks.</summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/Prank Definition", fileName = "Prank")]
    public class PrankDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string hint;
        public Color accent = Color.white;
    }

    /// <summary>Какие пранки доступны на каком уровне (ключ: имя сцены).</summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/Prank Database", fileName = "PrankDatabase")]
    public class PrankDatabase : ScriptableObject
    {
        [System.Serializable]
        public class LevelEntry
        {
            public string sceneName;
            public List<PrankDefinition> pranks = new List<PrankDefinition>();
        }

        public List<LevelEntry> levels = new List<LevelEntry>();

        public IReadOnlyList<PrankDefinition> ForScene(string sceneName)
        {
            foreach (LevelEntry level in levels)
                if (level.sceneName == sceneName) return level.pranks;
            return System.Array.Empty<PrankDefinition>();
        }
    }

    /// <summary>
    /// Слушает GameEvents.PrankPerformed и сохраняет прогресс. Пранки сами ничего не знают о сохранениях:
    /// они только сообщают, что сработали.
    /// </summary>
    public static class PrankTracker
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            GameEvents.PrankPerformed -= Progress.SetPrankDone;
            GameEvents.PrankPerformed += Progress.SetPrankDone;
        }
    }
}
