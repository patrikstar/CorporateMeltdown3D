using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using CorporateMeltdown.Core;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.EditorTools
{
    /// <summary>
    /// The "Delay Airways" level: a 52x32 terminal. At the top the boss's office, a cafe and three gates, in
    /// the middle a wide hall, at the bottom the lobby with check-in, baggage claim and the sorting room, where
    /// the player starts next to the baggage tug. Passages are wider than three metres, so the tug can get
    /// almost everywhere and even leave through the main entrance. A baggage belt runs along the front wall:
    /// the player can ride it unseen from sorting to baggage claim.
    /// </summary>
    public static partial class IsoOfficeBuilder
    {
        private const string AirportPath = "Assets/_Project/Scenes/Airport.unity";

        private const float AirHalfX = 26f;
        private const float AirHalfZ = 16f;

        private const float AirRoomsZ = 7f;      // front wall of the office and the cafe
        private const float AirLowerZ = -5f;     // line of the bottom rooms
        private const float AirNorthLaneZ = 5.3f;
        private const float AirSouthLaneZ = -3.5f;
        private const float AirGateSeatZ = 11.8f;
        private const float AirGateDeskZ = 14f;
        private const float AirBeltZ = -14.6f;
        private const float AirFireAlarmZ = 1.5f;

        private static readonly float[] AirGateX = { 0.3f, 10.5f, 20.7f };
        private static readonly Vector3 AirExit = new Vector3(-24.8f, 0f, -10.5f);
        private static readonly Vector3 AirTug = new Vector3(16.5f, 0f, -7.9f);

        // x, z and rotation (w). The first cart is right behind the tug: back up a little and it hooks on.
        private static readonly Vector4[] AirCarts =
        {
            new Vector4(16.5f, 0f, -12.2f, 0f), new Vector4(10.8f, 0f, -8f, 90f), new Vector4(-2f, 0f, -11.3f, 0f)
        };
        private static readonly Vector3 AirBeltFrom = new Vector3(24.8f, 0f, AirBeltZ);
        private static readonly Vector3 AirBeltTo = new Vector3(-8f, 0f, AirBeltZ);
        private static readonly Vector3 AirBoard = new Vector3(5.4f, 0f, 10.2f);
        private static readonly Vector3 AirMicrophone = new Vector3(0.3f - 0.7f, 0f, AirGateDeskZ);
        private static readonly Vector3 AirCoffee = new Vector3(-12f, 0f, 15.3f);
        private static readonly Vector3 AirBanana = new Vector3(-8.6f, 1.15f, 15.3f);
        private static readonly Vector3 AirSalt = new Vector3(-7.4f, 1f, 10.4f);
        private static readonly Vector3 AirGlue = new Vector3(-13.6f, 1.25f, -13f);
        private static readonly Vector3 AirHorn = new Vector3(25.5f, 2f, -7.4f);
        private static readonly Vector3 AirWetSign = new Vector3(6.8f, 0.7f, -6.2f);
        private static readonly Vector3[] AirPiles =
        {
            new Vector3(-14.5f, 0f, 1f), new Vector3(0.5f, 0f, -0.5f), new Vector3(13.5f, 0f, 1.8f)
        };

        [MenuItem("CorporateMeltdown/Scenes/Build Airport Scene")]
        public static void BuildAirport()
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
            root = new GameObject("Airport").transform;

            BuildAirportShell();
            BuildAirportBossOffice();
            BuildAirportCafe();
            BuildAirportHall();
            BuildAirportLobby();
            BuildAirportArrivals();
            BuildAirportSorting();
            BuildEntrance(-AirHalfX, AirExit.z);
            VehicleStop(new Vector3(-AirHalfX, 0.5f, AirExit.z), new Vector3(0.2f, 1f, 2.4f));

            Transform exit = BuildExit(AirExit);
            Transform player = BuildPlayer(new Vector3(20f, 0f, -9.5f));
            List<NpcController> passengers = BuildAirportNpcs(player);
            BuildAirportTargets(passengers);
            BuildCameraAndLight(player, AirHalfX, AirHalfZ);
            BuildSystems(player, exit);
            StaticCombiner.Combine(root);

            EditorSceneManager.SaveScene(scene, AirportPath);
            SetBuildOrder();
            AssetDatabase.SaveAssets();
            Debug.Log("Airport built: " + AirportPath);
        }

        // ---------- walls and floor ----------

        private static void BuildAirportShell()
        {
            Box("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(AirHalfX * 2f, 0.1f, AirHalfZ * 2f), floorMat);
            Rug("Rug_Boss", -20.5f, 11.5f, 10.8f, 8.8f, rugBoss);
            Rug("Rug_Cafe", -10f, 11.5f, 9.8f, 8.8f, rugBreak);
            Rug("Rug_Gates", 10.5f, 11.5f, 30.8f, 8.8f, ColorMat(Col(0x4a5d78)));
            Rug("Rug_Lobby", -19f, -10.5f, 13.8f, 10.8f, rugLobby);
            Rug("Rug_Arrivals", -2f, -10.5f, 19.8f, 10.8f, rugConf);
            Rug("Rug_Sorting", 17f, -10.5f, 17.8f, 10.8f, rugCopy);

            Wall("OuterBack_Z", -AirHalfX, AirHalfZ, AirHalfX, AirHalfZ, Tall, wallMat);
            Wall("OuterBack_X", AirHalfX, -AirHalfZ, AirHalfX, AirHalfZ, Tall, wallMat);
            Wall("OuterFront_Z", -AirHalfX, -AirHalfZ, AirHalfX, -AirHalfZ, Low, lowMat);
            Wall("OuterFront_X_A", -AirHalfX, -AirHalfZ, -AirHalfX, AirExit.z - 1.2f, Low, lowMat);
            Wall("OuterFront_X_B", -AirHalfX, AirExit.z + 1.2f, -AirHalfX, AirHalfZ, Low, lowMat);

            // Top row: the boss's glass office and the cafe. The gates are open to the hall.
            WallX("Boss_Front", AirRoomsZ, -AirHalfX, -15f, new[] { -20f }, Tall, glassMat);
            Wall("Boss_Side", -15f, AirRoomsZ, -15f, AirHalfZ, Tall, glassMat);
            WallX("Cafe_Front", AirRoomsZ, -15f, -5f, new[] { -10f }, Divider, lowMat);
            Wall("Cafe_Side", -5f, AirRoomsZ, -5f, AirHalfZ, Divider, lowMat);

            // Bottom row: wide openings without doors.
            Wall("Lobby_Front", -AirHalfX, AirLowerZ, -22.5f, AirLowerZ, Divider, lowMat);
            Wall("Arrivals_Front_A", -12f, AirLowerZ, -4.5f, AirLowerZ, Divider, lowMat);
            Wall("Arrivals_Front_B", 0.5f, AirLowerZ, 8f, AirLowerZ, Divider, lowMat);
            Wall("Sorting_Front_A", 8f, AirLowerZ, 14f, AirLowerZ, Divider, lowMat);
            Wall("Sorting_Front_B", 19f, AirLowerZ, AirHalfX, AirLowerZ, Divider, lowMat);

            Wall("Lobby_Side_A", -12f, -AirHalfZ, -12f, -10.5f, Divider, lowMat);
            Wall("Lobby_Side_B", -12f, -6.8f, -12f, AirLowerZ, Divider, lowMat);

            // The sorting room wall has a window for the belt: a person cannot squeeze through next to it.
            Wall("Sorting_Side", 8f, AirBeltZ + 0.75f, 8f, AirLowerZ, Divider, lowMat);
            Wall("Sorting_Side_Low", 8f, -AirHalfZ, 8f, AirBeltZ - 0.75f, Divider, lowMat);
            Deco("BeltFlapHeader", new Vector3(8f, 1.5f, AirBeltZ), new Vector3(0.24f, 0.2f, 1.7f), 0xf5c518);
            for (int i = 0; i < 5; i++)
                Deco("BeltFlap", new Vector3(8f, 1.2f, AirBeltZ - 0.5f + i * 0.25f), new Vector3(0.04f, 0.5f, 0.2f), 0x23262b);
        }

        // ---------- rooms ----------

        private static void BuildAirportBossOffice()
        {
            Box("BossDesk", new Vector3(-20.5f, 0.4f, 11.6f), new Vector3(3f, 0.8f, 1.4f), deskMat);
            Computer(new Vector3(-20.5f, 0.8f, 11.6f), 0f, true);
            DeskClutter(new Vector3(-21f, 0.8f, 11.6f), 51);
            BuildBossChair(new Vector3(-20.5f, 0f, 12.7f), 180f);
            Box("BossShelf", new Vector3(-20.5f, 0.6f, 15.6f), new Vector3(5f, 1.2f, 0.5f), deskMat);

            // Model planes on a shelf: the boss has more of them than the company does.
            int[] tails = { 0xd9534f, 0x3a78b5, 0xf5c518 };
            for (int i = 0; i < tails.Length; i++)
            {
                Vector3 p = new Vector3(-22f + i * 1.5f, 1.45f, 15.6f);
                DecoCyl("ModelStand", p + Vector3.down * 0.25f, 0.03f, 0.2f, 0x23262b);
                Deco("ModelPlane", p, new Vector3(0.7f, 0.12f, 0.12f), 0xfafaf5);
                Deco("ModelWings", p, new Vector3(0.16f, 0.04f, 0.5f), 0xb8c0c8);
                Deco("ModelTail", p + new Vector3(0.3f, 0.13f, 0f), new Vector3(0.12f, 0.2f, 0.04f), tails[i]);
            }

            Box("BossSofa", new Vector3(-25.2f, 0.25f, 10.6f), new Vector3(0.9f, 0.5f, 2.4f), partMat);
            AddSeat(new Vector3(-25.2f, 0f, 10f), 90f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-25.2f, 0f, 11.2f), 90f, SeatKind.Sofa, 0.05f);
            Plant(new Vector3(-25.2f, 0f, 15.2f));
            Plant(new Vector3(-15.8f, 0f, 15.2f));
            WallScreen(new Vector3(-16.8f, 1.8f, AirHalfZ - 0.14f), 1.9f, 1.1f, 0x4f8fd9);
        }

        private static void BuildAirportCafe()
        {
            Box("KitchenCounter", new Vector3(-10f, 0.5f, 15.3f), new Vector3(5.6f, 1f, 0.8f), deskMat);
            Deco("CounterTop", new Vector3(-10f, 1.02f, 15.3f), new Vector3(5.7f, 0.04f, 0.9f), 0x30343a);
            Box("Fridge", new Vector3(-5.8f, 0.9f, 15.2f), new Vector3(0.9f, 1.8f, 0.9f), wallMat);
            Box("VendingMachine", new Vector3(-14.2f, 1f, 15.3f), new Vector3(1f, 2f, 0.9f), partMat);
            foreach (Vector3 table in new[] { new Vector3(-12.8f, 0f, 10.4f), new Vector3(-7.2f, 0f, 10.4f) })
            {
                Cylinder("RoundTable", table, 0.8f, 0.8f, deskMat);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                    ChairFacing(table + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 1.3f, table);
                }
            }
            Cylinder("WaterCooler", new Vector3(-5.6f, 0f, 12.8f), 0.3f, 1.1f, coolerMat);
        }

        private static void BuildAirportHall()
        {
            int[] colors = { 0x2e8b6f, 0xd98a2b, 0x8e5bd0 };
            for (int i = 0; i < AirGateX.Length; i++) BuildGate(AirGateX[i], colors[i]);

            // Low partitions between the gates: from the window to the seats, after that the way is clear.
            Wall("Gate_Divider", 5.4f, 12f, 5.4f, AirHalfZ, Divider, lowMat);
            Wall("Gate_Divider", 15.6f, 11f, 15.6f, AirHalfZ, Divider, lowMat);

            for (int i = 0; i < AirPiles.Length; i++) BuildLuggagePile(AirPiles[i], 60 + i);
            AdStand(new Vector3(-7f, 0f, 1.2f), 0f, 0xd9534f);
            AdStand(new Vector3(7f, 0f, 1.4f), 90f, 0x3a78b5);
            AdStand(new Vector3(20.5f, 0f, 0.6f), 0f, 0x2e8b6f);

            // Floor marking: tug lanes along the hall.
            foreach (float z in new[] { AirNorthLaneZ + 1.2f, AirSouthLaneZ + 1.2f })
                FloorLine("TugLane", 0f, z, AirHalfX * 2f - 2f, 0.08f);

            foreach (float z in new[] { 6.2f, -4.2f }) Plant(new Vector3(-25.3f, 0f, z));
            Plant(new Vector3(25.3f, 0f, -4.2f));
        }

        private static void BuildAirportLobby()
        {
            // Security: the X-ray in the middle, metal detectors on both sides. Even the tug fits between them.
            Box("XRay", new Vector3(-17.4f, 0.65f, AirLowerZ), new Vector3(1.6f, 1.3f, 1.4f), ColorMat(Col(0xd8dde3)));
            Deco("XRayMouth", new Vector3(-17.4f, 0.85f, AirLowerZ - 0.71f), new Vector3(1f, 0.55f, 0.03f), 0x23262b);
            Deco("XRayStripe", new Vector3(-17.4f, 1.32f, AirLowerZ), new Vector3(1.62f, 0.05f, 1.42f), 0x3a78b5);
            MetalDetector(new Vector3(-20.4f, 0f, AirLowerZ), 3.4f);
            MetalDetector(new Vector3(-14.4f, 0f, AirLowerZ), 3.4f);

            // Check-in along the front wall, the third desk is free.
            foreach (float x in new[] { -21.4f, -17.9f, -14.4f })
            {
                Box("CheckInDesk", new Vector3(x, 0.5f, -13f), new Vector3(2.2f, 1f, 0.8f), deskMat);
                Deco("CheckInTop", new Vector3(x, 1.02f, -13f), new Vector3(2.3f, 0.05f, 0.9f), 0xf4f4f0);
                Deco("CheckInStripe", new Vector3(x, 0.55f, -12.59f), new Vector3(2.2f, 0.3f, 0.03f), 0x3a78b5);
                Computer(new Vector3(x, 1.04f, -13f), 180f, true);
                Chair(new Vector3(x, 0f, -13.9f), 0f);
            }
            Box("LobbySofa", new Vector3(-25.2f, 0.25f, -7.3f), new Vector3(0.9f, 0.5f, 2.6f), partMat);
            AddSeat(new Vector3(-25.2f, 0f, -7.9f), 90f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-25.2f, 0f, -6.7f), 90f, SeatKind.Sofa, 0.05f);
            Plant(new Vector3(-25.2f, 0f, -15.2f));
        }

        private static void BuildAirportArrivals()
        {
            // People waiting for arrivals sit by the wall, forgotten luggage is on the floor.
            Box("ArrivalsSofa", new Vector3(5f, 0.25f, -5.7f), new Vector3(2.4f, 0.5f, 0.9f), partMat);
            AddSeat(new Vector3(4.4f, 0f, -5.8f), 180f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(5.6f, 0f, -5.8f), 180f, SeatKind.Sofa, 0.05f);
            Plant(new Vector3(-11.2f, 0f, -5.8f));
            Trolley(new Vector3(-10.9f, 0f, -12.6f), 90f, new System.Random(3));
            WallScreenStand(new Vector3(-7.5f, 0f, -5.6f));
        }

        /// <summary>The baggage claim screen on a stand.</summary>
        private static void WallScreenStand(Vector3 floorPos)
        {
            Box("ClaimPost", floorPos + Vector3.up * 1.1f, new Vector3(0.14f, 2.2f, 0.14f), ColorMat(Col(0x3a3f47)));
            WallScreen(floorPos + new Vector3(0f, 2.1f, -0.1f), 1.8f, 0.8f, 0x2e8b6f);
        }

        private static void BuildAirportSorting()
        {
            var rng = new System.Random(77);
            BuildTug(AirTug, 0f);
            foreach (Vector4 cart in AirCarts) BuildCart(new Vector3(cart.x, 0f, cart.z), cart.w, rng);
            BuildBaggageBelt(AirBeltFrom, AirBeltTo);

            Box("SortingShelf", new Vector3(25.5f, 0.9f, -8f), new Vector3(0.5f, 1.8f, 2.6f), partMat);
            Pallet(new Vector3(9.2f, 0f, -11.8f), 90f, 2, rng);

            // Parking marks for the tug.
            foreach (float x in new[] { -1.1f, 1.1f })
                FloorLine("TugBay", AirTug.x + x, AirTug.z, 0.1f, 3.4f);
        }

        // ---------- pranks and NPC points ----------

        private static void BuildAirportTargets(List<NpcController> passengers)
        {
            BuildBanana(AirBanana);
            BuildSaltPickup(AirSalt);
            BuildWetSignPickup(AirWetSign);
            BuildBottlePickup("Glue Pickup", AirGlue, ItemKind.Glue, 0xf2f2ea);
            BuildAirHornPickup(AirHorn);

            var gateSpots = new Vector3[AirGateX.Length];
            for (int i = 0; i < gateSpots.Length; i++) gateSpots[i] = new Vector3(AirGateX[i], 0f, 9.4f);
            BuildDeparturesBoard(AirBoard,
                new[] { "Gate A", "Gate B", "Gate C" },
                new[] { "The crowd gathers near the cafe.", "The crowd gathers in the middle of the hall.", "The crowd gathers at the far right." },
                gateSpots, passengers);

            BuildCoffeeTarget(AirCoffee);
            BuildFireAlarm(AirHalfX, AirFireAlarmZ, new Vector3(-22.5f, 0f, -10f));
            BuildMicrophone(AirMicrophone, 1.12f,
                new[] { "Unattended llama in baggage!", "Free upgrades at arrivals!", "The boss is giving away miles!" },
                new[] { "Security runs to baggage sorting.", "Security runs to baggage claim.", "Security runs to the boss's office." },
                new[] { new Vector3(18f, 0f, -11f), new Vector3(-2f, 0f, -10f), new Vector3(-20f, 0f, 9f) });

            AddVenue("Kitchen", new Vector3(-10f, 0f, 12.8f), VenueKind.Kitchen, 1.3f);
            AddVenue("Lobby", new Vector3(-18.5f, 0f, -9f), VenueKind.Lobby, 1.8f);
            AddVenue("Gate", new Vector3(AirGateX[1], 0f, 8.6f), VenueKind.Gate, 1.8f);

            AddRoutinePoint("Coffee", new Vector3(AirCoffee.x, 0f, 14.2f), RoutineKind.Coffee, "Nine dollars for a latte?!", "Need coffee...");
            AddRoutinePoint("Cooler", new Vector3(-6.5f, 0f, 12.8f), RoutineKind.Water, "They took my water at security.", "Hydration time.");
        }

        // ---------- characters ----------

        /// <summary>Returns the passengers: the departures board makes them run.</summary>
        private static List<NpcController> BuildAirportNpcs(Transform player)
        {
            NpcProfile guard = GuardProfile(false);
            NpcProfile patrolGuard = WarehouseGuardProfile();
            NpcProfile boss = AirportBossProfile();
            NpcProfile supervisor = AirportSupervisorProfile();
            NpcProfile passenger = PassengerProfile();
            NpcProfile worker = WorkerProfile();

            // The first guard walks around the hall from the start of the day.
            BuildNpc("Guard_Patrol",
                new Vector3(-22.5f, 0f, AirNorthLaneZ),
                new[]
                {
                    new Vector3(-22.5f, 0f, AirNorthLaneZ), new Vector3(22.5f, 0f, AirNorthLaneZ),
                    new Vector3(22.5f, 0f, AirSouthLaneZ), new Vector3(-22.5f, 0f, AirSouthLaneZ)
                },
                new[] { 1.5f, 1.5f, 1.5f, 1.5f },
                90f, GuardLook(), patrolGuard, player, label: "Otto - Airport security");

            // The second one dozes at security, the third at the far gate. The first prank or engine noise
            // wakes them.
            BuildNpc("Guard_Lobby",
                new Vector3(-18f, 0f, -7.4f),
                new[]
                {
                    new Vector3(-18f, 0f, -7.4f), new Vector3(-14f, 0f, -10.6f),
                    new Vector3(-22f, 0f, -10.6f), new Vector3(-20.4f, 0f, -1.5f)
                },
                new[] { 1.5f, 1.5f, 1f, 2f },
                180f, GuardLook(), guard, player, label: "Bruno - Checkpoint");
            BuildNpc("Guard",
                new Vector3(24.6f, 0f, 9f),
                new[]
                {
                    new Vector3(24.6f, 0f, 9f), new Vector3(24f, 0f, -2f),
                    new Vector3(17f, 0f, -2f), new Vector3(16.5f, 0f, 8.6f)
                },
                new[] { 1.5f, 1f, 1f, 2f },
                225f, GuardLook(), guard, player, label: "Greta - Gate security");

            // The boss: office, the whole hall, the Gate B desk, coffee and back. Most of the way is in the
            // open.
            BuildNpc("Boss",
                new Vector3(-20f, 0f, 9.4f),
                new[]
                {
                    new Vector3(-20f, 0f, 9.4f), new Vector3(-20f, 0f, 4f), new Vector3(9.5f, 0f, 4f),
                    new Vector3(AirGateX[1], 0f, 12.8f), new Vector3(9.5f, 0f, 4f), new Vector3(-3f, 0f, -2.8f),
                    new Vector3(-10f, 0f, 4f), new Vector3(AirCoffee.x, 0f, 14.2f), new Vector3(-10f, 0f, 4f), new Vector3(-20f, 0f, 4f)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 3f, 0.3f, 4f, 0.3f, 0.3f },
                180f, BossLook(), boss, player, label: "Mr. Layover - BOSS");

            // The terminal supervisor scolds but does not catch.
            BuildNpc("Supervisor",
                new Vector3(-10.5f, 0f, -2f),
                new[] { new Vector3(-10.5f, 0f, -2f), new Vector3(3.5f, 0f, 3f), new Vector3(3.5f, 0f, -2.4f) },
                new[] { 4f, 3f, 3f },
                0f, SecretaryLook(), supervisor, player, label: "Ms. Stamp - Terminal manager");

            // Staff: check-in, the Gate B desk, the sorter.
            BuildNpc("Worker1", new Vector3(-21.4f, 0f, -13.9f), new[] { new Vector3(-21.4f, 0f, -13.9f) }, new[] { 1000000f }, 0f,
                WorkerLook(0), worker, player, seated: true, label: "Nadia - Check-in");
            BuildNpc("Worker2", new Vector3(-17.9f, 0f, -13.9f), new[] { new Vector3(-17.9f, 0f, -13.9f) }, new[] { 1000000f }, 0f,
                WorkerLook(3), worker, player, seated: true, label: "Colin - Check-in");
            StandingWorker("Worker3", new Vector3(AirGateX[1], 0f, 15f), 180f, 1, "Faye - Gate agent", worker, player);
            StandingWorker("Worker4", new Vector3(13f, 0f, -12.9f), 180f, 6, "Mack - Baggage handler", worker, player);

            // Passengers: six wait at the gates, two wander around the hall.
            var passengers = new List<NpcController>();
            string[] names = { "Susan - Gate A", "Greg - Gate A", "Lin - Gate B", "Pablo - Gate B", "Mrs. Birch - Gate C", "Tariq - Gate C" };
            for (int i = 0; i < names.Length; i++)
            {
                var seat = new Vector3(AirGateX[i / 2] + (i % 2 == 0 ? -2.75f : 1.9f), 0f, AirGateSeatZ);
                Transform t = BuildNpc("Passenger" + (i + 1), seat, new[] { seat }, new[] { 1000000f }, 0f,
                    PassengerLook(i), passenger, player, seated: true, label: names[i]);
                passengers.Add(t.GetComponent<NpcController>());
            }

            Transform lost = BuildNpc("Passenger7",
                new Vector3(-8f, 0f, -1.8f),
                new[] { new Vector3(-8f, 0f, -1.8f), new Vector3(17f, 0f, -1.8f), new Vector3(17f, 0f, 4f), new Vector3(3.6f, 0f, 7.6f) },
                new[] { 3f, 3f, 2f, 5f },
                90f, PassengerLook(6), passenger, player, label: "Walter - Lost tourist");
            Transform late = BuildNpc("Passenger8",
                new Vector3(-4f, 0f, -9f),
                new[] { new Vector3(-4f, 0f, -9f), new Vector3(-2f, 0f, -2.6f), new Vector3(-10f, 0f, 2.8f), new Vector3(-2f, 0f, -2.6f) },
                new[] { 6f, 0.3f, 4f, 0.3f },
                0f, PassengerLook(7), passenger, player, speed: 2.3f, label: "Zoe - Late for a flight");
            passengers.Add(lost.GetComponent<NpcController>());
            passengers.Add(late.GetComponent<NpcController>());
            return passengers;
        }

        /// <summary>Passengers wear bright holiday clothes so that they are not confused with the staff.</summary>
        private static HumanoidLook PassengerLook(int i)
        {
            Color[] shirts = { Col(0xff7f6b), Col(0x3fb8af), Col(0xffd166), Col(0x7d5fff), Col(0x6bcb77), Col(0xff9ff3), Col(0xf8f1e5), Col(0xe84a5f) };
            Color[] pants = { Col(0xd8c3a5), Col(0x3d5a80), Col(0x8d6e63), Col(0x4a4e69) };
            HeadType[] heads = { HeadType.Round, HeadType.Long, HeadType.Heart, HeadType.Broad, HeadType.Oval, HeadType.Gaunt, HeadType.Heavy, HeadType.Oval };
            bool female = i % 2 == 0;
            return new HumanoidLook
            {
                shirt = shirts[i % shirts.Length], pants = pants[i % pants.Length], accent = shirts[(i + 3) % shirts.Length],
                skin = Skins[(i * 3 + 1) % Skins.Length], hair = Hairs[(i + 1) % Hairs.Length], eyes = EyeColors[i % EyeColors.Length],
                female = female, cap = i == 1 || i == 6, glasses = i == 6 || i == 4, build = 0.94f + 0.07f * (i % 4), belly = i == 6 ? 0.8f : 0f,
                height = (female ? 0.94f : 1f) + 0.02f * (i % 3), face = 41 + i, head = heads[i % heads.Length],
                hairStyle = female ? (i % 4 == 0 ? 3 : 4) : 1, beard = i == 3
            };
        }

        // ---------- level data ----------

        private static NpcProfile AirportBossProfile()
        {
            NpcProfile p = Profile("AirportBoss");
            p.role = NpcRole.Boss;
            p.speed = 1.7f;
            p.canSeePlayer = true;
            p.viewDistance = 5f;
            p.viewAngle = 60f;
            p.slipStockDelta = -12f;
            p.slipLabel = "BOSS SLIPPED!";
            p.scoldsInsteadOfCatching = true;
            p.scoldPhrases = new[]
            {
                "Who gave you a driving licence?!", "No running in my terminal!", "Passengers pay to wait here!", "Back to baggage, intern!"
            };
            p.chatterPhrases = new[] { "On time? Who promised that?", "Charge them for the carry-on!", "Smile, we are only four hours late." };
            Save(p);
            return p;
        }

        private static NpcProfile AirportSupervisorProfile()
        {
            NpcProfile p = Profile("AirportSupervisor");
            p.role = NpcRole.Secretary;
            p.speed = 1.8f;
            p.canSeePlayer = true;
            p.viewDistance = 6f;
            p.viewAngle = 65f;
            p.scanAngle = 45f;
            p.scanSpeed = 1.1f;
            p.slipStockDelta = -2f;
            p.slipLabel = "MANAGER DOWN!";
            p.scoldsInsteadOfCatching = true;
            p.scoldPhrases = new[] { "Boarding pass, please!", "Is that bag yours?", "That tug is not a toy!", "Liquids in the plastic bag!" };
            p.chatterPhrases = new[] { "Final call. Again.", "Your delay is important to us.", "Seats upright, people." };
            Save(p);
            return p;
        }

        /// <summary>A passenger: sits or wanders, does not notice the player, and a fall costs little.</summary>
        private static NpcProfile PassengerProfile()
        {
            NpcProfile p = Profile("Passenger");
            p.role = NpcRole.Runner;
            p.speed = 1.6f;
            p.canSeePlayer = false;
            p.slipStockDelta = -1.5f;
            p.slipLabel = "PASSENGER DOWN!";
            p.routine = NpcRoutineKind.None;
            p.scoldPhrases = new string[0];
            p.chatterPhrases = new[]
            {
                "Is this the line?", "My flight was yesterday.", "Do you work here?", "Delayed again...",
                "I paid extra for this seat.", "Have you seen a green suitcase?"
            };
            Save(p);
            return p;
        }

        private static List<PrankDefinition> AirportPranks(params PrankDefinition[] shared)
        {
            var pranks = new List<PrankDefinition>
            {
                Prank(PrankIds.Tug, "Road Rage",
                    "With no item selected, tap the baggage tug to get in. Drag a finger to drive and hit people at speed: three in a row is a strike. After your first prank guards hear the engine and catch you if they see you.",
                    new Color(1f, 0.65f, 0.2f)),
                Prank(PrankIds.Carts, "Runaway Carts",
                    "Back the tug up to a baggage cart, or drive close past its tow bar, and it hooks on, up to three. Speed up towards a crowd, press UNHOOK and turn away: the carts keep rolling.",
                    new Color(0.5f, 0.8f, 1f)),
                Prank(PrankIds.Luggage, "Bag Bowling",
                    "Ram a mountain of suitcases at full speed, or roll a cart into it. The bags fly forward and knock down everyone behind it.",
                    new Color(1f, 0.5f, 0.6f)),
                Prank(PrankIds.GateSwap, "Gate Change",
                    "With no item selected, tap the departures board and pick a gate. All passengers run there and stand in neat rows, like pins. The boss comes to check the board.",
                    new Color(1f, 0.85f, 0.35f)),
                AirportPrank(PrankIds.Banana, "Banana Peel",
                    "Take the banana from the cafe counter and place it in the hall where the boss walks between his office, Gate B and the cafe.",
                    new Color(1f, 0.85f, 0.25f)),
                AirportPrank(PrankIds.WetFloor, "Wet Floor",
                    "Take the Wet Floor sign from the baggage claim, select it and place it on a walkway. It catches two victims.",
                    new Color(0.4f, 0.75f, 1f)),
                AirportPrank(PrankIds.SaltCoffee, "Salty Coffee",
                    "Take the salt from the cafe table, select it and tap the coffee machine. The boss stops here on every round.",
                    new Color(0.95f, 0.6f, 0.35f)),
                AirportPrank(PrankIds.Glue, "Glued to the Job",
                    "Take the label glue from the free check-in desk, select it and tap the boss's chair while it is free. He walks slowly for a while: an easy target for the tug.",
                    new Color(0.95f, 0.95f, 0.8f)),
                AirportPrank(PrankIds.FireAlarm, "Fire Alarm",
                    "With no item selected, tap the red button on the right wall of the hall. Everyone runs to the exit, but all three guards come to the button.",
                    new Color(1f, 0.45f, 0.4f)),
                AirportPrank(PrankIds.Announcement, "Silly Announcement",
                    "With no item selected, tap the microphone on the Gate A desk and pick an announcement. All the guards run there and stay for a while. Then the hall is yours.",
                    new Color(0.55f, 0.8f, 1f))
            };
            pranks.AddRange(shared);
            return pranks;
        }

        private static PrankDefinition AirportPrank(string id, string title, string hint, Color accent)
        {
            PrankDefinition d = Prank(id + "_airport", title, hint, accent);
            d.id = id; // the same progress as in other levels
            Save(d);
            return d;
        }

        private static OfficePlan AirportPlan()
        {
            OfficePlan p = EnsureAsset<OfficePlan>("Assets/_Project/Data/Plans", "Plan_airport");
            p.boundsMin = new Vector2(-AirHalfX, -AirHalfZ);
            p.boundsMax = new Vector2(AirHalfX, AirHalfZ);
            p.rooms = new List<PlanRoom>
            {
                PRoom("BOSS", -20.5f, 11.5f, 11f, 9f, new Color(0.55f, 0.38f, 0.65f, 0.55f)),
                PRoom("CAFE", -10f, 11.5f, 10f, 9f, new Color(0.7f, 0.58f, 0.38f, 0.55f)),
                PRoom("GATE A", AirGateX[0], 11.5f, 10.2f, 9f, new Color(0.25f, 0.55f, 0.45f, 0.55f)),
                PRoom("GATE B", AirGateX[1], 11.5f, 10.2f, 9f, new Color(0.7f, 0.48f, 0.25f, 0.55f)),
                PRoom("GATE C", AirGateX[2], 11.5f, 10.2f, 9f, new Color(0.5f, 0.38f, 0.7f, 0.55f)),
                PRoom("TERMINAL HALL", 0f, 1f, 52f, 12f, new Color(0.45f, 0.5f, 0.62f, 0.45f)),
                PRoom("LOBBY", -19f, -10.5f, 14f, 11f, new Color(0.65f, 0.52f, 0.42f, 0.55f)),
                PRoom("BAGGAGE CLAIM", -2f, -10.5f, 20f, 11f, new Color(0.4f, 0.5f, 0.65f, 0.55f)),
                PRoom("SORTING", 17f, -10.5f, 18f, 11f, new Color(0.5f, 0.52f, 0.5f, 0.55f))
            };
            p.markers = new List<PlanMarker>
            {
                PMark(PlanMarkerKind.Exit, "Main entrance", AirExit.x, AirExit.z,
                    "The exit. You can walk out or drive out on the tug. A guard dozes at the checkpoint until the first prank."),
                PMark(PlanMarkerKind.Target, "Baggage tug", AirTug.x, AirTug.z,
                    "Next to your starting point. Tap it to drive. After your first prank guards nearby hear the engine and come to check."),
                PMark(PlanMarkerKind.Target, "Baggage carts", AirCarts[1].x, AirCarts[1].z,
                    "One is right behind the tug, one is here and one is in the baggage claim. Back the tug up to a cart or pass close to its tow bar to hook it on. Unhook at speed and the carts roll on by themselves."),
                PMark(PlanMarkerKind.Target, "Baggage belt", 22.2f, AirBeltZ,
                    "Tap it to ride among the suitcases to the baggage claim. Nobody can see you there."),
                PMark(PlanMarkerKind.Target, "Departures board", AirBoard.x, AirBoard.z,
                    "Tap it with no item selected and choose a gate. All passengers run there, and the boss comes to the board."),
                PMark(PlanMarkerKind.Target, "Luggage mountain", AirPiles[1].x, AirPiles[1].z,
                    "There are three in the hall. Good cover on foot, and a good target on the tug."),
                PMark(PlanMarkerKind.Item, "Banana", AirBanana.x, AirBanana.z,
                    "On the cafe counter. The boss crosses the whole hall on his round."),
                PMark(PlanMarkerKind.Item, "Salt shaker", AirSalt.x, AirSalt.z,
                    "On the cafe table, close to the coffee machine."),
                PMark(PlanMarkerKind.Item, "Wet Floor sign", AirWetSign.x, AirWetSign.z,
                    "In the corner of the baggage claim. Catches two people."),
                PMark(PlanMarkerKind.Item, "Label glue", AirGlue.x, AirGlue.z,
                    "On the free check-in desk. Use it on the chair in the boss's office."),
                PMark(PlanMarkerKind.Item, "Air horn", AirHorn.x, AirHorn.z,
                    "On the shelf in sorting, where you start. Hide it under any free seat."),
                PMark(PlanMarkerKind.Target, "Coffee machine", AirCoffee.x, AirCoffee.z,
                    "Select the salt shaker and tap the machine. The boss drinks here too."),
                PMark(PlanMarkerKind.Target, "Microphone", AirMicrophone.x, AirMicrophone.z,
                    "On the Gate A desk. Tap it with no item selected and choose where to send all the guards."),
                PMark(PlanMarkerKind.Target, "Fire alarm", AirHalfX - 0.5f, AirFireAlarmZ,
                    "Everyone runs to the exit, but the guards come to the button.")
            };
            p.routes = new List<PlanRoute>
            {
                PRoute("Guard patrol (from the start)", new Color(1f, 0.4f, 0.4f), true,
                    -22.5f, AirNorthLaneZ, 22.5f, AirNorthLaneZ, 22.5f, AirSouthLaneZ, -22.5f, AirSouthLaneZ),
                PRoute("Boss route", new Color(0.8f, 0.55f, 1f), true,
                    -20f, 9.4f, -20f, 4f, 9.5f, 4f, AirGateX[1], 12.8f, 9.5f, 4f, -3f, -2.8f, -10f, 4f, AirCoffee.x, 14.2f, -10f, 4f, -20f, 4f)
            };
            EditorUtility.SetDirty(p);
            return p;
        }
    }
}
