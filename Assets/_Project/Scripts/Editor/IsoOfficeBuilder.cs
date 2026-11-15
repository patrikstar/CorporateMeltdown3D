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
    /// Меню CorporateMeltdown -> Build Iso Office Scene.
    /// Собирает серый одноэтажный офис из кубов: комнаты, кубиклы, ресепшен, игрок, охранник, камера, NavMesh.
    /// </summary>
    public static class IsoOfficeBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Office.unity";
        private const string MatFolder = "Assets/_Project/Materials";

        private const float WallT = 0.2f;
        private const float Tall = 3f;
        private const float Low = 0.5f;
        private const float Divider = 1.2f;

        private static Transform root;
        private static Material wallMat, lowMat, glassMat, floorMat, deskMat, partMat, exitMat, playerMat, guardMat, bananaMat;

        [MenuItem("CorporateMeltdown/Build Iso Office Scene")]
        public static void Build()
        {
            EnsureFolder("Assets/_Project", "Scenes");
            EnsureFolder("Assets/_Project", "Materials");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateMaterials();

            root = new GameObject("Office").transform;

            BuildFloor();
            BuildWalls();
            BuildFurniture();

            Transform exit = BuildExit(new Vector3(10f, 0f, -6.5f));
            Transform player = BuildPlayer(new Vector3(-5f, 0f, -6.5f));
            BuildGuard(player);
            BuildCameraAndLight();
            BuildSystems(player, exit);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Iso office built: " + ScenePath);
        }

        // ---------- материалы ----------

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
            bananaMat = Mat("Banana", new Color(1f, 0.88f, 0.15f), false);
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

        // ---------- геометрия ----------

        private static GameObject Box(string name, Vector3 center, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static void BuildFloor()
        {
            Box("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(24f, 0.1f, 16f), floorMat);
        }

        /// <summary>Стена по линии (x1,z1)-(x2,z2): либо вдоль X, либо вдоль Z.</summary>
        private static void Wall(string name, float x1, float z1, float x2, float z2, float h, Material mat)
        {
            float cx = (x1 + x2) * 0.5f;
            float cz = (z1 + z2) * 0.5f;
            float sx = Mathf.Abs(x2 - x1) + WallT;
            float sz = Mathf.Abs(z2 - z1) + WallT;
            if (Mathf.Abs(x2 - x1) < 0.001f) sx = WallT;
            if (Mathf.Abs(z2 - z1) < 0.001f) sz = WallT;
            Box(name, new Vector3(cx, h * 0.5f, cz), new Vector3(sx, h, sz), mat);
        }

        private static void BuildWalls()
        {
            // Внешние стены: задние (z=8, x=12) высокие, передние (z=-8, x=-12) низкие.
            Wall("OuterBack_Z", -12f, 8f, 12f, 8f, Tall, wallMat);
            Wall("OuterBack_X", 12f, -8f, 12f, 8f, Tall, wallMat);
            Wall("OuterFront_Z", -12f, -8f, 12f, -8f, Low, lowMat);
            Wall("OuterFront_X", -12f, -8f, -12f, 8f, Low, lowMat);

            // Линия z=2: передние стены верхних комнат с дверными проёмами шириной 2.
            // Кабинет босса (-12..-5): проём -9.5..-7.5, стекло.
            Wall("Boss_Front_A", -12f, 2f, -9.5f, 2f, Tall, glassMat);
            Wall("Boss_Front_B", -7.5f, 2f, -5f, 2f, Tall, glassMat);
            // Переговорная (-5..2): проём -2.5..-0.5.
            Wall("Conf_Front_A", -5f, 2f, -2.5f, 2f, Divider, lowMat);
            Wall("Conf_Front_B", -0.5f, 2f, 2f, 2f, Divider, lowMat);
            // Кухня (2..8): проём 4..6.
            Wall("Break_Front_A", 2f, 2f, 4f, 2f, Divider, lowMat);
            Wall("Break_Front_B", 6f, 2f, 8f, 2f, Divider, lowMat);
            // Копир-комната (8..12): проём 9..11.
            Wall("Copy_Front_A", 8f, 2f, 9f, 2f, Divider, lowMat);
            Wall("Copy_Front_B", 11f, 2f, 12f, 2f, Divider, lowMat);

            // Вертикальные перегородки между комнатами (от z=2 до z=8).
            Wall("Boss_Side", -5f, 2f, -5f, 8f, Tall, glassMat);
            Wall("Conf_Side", 2f, 2f, 2f, 8f, Divider, lowMat);
            Wall("Break_Side", 8f, 2f, 8f, 8f, Divider, lowMat);
        }

        private static void BuildFurniture()
        {
            // Блоки кубиклов: три блока в центре.
            foreach (float cx in new[] { -8f, 0f, 8f })
            {
                Box("CubiclePartition", new Vector3(cx, 0.65f, -2.5f), new Vector3(4f, 1.3f, 0.15f), partMat);
                Box("CubicleSide_L", new Vector3(cx - 2f, 0.65f, -1.5f), new Vector3(0.15f, 1.3f, 2f), partMat);
                Box("CubicleSide_R", new Vector3(cx + 2f, 0.65f, -1.5f), new Vector3(0.15f, 1.3f, 2f), partMat);
                Box("Desk_L", new Vector3(cx - 1f, 0.375f, -1.7f), new Vector3(1.6f, 0.75f, 0.8f), deskMat);
                Box("Desk_R", new Vector3(cx + 1f, 0.375f, -1.7f), new Vector3(1.6f, 0.75f, 0.8f), deskMat);
            }

            // Ресепшен.
            Box("ReceptionDesk", new Vector3(-9f, 0.55f, -7f), new Vector3(4f, 1.1f, 1f), deskMat);

            // Кабинет босса: стол.
            Box("BossDesk", new Vector3(-8.5f, 0.4f, 5.5f), new Vector3(2.5f, 0.8f, 1.2f), deskMat);

            // Переговорная: стол.
            Box("ConferenceTable", new Vector3(-1.5f, 0.4f, 5f), new Vector3(3.5f, 0.8f, 1.6f), deskMat);

            // Кухня: стойка и холодильник.
            Box("KitchenCounter", new Vector3(5f, 0.5f, 7.4f), new Vector3(4f, 1f, 0.8f), deskMat);
            Box("Fridge", new Vector3(7.2f, 0.9f, 6.5f), new Vector3(0.9f, 1.8f, 0.9f), wallMat);

            // Копир-комната: принтер.
            Box("Printer", new Vector3(10.5f, 0.5f, 7.2f), new Vector3(1.4f, 1f, 1f), partMat);

            BuildBanana(new Vector3(5f, 1.15f, 7.4f));
        }

        private static void BuildBanana(Vector3 pos)
        {
            var go = new GameObject("Banana Pickup");
            go.transform.SetParent(root, false);
            go.transform.position = pos;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.15f, 0.3f, 0.15f);
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, 70f);
            visual.GetComponent<MeshRenderer>().sharedMaterial = bananaMat;
            Object.DestroyImmediate(visual.GetComponent<Collider>());

            var trigger = go.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.6f;

            go.AddComponent<Pickup>().Configure(ItemKind.BananaPeel, visual.transform);
        }

        private static Transform BuildExit(Vector3 pos)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Exit";
            go.transform.SetParent(root, false);
            go.transform.position = pos + Vector3.up * 0.02f;
            go.transform.localScale = new Vector3(2f, 0.02f, 2f);
            go.GetComponent<MeshRenderer>().sharedMaterial = exitMat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go.transform;
        }

        // ---------- персонажи ----------

        private static Transform BuildCharacter(string name, Vector3 pos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.position = pos;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            body.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            // Нос, чтобы было видно направление.
            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Nose";
            nose.transform.SetParent(go.transform, false);
            nose.transform.localPosition = new Vector3(0f, 1.3f, 0.35f);
            nose.transform.localScale = new Vector3(0.2f, 0.2f, 0.3f);
            nose.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(nose.GetComponent<Collider>());

            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.angularSpeed = 720f;
            agent.acceleration = 20f;
            agent.stoppingDistance = 0f;
            agent.enabled = false; // включится в Start, уже после запекания NavMesh

            return go.transform;
        }

        private static Transform BuildPlayer(Vector3 pos)
        {
            Transform t = BuildCharacter("Player", pos, playerMat);
            t.GetComponent<NavMeshAgent>().speed = 3.5f;
            t.gameObject.AddComponent<PlayerController>().Configure(bananaMat);
            return t;
        }

        private static void BuildGuard(Transform player)
        {
            Transform t = BuildCharacter("Guard", new Vector3(-10f, 0f, 0.8f), guardMat);
            t.GetComponent<NavMeshAgent>().speed = 2.2f;

            Transform patrol = new GameObject("GuardPatrol").transform;
            patrol.SetParent(root, false);

            var steps = new List<NpcController.PatrolStep>();
            Vector3[] points =
            {
                new Vector3(-10f, 0f, 0.8f),
                new Vector3(-10f, 0f, -5f),
                new Vector3(10f, 0f, -5f),
                new Vector3(10f, 0f, 0.8f)
            };
            for (int i = 0; i < points.Length; i++)
            {
                var p = new GameObject("P" + i).transform;
                p.SetParent(patrol, false);
                p.position = points[i];
                steps.Add(new NpcController.PatrolStep { point = p, waitSeconds = 1.5f });
            }

            var coneGo = new GameObject("GuardCone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeMesh));
            coneGo.transform.SetParent(root, false);
            var cone = coneGo.GetComponent<VisionConeMesh>();

            var npc = t.gameObject.AddComponent<NpcController>();
            npc.Configure(steps, player, cone, (LayerMask)(~0));
        }

        // ---------- камера, свет, системы ----------

        private static void BuildCameraAndLight()
        {
            var rigGo = new GameObject("IsoCameraRig");
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rigGo.transform, false);

            Camera cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;

            var rig = rigGo.AddComponent<IsoCameraRig>();
            rig.Configure(cam);
            rig.ApplyRig();

            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.1f;
            l.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.6f);
        }

        private static void BuildSystems(Transform player, Transform exit)
        {
            var systems = new GameObject("Systems");
            systems.AddComponent<GameInput>();
            systems.AddComponent<Inventory>();
            systems.AddComponent<StockTicker>();

            var gm = systems.AddComponent<GameManager>();
            gm.Configure(player, exit);

            var navGo = new GameObject("NavMesh");
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            var boot = navGo.AddComponent<NavMeshBootstrap>();
            boot.Configure(surface);
        }

        // ---------- утилиты ----------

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
