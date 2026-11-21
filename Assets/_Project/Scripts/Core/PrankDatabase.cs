using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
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
}
