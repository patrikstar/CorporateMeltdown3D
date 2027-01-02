using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using CorporateMeltdown.Core;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.EditorTools
{
    /// <summary>
    /// Menu CorporateMeltdown -> Scenes -> Build Tutorial Scene / Build Main Menu Scene. Tutorial: a small 16x12 room
    /// separate from the office. Menu: a dark screen with buttons. The build also sets the scene order in Build
    /// Settings.
    /// </summary>
    public static partial class IsoOfficeBuilder
    {
        private const string TutorialPath = "Assets/_Project/Scenes/Tutorial.unity";
        private const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";

        private const float TutHalfX = 8f;
        private const float TutHalfZ = 6f;

        [MenuItem("CorporateMeltdown/Scenes/Build Tutorial Scene")]
        public static void BuildTutorial()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play mode first, then build the scene.");
                return;
            }

            EnsureFolder("Assets/_Project", "Scenes");
            EnsureFolder("Assets/_Project", "Materials");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            colorMats.Clear();
            CreateMaterials();
            root = new GameObject("Tutorial").transform;

            // Floor, the boss's path and walls (back ones high, front ones low).
            Box("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(TutHalfX * 2f, 0.1f, TutHalfZ * 2f), floorMat);
            Rug("Rug_BossPath", 0f, 0f, 14f, 1.2f, ColorMat(Col(0x8a6f9e)));
            Rug("Rug_Start", 5.5f, -4f, 4f, 3f, rugLobby);
            Rug("Rug_Guard", -1f, 3.5f, 12f, 2.2f, rugAnnex);

            Wall("Back_Z", -TutHalfX, TutHalfZ, TutHalfX, TutHalfZ, Tall, wallMat);
            Wall("Back_X", TutHalfX, -TutHalfZ, TutHalfX, TutHalfZ, Tall, wallMat);
            Wall("Front_Z", -TutHalfX, -TutHalfZ, TutHalfX, -TutHalfZ, Low, lowMat);
            Wall("Front_X", -TutHalfX, -TutHalfZ, -TutHalfX, TutHalfZ, Low, lowMat);

            // A table with a banana and some decor.
            Box("BananaDesk", new Vector3(-5.5f, 0.5f, -3.5f), new Vector3(1.6f, 1f, 0.8f), deskMat);
            BuildBanana(new Vector3(-5.5f, 1.15f, -3.5f));
            Box("Desk_A", new Vector3(-2f, 0.375f, -4.6f), new Vector3(1.8f, 0.75f, 0.9f), deskMat);
            Computer(new Vector3(-2f, 0.75f, -4.6f), 0f);
            Chair(new Vector3(-2f, 0f, -3.8f), 180f);
            Box("Cabinet", new Vector3(2.5f, 0.8f, 5.5f), new Vector3(2.5f, 1.6f, 0.5f), partMat);
            Plant(new Vector3(-7.2f, 0f, 5.2f));
            Plant(new Vector3(7.2f, 0f, -5.2f));
            Plant(new Vector3(7.2f, 0f, 0.8f));

            // The ring for the first step and the exit.
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "TutorialRing";
            ring.transform.SetParent(root, false);
            ring.transform.position = new Vector3(1.5f, 0.03f, -4.2f);
            ring.transform.localScale = new Vector3(2f, 0.02f, 2f);
            ring.GetComponent<MeshRenderer>().sharedMaterial = ColorMat(Col(0xf5c518));
            Object.DestroyImmediate(ring.GetComponent<Collider>());

            Transform exit = BuildExit(new Vector3(6.4f, 0f, 4.4f));
            Transform player = BuildPlayer(new Vector3(5.8f, 0f, -4.2f));

            // The boss walks along the path, the guard stands at the post and wakes up after the first prank.
            BuildNpc("Boss",
                new Vector3(-6f, 0f, 0f),
                new[] { new Vector3(-6f, 0f, 0f), new Vector3(5f, 0f, 0f) },
                new[] { 1.5f, 1.5f },
                90f, BossLook(), BossProfile(false), player);

            BuildNpc("Guard",
                new Vector3(-5f, 0f, 3.5f),
                new[] { new Vector3(-5f, 0f, 3.5f), new Vector3(2f, 0f, 3.5f) },
                new[] { 1.5f, 1.5f },
                90f, GuardLook(), GuardProfile(true), player);

            BuildCameraAndLight(player, TutHalfX, TutHalfZ);

            // Systems: input, inventory, stock, NavMesh and the tutorial itself.
            var systems = new GameObject("Systems");
            systems.AddComponent<GameInput>();
            var inventory = systems.AddComponent<Inventory>();
            inventory.SetIcons(new List<Inventory.ItemIconEntry>
            {
                new Inventory.ItemIconEntry { kind = ItemKind.BananaPeel, icon = EnsureIcon("banana_peel", DrawBananaIcon) }
            });
            systems.AddComponent<StockTicker>();
            systems.AddComponent<PrankList>().Configure(BuildPrankDatabase());
            systems.AddComponent<TutorialManager>().Configure(player, ring, exit);

            var navGo = new GameObject("NavMesh");
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navGo.AddComponent<NavMeshBootstrap>().Configure(surface);

            EditorSceneManager.SaveScene(scene, TutorialPath);
            SetBuildOrder();
            AssetDatabase.SaveAssets();
            Debug.Log("Tutorial built: " + TutorialPath);
        }

        [MenuItem("CorporateMeltdown/Scenes/Build Main Menu Scene")]
        public static void BuildMainMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play mode first, then build the scene.");
                return;
            }

            EnsureFolder("Assets/_Project", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            Camera cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);

            var systems = new GameObject("Systems");
            systems.AddComponent<GameInput>();
            systems.AddComponent<MainMenu>();

            EditorSceneManager.SaveScene(scene, MenuPath);
            SetBuildOrder();
            AssetDatabase.SaveAssets();
            Debug.Log("Main menu built: " + MenuPath);
        }

        /// <summary>
        /// Scene order: MainMenu, Tutorial, Apartment, Warmup, Office, Warehouse, TvStudio, Airport, then
        /// everything else.
        /// </summary>
        private static void SetBuildOrder()
        {
            string[] order = { MenuPath, TutorialPath, ApartmentPath, WarmupPath, ScenePath, WarehousePath, TvStudioPath, AirportPath };
            var list = new List<EditorBuildSettingsScene>();
            var used = new HashSet<string>();

            foreach (string path in order)
            {
                if (!System.IO.File.Exists(path)) continue;
                list.Add(new EditorBuildSettingsScene(path, true));
                used.Add(path);
            }
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (!used.Contains(s.path)) list.Add(s);

            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
