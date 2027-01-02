using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// A company is a level: name, description for the Companies screen, difficulty and scene. Assets are in
    /// Assets/_Project/Data/Companies.
    /// </summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/Company", fileName = "Company")]
    public class CompanyDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public string tagline;
        [TextArea(3, 8)] public string description;
        [Range(1, 5)] public int difficulty = 1;
        public Color accent = Color.white;
        [Tooltip("Scene name of the level (as in SceneNames).")] public string sceneName;
        [Tooltip("Office plan for the board in the apartment.")] public OfficePlan plan;
        [Header("News events per day")]
        public int newsEventsMin = 1;
        public int newsEventsMax = 2;
    }
}
