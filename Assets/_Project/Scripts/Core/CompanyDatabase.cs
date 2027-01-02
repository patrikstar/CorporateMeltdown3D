using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>Companies in the order they unlock. Lives in Resources so that any scene can load it.</summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/Company Database", fileName = "CompanyDatabase")]
    public class CompanyDatabase : ScriptableObject
    {
        public const string ResourceName = "CompanyDatabase";

        public List<CompanyDefinition> companies = new List<CompanyDefinition>();

        private static CompanyDatabase instance;

        public static CompanyDatabase Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<CompanyDatabase>(ResourceName);
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        public int IndexOf(CompanyDefinition company)
        {
            return companies.IndexOf(company);
        }

        public CompanyDefinition ForScene(string sceneName)
        {
            foreach (CompanyDefinition c in companies)
                if (c != null && c.sceneName == sceneName) return c;
            return null;
        }

        /// <summary>
        /// The first company is always open, each next one opens after the previous one is completed.
        /// </summary>
        public bool IsUnlocked(CompanyDefinition company)
        {
            int i = IndexOf(company);
            if (i < 0) return false;
            if (i == 0 || DebugOptions.UnlockLevels) return true;
            return Progress.IsCompanyDone(companies[i - 1].id);
        }

        /// <summary>The first open company that is not completed yet, or null if all are completed.</summary>
        public CompanyDefinition NextToPlay()
        {
            foreach (CompanyDefinition c in companies)
                if (c != null && IsUnlocked(c) && !Progress.IsCompanyDone(c.id)) return c;
            return null;
        }
    }
}
