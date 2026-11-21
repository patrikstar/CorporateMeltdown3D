using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>Какая компания выбрана сейчас. Меню ставит её, квартира и уровень читают.</summary>
    public static class GameSession
    {
        public static CompanyDefinition Selected { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Selected = null;
        }

        /// <summary>Компания текущей сцены: выбранная, если сцена совпадает, иначе найденная по имени сцены (запуск из редактора).</summary>
        public static CompanyDefinition Current
        {
            get
            {
                string scene = SceneManager.GetActiveScene().name;
                if (Selected != null && Selected.sceneName == scene) return Selected;
                CompanyDatabase db = CompanyDatabase.Instance;
                return db != null ? db.ForScene(scene) : null;
            }
        }

        /// <summary>После победы: следующая открытая компания становится выбранной (её покажет квартира).</summary>
        public static void AdvanceAfterWin()
        {
            CompanyDatabase db = CompanyDatabase.Instance;
            CompanyDefinition next = db != null ? db.NextToPlay() : null;
            if (next != null) Selected = next;
        }

        /// <summary>Вызывается GameManager'ом при победе: отмечает компанию пройденной.</summary>
        public static void ReportLevelWon()
        {
            CompanyDefinition c = Current;
            if (c != null) Progress.SetCompanyDone(c.id);
        }
    }
}
