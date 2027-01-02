using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using CorporateMeltdown.Core;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.EditorTools
{
    /// <summary>
    /// The "Big Box Logistics" level: a 44x30.4 warehouse. At the top the boss's office, a break room and
    /// packing with a conveyor, in the middle three rows of racks, at the bottom the lobby, accounting and
    /// forklift charging, on the right the loading area. Racks block the guards' view. One guard patrols the
    /// perimeter from the very start, the second wakes up after the first prank, and a forklift drives through
    /// the inner aisles. Another forklift is charging: the player can drive it.
    /// </summary>
    public static partial class IsoOfficeBuilder
    {
        private const string WarehousePath = "Assets/_Project/Scenes/Warehouse.unity";

        private const float WhHalfX = 22f;
        private const float WhHalfZ = 14f;      // back wall
        private const float WhFrontZ = -16.4f;  // front wall

        private const float WhRoomsZ = 5f;     // door line of the top rooms
        private const float WhLowerZ = -10.9f; // line of the bottom rooms
        private const float WhCorridorZ = 3.5f;
        private const float WhAisleNorthZ = -0.83f;
        private const float WhAisleSouthZ = -5.08f;
        private const float WhLowerAisleZ = -9.3f;

        // Racks: three rows of three. There are 3.15 m between rows, so a forklift with a pallet can turn;
        // cross aisles are 2.6 m.
        private const float WhRackLength = 6.4f;
        private static readonly float[] WhRackX = { -15.5f, -6.5f, 2.5f };
        private static readonly float[] WhRackZ = { 1.3f, -2.95f, -7.2f };

        private static readonly Vector3 WhExit = new Vector3(-20.8f, 0f, -12.4f);
        private static readonly Vector3 WhStackCorridor = new Vector3(7.5f, 0f, WhRackZ[0]);
        private static readonly Vector3 WhStackAisle = new Vector3(7.5f, 0f, WhRackZ[1]);
        private static readonly Vector3 WhConveyorPanel = new Vector3(15.6f, 0f, 8.5f);
        private static readonly Vector3 WhFireAlarm = new Vector3(21.5f, 1.2f, 6.5f);
        private static readonly Vector3 WhCoffee = new Vector3(-10.2f, 0f, 13.3f);
        private static readonly Vector3 WhBanana = new Vector3(-7f, 1.15f, 13.3f);
        private static readonly Vector3 WhWetSign = new Vector3(11.8f, 0.7f, -15f);
        private static readonly Vector3 WhForklift = new Vector3(6.2f, 0f, -14f);

        // Pallets for the forks: the first one is next to the forklift, the rest are in the loading area.
        private static readonly Vector3[] WhCargo =
        {
            new Vector3(9.4f, 0f, -12.6f), new Vector3(21f, 0f, -3f), new Vector3(20.8f, 0f, -15.5f), new Vector3(16.8f, 0f, -15.6f)
        };

        [MenuItem("CorporateMeltdown/Scenes/Build Warehouse Scene")]
        public static void BuildWarehouse()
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
            root = new GameObject("Warehouse").transform;

            BuildWarehouseShell();
            BuildWarehouseHall();
            BuildWarehouseBossOffice();
            BuildWarehouseBreakRoom();
            BuildWarehousePacking();
            BuildWarehouseLowerRooms();
            BuildWarehouseDock();
            BuildWarehouseTargets();
            BuildEntrance(-WhHalfX, WhExit.z);

            Transform exit = BuildExit(WhExit);
            Transform player = BuildPlayer(new Vector3(19.8f, 0f, -6.2f));
            BuildWarehouseNpcs(player);
            BuildCameraAndLight(player, WhHalfX, -WhFrontZ);
            BuildSystems(player, exit);
            StaticCombiner.Combine(root);

            EditorSceneManager.SaveScene(scene, WarehousePath);
            SetBuildOrder();
            AssetDatabase.SaveAssets();
            Debug.Log("Warehouse built: " + WarehousePath);
        }

        // ---------- walls and floor ----------

        private static void BuildWarehouseShell()
        {
            Box("Floor", new Vector3(0f, -0.05f, (WhHalfZ + WhFrontZ) * 0.5f), new Vector3(WhHalfX * 2f, 0.1f, WhHalfZ - WhFrontZ), floorMat);
            Rug("Rug_Boss", -17.5f, 9.5f, 8.8f, 8.8f, rugBoss);
            Rug("Rug_Break", -8f, 9.5f, 9.8f, 8.8f, rugBreak);
            Rug("Rug_Packing", 9.5f, 9.5f, 24.8f, 8.8f, rugCopy);
            Rug("Rug_Lobby", -17.5f, -13.65f, 8.8f, 5.3f, rugLobby);
            Rug("Rug_Inventory", -6f, -13.65f, 13.8f, 5.3f, rugConf);

            // Outer walls: the back ones (z=14, x=22) are high, the front ones are low; the entrance is on the
            // left, into the lobby.
            Wall("OuterBack_Z", -WhHalfX, WhHalfZ, WhHalfX, WhHalfZ, Tall, wallMat);
            Wall("OuterBack_X", WhHalfX, WhFrontZ, WhHalfX, WhHalfZ, Tall, wallMat);
            Wall("OuterFront_Z", -WhHalfX, WhFrontZ, WhHalfX, WhFrontZ, Low, lowMat);
            Wall("OuterFront_X_A", -WhHalfX, WhFrontZ, -WhHalfX, WhExit.z - 1.2f, Low, lowMat);
            Wall("OuterFront_X_B", -WhHalfX, WhExit.z + 1.2f, -WhHalfX, WhHalfZ, Low, lowMat);

            // Top row: the boss's glass office and the break room. Packing is open to the hall.
            WallX("Boss_Front", WhRoomsZ, -WhHalfX, -13f, new[] { -17.5f }, Tall, glassMat);
            Wall("Boss_Side", -13f, WhRoomsZ, -13f, WhHalfZ, Tall, glassMat);
            WallX("Break_Front", WhRoomsZ, -13f, -3f, new[] { -8f }, Divider, lowMat);
            Wall("Break_Side", -3f, WhRoomsZ, -3f, WhHalfZ, Divider, lowMat);

            // Bottom row: accounting. The lobby and charging are open.
            WallX("Inventory_Front", WhLowerZ, -13f, 1f, new[] { -6f }, Divider, lowMat);
            Wall("Lobby_Side", -13f, WhFrontZ, -13f, WhLowerZ, Divider, lowMat);
            Wall("Inventory_Side", 1f, WhFrontZ, 1f, WhLowerZ, Divider, lowMat);
        }

        // ---------- hall with racks ----------

        private static void BuildWarehouseHall()
        {
            var rng = new System.Random(21);

            // Every second rack has a pallet on the top level that the forks can take from either side.
            for (int row = 0; row < WhRackZ.Length; row++)
            {
                for (int i = 0; i < WhRackX.Length; i++)
                {
                    var pos = new Vector3(WhRackX[i], 0f, WhRackZ[row]);
                    bool withCargo = (row + i) % 2 == 1;
                    Collider rack = PalletRack(pos, WhRackLength, rng, withCargo);
                    if (withCargo) BuildCargoPallet(pos + Vector3.up * RackShelfTop, 0f, rng, rack);
                }
            }

            // Floor marking: the corridor along the rooms and the lanes where the forklift drives.
            FloorLine("Lane_Corridor", -1f, 4.85f, 41f, 0.1f);
            foreach (float z in new[] { WhAisleNorthZ, WhAisleSouthZ })
                foreach (float side in new[] { -1.2f, 1.2f })
                    FloorLine("Lane_Forklift", -2f, z + side, 33f, 0.08f);
        }

        // ---------- rooms ----------

        private static void BuildWarehouseBossOffice()
        {
            Box("BossDesk", new Vector3(-17.5f, 0.4f, 9.4f), new Vector3(3f, 0.8f, 1.4f), deskMat);
            Computer(new Vector3(-17.5f, 0.8f, 9.4f), 0f, true);
            DeskClutter(new Vector3(-18f, 0.8f, 9.4f), 31);
            BuildBossChair(new Vector3(-17.5f, 0f, 10.5f), 180f);
            Box("BossShelf", new Vector3(-17.5f, 1f, 13.6f), new Vector3(4f, 2f, 0.6f), deskMat);
            Box("BossSofa", new Vector3(-21.2f, 0.25f, 8.6f), new Vector3(0.9f, 0.5f, 2.4f), partMat);
            AddSeat(new Vector3(-21.2f, 0f, 8f), 90f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-21.2f, 0f, 9.2f), 90f, SeatKind.Sofa, 0.05f);
            Plant(new Vector3(-21.2f, 0f, 13.2f));
            Plant(new Vector3(-13.8f, 0f, 13.2f));

            // Shipping chart on the back wall.
            Deco("ShippingBoard", new Vector3(-20.6f, 1.75f, 13.87f), new Vector3(1.8f, 1.1f, 0.06f), 0xf4f4ef);
            int[] bars = { 0x4f8fd9, 0xf0ad4e, 0xd9534f };
            for (int i = 0; i < bars.Length; i++)
                Deco("ShippingBar", new Vector3(-21f + i * 0.4f, 1.5f + i * 0.12f, 13.83f), new Vector3(0.24f, 0.4f + i * 0.24f, 0.04f), bars[i]);
        }

        private static void BuildWarehouseBreakRoom()
        {
            Box("KitchenCounter", new Vector3(-8f, 0.5f, 13.3f), new Vector3(6f, 1f, 0.8f), deskMat);
            Deco("CounterTop", new Vector3(-8f, 1.02f, 13.3f), new Vector3(6.1f, 0.04f, 0.9f), 0x30343a);
            Box("Fridge", new Vector3(-3.7f, 0.9f, 13.2f), new Vector3(0.9f, 1.8f, 0.9f), wallMat);
            Box("VendingMachine", new Vector3(-12.2f, 1f, 13.3f), new Vector3(1f, 2f, 0.9f), partMat);

            foreach (Vector3 table in new[] { new Vector3(-10.9f, 0f, 8.2f), new Vector3(-5.1f, 0f, 8.2f) })
            {
                Cylinder("RoundTable", table, 0.8f, 0.8f, deskMat);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                    ChairFacing(table + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 1.3f, table);
                }
            }
            Cylinder("WaterCooler", new Vector3(-3.6f, 0f, 10.6f), 0.3f, 1.1f, coolerMat);
        }

        private static void BuildWarehousePacking()
        {
            // Packing tables behind the conveyor, the fourth one is free.
            foreach (float x in new[] { 2f, 6.5f, 11f, 15.5f })
            {
                Box("PackingDesk", new Vector3(x, 0.375f, 11.6f), new Vector3(1.8f, 0.75f, 0.9f), deskMat);
                Computer(new Vector3(x, 0.75f, 11.6f), 0f, true);
                Chair(new Vector3(x, 0f, 12.4f), 180f);
            }

            // Rolls of packing paper by the back wall.
            int[] rolls = { 0xb98b5b, 0xe8dcc0, 0x9b7b5a };
            for (int i = 0; i < rolls.Length; i++)
                Cylinder("PaperRoll", new Vector3(19.2f + i * 0.7f, 0f, 13.4f), 0.28f, 1.1f, ColorMat(Col(rolls[i])));

            Box("PackingShelf", new Vector3(-1.6f, 0.9f, 13.6f), new Vector3(2.2f, 1.8f, 0.5f), partMat);
        }

        private static void BuildWarehouseLowerRooms()
        {
            // Lobby.
            Box("LobbySofa", new Vector3(-16.5f, 0.25f, -15.7f), new Vector3(3f, 0.5f, 0.9f), partMat);
            AddSeat(new Vector3(-17.2f, 0f, -15.6f), 0f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-15.8f, 0f, -15.6f), 0f, SeatKind.Sofa, 0.05f);
            Plant(new Vector3(-21.2f, 0f, -15.6f));
            Plant(new Vector3(-13.8f, 0f, -15.6f));

            // Accounting.
            foreach (float x in new[] { -11.2f, -7.8f, -4.4f, -1f })
            {
                Box("InventoryDesk", new Vector3(x, 0.375f, -14.9f), new Vector3(1.8f, 0.75f, 0.9f), deskMat);
                Computer(new Vector3(x, 0.75f, -14.9f), 0f, true);
                DeskClutter(new Vector3(x, 0.75f, -14.9f), (int)(x * 10f) + 200);
                Chair(new Vector3(x, 0f, -14.1f), 180f);
            }

            // Charging: two forklifts (the right one can be driven), charging cabinets, a cart and the
            // janitor's corner.
            BuildPlayerForklift(WhForklift, 0f);
            foreach (float x in new[] { 3.4f, WhForklift.x })
            {
                if (x < WhForklift.x)
                {
                    Transform parked = Group("ParkedForklift", new Vector3(x, 0f, WhForklift.z), 0f);
                    ForkliftModel(parked, false);
                    var col = parked.gameObject.AddComponent<BoxCollider>();
                    col.center = new Vector3(0f, 1f, 0.2f);
                    col.size = new Vector3(1.1f, 2f, 2.6f);
                }

                Box("Charger", new Vector3(x, 0.6f, -15.9f), new Vector3(0.7f, 1.2f, 0.5f), ColorMat(Col(0x3a3f47)));
                Deco("ChargerLight", new Vector3(x, 1.24f, -15.9f), new Vector3(0.3f, 0.08f, 0.2f), 0x2ecc71);
                FloorLine("ChargeBay", x - 1.3f, -13.8f, 0.1f, 4.4f);
            }
            FloorLine("ChargeBay", 7.5f, -13.8f, 0.1f, 4.4f);
            Trolley(new Vector3(9.6f, 0f, -15.6f), 0f, new System.Random(5));
        }

        private static void BuildWarehouseDock()
        {
            var rng = new System.Random(9);

            DockGate(-10.5f, false);
            DockGate(-5.5f, true); // open: the player came in from here
            DockGate(-0.5f, false);

            // Pallets by the wall between the gates and in the corners, the aisles stay free.
            Pallet(new Vector3(21f, 0f, -8f), 90f, 3, rng);
            Pallet(new Vector3(21f, 0f, 2.4f), 90f, 3, rng);
            for (int i = 0; i < WhCargo.Length; i++) BuildCargoPallet(WhCargo[i], i == 1 ? 90f : 0f, rng);

            FloorLine("DockEdge", 13.2f, -5.7f, 0.12f, 20.8f);
        }

        // ---------- pranks and NPC points ----------

        private static void BuildWarehouseTargets()
        {
            BuildBanana(WhBanana);
            BuildWetSignPickup(WhWetSign);

            LooseStack(WhStackCorridor, new Vector3(WhStackCorridor.x, 0f, WhCorridorZ), new System.Random(3));
            LooseStack(WhStackAisle, new Vector3(WhStackAisle.x, 0f, WhAisleNorthZ), new System.Random(4));
            BuildConveyor(new Vector3(0f, 0f, 8.5f), new Vector3(14f, 0f, 8.5f));

            BuildBottlePickup("Glue Pickup", WhGlue, ItemKind.Glue, 0xf2f2ea);
            BuildAirHornPickup(WhHorn);
            BuildLabelDesk(WhLabelDesk, new Vector3(-2f, 0f, WhCorridorZ));
            Box("IntercomPost", WhIntercom + Vector3.up * 0.5f, new Vector3(0.3f, 1f, 0.3f), ColorMat(Col(0x555a62)));
            BuildMicrophone(WhIntercom, 1f,
                new[] { "Raccoon in packing!", "The truck is rolling away!", "Stapler thief at the boss's!" },
                new[] { "Security runs to the top right corner.", "Security runs to the loading dock.", "Security runs to the boss's office." },
                new[] { new Vector3(18f, 0f, 10f), new Vector3(17f, 0f, -9f), new Vector3(-17.5f, 0f, 6.8f) });

            // Coffee machine: the player brings the salt from the apartment.
            BuildCoffeeTarget(WhCoffee);
            // Fire alarm button on the right wall by packing.
            BuildFireAlarm(WhHalfX, WhFireAlarm.z, new Vector3(-19.4f, 0f, -13.4f));

            AddVenue("Kitchen", new Vector3(-8f, 0f, 10.7f), VenueKind.Kitchen, 1.5f);
            AddVenue("Lobby", new Vector3(-17.5f, 0f, -13f), VenueKind.Lobby, 1.7f);
            AddVenue("LoadingDock", new Vector3(17.2f, 0f, -9.6f), VenueKind.LoadingDock, 1.8f);

            AddRoutinePoint("Coffee", new Vector3(WhCoffee.x, 0f, 12.2f), RoutineKind.Coffee, "Need coffee...", "Night shift fuel.");
            AddRoutinePoint("Cooler", new Vector3(-4.5f, 0f, 10.6f), RoutineKind.Water, "Hydration time.", "Lifting makes me thirsty.");
        }

        // ---------- characters ----------

        private static void BuildWarehouseNpcs(Transform player)
        {
            NpcProfile guard = GuardProfile(false);
            NpcProfile patrolGuard = WarehouseGuardProfile();
            NpcProfile boss = WarehouseBossProfile();
            NpcProfile worker = WorkerProfile();
            NpcProfile runner = RunnerProfile();
            NpcProfile driver = ForkliftDriverProfile();

            // The first guard is awake from the very start: walks around the racks along the perimeter.
            BuildNpc("Guard_Patrol",
                new Vector3(-20.5f, 0f, WhCorridorZ),
                new[]
                {
                    new Vector3(-20.5f, 0f, WhCorridorZ), new Vector3(10f, 0f, WhCorridorZ),
                    new Vector3(10f, 0f, WhLowerAisleZ), new Vector3(-20.5f, 0f, WhLowerAisleZ)
                },
                new[] { 1.5f, 1.5f, 1.5f, 1.5f },
                90f, GuardLook(), patrolGuard, player, label: "Vera - Security");

            // The second one dozes at the gates and patrols the loading area after the first prank.
            BuildNpc("Guard",
                new Vector3(19f, 0f, 3.4f),
                new[]
                {
                    new Vector3(19f, 0f, 3.4f), new Vector3(19f, 0f, -14f),
                    new Vector3(14.6f, 0f, -14f), new Vector3(14.6f, 0f, 3.4f)
                },
                new[] { 1.5f, 1.5f, 1.5f, 1.5f },
                270f, GuardLook(), guard, player, label: "Rocco - Security");

            // The boss: office, the whole top corridor, conveyor console, coffee and back.
            BuildNpc("Boss",
                new Vector3(-17.5f, 0f, 7.3f),
                new[]
                {
                    new Vector3(-17.5f, 0f, 7.3f), new Vector3(-17.5f, 0f, WhCorridorZ),
                    new Vector3(14.5f, 0f, WhCorridorZ), new Vector3(15.6f, 0f, 6.9f),
                    new Vector3(14.5f, 0f, WhCorridorZ), new Vector3(-8f, 0f, WhCorridorZ),
                    new Vector3(WhCoffee.x, 0f, 12.2f), new Vector3(-8f, 0f, WhCorridorZ),
                    new Vector3(-17.5f, 0f, WhCorridorZ)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, BossLook(), boss, player, label: "Mr. Crane - BOSS");

            // Packers and accountants at their desks (do not notice the player).
            Vector3[] seats =
            {
                new Vector3(2f, 0f, 12.4f), new Vector3(6.5f, 0f, 12.4f), new Vector3(11f, 0f, 12.4f),
                new Vector3(-11.2f, 0f, -14.1f), new Vector3(-4.4f, 0f, -14.1f)
            };
            string[] labels =
            {
                "Stan - Packer", "Rita - Packer", "Oleh - Packer", "Paula - Inventory", "Victor - Inventory"
            };
            for (int i = 0; i < seats.Length; i++)
                BuildNpc("Worker" + (i + 1), seats[i], new[] { seats[i] }, new[] { 1000000f }, 180f,
                    WorkerLook(i), worker, player, seated: true, label: labels[i]);

            // The picker carries orders from the bottom aisle to packing.
            BuildNpc("Runner_Picker",
                new Vector3(4f, 0f, 6.6f),
                new[]
                {
                    new Vector3(4f, 0f, 6.6f), new Vector3(11.5f, 0f, 2f), new Vector3(11.5f, 0f, WhLowerAisleZ),
                    new Vector3(-8f, 0f, WhLowerAisleZ), new Vector3(11.5f, 0f, WhLowerAisleZ), new Vector3(11.5f, 0f, 2f)
                },
                new[] { 4f, 0.2f, 0.2f, 3f, 0.2f, 0.2f },
                180f, RunnerLook(0), runner, player, label: "Tom - Picker");

            // The receiving clerk walks between the gates and the break room.
            BuildNpc("Runner_Receiver",
                new Vector3(16.5f, 0f, -8f),
                new[]
                {
                    new Vector3(16.5f, 0f, -8f), new Vector3(12f, 0f, WhCorridorZ), new Vector3(-8f, 0f, WhCorridorZ),
                    new Vector3(-6.5f, 0f, 11.8f), new Vector3(-8f, 0f, WhCorridorZ), new Vector3(12f, 0f, WhCorridorZ)
                },
                new[] { 4f, 0.2f, 0.2f, 4f, 0.2f, 0.2f },
                0f, RunnerLook(1), runner, player, label: "Lena - Receiving");

            // Forklift: there along the top aisle between the racks, back along the bottom one.
            BuildForkliftNpc(
                new Vector3(17.2f, 0f, WhAisleNorthZ),
                new[]
                {
                    new Vector3(17.2f, 0f, WhAisleNorthZ), new Vector3(-20.5f, 0f, WhAisleNorthZ),
                    new Vector3(-20.5f, 0f, WhAisleSouthZ), new Vector3(17.2f, 0f, WhAisleSouthZ)
                },
                new[] { 3f, 0.1f, 0.1f, 2f },
                270f, driver, player);
        }

        // ---------- level data ----------

        /// <summary>
        /// Warehouse guard: awake from the start of the day and sees slightly further than usual.
        /// </summary>
        private static NpcProfile WarehouseGuardProfile()
        {
            NpcProfile p = Profile("WarehouseGuard");
            p.role = NpcRole.Guard;
            p.speed = 2f;
            p.canSeePlayer = true;
            p.viewDistance = 6.5f;
            p.viewAngle = 70f;
            p.scanAngle = 35f;
            p.scanSpeed = 0.8f;
            p.dormantUntilPrank = false;
            p.respondsToAlarms = true;
            p.slipStockDelta = -3f;
            p.slipLabel = "GUARD DOWN!";
            p.scoldsInsteadOfCatching = false;
            p.scoldPhrases = new string[0];
            p.chatterPhrases = ChatterFor("Guard");
            Save(p);
            return p;
        }

        private static NpcProfile WarehouseBossProfile()
        {
            NpcProfile p = Profile("WarehouseBoss");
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
                "Those boxes won't move themselves!",
                "Where is your hard hat?!",
                "This is a warehouse, not a museum!",
                "Intern! Back to the dock!"
            };
            p.chatterPhrases = new[] { "Faster, people!", "Who parked that pallet here?", "Safety first. After the deadline." };
            Save(p);
            return p;
        }

        private static NpcProfile ForkliftDriverProfile()
        {
            NpcProfile p = Profile("ForkliftDriver");
            p.role = NpcRole.Driver;
            p.speed = 2.8f;
            p.canSeePlayer = false;
            p.slipStockDelta = -5f;
            p.slipLabel = "FORKLIFT DOWN!";
            p.scoldsInsteadOfCatching = false;
            p.scoldPhrases = new string[0];
            p.chatterPhrases = new[] { "Beep beep!", "Watch your toes, intern!", "Brakes? What brakes?", "Coming through!" };
            Save(p);
            return p;
        }

        private static List<PrankDefinition> WarehousePranks(params PrankDefinition[] shared)
        {
            // The same ids as in other levels (shared progress), but the hints describe the warehouse.
            var pranks = new List<PrankDefinition>
            {
                WarehousePrank(PrankIds.Banana, "Banana Peel",
                    "Take the banana from the break room counter and place it in the top corridor for the boss, or between the racks to flip the forklift.",
                    new Color(1f, 0.85f, 0.25f)),
                WarehousePrank(PrankIds.WetFloor, "Wet Floor",
                    "Take the Wet Floor sign from the charging bay (bottom), select it and place it on a walkway. It catches two victims.",
                    new Color(0.4f, 0.75f, 1f)),
                WarehousePrank(PrankIds.SaltCoffee, "Salty Coffee",
                    "There is no salt here, so pack the shaker at home. Select it and tap the coffee machine in the break room.",
                    new Color(0.95f, 0.6f, 0.35f)),
                WarehousePrank(PrankIds.FallingBoxes, "Falling Boxes",
                    "With no item selected, tap a loose stack at the end of the racks when someone walks past. Everyone under the boxes goes down, but the noise brings security.",
                    new Color(0.85f, 0.62f, 0.38f)),
                WarehousePrank(PrankIds.Conveyor, "Conveyor Chaos",
                    "With no item selected, tap the control panel at the right end of the conveyor. Parcels fly everywhere and the boss comes to check.",
                    new Color(0.6f, 0.9f, 0.5f)),
                WarehousePrank(PrankIds.FireAlarm, "Fire Alarm",
                    "With no item selected, tap the red button on the right wall near packing. Everyone runs to the exit, but both guards come to the button.",
                    new Color(1f, 0.45f, 0.4f)),
                Prank(PrankIds.LabelSwap, "Wrong Labels",
                    "With no item selected, tap the label desk by the dock. The forklift takes the next load to the top corridor and drops it there. Two people can trip over the boxes.",
                    new Color(1f, 0.75f, 0.35f)),
                Prank(PrankIds.Forklift, "Forklift Rodeo",
                    "With no item selected, tap the free forklift in the charging bay to get in. Drag a finger to drive and hit people at speed: three in a row is a strike. After your first prank guards hear the engine and catch you if they see you.",
                    new Color(1f, 0.65f, 0.2f)),
                Prank(PrankIds.Cargo, "Special Delivery",
                    "Drive the forklift up to a pallet with green straps, on the floor or on a rack, and press LIFT. From a rack, back out first. Speed up towards people and press THROW: the boxes fly forward. Standing still, you set the pallet down and block the way.",
                    new Color(0.35f, 0.85f, 0.5f))
            };
            pranks.AddRange(shared);
            return pranks;
        }

        private static PrankDefinition WarehousePrank(string id, string title, string hint, Color accent)
        {
            PrankDefinition d = Prank(id + "_warehouse", title, hint, accent);
            d.id = id;
            Save(d);
            return d;
        }

        private static OfficePlan WarehousePlan()
        {
            OfficePlan p = EnsureAsset<OfficePlan>("Assets/_Project/Data/Plans", "Plan_warehouse");
            p.boundsMin = new Vector2(-WhHalfX, WhFrontZ);
            p.boundsMax = new Vector2(WhHalfX, WhHalfZ);

            p.rooms = new List<PlanRoom>
            {
                PRoom("BOSS", -17.5f, 9.5f, 9f, 9f, new Color(0.55f, 0.38f, 0.65f, 0.55f)),
                PRoom("BREAK ROOM", -8f, 9.5f, 10f, 9f, new Color(0.7f, 0.58f, 0.38f, 0.55f)),
                PRoom("PACKING", 9.5f, 9.5f, 25f, 9f, new Color(0.5f, 0.52f, 0.5f, 0.55f)),
                PRoom("STORAGE HALL", -4.5f, -2.95f, 35f, 15.9f, new Color(0.45f, 0.5f, 0.62f, 0.45f)),
                PRoom("LOADING DOCK", 17.5f, -5.7f, 9f, 21.4f, new Color(0.62f, 0.55f, 0.3f, 0.5f)),
                PRoom("LOBBY", -17.5f, -13.65f, 9f, 5.5f, new Color(0.65f, 0.52f, 0.42f, 0.55f)),
                PRoom("INVENTORY", -6f, -13.65f, 14f, 5.5f, new Color(0.4f, 0.5f, 0.65f, 0.55f)),
                PRoom("CHARGING", 7f, -13.65f, 12f, 5.5f, new Color(0.45f, 0.58f, 0.5f, 0.55f))
            };
            foreach (float z in WhRackZ)
                foreach (float x in WhRackX)
                    p.rooms.Add(PRoom("", x, z, WhRackLength, 1.1f, new Color(0.3f, 0.42f, 0.62f, 0.95f)));

            // Up to 12 objects are listed in one column, above that PlanViewer splits them into two.
            p.markers = new List<PlanMarker>
            {
                PMark(PlanMarkerKind.Exit, "Main entrance", WhExit.x, WhExit.z,
                    "The exit. You start at the loading dock, so you have to cross the whole warehouse to leave."),
                PMark(PlanMarkerKind.Item, "Banana", WhBanana.x, WhBanana.z,
                    "On the break room counter. Works on the boss, and on the forklift too."),
                PMark(PlanMarkerKind.Item, "Wet Floor sign", WhWetSign.x, WhWetSign.z,
                    "In the corner of the charging bay. Catches two people."),
                PMark(PlanMarkerKind.Item, "Super glue", WhGlue.x, WhGlue.z,
                    "On the shelf in packing. Use it on the chair in the boss's office."),
                PMark(PlanMarkerKind.Item, "Air horn", WhHorn.x, WhHorn.z,
                    "On the shelf in packing. Hide it under any free seat."),
                PMark(PlanMarkerKind.Target, "Free forklift", WhForklift.x, WhForklift.z,
                    "Tap it to drive. Ram people and loose stacks, or drive out of the main entrance. After your first prank guards nearby hear the engine and come to check."),
                PMark(PlanMarkerKind.Target, "Pallets with green straps", WhCargo[0].x, WhCargo[0].z,
                    "One is here, three are in the loading dock and four are on the top shelves of the racks. Lift one with the forklift: it hides you from people ahead. Throw it at speed or block an aisle with it."),
                PMark(PlanMarkerKind.Target, "Label desk", WhLabelDesk.x, WhLabelDesk.z,
                    "Tap it with no item selected: the forklift drops its load in the top corridor."),
                PMark(PlanMarkerKind.Target, "Intercom", WhIntercom.x, WhIntercom.z,
                    "Tap it with no item selected and choose where to send both guards."),
                PMark(PlanMarkerKind.Target, "Coffee machine", WhCoffee.x, WhCoffee.z,
                    "The boss drinks here. There is no salt in the warehouse: bring it from home."),
                PMark(PlanMarkerKind.Target, "Loose boxes (corridor)", WhStackCorridor.x, WhStackCorridor.z,
                    "Tap to knock them over into the corridor when the boss walks past. The noise brings security."),
                PMark(PlanMarkerKind.Target, "Loose boxes (aisle)", WhStackAisle.x, WhStackAisle.z,
                    "These fall into the forklift lane. The noise brings security."),
                PMark(PlanMarkerKind.Target, "Conveyor panel", WhConveyorPanel.x, WhConveyorPanel.z,
                    "Tap it with no item selected. The boss drops everything and comes here."),
                PMark(PlanMarkerKind.Target, "Fire alarm", WhFireAlarm.x, WhFireAlarm.z,
                    "Everyone runs to the exit, but both guards come to the button. One of them dozes by the dock until your first prank.")
            };
            p.routes = new List<PlanRoute>
            {
                PRoute("Guard patrol (from the start)", new Color(1f, 0.4f, 0.4f), true,
                    -20.5f, WhCorridorZ, 10f, WhCorridorZ, 10f, WhLowerAisleZ, -20.5f, WhLowerAisleZ),
                PRoute("Boss route", new Color(0.8f, 0.55f, 1f), false,
                    -17.5f, 7.3f, -17.5f, 4.2f, -8f, 4.2f, WhCoffee.x, 12.2f, -8f, 4.2f, 14.5f, 4.2f, 15.6f, 6.9f),
                PRoute("Forklift", new Color(1f, 0.8f, 0.3f), true,
                    17.2f, WhAisleNorthZ, -20.5f, WhAisleNorthZ, -20.5f, WhAisleSouthZ, 17.2f, WhAisleSouthZ)
            };
            EditorUtility.SetDirty(p);
            return p;
        }
    }
}
