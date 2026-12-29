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
    // Часть IsoOfficeBuilder: Layout.
    public static partial class IsoOfficeBuilder
    {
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
            AddSeat(new Vector3(-17.7f, 0f, -9.1f), 180f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-16.3f, 0f, -9.1f), 180f, SeatKind.Sofa, 0.05f);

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
            BuildPresentation();
            BuildMemeDrivePickup(new Vector3(OfficeMemeDrive.x, 1.75f, OfficeMemeDrive.z));
            BuildPrinter(OfficePrinter, new Vector3(1.9f, 0f, 2.2f), new Vector2(2.6f, 0.95f));

            BuildBottlePickup("Laxative Pickup", OfficeLaxative, ItemKind.Laxative, 0x8e5bd0);
            BuildBottlePickup("Glue Pickup", OfficeGlue, ItemKind.Glue, 0xf2f2ea);
            BuildAirHornPickup(OfficeHorn);
            BuildCoolerTarget(new Vector3(13.2f, 0f, 5.2f), new Vector3(12.2f, 0f, 5.4f), new Vector3(0.6f, 0f, -7.1f));
            BuildMicrophone(OfficeMicrophone, 1.15f,
                new[] { "Raccoon in the storage room!", "Free donuts in the annex!", "Stapler thief at the boss's!" },
                new[] { "Security runs to the top right corner.", "Security runs to the bottom right corner.", "Security runs to the boss's office." },
                new[] { new Vector3(17f, 0f, 9f), new Vector3(10f, 0f, -10.4f), new Vector3(-14f, 0f, 6.4f) });
        }
    }
}
