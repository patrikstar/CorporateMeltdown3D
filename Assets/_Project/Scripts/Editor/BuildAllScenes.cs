using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CorporateMeltdown.EditorTools
{
    /// <summary>One command that rebuilds all game scenes and updates Always Included Shaders.</summary>
    public static class BuildAllScenes
    {
        [MenuItem("CorporateMeltdown/Scenes/Build ALL Scenes %#&b")]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                EditorUtility.DisplayProgressBar("Corporate Meltdown", "Shaders...", 0.05f);
                BuildShaderGuard.Ensure();
                IsoOfficeBuilder.EnsureCompanyDatabase();
                IsoOfficeBuilder.EnsurePanelSettings();

                EditorUtility.DisplayProgressBar("Corporate Meltdown", "Office...", 0.2f);
                IsoOfficeBuilder.Build();

                EditorUtility.DisplayProgressBar("Corporate Meltdown", "Apartment...", 0.35f);
                IsoOfficeBuilder.BuildApartment();

                EditorUtility.DisplayProgressBar("Corporate Meltdown", "Warmup...", 0.45f);
                IsoOfficeBuilder.BuildWarmup();

                EditorUtility.DisplayProgressBar("Corporate Meltdown", "Warehouse...", 0.52f);
                IsoOfficeBuilder.BuildWarehouse();

                EditorUtility.DisplayProgressBar("Corporate Meltdown", "TV Studio...", 0.56f);
                IsoOfficeBuilder.BuildTvStudio();

                EditorUtility.DisplayProgressBar("Corporate Meltdown", "Airport...", 0.58f);
                IsoOfficeBuilder.BuildAirport();

                EditorUtility.DisplayProgressBar("Corporate Meltdown", "Tutorial...", 0.6f);
                IsoOfficeBuilder.BuildTutorial();

                EditorUtility.DisplayProgressBar("Corporate Meltdown", "Main Menu...", 0.85f);
                IsoOfficeBuilder.BuildMainMenu();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Debug.Log("All scenes rebuilt: Office, Apartment, Warmup, Warehouse, TvStudio, Airport, Tutorial, MainMenu.");
        }
    }
}
