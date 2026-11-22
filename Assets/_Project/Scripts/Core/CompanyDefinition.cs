using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>Компания = уровень: название, описание для экрана «Компании», сложность и сцена. Ассеты в Assets/_Project/Data/Companies.</summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/Company", fileName = "Company")]
    public class CompanyDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public string tagline;
        [TextArea(3, 8)] public string description;
        [Range(1, 5)] public int difficulty = 1;
        public Color accent = Color.white;
        [Tooltip("Имя сцены уровня (как в SceneNames).")] public string sceneName;
        [Tooltip("План офиса для доски в квартире.")] public OfficePlan plan;
        [Header("News events per day")]
        public int newsEventsMin = 1;
        public int newsEventsMax = 2;
    }
}
