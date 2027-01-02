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
    /// Menu CorporateMeltdown -> Scenes -> Build Iso Office Scene. Builds a one-storey 40x28 office from cubes:
    /// reception, open space, boss's office, meeting room, kitchen, copy room, toilets, annex; the player,
    /// NPCs, the camera and the NavMesh. The camera looks towards +X +Z: the back walls (z=14, x=20) are high,
    /// the front ones (z=-14, x=-20) are low.
    /// </summary>
    public static partial class IsoOfficeBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Office.unity";
        private const string MatFolder = "Assets/_Project/Materials";

        private const float HalfX = 20f;
        private const float HalfZ = 14f;

        private const float WallT = 0.2f;
        private const float Tall = 3f;
        private const float Low = 0.5f;
        private const float Divider = 1.2f;
        private const float DoorW = 2.4f;

        private static Transform root;
        private static Material wallMat, lowMat, glassMat, floorMat, deskMat, partMat, exitMat;
        private static Material playerMat, guardMat, bossMat, secretaryMat, bananaMat, wetMat;
        private static Material doorMat, chairMat, monitorMat, keyboardMat, plantMat, potMat, coolerMat;
        private static Material workerA, workerB, workerC, runnerA, runnerB, runnerC;
        private static Material rugLobby, rugBoss, rugConf, rugBreak, rugCopy, rugToilet, rugAnnex;

        [MenuItem("CorporateMeltdown/Scenes/Build Iso Office Scene")]
        public static void Build()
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

            root = new GameObject("Office").transform;

            BuildFloorAndRugs();
            BuildWalls();
            ColorRestroomDoors();
            BuildFurniture();

            Transform exit = BuildExit(new Vector3(-18.8f, 0f, -11f));
            Transform player = BuildPlayer(new Vector3(17.5f, 0f, -2.5f));
            BuildNpcs(player);
            BuildToiletZones(player);
            BuildCameraAndLight(player);
            BuildSystems(player, exit);
            StaticCombiner.Combine(root);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Iso office built: " + ScenePath);
        }

        // ---------- materials ----------

        private static void CreateMaterials()
        {
            wallMat = Mat("Wall", new Color(0.86f, 0.84f, 0.80f), false);
            lowMat = Mat("WallLow", new Color(0.75f, 0.73f, 0.70f), false);
            glassMat = Mat("Glass", new Color(0.55f, 0.8f, 0.95f, 0.3f), true);
            floorMat = Mat("Floor", new Color(0.42f, 0.45f, 0.5f), false);
            deskMat = Mat("Desk", new Color(0.65f, 0.5f, 0.35f), false);
            partMat = Mat("Partition", new Color(0.5f, 0.6f, 0.72f), false);
            exitMat = Mat("Exit", new Color(0.2f, 0.85f, 0.35f), false);
            playerMat = Mat("Player", new Color(0.2f, 0.75f, 0.95f), false);
            guardMat = Mat("Guard", new Color(0.85f, 0.25f, 0.25f), false);
            bossMat = Mat("Boss", new Color(0.55f, 0.3f, 0.8f), false);
            secretaryMat = Mat("Secretary", new Color(0.95f, 0.6f, 0.2f), false);
            bananaMat = Mat("Banana", new Color(1f, 0.88f, 0.15f), false);
            wetMat = Mat("WetPuddle", new Color(0.35f, 0.65f, 0.95f, 0.55f), true);

            doorMat = Mat("Door", new Color(0.45f, 0.32f, 0.22f), false);
            chairMat = Mat("Chair", new Color(0.18f, 0.19f, 0.24f), false);
            monitorMat = Mat("Monitor", new Color(0.08f, 0.1f, 0.14f), false);
            keyboardMat = Mat("Keyboard", new Color(0.72f, 0.72f, 0.75f), false);
            plantMat = Mat("Plant", new Color(0.25f, 0.6f, 0.3f), false);
            potMat = Mat("Pot", new Color(0.55f, 0.35f, 0.25f), false);
            coolerMat = Mat("Cooler", new Color(0.6f, 0.82f, 0.95f), false);

            workerA = Mat("WorkerA", new Color(0.55f, 0.65f, 0.6f), false);
            workerB = Mat("WorkerB", new Color(0.75f, 0.7f, 0.5f), false);
            workerC = Mat("WorkerC", new Color(0.6f, 0.6f, 0.78f), false);
            runnerA = Mat("RunnerA", new Color(0.35f, 0.75f, 0.4f), false);
            runnerB = Mat("RunnerB", new Color(0.9f, 0.55f, 0.7f), false);
            runnerC = Mat("RunnerC", new Color(0.3f, 0.7f, 0.7f), false);

            rugLobby = Mat("RugLobby", new Color(0.62f, 0.5f, 0.42f), false);
            rugBoss = Mat("RugBoss", new Color(0.4f, 0.3f, 0.5f), false);
            rugConf = Mat("RugConf", new Color(0.35f, 0.42f, 0.55f), false);
            rugBreak = Mat("RugBreak", new Color(0.7f, 0.6f, 0.4f), false);
            rugCopy = Mat("RugCopy", new Color(0.5f, 0.52f, 0.5f), false);
            rugToilet = Mat("RugToilet", new Color(0.55f, 0.72f, 0.78f), false);
            rugAnnex = Mat("RugAnnex", new Color(0.45f, 0.58f, 0.45f), false);
        }

        private static Material Mat(string name, Color color, bool transparent)
        {
            string path = MatFolder + "/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(shader);
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);

            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                m.SetOverrideTag("RenderType", "Transparent");
            }

            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ---------- utilities ----------

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes) if (s.path == path) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
