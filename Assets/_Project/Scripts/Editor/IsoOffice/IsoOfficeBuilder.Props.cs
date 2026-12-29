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
    // Часть IsoOfficeBuilder: Props.
    public static partial class IsoOfficeBuilder
    {
        // ---------- мелкие детали: компьютеры, стулья, растения ----------

        private static Transform Group(string name, Vector3 pos, float yaw)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            g.position = pos;
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            return g;
        }

        private static GameObject Part(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Стул: сиденье, спинка и стойка. Человек сидит лицом по направлению yaw, спинка сзади. Без коллайдеров.</summary>
        private static void Chair(Vector3 floorPos, float yaw)
        {
            AddSeat(floorPos, yaw, SeatKind.Chair, 0f);
            Transform g = Group("Chair", floorPos, yaw);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.08f, 0.5f), chairMat);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.75f, -0.22f), new Vector3(0.5f, 0.55f, 0.07f), chairMat);
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.08f, 0.22f, 0.08f), chairMat);
        }

        /// <summary>Компьютер на столе: монитор, подставка, клавиатура и системник. Пользователь сидит со стороны yaw.</summary>
        private static void Computer(Vector3 deskTop, float yaw, bool hackable = false)
        {
            Transform g = Group("Computer", deskTop, yaw);
            GameObject screen = Part(g, PrimitiveType.Cube, new Vector3(0f, 0.33f, -0.175f), new Vector3(0.5f, 0.28f, 0.01f), ColorMat(new Color(0.12f, 0.3f, 0.4f)));

            if (hackable)
            {
                // Тап по монитору: триггер вокруг компьютера. Скрипт на группе, поэтому склейка статики её пропускает.
                var trigger = g.gameObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = new Vector3(0.1f, 0.3f, -0.05f);
                trigger.size = new Vector3(1.2f, 0.7f, 0.6f);
                g.gameObject.AddComponent<ComputerTarget>().Configure(screen.GetComponent<MeshRenderer>());
            }

            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.32f, -0.2f), new Vector3(0.55f, 0.34f, 0.04f), monitorMat);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.1f, -0.2f), new Vector3(0.08f, 0.2f, 0.08f), monitorMat);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.015f, 0.12f), new Vector3(0.42f, 0.03f, 0.14f), keyboardMat);
            Part(g, PrimitiveType.Cube, new Vector3(0.6f, 0.2f, -0.2f), new Vector3(0.18f, 0.4f, 0.3f), monitorMat);
        }

        /// <summary>Место для сидения: объект с триггером под тап. yaw задаёт, куда смотрит сидящий.</summary>
        /// <summary>Точка, куда сотрудники ходят по делам (кулер, кофе, туалет). Ставить на пол в проходимом месте.</summary>
        private static void AddRoutinePoint(string name, Vector3 floorPos, RoutineKind kind, params string[] lines)
        {
            var go = new GameObject("Routine_" + name);
            go.transform.SetParent(root, false);
            go.transform.position = floorPos;
            go.AddComponent<RoutinePoint>().Configure(kind, kind == RoutineKind.Restroom ? 8f : 5f, kind == RoutineKind.Restroom ? 14f : 9f, lines);
        }

        /// <summary>Место сбора на событие (переговорная, кухня, холл). Участники встают по кругу радиуса radius.</summary>
        private static void AddVenue(string name, Vector3 floorPos, VenueKind kind, float radius)
        {
            var go = new GameObject("Venue_" + name);
            go.transform.SetParent(root, false);
            go.transform.position = floorPos;
            go.AddComponent<EventVenue>().Configure(kind, radius);
        }

        private static void AddSeat(Vector3 floorPos, float yaw, SeatKind kind, float sitHeight)
        {
            var go = new GameObject(kind + " Seat");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));

            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.55f, 0f);
            col.size = kind == SeatKind.Chair ? new Vector3(0.8f, 1.1f, 0.8f) : new Vector3(1.2f, 1.1f, 1.0f);

            go.AddComponent<Seat>().Configure(kind, sitHeight);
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

                // Дверь на петле: pivot в петле у перегородки, створка уходит по локальной +Z к следующей перегородке.
                var pivot = new GameObject("StallDoor");
                pivot.transform.SetParent(root, false);
                pivot.transform.position = new Vector3(doorX, 0f, z0);

                GameObject leaf = Part(pivot.transform, PrimitiveType.Cube, new Vector3(0f, 0.85f, len * 0.5f), new Vector3(0.04f, 1.4f, len - 0.08f), stallMat);
                leaf.name = "Leaf";

                // Закрытая дверь смотрит вдоль перегородок к z1; открытая отклонена наружу (в сторону -X).
                float closedYaw = z1 < z0 ? 180f : 0f;
                float openYaw = closedYaw + (z1 < z0 ? openDeg : -openDeg);
                pivot.AddComponent<StallDoor>().Configure(openYaw, closedYaw,
                    new Vector2(doorX + 0.15f, Mathf.Min(z0, z1) + 0.1f), new Vector2(wallInnerX, Mathf.Max(z0, z1) - 0.1f));

                // Точка в кабинке для NPC: перед унитазом.
                AddRoutinePoint("Stall", new Vector3(wallInnerX - 1.0f, 0f, (z0 + z1) * 0.5f), RoutineKind.Restroom);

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
                        Computer(new Vector3(cx + dx, 0.75f, rowOffset - 1.7f), 0f, true);
                        Chair(new Vector3(cx + dx, 0f, rowOffset - 0.9f), 180f);
                    }
                }
            }

            // Ресепшен.
            Computer(new Vector3(-12.8f, 1.1f, -12f), 0f);

            // Кабинет босса.
            Computer(new Vector3(-14f, 0.8f, 9f), 0f, true);
            BuildBossChair(new Vector3(-14f, 0f, 10.3f), 180f);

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
                Computer(new Vector3(x, 0.75f, -12.5f), 0f, true);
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
    }
}
