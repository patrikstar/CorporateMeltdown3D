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
    /// Собирает серый одноэтажный офис 40x28 из кубов: ресепшен, open space, кабинет босса, переговорная,
    /// кухня, копир-комната, туалеты, annex; игрок, три NPC, камера и NavMesh.
    ///
    /// Камера смотрит в сторону +X +Z: задние стены (z=14, x=20) высокие, передние (z=-14, x=-20) низкие.
    /// </summary>
    public static class IsoOfficeBuilder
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
        private static Material playerMat, guardMat, bossMat, secretaryMat, bananaMat;
        private static Material doorMat, chairMat, monitorMat, keyboardMat, plantMat, potMat, coolerMat;
        private static Material workerA, workerB, workerC, runnerA, runnerB, runnerC;
        private static Material rugLobby, rugBoss, rugConf, rugBreak, rugCopy, rugToilet, rugAnnex;

        [MenuItem("CorporateMeltdown/Build Iso Office Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Выйди из Play, потом запускай сборку сцены.");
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
            BuildFurniture();

            Transform exit = BuildExit(new Vector3(-17.5f, 0f, -11f));
            Transform player = BuildPlayer(new Vector3(17.5f, 0f, -2.5f));
            BuildNpcs(player);
            BuildToiletZones(player);
            BuildCameraAndLight(player);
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
            bossMat = Mat("Boss", new Color(0.55f, 0.3f, 0.8f), false);
            secretaryMat = Mat("Secretary", new Color(0.95f, 0.6f, 0.2f), false);
            bananaMat = Mat("Banana", new Color(1f, 0.88f, 0.15f), false);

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

        private static GameObject Cylinder(string name, Vector3 basePos, float radius, float height, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = basePos + Vector3.up * (height * 0.5f);
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Цветной коврик на полу, чтобы комнаты читались с первого взгляда. Без коллайдера.</summary>
        private static void Rug(string name, float cx, float cz, float sx, float sz, Material mat)
        {
            GameObject go = Box(name, new Vector3(cx, 0.011f, cz), new Vector3(sx, 0.02f, sz), mat);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static void BuildFloorAndRugs()
        {
            Box("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(HalfX * 2f, 0.1f, HalfZ * 2f), floorMat);

            Rug("Rug_Lobby", -14f, -11f, 11.8f, 5.8f, rugLobby);
            Rug("Rug_Boss", -14f, 9f, 11.8f, 9.8f, rugBoss);
            Rug("Rug_Conference", -2f, 9f, 11.8f, 9.8f, rugConf);
            Rug("Rug_Break", 9f, 9f, 9.8f, 9.8f, rugBreak);
            Rug("Rug_Copy", 17f, 9f, 5.8f, 9.8f, rugCopy);
            Rug("Rug_ToiletM", -6f, -11f, 3.8f, 5.8f, rugToilet);
            Rug("Rug_ToiletW", -2f, -11f, 3.8f, 5.8f, rugToilet);
            Rug("Rug_Annex", 10f, -11f, 19.8f, 5.8f, rugAnnex);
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

        /// <summary>Стена вдоль X на высоте z от x1 до x2 с дверными проёмами (центры дверей в doors).</summary>
        private static void WallX(string name, float z, float x1, float x2, float[] doors, float h, Material mat)
        {
            float[] sorted = (float[])doors.Clone();
            System.Array.Sort(sorted);
            float cursor = x1;
            foreach (float d in sorted)
            {
                float a = d - DoorW * 0.5f;
                if (a > cursor) Wall(name, cursor, z, a, z, h, mat);
                cursor = d + DoorW * 0.5f;
            }
            if (x2 > cursor) Wall(name, cursor, z, x2, z, h, mat);

            // В каждом проёме ставим дверь как в салуне. В высоких стенах над дверью добавляем перемычку.
            foreach (float d in sorted)
                BuildDoor(new Vector3(d, 0f, z), h, mat);
        }

        private static void BuildDoor(Vector3 pos, float h, Material wallMaterial)
        {
            var door = new GameObject("Door");
            door.transform.SetParent(root, false);
            door.transform.position = pos;

            float half = (DoorW - WallT) * 0.5f;
            Transform hingeA = DoorLeaf(door.transform, -half, 1f, half, doorMat);
            Transform hingeB = DoorLeaf(door.transform, half, -1f, half, doorMat);
            door.AddComponent<AutoDoor>().Configure(hingeA, hingeB);

            if (h > 2f)
            {
                // Перемычка над дверью. Нижний край выше роста агента (1.8), поэтому NavMesh не страдает.
                GameObject lintel = Box("DoorLintel", new Vector3(pos.x, (2.2f + h) * 0.5f, pos.z),
                    new Vector3(DoorW, h - 2.2f, WallT), wallMaterial);
                Object.DestroyImmediate(lintel.GetComponent<Collider>());
            }
        }

        /// <summary>Створка на петле: pivot в точке hingeX, сама створка уходит от петли в сторону dir.</summary>
        private static Transform DoorLeaf(Transform parent, float hingeX, float dir, float width, Material mat)
        {
            Transform hinge = new GameObject("Hinge").transform;
            hinge.SetParent(parent, false);
            hinge.localPosition = new Vector3(hingeX, 0f, 0f);

            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "Leaf";
            leaf.transform.SetParent(hinge, false);
            // Створка как в салуне: не до пола и не до верха проёма.
            leaf.transform.localPosition = new Vector3(dir * width * 0.5f, 0.825f, 0f);
            leaf.transform.localScale = new Vector3(width, 1.05f, 0.06f);
            leaf.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Створки не должны попадать в NavMesh: проходить сквозь закрытую дверь можно.
            leaf.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            return hinge;
        }

        private static void BuildWalls()
        {
            // Внешние стены: задние (z=14, x=20) высокие, передние (z=-14, x=-20) низкие.
            Wall("OuterBack_Z", -HalfX, HalfZ, HalfX, HalfZ, Tall, wallMat);
            Wall("OuterBack_X", HalfX, -HalfZ, HalfX, HalfZ, Tall, wallMat);
            Wall("OuterFront_Z", -HalfX, -HalfZ, HalfX, -HalfZ, Low, lowMat);
            Wall("OuterFront_X", -HalfX, -HalfZ, -HalfX, HalfZ, Low, lowMat);

            // Верхний ряд комнат, передняя линия z=4 (у каждой комнаты свой проём).
            WallX("Boss_Front", 4f, -20f, -8f, new[] { -11f }, Tall, glassMat);
            WallX("Conf_Front", 4f, -8f, 4f, new[] { -2f }, Divider, lowMat);
            WallX("Break_Front", 4f, 4f, 14f, new[] { 9.5f }, Divider, lowMat);
            WallX("Copy_Front", 4f, 14f, 20f, new[] { 17f }, Divider, lowMat);

            // Перегородки между комнатами верхнего ряда.
            Wall("Boss_Side", -8f, 4f, -8f, HalfZ, Tall, glassMat);
            Wall("Conf_Side", 4f, 4f, 4f, HalfZ, Divider, lowMat);
            Wall("Break_Side", 14f, 4f, 14f, HalfZ, Divider, lowMat);

            // Нижний ряд: лобби открыто, туалеты и annex отделены стеной z=-8.
            WallX("Toilets_Front", -8f, -8f, 0f, new[] { -6f, -2f }, Divider, lowMat);
            WallX("Annex_Front", -8f, 0f, 20f, new[] { 11f }, Divider, lowMat);
            Wall("Lobby_Side", -8f, -HalfZ, -8f, -8f, Divider, lowMat);
            Wall("Toilets_Mid", -4f, -HalfZ, -4f, -8f, Divider, lowMat);
            Wall("Annex_Side", 0f, -HalfZ, 0f, -8f, Divider, lowMat);
        }

        private static void BuildFurniture()
        {
            // Open space: два ряда по три блока кубиклов.
            foreach (float rowOffset in new[] { 1.5f, -3.5f })
            {
                foreach (float cx in new[] { -13f, 0f, 13f })
                {
                    float z0 = rowOffset;
                    Box("CubiclePartition", new Vector3(cx, 0.65f, z0 - 2.5f), new Vector3(4f, 1.3f, 0.15f), partMat);
                    Box("CubicleSide_L", new Vector3(cx - 2f, 0.65f, z0 - 1.5f), new Vector3(0.15f, 1.3f, 2f), partMat);
                    Box("CubicleSide_R", new Vector3(cx + 2f, 0.65f, z0 - 1.5f), new Vector3(0.15f, 1.3f, 2f), partMat);
                    Box("Desk_L", new Vector3(cx - 1f, 0.375f, z0 - 1.7f), new Vector3(1.6f, 0.75f, 0.8f), deskMat);
                    Box("Desk_R", new Vector3(cx + 1f, 0.375f, z0 - 1.7f), new Vector3(1.6f, 0.75f, 0.8f), deskMat);
                }
            }

            // Лобби и ресепшен.
            Box("ReceptionDesk", new Vector3(-12f, 0.55f, -12f), new Vector3(5f, 1.1f, 1f), deskMat);
            Box("LobbySofa", new Vector3(-17f, 0.25f, -9f), new Vector3(3f, 0.5f, 0.9f), partMat);

            // Кабинет босса.
            Box("BossDesk", new Vector3(-14f, 0.4f, 9f), new Vector3(3f, 0.8f, 1.4f), deskMat);
            Box("BossShelf", new Vector3(-17f, 1f, 13.5f), new Vector3(4f, 2f, 0.6f), deskMat);

            // Переговорная.
            Box("ConferenceTable", new Vector3(-2f, 0.4f, 9f), new Vector3(6f, 0.8f, 2.4f), deskMat);
            Box("Whiteboard", new Vector3(-2f, 1.2f, 13.7f), new Vector3(4f, 1.6f, 0.15f), wallMat);

            // Кухня и break room.
            Box("KitchenCounter", new Vector3(9f, 0.5f, 13.3f), new Vector3(6f, 1f, 0.8f), deskMat);
            Box("Fridge", new Vector3(13f, 0.9f, 12.6f), new Vector3(0.9f, 1.8f, 0.9f), wallMat);
            Box("VendingMachine", new Vector3(5f, 1f, 13.3f), new Vector3(1f, 2f, 0.9f), partMat);
            Cylinder("RoundTable_A", new Vector3(8f, 0f, 8f), 0.8f, 0.8f, deskMat);
            Cylinder("RoundTable_B", new Vector3(11f, 0f, 8f), 0.8f, 0.8f, deskMat);

            // Копир-комната.
            Box("Printer", new Vector3(18f, 0.5f, 13f), new Vector3(1.4f, 1f, 1f), partMat);
            Box("PaperShelf", new Vector3(19.3f, 1f, 8f), new Vector3(0.6f, 2f, 4f), deskMat);

            // Туалеты.
            Box("Toilet_M", new Vector3(-6f, 0.4f, -13.2f), new Vector3(0.7f, 0.8f, 0.6f), wallMat);
            Box("Toilet_W", new Vector3(-2f, 0.4f, -13.2f), new Vector3(0.7f, 0.8f, 0.6f), wallMat);

            // Annex: четыре стола и шкафы.
            foreach (float x in new[] { 3.5f, 7f, 14f, 17.5f })
                Box("AnnexDesk", new Vector3(x, 0.375f, -12.5f), new Vector3(1.8f, 0.75f, 0.9f), deskMat);
            Box("AnnexCabinet", new Vector3(10f, 0.8f, -13.5f), new Vector3(2.5f, 1.6f, 0.5f), partMat);

            BuildDetails();

            BuildBanana(new Vector3(9f, 1.15f, 13.3f));
        }

        // ---------- мелкие детали: компьютеры, стулья, растения ----------

        private static Transform Group(string name, Vector3 pos, float yaw)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            g.position = pos;
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            return g;
        }

        private static void Part(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        /// <summary>Стул: сиденье, спинка и стойка. Человек сидит лицом по направлению yaw, спинка сзади. Без коллайдеров.</summary>
        private static void Chair(Vector3 floorPos, float yaw)
        {
            Transform g = Group("Chair", floorPos, yaw);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.08f, 0.5f), chairMat);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.75f, -0.22f), new Vector3(0.5f, 0.55f, 0.07f), chairMat);
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.08f, 0.22f, 0.08f), chairMat);
        }

        /// <summary>Компьютер на столе: монитор, подставка, клавиатура и системник. Пользователь сидит со стороны yaw.</summary>
        private static void Computer(Vector3 deskTop, float yaw)
        {
            Transform g = Group("Computer", deskTop, yaw);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.32f, -0.2f), new Vector3(0.55f, 0.34f, 0.04f), monitorMat);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.1f, -0.2f), new Vector3(0.08f, 0.2f, 0.08f), monitorMat);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.015f, 0.12f), new Vector3(0.42f, 0.03f, 0.14f), keyboardMat);
            Part(g, PrimitiveType.Cube, new Vector3(0.6f, 0.2f, -0.2f), new Vector3(0.18f, 0.4f, 0.3f), monitorMat);
        }

        private static void Plant(Vector3 floorPos)
        {
            Transform g = Group("Plant", floorPos, 0f);
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.2f, 0.5f), potMat, true);
            Part(g, PrimitiveType.Sphere, new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 0.8f, 0.8f), plantMat);
        }

        private static void ChairFacing(Vector3 floorPos, Vector3 lookAt)
        {
            Vector3 d = lookAt - floorPos;
            Chair(floorPos, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
        }

        private static void BuildDetails()
        {
            // Open space: на каждом столе компьютер, перед ним стул лицом к столу.
            foreach (float rowOffset in new[] { 1.5f, -3.5f })
            {
                foreach (float cx in new[] { -13f, 0f, 13f })
                {
                    foreach (float dx in new[] { -1f, 1f })
                    {
                        Computer(new Vector3(cx + dx, 0.75f, rowOffset - 1.7f), 0f);
                        Chair(new Vector3(cx + dx, 0f, rowOffset - 0.9f), 180f);
                    }
                }
            }

            // Ресепшен.
            Computer(new Vector3(-12.8f, 1.1f, -12f), 0f);

            // Кабинет босса.
            Computer(new Vector3(-14f, 0.8f, 9f), 0f);
            Chair(new Vector3(-14f, 0f, 10.3f), 180f);

            // Переговорная: стулья вокруг стола.
            foreach (float x in new[] { -4f, -2f, 0f })
            {
                Chair(new Vector3(x, 0f, 7.2f), 0f);
                Chair(new Vector3(x, 0f, 10.8f), 180f);
            }
            Chair(new Vector3(-5.8f, 0f, 9f), 90f);
            Chair(new Vector3(1.8f, 0f, 9f), 270f);

            // Кухня: по три стула вокруг каждого круглого стола.
            foreach (Vector3 tableCenter in new[] { new Vector3(8f, 0f, 8f), new Vector3(11f, 0f, 8f) })
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                    ChairFacing(tableCenter + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 1.3f, tableCenter);
                }
            }
            Cylinder("WaterCooler", new Vector3(13.2f, 0f, 5.2f), 0.3f, 1.1f, coolerMat);

            // Annex: компьютеры и стулья.
            foreach (float x in new[] { 3.5f, 7f, 14f, 17.5f })
            {
                Computer(new Vector3(x, 0.75f, -12.5f), 0f);
                Chair(new Vector3(x, 0f, -11.7f), 180f);
            }

            // Растения по углам и коридорам.
            foreach (Vector3 p in new[]
            {
                new Vector3(-19f, 0f, -13f), new Vector3(-9.2f, 0f, -13f),
                new Vector3(-19f, 0f, 5f), new Vector3(-9f, 0f, 13f),
                new Vector3(5f, 0f, 5.5f), new Vector3(-7f, 0f, 13f),
                new Vector3(19.2f, 0f, -6.5f), new Vector3(-19.3f, 0f, 3f), new Vector3(19.3f, 0f, 3f)
            })
            {
                Plant(p);
            }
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
            go.transform.position = pos + Vector3.up * 0.03f;
            go.transform.localScale = new Vector3(2f, 0.02f, 2f);
            go.GetComponent<MeshRenderer>().sharedMaterial = exitMat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go.transform;
        }

        // ---------- персонажи ----------

        // ---------- человечки ----------

        private struct HumanoidLook
        {
            public Color shirt, pants, skin, hair, accent;
            public bool female, tie, cap;
        }

        private static readonly Dictionary<string, Material> colorMats = new Dictionary<string, Material>();

        private static readonly Color[] Skins =
        {
            new Color(0.96f, 0.80f, 0.69f), new Color(0.87f, 0.68f, 0.52f),
            new Color(0.69f, 0.48f, 0.34f), new Color(0.45f, 0.30f, 0.22f)
        };

        private static readonly Color[] Hairs =
        {
            new Color(0.12f, 0.10f, 0.09f), new Color(0.30f, 0.20f, 0.12f), new Color(0.55f, 0.25f, 0.12f),
            new Color(0.70f, 0.70f, 0.72f), new Color(0.85f, 0.70f, 0.30f)
        };

        /// <summary>Материал по цвету. Одинаковые цвета используют один материал.</summary>
        private static Material ColorMat(Color c)
        {
            string name = "Auto_" + ColorUtility.ToHtmlStringRGB(c);
            if (colorMats.TryGetValue(name, out Material cached) && cached != null) return cached;

            Material m = Mat(name, c, false);
            colorMats[name] = m;
            return m;
        }

        private static HumanoidLook PlayerLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.2f, 0.75f, 0.95f), pants = new Color(0.15f, 0.2f, 0.4f),
                skin = Skins[1], hair = Hairs[1], cap = true, accent = new Color(0.1f, 0.4f, 0.7f)
            };
        }

        private static HumanoidLook GuardLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.8f, 0.2f, 0.2f), pants = new Color(0.15f, 0.15f, 0.2f),
                skin = Skins[2], hair = Hairs[0], cap = true, accent = new Color(0.55f, 0.1f, 0.1f)
            };
        }

        private static HumanoidLook BossLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.55f, 0.3f, 0.8f), pants = new Color(0.3f, 0.17f, 0.45f),
                skin = Skins[0], hair = Hairs[3], tie = true, accent = new Color(0.95f, 0.8f, 0.2f)
            };
        }

        private static HumanoidLook SecretaryLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.95f, 0.6f, 0.2f), pants = new Color(0.25f, 0.2f, 0.2f),
                skin = Skins[3], hair = Hairs[2], female = true
            };
        }

        private static HumanoidLook WorkerLook(int i)
        {
            Color[] shirts =
            {
                new Color(0.55f, 0.65f, 0.6f), new Color(0.75f, 0.7f, 0.5f), new Color(0.6f, 0.6f, 0.78f),
                new Color(0.8f, 0.8f, 0.82f), new Color(0.5f, 0.7f, 0.8f)
            };
            Color[] pants =
            {
                new Color(0.3f, 0.3f, 0.34f), new Color(0.38f, 0.3f, 0.24f), new Color(0.2f, 0.22f, 0.3f)
            };

            return new HumanoidLook
            {
                shirt = shirts[i % shirts.Length], pants = pants[i % pants.Length],
                skin = Skins[i % Skins.Length], hair = Hairs[(i * 2) % Hairs.Length],
                female = i % 3 == 1, tie = i % 4 == 0, accent = new Color(0.7f, 0.15f, 0.2f)
            };
        }

        private static HumanoidLook RunnerLook(int i)
        {
            Color[] shirts =
            {
                new Color(0.35f, 0.75f, 0.4f), new Color(0.9f, 0.55f, 0.7f),
                new Color(0.3f, 0.7f, 0.7f), new Color(0.65f, 0.5f, 0.85f)
            };

            return new HumanoidLook
            {
                shirt = shirts[i % shirts.Length], pants = new Color(0.25f, 0.27f, 0.35f),
                skin = Skins[(i + 1) % Skins.Length], hair = Hairs[(i + 3) % Hairs.Length],
                female = i % 2 == 1
            };
        }

        private static Transform Limb(Transform parent, string name, Vector3 localPos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        /// <summary>Строит человечка из кубов и сфер высотой около 1.8 м. Нос смотрит по +Z. Без коллайдеров.</summary>
        private static void BuildHumanoid(Transform parent, HumanoidLook look, bool seated)
        {
            Transform model = new GameObject("Model").transform;
            model.SetParent(parent, false);
            if (seated) model.localPosition = new Vector3(0f, -0.42f, 0f);

            Material shirt = ColorMat(look.shirt);
            Material pants = ColorMat(look.pants);
            Material skin = ColorMat(look.skin);
            Material hair = ColorMat(look.hair);
            Material shoe = ColorMat(new Color(0.1f, 0.1f, 0.12f));
            Material eye = ColorMat(Color.black);

            // Корпус и таз.
            Part(model, PrimitiveType.Cube, new Vector3(0f, 1.22f, 0f), new Vector3(0.44f, 0.56f, 0.26f), shirt);
            Part(model, PrimitiveType.Cube, new Vector3(0f, 0.97f, 0f), new Vector3(0.38f, 0.16f, 0.25f), pants);

            // Голова, волосы, лицо.
            Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.64f, 0f), new Vector3(0.27f, 0.29f, 0.27f), skin);
            Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.70f, -0.03f), new Vector3(0.285f, 0.19f, 0.27f), hair);
            Part(model, PrimitiveType.Cube, new Vector3(0f, 1.62f, 0.135f), new Vector3(0.05f, 0.05f, 0.07f), skin);
            Part(model, PrimitiveType.Cube, new Vector3(-0.05f, 1.65f, 0.125f), new Vector3(0.035f, 0.035f, 0.02f), eye);
            Part(model, PrimitiveType.Cube, new Vector3(0.05f, 1.65f, 0.125f), new Vector3(0.035f, 0.035f, 0.02f), eye);

            if (look.female)
            {
                Part(model, PrimitiveType.Cube, new Vector3(0f, 1.55f, -0.11f), new Vector3(0.28f, 0.36f, 0.1f), hair);
                Part(model, PrimitiveType.Cube, new Vector3(0f, 0.84f, 0f), new Vector3(0.5f, 0.3f, 0.32f), pants);
            }

            if (look.tie)
                Part(model, PrimitiveType.Cube, new Vector3(0f, 1.28f, 0.135f), new Vector3(0.07f, 0.32f, 0.02f), ColorMat(look.accent));

            if (look.cap)
            {
                Material capMat = ColorMat(look.accent);
                Part(model, PrimitiveType.Cube, new Vector3(0f, 1.78f, 0f), new Vector3(0.3f, 0.08f, 0.3f), capMat);
                Part(model, PrimitiveType.Cube, new Vector3(0f, 1.76f, 0.17f), new Vector3(0.28f, 0.03f, 0.14f), capMat);
            }

            // Руки: рукав цвета рубашки и кисть цвета кожи, вращаются в плече.
            Transform armL = Limb(model, "ArmL", new Vector3(-0.27f, 1.45f, 0f));
            Transform armR = Limb(model, "ArmR", new Vector3(0.27f, 1.45f, 0f));
            foreach (Transform arm in new[] { armL, armR })
            {
                Part(arm, PrimitiveType.Cube, new Vector3(0f, -0.17f, 0f), new Vector3(0.11f, 0.34f, 0.11f), shirt);
                Part(arm, PrimitiveType.Cube, new Vector3(0f, -0.44f, 0f), new Vector3(0.09f, 0.22f, 0.09f), skin);
            }

            // Ноги: бедро и голень с коленом, ботинок.
            Transform hipL = Limb(model, "HipL", new Vector3(-0.11f, 0.95f, 0f));
            Transform hipR = Limb(model, "HipR", new Vector3(0.11f, 0.95f, 0f));
            Transform kneeL = null, kneeR = null;
            foreach (Transform hip in new[] { hipL, hipR })
            {
                Part(hip, PrimitiveType.Cube, new Vector3(0f, -0.235f, 0f), new Vector3(0.16f, 0.47f, 0.16f), pants);
                Transform knee = Limb(hip, "Knee", new Vector3(0f, -0.47f, 0f));
                Part(knee, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.44f, 0.14f), pants);
                Part(knee, PrimitiveType.Cube, new Vector3(0f, -0.46f, 0.05f), new Vector3(0.14f, 0.08f, 0.26f), shoe);
                if (hip == hipL) kneeL = knee; else kneeR = knee;
            }

            model.gameObject.AddComponent<HumanoidAnimator>().Configure(hipL, hipR, kneeL, kneeR, armL, armR, seated);
        }

        private static Transform BuildCharacter(string name, Vector3 pos, HumanoidLook look, bool seated = false)
        {
            var go = new GameObject(name);
            go.transform.position = pos;

            BuildHumanoid(go.transform, look, seated);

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
            Transform t = BuildCharacter("Player", pos, PlayerLook());
            t.GetComponent<NavMeshAgent>().speed = 3.5f;
            t.gameObject.AddComponent<PlayerController>().Configure(bananaMat);
            return t;
        }

        /// <summary>NPC с маршрутом: точки и паузы на них. Если canSee, то у него есть конус зрения.</summary>
        private static void BuildNpc(string name, Vector3 spawn, Vector3[] points, float[] waits, float yaw, HumanoidLook look,
            float speed, Transform player,
            float viewDistance = 0f, float viewAngle = 0f, float scanAngle = 0f, float scanSpeed = 0f,
            bool canSee = false, bool seated = false, bool dormant = false,
            float slipDelta = -1f, string slipLabel = "OOPS!", string[] scoldPhrases = null,
            bool respondsToAlarms = false)
        {
            Transform t = BuildCharacter(name, spawn, look, seated);
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            t.GetComponent<NavMeshAgent>().speed = speed;

            Transform patrol = new GameObject(name + "Patrol").transform;
            patrol.SetParent(root, false);

            var steps = new List<NpcController.PatrolStep>();
            for (int i = 0; i < points.Length; i++)
            {
                var p = new GameObject("P" + i).transform;
                p.SetParent(patrol, false);
                p.position = points[i];
                steps.Add(new NpcController.PatrolStep { point = p, waitSeconds = waits[i] });
            }

            VisionConeMesh cone = null;
            if (canSee)
            {
                var coneGo = new GameObject(name + "Cone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeMesh));
                coneGo.transform.SetParent(root, false);
                cone = coneGo.GetComponent<VisionConeMesh>();
            }

            var npc = t.gameObject.AddComponent<NpcController>();
            npc.Configure(steps, player, cone, (LayerMask)(~0), viewDistance, viewAngle, scanAngle, scanSpeed);
            npc.SetProfile(canSee, slipDelta, slipLabel, dormant);
            if (scoldPhrases != null) npc.SetScolding(scoldPhrases);
            npc.SetRespondsToAlarms(respondsToAlarms);

            string[] chatter = ChatterFor(name);
            if (chatter != null) npc.SetChatter(chatter);

            t.gameObject.AddComponent<NameTag>().Configure(LabelFor(name), player);
        }

        private static void BuildNpcs(Transform player)
        {
            // Охранник: до первого пранка стоит на посту у левого края и водит взглядом.
            // После пранка начинает патрулировать коридоры open space по кругу.
            BuildNpc("Guard",
                new Vector3(-18.2f, 0f, -4.2f),
                new[]
                {
                    new Vector3(-17f, 0f, 2.5f), new Vector3(17.5f, 0f, 2.5f),
                    new Vector3(17.5f, 0f, -2.8f), new Vector3(-17f, 0f, -2.8f)
                },
                new[] { 1.5f, 1.5f, 1.5f, 1.5f },
                90f, GuardLook(), 2.2f, player,
                viewDistance: 6f, viewAngle: 70f, scanAngle: 35f, scanSpeed: 0.8f,
                canSee: true, dormant: true, respondsToAlarms: true, slipDelta: -3f, slipLabel: "GUARD DOWN!");

            // Босс (главная цель): кабинет, коридор, кухня и обратно. Его падение сильно роняет акции.
            BuildNpc("Boss",
                new Vector3(-14f, 0f, 7f),
                new[]
                {
                    new Vector3(-14f, 0f, 7f), new Vector3(-11f, 0f, 2.5f), new Vector3(9.5f, 0f, 2.5f),
                    new Vector3(9.5f, 0f, 10.5f), new Vector3(9.5f, 0f, 2.5f), new Vector3(-11f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, BossLook(), 1.6f, player,
                viewDistance: 5f, viewAngle: 60f,
                canSee: true, slipDelta: -12f, slipLabel: "BOSS SLIPPED!",
                scoldPhrases: new[]
                {
                    "Why aren't you working?!",
                    "Intern! Back to work!",
                    "Is this a mop or a vacation?",
                    "I don't pay you to wander around!",
                    "Don't you have floors to clean?"
                });

            // Секретарь: стоит у ресепшена и водит взглядом по лобби.
            BuildNpc("Secretary",
                new Vector3(-12f, 0f, -10.5f),
                new[] { new Vector3(-12f, 0f, -10.5f) },
                new[] { 1000000f },
                45f, SecretaryLook(), 1.5f, player,
                viewDistance: 6f, viewAngle: 60f, scanAngle: 55f, scanSpeed: 1.2f,
                canSee: true, slipDelta: -2f, slipLabel: "SECRETARY DOWN!",
                scoldPhrases: new[]
                {
                    "Do you have an appointment?",
                    "Employees only back there!",
                    "Where do you think you're going?",
                    "Please sign in at the desk!"
                });

            // Сотрудники, сидящие за компьютерами (не замечают игрока).
            Vector3[] seats =
            {
                new Vector3(-14f, 0f, 0.6f), new Vector3(1f, 0f, 0.6f), new Vector3(12f, 0f, 0.6f),
                new Vector3(-12f, 0f, -4.4f), new Vector3(-1f, 0f, -4.4f), new Vector3(14f, 0f, -4.4f),
                new Vector3(3.5f, 0f, -11.7f), new Vector3(14f, 0f, -11.7f)
            };
            for (int i = 0; i < seats.Length; i++)
            {
                BuildNpc("Worker" + (i + 1), seats[i], new[] { seats[i] }, new[] { 1000000f }, 180f,
                    WorkerLook(i), 1.5f, player, seated: true);
            }

            // Ходящие сотрудники.
            BuildNpc("Runner_Coffee",
                new Vector3(-2f, 0f, 6.5f),
                new[]
                {
                    new Vector3(-2f, 0f, 6.5f), new Vector3(-2f, 0f, 2.5f), new Vector3(9.5f, 0f, 2.5f),
                    new Vector3(9.5f, 0f, 6f), new Vector3(9.5f, 0f, 2.5f), new Vector3(-2f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, RunnerLook(0), 1.6f, player);

            BuildNpc("Runner_Copy",
                new Vector3(17f, 0f, 6.5f),
                new[]
                {
                    new Vector3(17f, 0f, 6.5f), new Vector3(17f, 0f, 2.5f), new Vector3(17.5f, 0f, -2.8f),
                    new Vector3(-17f, 0f, -2.8f), new Vector3(17.5f, 0f, -2.8f), new Vector3(17f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 1f, 0.3f, 0.3f },
                0f, RunnerLook(1), 1.7f, player);

            BuildNpc("Runner_Toilet2",
                new Vector3(-12f, 0f, -6.8f),
                new[]
                {
                    new Vector3(-12f, 0f, -6.8f), new Vector3(-2f, 0f, -6.8f),
                    new Vector3(-2f, 0f, -11f), new Vector3(-2f, 0f, -6.8f)
                },
                new[] { 3f, 0.2f, 6f, 0.2f },
                0f, RunnerLook(3), 1.5f, player);

            BuildNpc("Runner_Toilet",
                new Vector3(-6f, 0f, -11f),
                new[]
                {
                    new Vector3(-6f, 0f, -11f), new Vector3(-6f, 0f, -6.8f),
                    new Vector3(-17f, 0f, -6.8f), new Vector3(-6f, 0f, -6.8f)
                },
                new[] { 5f, 0.2f, 2f, 0.2f },
                0f, RunnerLook(2), 1.6f, player);
        }

        private static void BuildToiletZones(Transform player)
        {
            foreach (float x in new[] { -6f, -2f })
            {
                var zone = new GameObject(x < -4f ? "Toilet_M_Zone" : "Toilet_W_Zone");
                zone.transform.SetParent(root, false);
                zone.transform.position = new Vector3(x, 0f, -11f);
                zone.AddComponent<ToiletZone>().Configure(player, new Vector2(3.6f, 5.8f));
            }
        }

        /// <summary>Подпись над головой: имя и должность.</summary>
        private static string LabelFor(string npcName)
        {
            string[] workers =
            {
                "Ben - Accountant", "Carla - Sales", "Dmitri - Analyst", "Elena - Designer",
                "Frank - IT Support", "Gina - Marketing", "Hugo - Legal", "Iris - HR"
            };

            switch (npcName)
            {
                case "Guard": return "Gus - Security";
                case "Boss": return "Mr. Hale - BOSS";
                case "Secretary": return "Dolores - Reception";
                case "Runner_Coffee": return "Leo - Assistant";
                case "Runner_Copy": return "Mia - Clerk";
                case "Runner_Toilet": return "Omar - Sales";
                case "Runner_Toilet2": return "Nina - Designer";
            }

            if (npcName.StartsWith("Worker") && int.TryParse(npcName.Substring(6), out int n) && n >= 1 && n <= workers.Length)
                return workers[n - 1];

            return npcName;
        }

        /// <summary>Случайные фразы, которые NPC говорит, когда игрок проходит рядом.</summary>
        private static string[] ChatterFor(string npcName)
        {
            if (npcName == "Guard")
                return new[] { "Keep it moving, intern.", "Nothing to see here.", "I'm watching you.", "Slow day..." };
            if (npcName == "Boss")
                return new[] { "Where is my coffee?", "Synergy, people!", "Hustle, hustle!" };
            if (npcName == "Secretary")
                return new[] { "Good morning!", "Please hold.", "Mr. Hale is busy." };

            return new[]
            {
                "Hi, intern!", "Is it Friday yet?", "Don't touch my coffee.", "Mind the cables.",
                "Have you seen my stapler?", "The printer is broken again.", "Meeting could have been an email.",
                "Shh, deadline!", "Lunch? It's 10 a.m.", "Nice weather, if we had windows."
            };
        }

        // ---------- камера, свет, системы ----------

        private static void BuildCameraAndLight(Transform player)
        {
            var rigGo = new GameObject("IsoCameraRig");
            rigGo.transform.position = new Vector3(player.position.x, 0f, player.position.z);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rigGo.transform, false);

            Camera cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 250f;

            var rig = rigGo.AddComponent<IsoCameraRig>();
            rig.Configure(cam, player, new Vector2(-HalfX, -HalfZ), new Vector2(HalfX, HalfZ));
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

            var inventory = systems.AddComponent<Inventory>();
            inventory.SetIcons(new List<Inventory.ItemIconEntry>
            {
                new Inventory.ItemIconEntry { kind = ItemKind.BananaPeel, icon = EnsureIcon("banana_peel", DrawBananaIcon) }
            });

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

        // ---------- иконки предметов ----------

        /// <summary>
        /// Возвращает иконку из Assets/_Project/Art/Icons. Если файла нет, рисует временную и сохраняет в PNG.
        /// Существующий файл не перезаписывается: можно положить свою картинку с тем же именем.
        /// </summary>
        private static Texture2D EnsureIcon(string fileName, System.Action<Texture2D> draw)
        {
            EnsureFolder("Assets/_Project/Art", "Icons");
            string path = "Assets/_Project/Art/Icons/" + fileName + ".png";

            if (!System.IO.File.Exists(path))
            {
                var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
                draw(tex);
                tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Рисует банан: полумесяц жёлтого цвета с тёмной обводкой.</summary>
        private static void DrawBananaIcon(Texture2D tex)
        {
            int size = tex.width;
            var a = new Vector2(64f, 74f);
            const float ra = 50f;
            var b = new Vector2(64f, 96f);
            const float rb = 50f;

            Color yellow = new Color(1f, 0.87f, 0.15f);
            Color outline = new Color(0.45f, 0.3f, 0.05f);
            Color tip = new Color(0.35f, 0.22f, 0.05f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    // Расстояние со знаком до фигуры (круг A минус круг B).
                    float d = Mathf.Max(Vector2.Distance(p, a) - ra, -(Vector2.Distance(p, b) - rb));

                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0f)
                    {
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                        continue;
                    }

                    Color c = d > -3.5f ? outline : yellow;

                    // Тёмные кончики с обеих сторон.
                    if (x < 24 || x > 104) c = tip;
                    // Блик на выпуклой стороне.
                    else if (d < -7f && y > 40 && Vector2.Distance(p, a) > ra - 14f && x < 70) c = Color.Lerp(yellow, Color.white, 0.4f);

                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }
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
