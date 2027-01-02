using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Which pranks are available in which level (key: scene name).</summary>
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
