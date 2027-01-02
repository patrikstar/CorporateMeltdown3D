using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>The company that is selected now. The menu sets it, the apartment and the levels read it.</summary>
    public static class GameSession
    {
        public static CompanyDefinition Selected { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Selected = null;
        }

        /// <summary>
        /// The company of the current scene: the selected one if its scene matches, otherwise found by scene
        /// name (when started from the editor).
        /// </summary>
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

        /// <summary>After a win, selects the next open company, which the apartment will show.</summary>
        public static void AdvanceAfterWin()
        {
            CompanyDatabase db = CompanyDatabase.Instance;
            CompanyDefinition next = db != null ? db.NextToPlay() : null;
            if (next != null) Selected = next;
        }

        /// <summary>Called by GameManager on a win: marks the company as completed.</summary>
        public static void ReportLevelWon()
        {
            CompanyDefinition c = Current;
            if (c != null) Progress.SetCompanyDone(c.id);
        }
    }
}
