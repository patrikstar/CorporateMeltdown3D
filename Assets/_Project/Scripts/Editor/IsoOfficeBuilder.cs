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
            ColorRestroomDoors();
            BuildFurniture();

            Transform exit = BuildExit(new Vector3(-18.8f, 0f, -11f));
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
            Rug("Rug_ToiletW", -2f, -11f, 3.8f, 5.8f, ColorMat(new Color(0.9f, 0.78f, 0.83f)));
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
            // Левая стена с проёмом под главный вход (z от -12.2 до -9.8).
            Wall("OuterFront_X_A", -HalfX, -HalfZ, -HalfX, -12.2f, Low, lowMat);
            Wall("OuterFront_X_B", -HalfX, -9.8f, -HalfX, HalfZ, Low, lowMat);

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

            // Копир-комната и склад.
            BuildStorageRoom();

            // Туалеты.
            BuildRestrooms();

            // Annex: четыре стола и шкафы.
            foreach (float x in new[] { 3.5f, 7f, 14f, 17.5f })
                Box("AnnexDesk", new Vector3(x, 0.375f, -12.5f), new Vector3(1.8f, 0.75f, 0.9f), deskMat);
            Box("AnnexCabinet", new Vector3(10f, 0.8f, -13.5f), new Vector3(2.5f, 1.6f, 0.5f), partMat);

            BuildDetails();
            BuildRoomDetails();
            BuildEntrance();

            BuildBanana(new Vector3(9f, 1.15f, 13.3f));
            BuildPrankItems();
            BuildPrankTargets();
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

        // ---------- туалеты ----------

        private static Material Porcelain => ColorMat(new Color(0.95f, 0.95f, 0.97f));
        private static Material Chrome => ColorMat(new Color(0.75f, 0.78f, 0.82f));

        /// <summary>Двери: мужской туалет синий, женский розовый, склад жёлто-оранжевый.</summary>
        private static void ColorRestroomDoors()
        {
            foreach (Transform door in root)
            {
                if (door.name != "Door") continue;

                Material m = null;
                if (Mathf.Abs(door.position.z + 8f) < 0.01f)
                {
                    if (Mathf.Abs(door.position.x + 6f) < 0.01f) m = ColorMat(new Color(0.3f, 0.5f, 0.85f));
                    else if (Mathf.Abs(door.position.x + 2f) < 0.01f) m = ColorMat(new Color(0.88f, 0.42f, 0.62f));
                }
                else if (Mathf.Abs(door.position.z - 4f) < 0.01f && Mathf.Abs(door.position.x - 17f) < 0.01f)
                {
                    m = ColorMat(new Color(0.9f, 0.65f, 0.15f));
                }
                if (m == null) continue;

                foreach (MeshRenderer r in door.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = m;
            }
        }

        private static void Toilet(Vector3 floorPos, float yaw)
        {
            Transform g = Group("Toilet", floorPos, yaw);
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.19f, 0.05f), new Vector3(0.36f, 0.19f, 0.4f), Porcelain, true);
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.395f, 0.05f), new Vector3(0.38f, 0.015f, 0.42f), ColorMat(new Color(0.85f, 0.85f, 0.88f)));
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.62f, -0.22f), new Vector3(0.4f, 0.42f, 0.16f), Porcelain, true);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.2f, -0.12f), new Vector3(0.2f, 0.4f, 0.2f), Porcelain);
        }

        private static void Sink(Vector3 floorPos, float yaw)
        {
            Transform g = Group("Sink", floorPos, yaw);
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.4f, -0.05f), new Vector3(0.14f, 0.4f, 0.14f), Porcelain, true);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.86f, 0f), new Vector3(0.5f, 0.14f, 0.42f), Porcelain, true);
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 1.0f, -0.15f), new Vector3(0.04f, 0.07f, 0.04f), Chrome);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 1.07f, -0.09f), new Vector3(0.03f, 0.03f, 0.14f), Chrome);
        }

        private static void Urinal(Vector3 floorPos)
        {
            Transform g = Group("Urinal", floorPos, 0f);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0f), new Vector3(0.32f, 0.6f, 0.28f), Porcelain, true);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.1f), new Vector3(0.22f, 0.12f, 0.1f), ColorMat(new Color(0.8f, 0.8f, 0.85f)));
        }

        /// <summary>Кабинки вдоль правой стены: перегородки, наполовину открытые двери и унитазы.</summary>
        private static void Stalls(float wallInnerX, float[] boundariesZ, Material stallMat)
        {
            const float depth = 1.5f;
            float partitionCenterX = wallInnerX - depth * 0.5f;
            float doorX = wallInnerX - depth;

            foreach (float zb in boundariesZ)
                Box("StallPartition", new Vector3(partitionCenterX, 0.9f, zb), new Vector3(depth, 1.5f, 0.05f), stallMat);

            for (int i = 0; i < boundariesZ.Length - 1; i++)
            {
                float z0 = boundariesZ[i];
                float z1 = boundariesZ[i + 1];
                float len = Mathf.Abs(z1 - z0);

                // Дверь на петле у перегородки z0, приоткрыта на разный угол.
                float openDeg = i % 2 == 0 ? 55f : 20f;
                float rad = openDeg * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(-Mathf.Sin(rad), 0f, -Mathf.Cos(rad));
                Vector3 center = new Vector3(doorX, 0.85f, z0) + dir * (len * 0.5f);

                GameObject door = Box("StallDoor", center, new Vector3(0.04f, 1.4f, len - 0.08f), stallMat);
                door.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
                Object.DestroyImmediate(door.GetComponent<Collider>()); // приоткрытая дверь не мешает проходу

                Toilet(new Vector3(wallInnerX - 0.3f, 0f, (z0 + z1) * 0.5f), 270f);
            }
        }

        /// <summary>Шахматная плитка: тёмные клетки 1x1 поверх коврика комнаты.</summary>
        private static void Tiles(float minX, float minZ, int countX, int countZ, Color dark)
        {
            Material m = ColorMat(dark);
            for (int ix = 0; ix < countX; ix++)
            {
                for (int iz = 0; iz < countZ; iz++)
                {
                    if ((ix + iz) % 2 != 0) continue;
                    GameObject t = Box("Tile", new Vector3(minX + ix + 0.5f, 0.014f, minZ + iz + 0.5f), new Vector3(1f, 0.028f, 1f), m);
                    Object.DestroyImmediate(t.GetComponent<Collider>());
                }
            }
        }

        private static void BuildRestrooms()
        {
            // Плитка. Комнаты: мужская x -8..-4, женская x -4..0, по z -14..-8.
            Tiles(-7.9f, -13.9f, 4, 6, new Color(0.42f, 0.6f, 0.67f));
            Tiles(-3.9f, -13.9f, 4, 6, new Color(0.82f, 0.62f, 0.7f));

            // Мужской: две кабинки справа, два писсуара у задней стены, две раковины слева.
            Stalls(-4.1f, new[] { -9f, -10.3f, -11.6f }, ColorMat(new Color(0.45f, 0.62f, 0.7f)));
            Urinal(new Vector3(-7.0f, 0f, -13.76f));
            Urinal(new Vector3(-6.2f, 0f, -13.76f));
            Sink(new Vector3(-7.65f, 0f, -9.7f), 90f);
            Sink(new Vector3(-7.65f, 0f, -10.8f), 90f);
            Box("HandDryer_M", new Vector3(-7.8f, 1.0f, -12.0f), new Vector3(0.2f, 0.3f, 0.4f), Chrome);
            Cylinder("Bin_M", new Vector3(-7.4f, 0f, -8.6f), 0.2f, 0.45f, ColorMat(new Color(0.35f, 0.38f, 0.42f)));

            // Женский: три кабинки справа, две раковины слева.
            Stalls(-0.1f, new[] { -9f, -10.3f, -11.6f, -12.9f }, ColorMat(new Color(0.78f, 0.5f, 0.62f)));
            Sink(new Vector3(-3.65f, 0f, -9.7f), 90f);
            Sink(new Vector3(-3.65f, 0f, -10.8f), 90f);
            Box("HandDryer_W", new Vector3(-3.8f, 1.0f, -12.0f), new Vector3(0.2f, 0.3f, 0.4f), Chrome);
            Cylinder("Bin_W", new Vector3(-3.4f, 0f, -8.6f), 0.2f, 0.45f, ColorMat(new Color(0.35f, 0.38f, 0.42f)));
        }

        // ---------- склад ----------

        private static readonly Color[] CartonColors =
        {
            new Color(0.72f, 0.55f, 0.35f), new Color(0.65f, 0.5f, 0.32f), new Color(0.82f, 0.68f, 0.45f),
            new Color(0.88f, 0.88f, 0.85f), new Color(0.3f, 0.45f, 0.7f)
        };

        private static Material RandomCarton(System.Random rng)
        {
            return ColorMat(CartonColors[rng.Next(CartonColors.Length)]);
        }

        /// <summary>Металлический стеллаж с четырьмя полками и коробками разного размера. Длинная сторона по локальной X.</summary>
        private static void Rack(Vector3 floorPos, float yaw, float length, System.Random rng)
        {
            Transform g = Group("StorageRack", floorPos, yaw);
            Material steel = ColorMat(new Color(0.3f, 0.42f, 0.62f));
            Material board = ColorMat(new Color(0.88f, 0.55f, 0.2f));

            foreach (float x in new[] { -length * 0.5f + 0.03f, length * 0.5f - 0.03f })
                foreach (float z in new[] { -0.22f, 0.22f })
                    Part(g, PrimitiveType.Cube, new Vector3(x, 1f, z), new Vector3(0.05f, 2f, 0.05f), steel);

            foreach (float y in new[] { 0.1f, 0.7f, 1.3f, 1.9f })
            {
                Part(g, PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(length, 0.04f, 0.5f), board);

                float x = -length * 0.5f + 0.12f;
                while (x < length * 0.5f - 0.3f)
                {
                    float w = 0.35f + (float)rng.NextDouble() * 0.25f;
                    float h = 0.22f + (float)rng.NextDouble() * 0.22f;
                    float d = 0.3f + (float)rng.NextDouble() * 0.12f;
                    if (x + w > length * 0.5f - 0.08f) break;

                    if (rng.NextDouble() > 0.2)
                        Part(g, PrimitiveType.Cube, new Vector3(x + w * 0.5f, y + 0.02f + h * 0.5f, ((float)rng.NextDouble() - 0.5f) * 0.06f),
                            new Vector3(w, h, d), RandomCarton(rng));

                    x += w + 0.03f + (float)rng.NextDouble() * 0.1f;
                }
            }

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1f, 0f);
            col.size = new Vector3(length, 2f, 0.5f);
        }

        /// <summary>Деревянный поддон со стопкой картонных коробок.</summary>
        private static void Pallet(Vector3 floorPos, float yaw, int layers, System.Random rng)
        {
            Transform g = Group("Pallet", floorPos, yaw);
            Material wood = ColorMat(new Color(0.7f, 0.52f, 0.3f));

            foreach (float z in new[] { -0.42f, 0f, 0.42f })
                Part(g, PrimitiveType.Cube, new Vector3(0f, 0.04f, z), new Vector3(1.2f, 0.08f, 0.12f), wood);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.095f, 0f), new Vector3(1.2f, 0.03f, 1f), wood);

            for (int layer = 0; layer < layers; layer++)
            {
                float y = 0.11f + layer * 0.4f + 0.2f;
                foreach (float x in new[] { -0.3f, 0.3f })
                    foreach (float z in new[] { -0.26f, 0.26f })
                        Part(g, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(0.58f, 0.38f, 0.48f), RandomCarton(rng));
            }

            var col = g.gameObject.AddComponent<BoxCollider>();
            float height = 0.11f + layers * 0.4f;
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.size = new Vector3(1.2f, height, 1f);
        }

        /// <summary>Платформенная тележка с ручкой, колёсами и двумя коробками.</summary>
        private static void Trolley(Vector3 floorPos, float yaw, System.Random rng)
        {
            Transform g = Group("Trolley", floorPos, yaw);
            Material steel = ColorMat(new Color(0.35f, 0.38f, 0.42f));
            Material wheel = ColorMat(new Color(0.08f, 0.08f, 0.1f));

            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.9f, 0.06f, 0.6f), steel);
            foreach (float x in new[] { -0.38f, 0.38f })
                foreach (float z in new[] { -0.24f, 0.24f })
                    Part(g, PrimitiveType.Sphere, new Vector3(x, 0.09f, z), new Vector3(0.16f, 0.16f, 0.16f), wheel);

            foreach (float x in new[] { -0.4f, 0.4f })
                Part(g, PrimitiveType.Cube, new Vector3(x, 0.65f, -0.28f), new Vector3(0.04f, 0.85f, 0.04f), steel);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 1.07f, -0.28f), new Vector3(0.84f, 0.04f, 0.04f), steel);

            Part(g, PrimitiveType.Cube, new Vector3(-0.2f, 0.45f, 0.05f), new Vector3(0.45f, 0.4f, 0.4f), RandomCarton(rng));
            Part(g, PrimitiveType.Cube, new Vector3(0.22f, 0.4f, 0.05f), new Vector3(0.35f, 0.3f, 0.4f), RandomCarton(rng));

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.size = new Vector3(0.9f, 1.1f, 0.6f);
        }

        /// <summary>Офисный копир: корпус, крышка, панель управления и лоток для бумаги.</summary>
        private static void Copier(Vector3 floorPos, float yaw)
        {
            Transform g = Group("Copier", floorPos, yaw);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.475f, 0f), new Vector3(0.8f, 0.95f, 0.65f), ColorMat(new Color(0.82f, 0.83f, 0.85f)));
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.975f, 0f), new Vector3(0.82f, 0.05f, 0.67f), ColorMat(new Color(0.25f, 0.27f, 0.3f)));
            Part(g, PrimitiveType.Cube, new Vector3(0f, 1.0f, -0.22f), new Vector3(0.28f, 0.04f, 0.14f), ColorMat(new Color(0.3f, 0.5f, 0.85f)));
            Part(g, PrimitiveType.Cube, new Vector3(0.55f, 0.55f, 0f), new Vector3(0.3f, 0.06f, 0.4f), ColorMat(new Color(0.95f, 0.95f, 0.95f)));

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0.1f, 0.5f, 0f);
            col.size = new Vector3(1.1f, 1f, 0.67f);
        }

        /// <summary>Жёлтые линии разметки на полу склада.</summary>
        private static void FloorLine(string name, float cx, float cz, float sx, float sz)
        {
            GameObject line = Box(name, new Vector3(cx, 0.013f, cz), new Vector3(sx, 0.026f, sz), ColorMat(new Color(0.95f, 0.8f, 0.1f)));
            Object.DestroyImmediate(line.GetComponent<Collider>());
        }

        /// <summary>
        /// Копир-комната с хранением: стеллажи с коробками у правой и задней стен, паллеты у левой,
        /// тележка, копир у входа, принтер на столе, огнетушитель и жёлтая разметка прохода.
        /// Проход по центру (x от 15.9 до 18.9) остаётся свободным.
        /// </summary>
        private static void BuildStorageRoom()
        {
            var rng = new System.Random(7);

            // Стеллажи вдоль правой стены (лицом к камере) и вдоль задней.
            foreach (float z in new[] { 6f, 8.7f, 11.4f })
                Rack(new Vector3(19.5f, 0f, z), 90f, 2.4f, rng);
            Rack(new Vector3(17f, 0f, 13.55f), 0f, 2.4f, rng);

            // Паллеты у левой стены.
            Pallet(new Vector3(15f, 0f, 8.5f), 0f, 2, rng);
            Pallet(new Vector3(15f, 0f, 11f), 0f, 3, rng);

            // Копир и тележка у входа.
            Copier(new Vector3(15f, 0f, 5.4f), 0f);
            Trolley(new Vector3(18.3f, 0f, 5.4f), 0f, rng);

            // Принтер на столе у задней стены и пачки бумаги.
            Box("PrinterTable", new Vector3(14.95f, 0.375f, 13.5f), new Vector3(1.4f, 0.75f, 0.6f), deskMat);
            Box("Printer", new Vector3(14.95f, 0.9f, 13.5f), new Vector3(0.55f, 0.3f, 0.4f), ColorMat(new Color(0.82f, 0.83f, 0.85f)));
            Box("PaperReam_A", new Vector3(14.6f, 0.86f, 13.2f), new Vector3(0.22f, 0.22f, 0.3f), ColorMat(new Color(0.95f, 0.95f, 0.95f)));

            // Огнетушитель на левой стене.
            Cylinder("FireExtinguisher", new Vector3(14.35f, 0f, 12.6f), 0.1f, 0.45f, ColorMat(new Color(0.85f, 0.15f, 0.12f)));

            // Разметка прохода.
            FloorLine("LaneLine_L", 15.7f, 9f, 0.12f, 8.6f);
            FloorLine("LaneLine_R", 18.9f, 9f, 0.12f, 8.6f);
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

        // ---------- детали остальных комнат ----------

        private static Color Col(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }

        /// <summary>Декор без коллайдера (не влияет на NavMesh).</summary>
        private static GameObject Deco(string name, Vector3 center, Vector3 size, int rgb)
        {
            GameObject go = Box(name, center, size, ColorMat(Col(rgb)));
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject DecoCyl(string name, Vector3 basePos, float radius, float height, int rgb)
        {
            GameObject go = Cylinder(name, basePos, radius, height, ColorMat(Col(rgb)));
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Круглая плоская деталь, повёрнутая лицом по оси Z (часы, ручки).</summary>
        private static void DecoDiscZ(string name, Vector3 center, float diameter, int rgb)
        {
            GameObject go = Cylinder(name, center, 0.5f, 1f, ColorMat(Col(rgb)));
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(diameter, 0.02f, diameter);
        }

        /// <summary>Рамка с картинкой на стене. alongX = true для стены x=20 (смотрит в -X), иначе стена z=14 (смотрит в -Z).</summary>
        private static void Frame(Vector3 center, float w, float h, int inner, bool alongX)
        {
            Vector3 outer = alongX ? new Vector3(0.05f, h, w) : new Vector3(w, h, 0.05f);
            Vector3 inn = alongX ? new Vector3(0.06f, h - 0.12f, w - 0.12f) : new Vector3(w - 0.12f, h - 0.12f, 0.06f);
            Deco("Frame", center, outer, 0x3b2a1e);
            Vector3 shift = alongX ? new Vector3(-0.005f, 0f, 0f) : new Vector3(0f, 0f, -0.005f);
            Deco("FrameArt", center + shift, inn, inner);
        }

        private static float BackZ => HalfZ - WallT * 0.5f - 0.03f;
        private static float SideX => HalfX - WallT * 0.5f - 0.03f;

        private static void DeskClutter(Vector3 top, int seed)
        {
            var r = new System.Random(seed);
            int[] mugs = { 0xd9534f, 0x4f8fd9, 0xe8e8e8, 0x5cb85c, 0xf0ad4e };
            Deco("Papers", top + new Vector3(-0.5f, 0.02f, 0.12f), new Vector3(0.28f, 0.03f, 0.36f), 0xf4f4ef);
            Deco("Papers2", top + new Vector3(-0.46f, 0.045f, 0.1f), new Vector3(0.26f, 0.02f, 0.3f), 0xe4e6ea);
            DecoCyl("Mug", top + new Vector3(-0.68f, 0f, -0.12f), 0.05f, 0.1f, mugs[r.Next(mugs.Length)]);
            Deco("Phone", top + new Vector3(0.45f, 0.02f, 0.2f), new Vector3(0.16f, 0.04f, 0.2f), 0x222428);
            if (r.Next(2) == 0)
            {
                DecoCyl("LampBase", top + new Vector3(0.7f, 0f, 0.15f), 0.07f, 0.03f, 0x333333);
                DecoCyl("LampPole", top + new Vector3(0.7f, 0.03f, 0.15f), 0.012f, 0.35f, 0x333333);
                Deco("LampHead", top + new Vector3(0.7f, 0.4f, 0.1f), new Vector3(0.18f, 0.05f, 0.14f), 0xf2d15c);
            }
            Deco("Sticky", top + new Vector3(0.25f, 0.34f, -0.17f), new Vector3(0.08f, 0.08f, 0.01f), r.Next(2) == 0 ? 0xffe36e : 0xff9ec4);
        }

        private static void Bin(Vector3 pos, int rgb)
        {
            DecoCyl("Bin", pos, 0.17f, 0.4f, rgb);
            DecoCyl("BinRim", pos + Vector3.up * 0.4f, 0.18f, 0.03f, 0x222222);
        }

        private static void BuildRoomDetails()
        {
            // ----- Open space: мелочи на столах и корзины -----
            foreach (float rowOffset in new[] { 1.5f, -3.5f })
            {
                foreach (float cx in new[] { -13f, 0f, 13f })
                {
                    int seed = (int)(cx * 7f + rowOffset * 13f) + 100;
                    DeskClutter(new Vector3(cx - 1f, 0.75f, rowOffset - 1.7f), seed);
                    DeskClutter(new Vector3(cx + 1f, 0.75f, rowOffset - 1.7f), seed + 1);
                    Bin(new Vector3(cx, 0f, rowOffset - 2.05f), 0x4a4f57);
                }
            }

            // ----- Кабинет босса -----
            Deco("BossDeskPad", new Vector3(-14f, 0.805f, 9.05f), new Vector3(1.3f, 0.015f, 0.6f), 0x2a2420);
            Deco("BossNameplate", new Vector3(-14f, 0.84f, 8.45f), new Vector3(0.5f, 0.07f, 0.1f), 0xd4af37);
            DecoCyl("BossPenCup", new Vector3(-12.9f, 0.8f, 9.1f), 0.05f, 0.1f, 0x333333);
            Deco("BossPapers", new Vector3(-15.1f, 0.82f, 9f), new Vector3(0.4f, 0.04f, 0.3f), 0xf4f4ef);
            DecoCyl("BossLampBase", new Vector3(-15.4f, 0.8f, 9.3f), 0.08f, 0.03f, 0xb8860b);
            DecoCyl("BossLampPole", new Vector3(-15.4f, 0.83f, 9.3f), 0.015f, 0.4f, 0xb8860b);
            Deco("BossLampShade", new Vector3(-15.4f, 1.28f, 9.3f), new Vector3(0.28f, 0.16f, 0.28f), 0x2f6b4f);
            Deco("BossChairTop", new Vector3(-14f, 1.15f, 10.62f), new Vector3(0.62f, 0.7f, 0.1f), 0x5b2222);
            Deco("BossChairSeat", new Vector3(-14f, 0.5f, 10.3f), new Vector3(0.62f, 0.12f, 0.6f), 0x5b2222);
            ChairFacing(new Vector3(-15.4f, 0f, 7.7f), new Vector3(-15.4f, 0f, 9f));
            ChairFacing(new Vector3(-12.6f, 0f, 7.7f), new Vector3(-12.6f, 0f, 9f));

            // Диван и журнальный столик у левой стены.
            Box("BossSofa", new Vector3(-19.2f, 0.25f, 11f), new Vector3(1f, 0.5f, 2.6f), ColorMat(Col(0x4a3b2f)));
            Deco("BossSofaBack", new Vector3(-19.7f, 0.7f, 11f), new Vector3(0.2f, 0.6f, 2.6f), 0x3a2e24);
            Deco("BossSofaArmA", new Vector3(-19.2f, 0.55f, 9.8f), new Vector3(1f, 0.25f, 0.2f), 0x3a2e24);
            Deco("BossSofaArmB", new Vector3(-19.2f, 0.55f, 12.2f), new Vector3(1f, 0.25f, 0.2f), 0x3a2e24);
            Deco("BossSofaCushion", new Vector3(-19.0f, 0.55f, 10.4f), new Vector3(0.7f, 0.12f, 0.8f), 0x6b5642);
            Deco("BossSofaCushion2", new Vector3(-19.0f, 0.55f, 11.6f), new Vector3(0.7f, 0.12f, 0.8f), 0x6b5642);
            Box("BossCoffeeTable", new Vector3(-17.9f, 0.2f, 11f), new Vector3(0.7f, 0.4f, 1.3f), ColorMat(Col(0x6b4a2f)));
            Deco("BossTableGlass", new Vector3(-17.9f, 0.41f, 11f), new Vector3(0.74f, 0.02f, 1.34f), 0xa8c6d9);

            // Книги на полке и шкаф с наградами.
            int[] bookCols = { 0xc0392b, 0x2e86c1, 0x27ae60, 0xf1c40f, 0x8e44ad, 0xe67e22, 0x1abc9c, 0xecf0f1 };
            var br = new System.Random(21);
            foreach (float y in new[] { 0.55f, 1.05f, 1.55f })
            {
                float x = -18.7f;
                while (x < -15.4f)
                {
                    float w = 0.08f + (float)br.NextDouble() * 0.08f;
                    float h = 0.28f + (float)br.NextDouble() * 0.14f;
                    Deco("Book", new Vector3(x, y - 0.05f + h * 0.5f, 13.18f), new Vector3(w, h, 0.18f), bookCols[br.Next(bookCols.Length)]);
                    x += w + 0.01f;
                }
            }
            Deco("ShelfBoardA", new Vector3(-17f, 0.5f, 13.17f), new Vector3(4f, 0.03f, 0.22f), 0x4a3a2a);
            Deco("ShelfBoardB", new Vector3(-17f, 1f, 13.17f), new Vector3(4f, 0.03f, 0.22f), 0x4a3a2a);
            Deco("ShelfBoardC", new Vector3(-17f, 1.5f, 13.17f), new Vector3(4f, 0.03f, 0.22f), 0x4a3a2a);
            Deco("Trophy", new Vector3(-14.9f, 2.1f, 13.2f), new Vector3(0.14f, 0.28f, 0.14f), 0xd4af37);

            // Дипломы на задней стене и глобус.
            Frame(new Vector3(-14f, 2f, BackZ), 0.8f, 0.55f, 0xe8dcc0, false);
            Frame(new Vector3(-12.6f, 2f, BackZ), 0.8f, 0.55f, 0xc9d6e3, false);
            Frame(new Vector3(-11.2f, 2f, BackZ), 0.55f, 0.55f, 0xd9a8a0, false);
            DecoCyl("GlobeStand", new Vector3(-9.2f, 0f, 12.4f), 0.04f, 0.9f, 0x333333);
            DecoCyl("GlobeBase", new Vector3(-9.2f, 0f, 12.4f), 0.22f, 0.05f, 0x333333);
            GameObject globe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            globe.name = "Globe";
            globe.transform.SetParent(root, false);
            globe.transform.position = new Vector3(-9.2f, 1.15f, 12.4f);
            globe.transform.localScale = Vector3.one * 0.5f;
            globe.GetComponent<MeshRenderer>().sharedMaterial = ColorMat(Col(0x3a78b5));
            Object.DestroyImmediate(globe.GetComponent<Collider>());
            Bin(new Vector3(-16.2f, 0f, 9.2f), 0x2e2e2e);

            // ----- Переговорная -----
            foreach (float x in new[] { -4f, -2f, 0f })
            {
                Deco("ConfPaperA", new Vector3(x, 0.805f, 8.35f), new Vector3(0.4f, 0.01f, 0.3f), 0xf4f4ef);
                Deco("ConfPaperB", new Vector3(x, 0.805f, 9.65f), new Vector3(0.4f, 0.01f, 0.3f), 0xf4f4ef);
                Deco("ConfLaptopA", new Vector3(x - 0.55f, 0.84f, 8.3f), new Vector3(0.35f, 0.04f, 0.25f), 0x9aa0a8);
                DecoCyl("ConfCupB", new Vector3(x + 0.55f, 0.8f, 9.7f), 0.045f, 0.09f, 0xffffff);
            }
            Deco("ConfPhone", new Vector3(-2f, 0.82f, 9f), new Vector3(0.3f, 0.04f, 0.3f), 0x222428);
            DecoCyl("ConfJug", new Vector3(-1.2f, 0.8f, 9f), 0.09f, 0.28f, 0x9fd3e8);
            DecoCyl("ConfJug2", new Vector3(-2.8f, 0.8f, 9f), 0.09f, 0.28f, 0x9fd3e8);

            // Доска: рамка, лоток, пометки и часы.
            Deco("WhiteboardFrame", new Vector3(-2f, 1.2f, 13.6f), new Vector3(4.15f, 1.75f, 0.06f), 0x9aa0a8);
            Deco("WhiteboardGlass", new Vector3(-2f, 1.2f, 13.58f), new Vector3(3.95f, 1.55f, 0.03f), 0xf7f9fb);
            Deco("WhiteboardTray", new Vector3(-2f, 0.35f, 13.5f), new Vector3(3.2f, 0.05f, 0.15f), 0x9aa0a8);
            Deco("BoardLine1", new Vector3(-2.6f, 1.7f, 13.55f), new Vector3(1.4f, 0.04f, 0.01f), 0x2e86c1);
            Deco("BoardLine2", new Vector3(-2.4f, 1.5f, 13.55f), new Vector3(1.0f, 0.04f, 0.01f), 0xc0392b);
            Deco("BoardLine3", new Vector3(-1.2f, 1.1f, 13.55f), new Vector3(1.8f, 0.04f, 0.01f), 0x27ae60);
            Deco("BoardChart", new Vector3(-2.7f, 0.95f, 13.55f), new Vector3(0.9f, 0.5f, 0.01f), 0xdfe9f3);
            Deco("BoardBar1", new Vector3(-3f, 0.8f, 13.54f), new Vector3(0.12f, 0.2f, 0.01f), 0x2e86c1);
            Deco("BoardBar2", new Vector3(-2.7f, 0.87f, 13.54f), new Vector3(0.12f, 0.35f, 0.01f), 0xc0392b);
            Deco("BoardBar3", new Vector3(-2.4f, 0.93f, 13.54f), new Vector3(0.12f, 0.45f, 0.01f), 0x27ae60);
            DecoDiscZ("WallClock", new Vector3(1.2f, 2.3f, BackZ), 0.5f, 0xf2f2f2);
            DecoDiscZ("WallClockRim", new Vector3(1.2f, 2.3f, BackZ + 0.01f), 0.56f, 0x222222);

            // Сервант, флипчарт и корзина.
            Box("ConfCredenza", new Vector3(3.5f, 0.45f, 9f), new Vector3(0.6f, 0.9f, 3f), ColorMat(Col(0x7a5a3a)));
            DecoCyl("Thermos1", new Vector3(3.5f, 0.9f, 8.3f), 0.07f, 0.3f, 0xb0b5bb);
            DecoCyl("Thermos2", new Vector3(3.5f, 0.9f, 8.7f), 0.07f, 0.3f, 0xb0b5bb);
            for (int i = 0; i < 5; i++)
                DecoCyl("CupStack", new Vector3(3.4f, 0.9f + i * 0.07f, 9.6f), 0.05f, 0.07f, 0xffffff);
            Deco("Snacks", new Vector3(3.5f, 0.95f, 10.2f), new Vector3(0.35f, 0.1f, 0.5f), 0xe9c46a);
            Deco("FlipchartLegA", new Vector3(-7.4f, 0.8f, 12f), new Vector3(0.05f, 1.6f, 0.05f), 0x333333);
            Deco("FlipchartLegB", new Vector3(-6.6f, 0.8f, 12f), new Vector3(0.05f, 1.6f, 0.05f), 0x333333);
            Deco("FlipchartPad", new Vector3(-7f, 1.35f, 11.95f), new Vector3(0.85f, 0.95f, 0.04f), 0xf7f7f2);
            Deco("FlipchartMark", new Vector3(-7f, 1.45f, 11.93f), new Vector3(0.5f, 0.05f, 0.01f), 0xc0392b);
            Deco("FlipchartMark2", new Vector3(-7f, 1.25f, 11.93f), new Vector3(0.4f, 0.05f, 0.01f), 0x2e86c1);
            Bin(new Vector3(3.3f, 0f, 12.6f), 0x4a4f57);

            // ----- Кухня -----
            Deco("CounterTop", new Vector3(9f, 1.02f, 13.3f), new Vector3(6.1f, 0.04f, 0.9f), 0x30343a);
            Deco("SinkBasin", new Vector3(11.2f, 1.045f, 13.3f), new Vector3(0.7f, 0.02f, 0.5f), 0xb8c0c8);
            DecoCyl("Faucet", new Vector3(11.2f, 1.04f, 13.6f), 0.02f, 0.3f, 0xb8c0c8);
            Deco("FaucetNeck", new Vector3(11.2f, 1.34f, 13.5f), new Vector3(0.04f, 0.04f, 0.22f), 0xb8c0c8);
            Deco("Microwave", new Vector3(7.3f, 1.25f, 13.3f), new Vector3(0.6f, 0.38f, 0.45f), 0xc8ccd2);
            Deco("MicrowaveDoor", new Vector3(7.2f, 1.25f, 13.07f), new Vector3(0.38f, 0.28f, 0.02f), 0x1d2a33);
            Deco("CoffeeMachine", new Vector3(6.4f, 1.27f, 13.3f), new Vector3(0.36f, 0.5f, 0.36f), 0x2b2b2b);
            Deco("CoffeeMachineRed", new Vector3(6.4f, 1.4f, 13.11f), new Vector3(0.3f, 0.08f, 0.02f), 0xc0392b);
            DecoCyl("CoffeePot", new Vector3(6.4f, 1.04f, 13.12f), 0.07f, 0.16f, 0x1d1d1d);
            Deco("Toaster", new Vector3(8.2f, 1.1f, 13.3f), new Vector3(0.3f, 0.14f, 0.2f), 0xcfd3d8);
            Deco("DishRack", new Vector3(10.2f, 1.1f, 13.3f), new Vector3(0.5f, 0.14f, 0.35f), 0xe4e6ea);
            Deco("UpperCabinetA", new Vector3(7.2f, 2.2f, 13.62f), new Vector3(2.2f, 0.8f, 0.5f), 0xb0824f);
            Deco("UpperCabinetB", new Vector3(10.8f, 2.2f, 13.62f), new Vector3(2.2f, 0.8f, 0.5f), 0xb0824f);
            Deco("CabHandleA", new Vector3(7.2f, 1.95f, 13.36f), new Vector3(0.6f, 0.03f, 0.03f), 0x333333);
            Deco("CabHandleB", new Vector3(10.8f, 1.95f, 13.36f), new Vector3(0.6f, 0.03f, 0.03f), 0x333333);
            Deco("CabDoorLine", new Vector3(7.2f, 2.2f, 13.36f), new Vector3(0.02f, 0.78f, 0.02f), 0x6b4a2f);
            Deco("CabDoorLine2", new Vector3(10.8f, 2.2f, 13.36f), new Vector3(0.02f, 0.78f, 0.02f), 0x6b4a2f);

            // Торговый автомат и холодильник.
            Deco("VendingPanel", new Vector3(5f, 1.35f, 12.83f), new Vector3(0.75f, 1.05f, 0.03f), 0x9fd3e8);
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 3; col++)
                    Deco("VendItem", new Vector3(4.75f + col * 0.25f, 1.7f - row * 0.25f, 12.81f), new Vector3(0.15f, 0.14f, 0.02f), (row + col) % 2 == 0 ? 0xe74c3c : 0xf1c40f);
            Deco("VendSlot", new Vector3(5f, 0.45f, 12.83f), new Vector3(0.6f, 0.2f, 0.03f), 0x1a1a1a);
            Deco("FridgeHandle", new Vector3(12.65f, 1.1f, 12.12f), new Vector3(0.05f, 0.5f, 0.05f), 0x9aa0a8);
            Deco("FreezerLine", new Vector3(13f, 1.35f, 12.14f), new Vector3(0.9f, 0.02f, 0.02f), 0x777777);
            Deco("FridgeMagnet", new Vector3(13.2f, 1.55f, 12.12f), new Vector3(0.1f, 0.1f, 0.01f), 0xe74c3c);
            Deco("FridgeNote", new Vector3(13.0f, 1.0f, 12.12f), new Vector3(0.14f, 0.18f, 0.01f), 0xffe36e);

            // Обеденные столы: скатерти, подносы, кружки.
            foreach (Vector3 t in new[] { new Vector3(8f, 0f, 8f), new Vector3(11f, 0f, 8f) })
            {
                DecoCyl("TableTop", t + Vector3.up * 0.8f, 0.85f, 0.03f, 0xf3ead2);
                DecoCyl("Tray", t + new Vector3(0.2f, 0.83f, 0.15f), 0.2f, 0.02f, 0xe67e22);
                DecoCyl("LunchCup", t + new Vector3(-0.3f, 0.83f, -0.2f), 0.05f, 0.1f, 0xffffff);
                Deco("Napkins", t + new Vector3(-0.1f, 0.85f, 0.3f), new Vector3(0.15f, 0.04f, 0.15f), 0xf1f1f1);
            }
            Bin(new Vector3(13.3f, 0f, 7f), 0x3b3f45);
            Bin(new Vector3(13.3f, 0f, 6.3f), 0x2e86c1);
            Frame(new Vector3(12.5f, 2.4f, BackZ), 0.9f, 0.6f, 0xf4c27a, false);

            // ----- Лобби -----
            Deco("ReceptionTop", new Vector3(-12f, 1.12f, -12f), new Vector3(5.1f, 0.05f, 1.1f), 0x7a5a3a);
            Deco("ReceptionFront", new Vector3(-12f, 0.55f, -11.47f), new Vector3(4.6f, 0.75f, 0.04f), 0x2e5f8f);
            Deco("ReceptionLogo", new Vector3(-12f, 0.65f, -11.44f), new Vector3(0.9f, 0.35f, 0.02f), 0xf1c40f);
            Deco("ReceptionLogo2", new Vector3(-12f, 0.65f, -11.43f), new Vector3(0.4f, 0.15f, 0.02f), 0x2e5f8f);
            Deco("ReceptionPhone", new Vector3(-10.8f, 1.17f, -12f), new Vector3(0.2f, 0.06f, 0.25f), 0x222428);
            DecoCyl("ReceptionBell", new Vector3(-13.4f, 1.15f, -11.8f), 0.07f, 0.05f, 0xd4af37);
            Deco("Brochures", new Vector3(-13.8f, 1.2f, -12.2f), new Vector3(0.3f, 0.08f, 0.22f), 0xe8dcc0);
            Deco("ReceptionPapers", new Vector3(-11.6f, 1.16f, -12.2f), new Vector3(0.35f, 0.03f, 0.3f), 0xf4f4ef);
            DecoCyl("ReceptionPen", new Vector3(-12.5f, 1.15f, -12.3f), 0.04f, 0.1f, 0x333333);

            // Диван с подлокотниками, подушки, журнальный столик.
            Deco("LobbySofaBack", new Vector3(-17f, 0.75f, -8.55f), new Vector3(3f, 0.55f, 0.15f), 0x3d4f66);
            Deco("LobbySofaArmL", new Vector3(-18.45f, 0.55f, -9f), new Vector3(0.15f, 0.3f, 0.9f), 0x3d4f66);
            Deco("LobbySofaArmR", new Vector3(-15.55f, 0.55f, -9f), new Vector3(0.15f, 0.3f, 0.9f), 0x3d4f66);
            Deco("LobbyCushionA", new Vector3(-17.7f, 0.54f, -9.05f), new Vector3(0.8f, 0.1f, 0.7f), 0x5a7191);
            Deco("LobbyCushionB", new Vector3(-16.3f, 0.54f, -9.05f), new Vector3(0.8f, 0.1f, 0.7f), 0x5a7191);
            Box("LobbyTable", new Vector3(-15.9f, 0.2f, -10.2f), new Vector3(0.9f, 0.4f, 0.5f), ColorMat(Col(0x6b4a2f)));
            Deco("LobbyMagazine", new Vector3(-16.1f, 0.41f, -10.2f), new Vector3(0.28f, 0.02f, 0.2f), 0xe74c3c);
            Deco("LobbyMagazine2", new Vector3(-15.7f, 0.41f, -10.15f), new Vector3(0.26f, 0.02f, 0.2f), 0x2e86c1);

            // Скамья у стены, вешалка, зонтичница.
            Box("LobbyBench", new Vector3(-8.7f, 0.25f, -10f), new Vector3(0.6f, 0.5f, 2f), ColorMat(Col(0x6b4a2f)));
            Deco("LobbyBenchPad", new Vector3(-8.7f, 0.52f, -10f), new Vector3(0.55f, 0.06f, 1.9f), 0x5a7191);
            DecoCyl("CoatRackPole", new Vector3(-19.4f, 0f, -13.2f), 0.03f, 1.7f, 0x3a2e24);
            DecoCyl("CoatRackBase", new Vector3(-19.4f, 0f, -13.2f), 0.2f, 0.04f, 0x3a2e24);
            Deco("CoatA", new Vector3(-19.4f, 1.3f, -13.2f), new Vector3(0.35f, 0.7f, 0.12f), 0x5a5f66);
            Deco("CoatB", new Vector3(-19.2f, 1.4f, -13.0f), new Vector3(0.3f, 0.5f, 0.12f), 0x8c3b3b);
            DecoCyl("UmbrellaStand", new Vector3(-18.5f, 0f, -13.3f), 0.15f, 0.4f, 0x333333);
            Deco("Umbrella", new Vector3(-18.5f, 0.55f, -13.3f), new Vector3(0.03f, 0.4f, 0.03f), 0x222222);
            Deco("DoorMat", new Vector3(-18.8f, 0.015f, -11f), new Vector3(1.1f, 0.03f, 1.8f), 0x4a3b2f);

            // ----- Annex -----
            foreach (float x in new[] { 5.25f, 15.75f })
                Deco("AnnexDivider", new Vector3(x, 0.9f, -12.5f), new Vector3(0.08f, 0.8f, 1.1f), 0x7d8fa3);
            foreach (float x in new[] { 3.5f, 7f, 14f, 17.5f })
                DeskClutter(new Vector3(x, 0.75f, -12.5f), (int)(x * 10f));
            foreach (float x in new[] { 1.0f, 1.7f })
                Box("FilingCabinet", new Vector3(x, 0.65f, -13.5f), new Vector3(0.6f, 1.3f, 0.6f), ColorMat(Col(0x8a9099)));
            foreach (float x in new[] { 1.0f, 1.7f })
                foreach (float y in new[] { 0.3f, 0.65f, 1.0f })
                {
                    Deco("DrawerLine", new Vector3(x, y + 0.17f, -13.19f), new Vector3(0.56f, 0.015f, 0.01f), 0x555a62);
                    Deco("DrawerHandle", new Vector3(x, y, -13.18f), new Vector3(0.18f, 0.03f, 0.02f), 0x333333);
                }
            foreach (float y in new[] { 0.4f, 0.8f, 1.2f })
            {
                Deco("AnnexDrawerLine", new Vector3(10f, y + 0.2f, -13.24f), new Vector3(2.4f, 0.015f, 0.01f), 0x555a62);
                Deco("AnnexHandleA", new Vector3(9.4f, y, -13.23f), new Vector3(0.25f, 0.03f, 0.02f), 0x333333);
                Deco("AnnexHandleB", new Vector3(10.6f, y, -13.23f), new Vector3(0.25f, 0.03f, 0.02f), 0x333333);
            }
            Deco("AnnexBinders", new Vector3(10f, 1.7f, -13.5f), new Vector3(1.6f, 0.2f, 0.3f), 0x2e86c1);

            // IT-стойка у правой стены.
            Box("ServerRack", new Vector3(19.3f, 0.95f, -13.3f), new Vector3(0.9f, 1.9f, 0.8f), ColorMat(Col(0x23262b)));
            for (int i = 0; i < 8; i++)
            {
                Deco("RackUnit", new Vector3(18.84f, 0.3f + i * 0.2f, -13.3f), new Vector3(0.02f, 0.14f, 0.7f), 0x353a41);
                Deco("RackLed", new Vector3(18.83f, 0.3f + i * 0.2f, -13.5f), new Vector3(0.02f, 0.04f, 0.04f), i % 3 == 0 ? 0xe74c3c : 0x2ecc71);
            }
            // Пробковая доска и рамки на стене x=20.
            Deco("Corkboard", new Vector3(SideX, 1.9f, -11f), new Vector3(0.05f, 1.0f, 2.2f), 0xb98b5b);
            Deco("CorkFrameTop", new Vector3(SideX - 0.005f, 2.43f, -11f), new Vector3(0.06f, 0.06f, 2.3f), 0x6b4a2f);
            Deco("CorkFrameBot", new Vector3(SideX - 0.005f, 1.37f, -11f), new Vector3(0.06f, 0.06f, 2.3f), 0x6b4a2f);
            Deco("CorkNoteA", new Vector3(SideX - 0.03f, 2.1f, -11.6f), new Vector3(0.02f, 0.3f, 0.25f), 0xffffff);
            Deco("CorkNoteB", new Vector3(SideX - 0.03f, 1.9f, -10.9f), new Vector3(0.02f, 0.25f, 0.3f), 0xffe36e);
            Deco("CorkNoteC", new Vector3(SideX - 0.03f, 2.15f, -10.4f), new Vector3(0.02f, 0.3f, 0.22f), 0xff9ec4);
            Deco("CorkNoteD", new Vector3(SideX - 0.03f, 1.7f, -11.8f), new Vector3(0.02f, 0.22f, 0.22f), 0x9fd3e8);
            Frame(new Vector3(SideX, 2.0f, -9f), 0.8f, 0.55f, 0xc9d6e3, true);
            Bin(new Vector3(8.6f, 0f, -12.7f), 0x4a4f57);
            Bin(new Vector3(15.2f, 0f, -12.7f), 0x4a4f57);
        }

        // ---------- пранки: предметы и объекты ----------

        private static void BuildPrankItems()
        {
            // Табличка «Wet floor» лежит у тележки на складе.
            var sign = new GameObject("WetFloorSign Pickup");
            sign.transform.SetParent(root, false);
            sign.transform.position = new Vector3(18.5f, 0.7f, 6.5f);
            Transform signVisual = new GameObject("Visual").transform;
            signVisual.SetParent(sign.transform, false);
            for (int i = 0; i < 2; i++)
                Part(signVisual, PrimitiveType.Cube, new Vector3(0f, 0.05f, i == 0 ? -0.07f : 0.07f),
                    new Vector3(0.4f, 0.6f, 0.04f), ColorMat(Col(0xf5c518)));
            signVisual.GetChild(0).localRotation = Quaternion.Euler(12f, 0f, 0f);
            signVisual.GetChild(1).localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Part(signVisual, PrimitiveType.Cube, new Vector3(0f, 0.1f, -0.1f), new Vector3(0.2f, 0.06f, 0.02f), ColorMat(Col(0x222222)));
            var signTrigger = sign.AddComponent<SphereCollider>();
            signTrigger.isTrigger = true;
            signTrigger.radius = 0.7f;
            sign.AddComponent<Pickup>().Configure(ItemKind.WetFloorSign, signVisual);

            // Солонка стоит на обеденном столе в кухне.
            var salt = new GameObject("SaltShaker Pickup");
            salt.transform.SetParent(root, false);
            salt.transform.position = new Vector3(11.4f, 1.0f, 7.6f);
            Transform saltVisual = new GameObject("Visual").transform;
            saltVisual.SetParent(salt.transform, false);
            Part(saltVisual, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.17f, 0.12f, 0.17f), ColorMat(Col(0xf4f4f0)));
            Part(saltVisual, PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), new Vector3(0.18f, 0.03f, 0.18f), ColorMat(Col(0x8a9099)));
            var saltTrigger = salt.AddComponent<SphereCollider>();
            saltTrigger.isTrigger = true;
            saltTrigger.radius = 0.6f;
            salt.AddComponent<Pickup>().Configure(ItemKind.SaltShaker, saltVisual);
        }

        private static void BuildPrankTargets()
        {
            // Кофемашина: триггер для тапа, индикатор меняет цвет, когда в ней соль.
            var coffee = new GameObject("CoffeeMachine Target");
            coffee.transform.SetParent(root, false);
            coffee.transform.position = new Vector3(6.4f, 1.25f, 13.3f);
            var coffeeBox = coffee.AddComponent<BoxCollider>();
            coffeeBox.isTrigger = true;
            coffeeBox.size = new Vector3(1.1f, 1.4f, 1.1f);
            Transform led = root.Find("CoffeeMachineRed");
            coffee.AddComponent<CoffeeMachineTarget>().Configure(led != null ? led.GetComponent<Renderer>() : null);

            // Серверная стойка: тап без предмета выдёргивает кабель.
            var rack = new GameObject("ServerRack Target");
            rack.transform.SetParent(root, false);
            rack.transform.position = new Vector3(19.3f, 1.0f, -13.3f);
            var rackBox = rack.AddComponent<BoxCollider>();
            rackBox.isTrigger = true;
            rackBox.size = new Vector3(1.3f, 2.2f, 1.2f);
            rack.AddComponent<ServerRackTarget>();

            // Пожарная кнопка на правой стене: красный короб, белая рукоятка, сирена сверху.
            Deco("FireAlarmBox", new Vector3(SideX - 0.04f, 1.4f, 0.5f), new Vector3(0.1f, 0.34f, 0.24f), 0xc0392b);
            Deco("FireAlarmPlate", new Vector3(SideX - 0.1f, 1.4f, 0.5f), new Vector3(0.03f, 0.2f, 0.14f), 0xf4f4f0);
            Deco("FireAlarmLever", new Vector3(SideX - 0.13f, 1.42f, 0.5f), new Vector3(0.03f, 0.1f, 0.05f), 0x8e1b12);
            Deco("FireAlarmSiren", new Vector3(SideX - 0.06f, 1.72f, 0.5f), new Vector3(0.14f, 0.12f, 0.14f), 0xff8c1a);

            var assembly = new GameObject("FireAssembly");
            assembly.transform.SetParent(root, false);
            assembly.transform.position = new Vector3(-18f, 0f, -11f);

            var fire = new GameObject("FireAlarm Target");
            fire.transform.SetParent(root, false);
            fire.transform.position = new Vector3(19.5f, 1.2f, 0.5f);
            var fireBox = fire.AddComponent<BoxCollider>();
            fireBox.isTrigger = true;
            fireBox.size = new Vector3(1.0f, 1.4f, 1.2f);
            fire.AddComponent<FireAlarmTarget>().Configure(assembly.transform);
        }

        /// <summary>Главный вход: стеклянные двери в левой стене лобби, табличка EXIT. Через них игрок уходит с уровня.</summary>
        private static void BuildEntrance()
        {
            const float x = -20f;
            const float zc = -11f;

            foreach (float z in new[] { zc - 1.25f, zc + 1.25f })
                Deco("EntrancePost", new Vector3(x, 1.2f, z), new Vector3(0.22f, 2.4f, 0.22f), 0x3a3f47);
            Deco("EntranceHeader", new Vector3(x, 2.35f, zc), new Vector3(0.22f, 0.16f, 2.72f), 0x3a3f47);
            Deco("EntranceThreshold", new Vector3(x + 0.1f, 0.02f, zc), new Vector3(0.45f, 0.04f, 2.4f), 0x23262b);

            foreach (float z in new[] { zc - 0.55f, zc + 0.55f })
            {
                GameObject glass = Box("EntranceGlass", new Vector3(x, 1.2f, z), new Vector3(0.05f, 2.2f, 1.05f), glassMat);
                Object.DestroyImmediate(glass.GetComponent<Collider>());
            }
            Deco("EntranceMidPost", new Vector3(x, 1.2f, zc), new Vector3(0.08f, 2.2f, 0.08f), 0xb8c0c8);
            Deco("EntranceHandleA", new Vector3(x + 0.06f, 1.1f, zc - 0.14f), new Vector3(0.05f, 0.5f, 0.05f), 0xb8c0c8);
            Deco("EntranceHandleB", new Vector3(x + 0.06f, 1.1f, zc + 0.14f), new Vector3(0.05f, 0.5f, 0.05f), 0xb8c0c8);

            Deco("ExitSign", new Vector3(x + 0.35f, 2.75f, zc), new Vector3(0.15f, 0.26f, 0.95f), 0x1fa34a);
            Deco("ExitSignGlow", new Vector3(x + 0.27f, 2.75f, zc), new Vector3(0.03f, 0.16f, 0.8f), 0xc9ffd8);
        }

        /// <summary>Иконка таблички: жёлтая А-образная фигура с восклицательным знаком.</summary>
        private static void DrawWetSignIcon(Texture2D tex)
        {
            int size = tex.width;
            Color yellow = new Color(1f, 0.8f, 0.1f);
            Color dark = new Color(0.25f, 0.18f, 0.02f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    if (y < 12 || y > 116) continue;

                    float halfW = 12f + (116f - y) / 104f * 36f;
                    float dx = Mathf.Abs(x - 64f);
                    if (dx > halfW) continue;

                    Color c = (dx > halfW - 4f || y < 16 || y > 112) ? dark : yellow;
                    if (dx < 5f && y > 52 && y < 92) c = dark;
                    if (dx < 5f && y > 34 && y < 44) c = dark;
                    tex.SetPixel(x, y, c);
                }
            }
        }

        /// <summary>Иконка солонки: белый корпус с серой крышкой и дырочками.</summary>
        private static void DrawSaltIcon(Texture2D tex)
        {
            int size = tex.width;
            Color body = new Color(0.96f, 0.96f, 0.94f);
            Color cap = new Color(0.55f, 0.58f, 0.63f);
            Color outline = new Color(0.2f, 0.22f, 0.26f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    float dx = Mathf.Abs(x - 64f);

                    bool inBody = y >= 12 && y <= 78 && dx <= 26f;
                    bool inCap = y > 78 && y <= 108 && dx <= 20f - (y - 78f) * 0.25f;
                    if (!inBody && !inCap) continue;

                    Color c = inCap ? cap : body;
                    if (inBody && (dx > 22f || y < 16)) c = outline;
                    if (inCap && (dx > 16f - (y - 78f) * 0.25f || y > 104)) c = outline;
                    if (inCap && y > 90 && y < 100 && (Mathf.Abs(x - 54f) < 3f || Mathf.Abs(x - 64f) < 3f || Mathf.Abs(x - 74f) < 3f)) c = outline;
                    if (inBody && y > 40 && y < 60 && dx < 14f) c = new Color(0.8f, 0.85f, 0.95f);
                    tex.SetPixel(x, y, c);
                }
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
            t.gameObject.AddComponent<PlayerController>().Configure(bananaMat, wetMat);
            return t;
        }

        /// <summary>NPC с маршрутом: точки и паузы на них. Если canSee, то у него есть конус зрения.</summary>
        private static void BuildNpc(string name, Vector3 spawn, Vector3[] points, float[] waits, float yaw, HumanoidLook look,
            NpcProfile profile, Transform player, bool seated = false, float speed = -1f)
        {
            Transform t = BuildCharacter(name, spawn, look, seated);
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            t.GetComponent<NavMeshAgent>().speed = speed > 0f ? speed : profile.speed;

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
            if (profile.canSeePlayer)
            {
                var coneGo = new GameObject(name + "Cone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeMesh));
                coneGo.transform.SetParent(root, false);
                cone = coneGo.GetComponent<VisionConeMesh>();
            }

            var npc = t.gameObject.AddComponent<NpcController>();
            npc.Configure(steps, player, cone, (LayerMask)(~0));
            npc.ApplyProfile(profile);

            t.gameObject.AddComponent<NameTag>().Configure(LabelFor(name), player);
        }

        private static void BuildNpcs(Transform player)
        {
            NpcProfile guard = GuardProfile(false);
            NpcProfile boss = BossProfile(true);
            NpcProfile secretary = SecretaryProfile();
            NpcProfile worker = WorkerProfile();
            NpcProfile runner = RunnerProfile();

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
                90f, GuardLook(), guard, player);

            // Босс (главная цель): кабинет, коридор, кофемашина на кухне и обратно. Его падение сильно роняет акции.
            BuildNpc("Boss",
                new Vector3(-14f, 0f, 7f),
                new[]
                {
                    new Vector3(-14f, 0f, 7f), new Vector3(-11f, 0f, 2.5f), new Vector3(9.5f, 0f, 2.5f),
                    new Vector3(6.6f, 0f, 12.2f), new Vector3(9.5f, 0f, 2.5f), new Vector3(-11f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, BossLook(), boss, player);

            // Секретарь: стоит у ресепшена и водит взглядом по лобби.
            BuildNpc("Secretary",
                new Vector3(-12f, 0f, -10.5f),
                new[] { new Vector3(-12f, 0f, -10.5f) },
                new[] { 1000000f },
                45f, SecretaryLook(), secretary, player);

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
                    WorkerLook(i), worker, player, seated: true);
            }

            // Ходящие сотрудники.
            BuildNpc("Runner_Coffee",
                new Vector3(-2f, 0f, 6.5f),
                new[]
                {
                    new Vector3(-2f, 0f, 6.5f), new Vector3(-2f, 0f, 2.5f), new Vector3(9.5f, 0f, 2.5f),
                    new Vector3(7.2f, 0f, 12.2f), new Vector3(9.5f, 0f, 2.5f), new Vector3(-2f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, RunnerLook(0), runner, player, speed: 1.6f);

            BuildNpc("Runner_Copy",
                new Vector3(17f, 0f, 6.5f),
                new[]
                {
                    new Vector3(17f, 0f, 6.5f), new Vector3(17f, 0f, 2.5f), new Vector3(17.5f, 0f, -2.8f),
                    new Vector3(-17f, 0f, -2.8f), new Vector3(17.5f, 0f, -2.8f), new Vector3(17f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 1f, 0.3f, 0.3f },
                0f, RunnerLook(1), runner, player, speed: 1.7f);

            BuildNpc("Runner_Toilet2",
                new Vector3(-12f, 0f, -6.8f),
                new[]
                {
                    new Vector3(-12f, 0f, -6.8f), new Vector3(-2f, 0f, -6.8f),
                    new Vector3(-2.5f, 0f, -11f), new Vector3(-2f, 0f, -6.8f)
                },
                new[] { 3f, 0.2f, 6f, 0.2f },
                0f, RunnerLook(3), runner, player, speed: 1.5f);

            BuildNpc("Runner_Toilet",
                new Vector3(-6.5f, 0f, -11f),
                new[]
                {
                    new Vector3(-6.5f, 0f, -11f), new Vector3(-6f, 0f, -6.8f),
                    new Vector3(-17f, 0f, -6.8f), new Vector3(-6f, 0f, -6.8f)
                },
                new[] { 5f, 0.2f, 2f, 0.2f },
                0f, RunnerLook(2), runner, player, speed: 1.6f);
        }

        // ---------- ассеты данных ----------

        private static T EnsureAsset<T>(string folder, string fileName) where T : ScriptableObject
        {
            EnsureFolder("Assets/_Project", "Data");
            string sub = folder.Substring(folder.LastIndexOf('/') + 1);
            EnsureFolder("Assets/_Project/Data", sub);

            string path = folder + "/" + fileName + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static NpcProfile Profile(string fileName)
        {
            return EnsureAsset<NpcProfile>("Assets/_Project/Data/Npcs", fileName);
        }

        private static void Save(Object asset)
        {
            EditorUtility.SetDirty(asset);
        }

        private static NpcProfile GuardProfile(bool tutorial)
        {
            NpcProfile p = Profile(tutorial ? "TutorialGuard" : "Guard");
            p.speed = tutorial ? 2f : 2.2f;
            p.canSeePlayer = true;
            p.viewDistance = tutorial ? 5f : 6f;
            p.viewAngle = 70f;
            p.scanAngle = tutorial ? 30f : 35f;
            p.scanSpeed = 0.8f;
            p.dormantUntilPrank = true;
            p.respondsToAlarms = !tutorial;
            p.slipStockDelta = -3f;
            p.slipLabel = "GUARD DOWN!";
            p.scoldsInsteadOfCatching = false;
            p.scoldPhrases = new string[0];
            p.chatterPhrases = ChatterFor("Guard");
            Save(p);
            return p;
        }

        private static NpcProfile BossProfile(bool full)
        {
            NpcProfile p = Profile(full ? "Boss" : "TutorialBoss");
            p.speed = full ? 1.6f : 1.5f;
            p.canSeePlayer = full;
            p.viewDistance = 5f;
            p.viewAngle = 60f;
            p.slipStockDelta = -12f;
            p.slipLabel = "BOSS SLIPPED!";
            p.scoldsInsteadOfCatching = full;
            p.scoldPhrases = full
                ? new[]
                {
                    "Why aren't you working?!",
                    "Intern! Back to work!",
                    "Is this a mop or a vacation?",
                    "I don't pay you to wander around!",
                    "Don't you have floors to clean?"
                }
                : new string[0];
            p.chatterPhrases = ChatterFor("Boss");
            Save(p);
            return p;
        }

        private static NpcProfile SecretaryProfile()
        {
            NpcProfile p = Profile("Secretary");
            p.speed = 1.5f;
            p.canSeePlayer = true;
            p.viewDistance = 6f;
            p.viewAngle = 60f;
            p.scanAngle = 55f;
            p.scanSpeed = 1.2f;
            p.slipStockDelta = -2f;
            p.slipLabel = "SECRETARY DOWN!";
            p.scoldsInsteadOfCatching = true;
            p.scoldPhrases = new[]
            {
                "Do you have an appointment?",
                "Employees only back there!",
                "Where do you think you're going?",
                "Please sign in at the desk!"
            };
            p.chatterPhrases = ChatterFor("Secretary");
            Save(p);
            return p;
        }

        private static NpcProfile WorkerProfile()
        {
            NpcProfile p = Profile("Worker");
            p.speed = 1.5f;
            p.slipStockDelta = -1f;
            p.slipLabel = "OOPS!";
            p.chatterPhrases = ChatterFor("Worker");
            Save(p);
            return p;
        }

        private static NpcProfile RunnerProfile()
        {
            NpcProfile p = Profile("Runner");
            p.speed = 1.6f;
            p.slipStockDelta = -1f;
            p.slipLabel = "OOPS!";
            p.chatterPhrases = ChatterFor("Runner");
            Save(p);
            return p;
        }

        private static PrankDefinition Prank(string id, string title, string hint, Color accent)
        {
            PrankDefinition d = EnsureAsset<PrankDefinition>("Assets/_Project/Data/Pranks", "Prank_" + id);
            d.id = id;
            d.title = title;
            d.hint = hint;
            d.accent = accent;
            Save(d);
            return d;
        }

        /// <summary>Создаёт или обновляет ассеты пранков и базу «какой пранк на каком уровне».</summary>
        private static PrankDatabase BuildPrankDatabase()
        {
            PrankDefinition banana = Prank(PrankIds.Banana, "Banana Peel",
                "Take the banana from the kitchen counter, select it in the inventory and tap the floor on the boss's route. The boss slipping drops the stock the most.",
                new Color(1f, 0.85f, 0.25f));
            PrankDefinition bananaTraining = Prank(PrankIds.Banana + "_training", "Banana Peel",
                "Pick up the banana from the desk, select it in the inventory and tap the floor on the long rug where the boss walks. When he steps on it, he falls.",
                new Color(1f, 0.85f, 0.25f));
            bananaTraining.id = PrankIds.Banana; // тот же прогресс, другой текст подсказки
            Save(bananaTraining);

            PrankDefinition wet = Prank(PrankIds.WetFloor, "Wet Floor",
                "Take the Wet Floor sign in the storage room next to the trolley, select it and place it on a walkway. It catches two victims.",
                new Color(0.4f, 0.75f, 1f));
            PrankDefinition salt = Prank(PrankIds.SaltCoffee, "Salty Coffee",
                "Grab the salt shaker from the kitchen table, select it and tap the coffee machine. The first person who stops for coffee spits it out and falls.",
                new Color(0.95f, 0.6f, 0.35f));
            PrankDefinition cable = Prank(PrankIds.ServerCable, "Server Cable",
                "With no item selected, tap the server rack in the annex (bottom right). Workers panic and the boss goes to check what happened.",
                new Color(0.6f, 0.9f, 0.5f));
            PrankDefinition alarm = Prank(PrankIds.FireAlarm, "Fire Alarm",
                "With no item selected, tap the red button on the right wall. Everyone runs to the exit, but security comes to the button, so flee!",
                new Color(1f, 0.45f, 0.4f));

            PrankDatabase db = EnsureAsset<PrankDatabase>("Assets/_Project/Data/Pranks", "PrankDatabase");
            db.levels = new List<PrankDatabase.LevelEntry>
            {
                new PrankDatabase.LevelEntry { sceneName = SceneNames.Tutorial, pranks = new List<PrankDefinition> { bananaTraining } },
                new PrankDatabase.LevelEntry { sceneName = SceneNames.Office, pranks = new List<PrankDefinition> { banana, wet, salt, cable, alarm } }
            };
            Save(db);
            AssetDatabase.SaveAssets();
            return db;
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

        private static void BuildCameraAndLight(Transform player, float halfX = HalfX, float halfZ = HalfZ)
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
            rig.Configure(cam, player, new Vector2(-halfX, -halfZ), new Vector2(halfX, halfZ));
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
                new Inventory.ItemIconEntry { kind = ItemKind.BananaPeel, icon = EnsureIcon("banana_peel", DrawBananaIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.WetFloorSign, icon = EnsureIcon("wet_floor_sign", DrawWetSignIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.SaltShaker, icon = EnsureIcon("salt_shaker", DrawSaltIcon) }
            });

            systems.AddComponent<StockTicker>();
            systems.AddComponent<PrankList>().Configure(BuildPrankDatabase());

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
