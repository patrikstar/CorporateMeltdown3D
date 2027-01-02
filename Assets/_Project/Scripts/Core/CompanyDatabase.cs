using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>Список компаний в порядке открытия. Лежит в Resources, чтобы любая сцена могла его загрузить.</summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/Company Database", fileName = "CompanyDatabase")]
    public class CompanyDatabase : ScriptableObject
    {
        public const string ResourceName = "CompanyDatabase";

        public List<CompanyDefinition> companies = new List<CompanyDefinition>();

        /// <summary>
        /// ВРЕМЕННО, для тестов: открыть все уровни сразу. Сохранённый прогресс и костюмы не трогает.
        /// Перед релизом вернуть false, и уровни снова открываются по порядку.
        /// </summary>
        private static readonly bool UnlockAllForTesting = true;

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

        /// <summary>Первая компания открыта всегда, каждая следующая после прохождения предыдущей.</summary>
        public bool IsUnlocked(CompanyDefinition company)
        {
            int i = IndexOf(company);
            if (i < 0) return false;
            if (i == 0 || UnlockAllForTesting) return true;
            return Progress.IsCompanyDone(companies[i - 1].id);
        }

        /// <summary>Первая ещё не пройденная открытая компания или null, если пройдено всё.</summary>
        public CompanyDefinition NextToPlay()
        {
            foreach (CompanyDefinition c in companies)
                if (c != null && IsUnlocked(c) && !Progress.IsCompanyDone(c.id)) return c;
            return null;
        }
    }
}
