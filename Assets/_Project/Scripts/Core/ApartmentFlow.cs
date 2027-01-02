using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Transitions around the apartment: menu, apartment, level, apartment. The office plan and the gear closet
    /// subscribe to the PlanRequested and StashRequested events.
    /// </summary>
    public static class ApartmentFlow
    {
        public static event Action PlanRequested;
        public static event Action StashRequested;
        public static event Action WardrobeRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PlanRequested = null;
            StashRequested = null;
            WardrobeRequested = null;
        }

        public static bool CanLoadApartment => Application.CanStreamedLevelBeLoaded(SceneNames.Apartment);

        /// <summary>
        /// The company the player goes to next: the selected one, or the first open company that is not
        /// completed yet.
        /// </summary>
        public static CompanyDefinition Target
        {
            get
            {
                if (GameSession.Selected != null) return GameSession.Selected;
                CompanyDatabase db = CompanyDatabase.Instance;
                if (db == null) return null;
                CompanyDefinition next = db.NextToPlay();
                if (next != null) return next;
                return db.companies.Count > 0 ? db.companies[0] : null;
            }
        }

        /// <summary>
        /// A company was picked in the menu: go to the apartment if its scene is in the build, otherwise
        /// straight to the level.
        /// </summary>
        public static void OpenFor(CompanyDefinition company)
        {
            GameSession.Selected = company;
            SceneManager.LoadScene(CanLoadApartment ? SceneNames.Apartment : company.sceneName);
        }

        public static void StartLevel()
        {
            CompanyDefinition c = Target;
            if (c == null)
            {
                ApartmentHud.Toast("No job selected. Pick a company in the main menu.");
                return;
            }

            GameSession.Selected = c;
            SceneManager.LoadScene(c.sceneName);
        }

        public static void RequestPlan()
        {
            if (PlanRequested != null) PlanRequested();
            else ApartmentHud.Toast("Office plan: coming soon");
        }

        public static void RequestWardrobe()
        {
            if (WardrobeRequested != null) WardrobeRequested();
            else ApartmentHud.Toast("Wardrobe: coming soon");
        }

        public static void RequestStash()
        {
            if (StashRequested != null) StashRequested();
            else ApartmentHud.Toast("Gear closet: coming soon");
        }
    }
}
