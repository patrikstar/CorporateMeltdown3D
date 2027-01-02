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
    /// The "Startup Garage" warm-up level: a 24x16 office with three rooms (open space, boss's office,
    /// kitchen), 3 employees at their desks, 1 walking employee and the boss. Simple pranks: banana, wet floor,
    /// printer, computers.
    /// </summary>
    public static partial class IsoOfficeBuilder
    {
        private const string WarmupPath = "Assets/_Project/Scenes/Warmup.unity";

        private const float WuHalfX = 12f;
        private const float WuHalfZ = 8f;

        [MenuItem("CorporateMeltdown/Scenes/Build Warmup Scene")]
        public static void BuildWarmup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play mode first, then build the scene.");
                return;
            }

            EnsureFolder("Assets/_Project", "Scenes");
            EnsureFolder("Assets/_Project", "Materials");
            EnsureCompanyDatabase();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            colorMats.Clear();
            CreateMaterials();
            root = new GameObject("Warmup").transform;

            // Floor and rugs: open space at the bottom, the boss's office at the top left, the kitchen at the
            // top right.
            Box("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(WuHalfX * 2f, 0.1f, WuHalfZ * 2f), floorMat);
            Rug("Rug_Open", 0f, -3f, 23.8f, 9.8f, rugLobby);
            Rug("Rug_Boss", -6f, 5f, 11.8f, 5.8f, rugBoss);
            Rug("Rug_Break", 6f, 5f, 11.8f, 5.8f, rugBreak);

            // Outer walls: the back ones (z=8, x=12) are high, the front ones (z=-8, x=-12) are low; the
            // entrance is on the left.
            Wall("OuterBack_Z", -WuHalfX, WuHalfZ, WuHalfX, WuHalfZ, Tall, wallMat);
            Wall("OuterBack_X", WuHalfX, -WuHalfZ, WuHalfX, WuHalfZ, Tall, wallMat);
            Wall("OuterFront_Z", -WuHalfX, -WuHalfZ, WuHalfX, -WuHalfZ, Low, lowMat);
            Wall("OuterFront_X_A", -WuHalfX, -WuHalfZ, -WuHalfX, -5.2f, Low, lowMat);
            Wall("OuterFront_X_B", -WuHalfX, -2.8f, -WuHalfX, WuHalfZ, Low, lowMat);

            // Inner walls: the z=2 line with a door to every room and a partition between the office and the
            // kitchen.
            WallX("Rooms_Front", 2f, -WuHalfX, WuHalfX, new[] { -6f, 6f }, Divider, lowMat);
            Wall("Rooms_Side", 0f, 2f, 0f, WuHalfZ, Divider, lowMat);

            BuildWarmupFurniture();
            BuildEntrance(-WuHalfX, -4f);

            Transform exit = BuildExit(new Vector3(-10.8f, 0f, -4f));
            Transform player = BuildPlayer(new Vector3(9f, 0f, -5f));
            BuildWarmupNpcs(player);
            BuildCameraAndLight(player, WuHalfX, WuHalfZ);

            // Systems: input, inventory (banana and sign), stock, prank list, GameManager, NavMesh.
            var systems = new GameObject("Systems");
            systems.AddComponent<GameInput>();
            var inventory = systems.AddComponent<Inventory>();
            inventory.SetIcons(new List<Inventory.ItemIconEntry>
            {
                new Inventory.ItemIconEntry { kind = ItemKind.BananaPeel, icon = EnsureIcon("banana_peel", DrawBananaIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.WetFloorSign, icon = EnsureIcon("wet_floor_sign", DrawWetSignIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.BlankDrive, icon = EnsureIcon("blank_drive", DrawBlankDriveIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.FlashDrive, icon = EnsureIcon("flash_drive", DrawFlashDriveIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.Glue, icon = EnsureIcon("glue", DrawGlueIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.AirHorn, icon = EnsureIcon("air_horn", DrawAirHornIcon) }
            });
            systems.AddComponent<StockTicker>();
            systems.AddComponent<PrankList>().Configure(BuildPrankDatabase());
            systems.AddComponent<GameManager>().Configure(player, exit);

            var navGo = new GameObject("NavMesh");
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navGo.AddComponent<NavMeshBootstrap>().Configure(surface);

            StaticCombiner.Combine(root);

            EditorSceneManager.SaveScene(scene, WarmupPath);
            SetBuildOrder();
            AssetDatabase.SaveAssets();
            Debug.Log("Warmup built: " + WarmupPath);
        }

        private static void BuildWarmupFurniture()
        {
            // Open space: three desks with computers by the front wall, chairs on the inner side.
            foreach (float x in new[] { -6f, -1f, 4f })
            {
                Box("Desk", new Vector3(x, 0.375f, -5.5f), new Vector3(1.8f, 0.75f, 0.9f), deskMat);
                Computer(new Vector3(x, 0.75f, -5.5f), 0f, true);
                Chair(new Vector3(x, 0f, -4.7f), 180f);
            }
            Box("Cabinet", new Vector3(9.5f, 0.8f, -7.4f), new Vector3(2.5f, 1.6f, 0.5f), partMat);
            Box("LobbySofa", new Vector3(-10.5f, 0.25f, -0.2f), new Vector3(0.9f, 0.5f, 2.2f), partMat);
            AddSeat(new Vector3(-10.5f, 0f, -0.8f), 90f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-10.5f, 0f, 0.4f), 90f, SeatKind.Sofa, 0.05f);
            Plant(new Vector3(-11f, 0f, -7f));
            Plant(new Vector3(11f, 0f, -0.8f));
            Plant(new Vector3(0f, 0f, 1.2f));

            // Boss's office. The desk is moved away from the back wall so that the player can walk behind it
            // (the gap behind the chair must be at least 1.5 m).
            Box("BossDesk", new Vector3(-6f, 0.4f, 5.4f), new Vector3(3f, 0.8f, 1.4f), deskMat);
            Computer(new Vector3(-6f, 0.8f, 5.4f), 0f, true);
            BuildBossChair(new Vector3(-6f, 0f, 6.5f), 180f);
            Box("BossShelf", new Vector3(-10.4f, 1f, 6f), new Vector3(0.6f, 2f, 3.4f), deskMat);
            Plant(new Vector3(-2.2f, 0f, 7.2f));

            // Kitchen: a counter with a banana, a round table, a cooler.
            Box("KitchenCounter", new Vector3(6f, 0.5f, 7.5f), new Vector3(5f, 1f, 0.8f), deskMat);
            Box("Fridge", new Vector3(10.8f, 0.9f, 7.2f), new Vector3(0.9f, 1.8f, 0.9f), wallMat);
            Cylinder("RoundTable", new Vector3(3.2f, 0f, 5f), 0.8f, 0.8f, deskMat);
            Cylinder("WaterCooler", new Vector3(11f, 0f, 4.2f), 0.3f, 1.1f, coolerMat);

            AddVenue("Kitchen", new Vector3(7f, 0f, 5.2f), VenueKind.Kitchen, 1.8f);
            AddVenue("Lobby", new Vector3(2f, 0f, -1.5f), VenueKind.Lobby, 2.5f);

            AddRoutinePoint("Cooler", new Vector3(11f, 0f, 3.4f), RoutineKind.Water, "Hydration time.");
            AddRoutinePoint("Kitchen", new Vector3(6f, 0f, 6.5f), RoutineKind.Coffee, "Need coffee...");

            BuildBanana(new Vector3(6f, 1.15f, 7.5f));
            BuildWetSignPickup(new Vector3(10.2f, 0.7f, 3.2f));
            BuildPrinter(GaragePrinter, new Vector3(2.4f, 0f, 0.1f), new Vector2(2.4f, 0.85f));
            BuildBottlePickup("Glue Pickup", GarageGlue, ItemKind.Glue, 0xf2f2ea);
            BuildAirHornPickup(GarageHorn);
        }

        private static void BuildWarmupNpcs(Transform player)
        {
            NpcProfile boss = WarmupBossProfile();
            NpcProfile worker = WorkerProfile();
            NpcProfile runner = RunnerProfile();

            // The boss: office, corridor, kitchen and back.
            BuildNpc("Boss",
                new Vector3(-6f, 0f, 3.7f),
                new[]
                {
                    new Vector3(-6f, 0f, 3.7f), new Vector3(-6f, 0f, 0.3f),
                    new Vector3(6f, 0f, 0.3f), new Vector3(6f, 0f, 4.5f),
                    new Vector3(6f, 0f, 0.3f), new Vector3(-6f, 0f, 0.3f)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, BossLook(), boss, player);

            // Three employees at their desks (do not notice the player).
            Vector3[] seats = { new Vector3(-6f, 0f, -4.7f), new Vector3(-1f, 0f, -4.7f), new Vector3(4f, 0f, -4.7f) };
            for (int i = 0; i < seats.Length; i++)
                BuildNpc("Worker" + (i + 1), seats[i], new[] { seats[i] }, new[] { 1000000f }, 180f,
                    WorkerLook(i), worker, player, seated: true);

            // The fourth employee walks around the open space.
            BuildNpc("Runner_Copy",
                new Vector3(-8f, 0f, -1.8f),
                new[] { new Vector3(-8f, 0f, -1.8f), new Vector3(9f, 0f, -1.8f) },
                new[] { 2f, 2f },
                90f, RunnerLook(1), runner, player, speed: 1.5f);
        }
    }
}
