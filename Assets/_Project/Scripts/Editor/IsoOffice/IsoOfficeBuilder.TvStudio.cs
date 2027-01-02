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
    /// The "Newsflash TV" level: a 44x28 TV station. At the top the boss's office, the control room and a large
    /// studio (news, weather, audience), in the middle the newsroom and the studio corridor, at the bottom the
    /// lobby, dressing room, kitchen and the prop storage, where the player starts. The studio is either on air
    /// or on a break: falls on air cost more. There are three guards, one patrols from the very start.
    /// </summary>
    public static partial class IsoOfficeBuilder
    {
        private const string TvStudioPath = "Assets/_Project/Scenes/TvStudio.unity";

        private const float TvHalfX = 22f;
        private const float TvHalfZ = 14f;

        private const float TvRoomsZ = 5f;    // front wall of the office and the control room
        private const float TvStudioZ = -1f;  // front wall of the studio
        private const float TvLowerZ = -7f;   // line of the bottom rooms
        private const float TvAisleZ = 3.4f;  // newsroom passage along the top rooms

        private static readonly Vector3 TvExit = new Vector3(-20.8f, 0f, -10.5f);
        private static readonly Vector3 TvNewsDesk = new Vector3(6.5f, 0f, 11.6f);
        private static readonly Vector3 TvPrompter = new Vector3(6.5f, 0f, 7.6f);
        private static readonly Vector3 TvFan = new Vector3(20.5f, 0f, 12f);
        private static readonly Vector3 TvWeather = new Vector3(15.5f, 0f, 12.2f);
        private static readonly Vector3 TvLights = new Vector3(21f, 0f, 4.2f);
        private static readonly Vector3 TvPrinter = new Vector3(-1.5f, 0f, 4.5f);
        private static readonly Vector3 TvIntercom = new Vector3(-0.8f, 0f, 7f);
        private static readonly Vector3 TvCoffee = new Vector3(4.2f, 0f, -7.6f);
        private static readonly Vector3 TvBanana = new Vector3(6f, 1.15f, -7.6f);
        private static readonly Vector3 TvSalt = new Vector3(4.5f, 1f, -11.6f);
        private static readonly Vector3 TvGlue = new Vector3(-3.5f, 0.95f, -10.6f);
        private static readonly Vector3 TvHorn = new Vector3(10.2f, 2f, -7.5f);
        private static readonly Vector3 TvWetSign = new Vector3(8.3f, 0.7f, -12.8f);
        private const float TvFireAlarmZ = -4.5f;

        [MenuItem("CorporateMeltdown/Scenes/Build TV Studio Scene")]
        public static void BuildTvStudio()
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
            root = new GameObject("TvStudio").transform;

            BuildTvShell();
            BuildTvStage();
            BuildTvBossOffice();
            BuildTvControlRoom();
            BuildTvNewsroom();
            BuildTvCorridor();
            BuildTvDressingRoom();
            BuildTvBreakRoom();
            BuildTvPropStore();
            BuildTvLobby();
            BuildEntrance(-TvHalfX, TvExit.z);

            Transform exit = BuildExit(TvExit);
            Transform player = BuildPlayer(new Vector3(18f, 0f, -11.5f));
            List<NpcController> anchors = BuildTvNpcs(player);
            BuildTvTargets(anchors);
            BuildCameraAndLight(player, TvHalfX, TvHalfZ);
            BuildSystems(player, exit);
            StaticCombiner.Combine(root);

            EditorSceneManager.SaveScene(scene, TvStudioPath);
            SetBuildOrder();
            AssetDatabase.SaveAssets();
            Debug.Log("TV studio built: " + TvStudioPath);
        }

        // ---------- walls and floor ----------

        private static void BuildTvShell()
        {
            Box("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(TvHalfX * 2f, 0.1f, TvHalfZ * 2f), floorMat);
            Rug("Rug_Studio", 11f, 6.5f, 21.8f, 14.8f, ColorMat(Col(0x343a4a)));
            Rug("Rug_Boss", -15.5f, 9.5f, 12.8f, 8.8f, rugBoss);
            Rug("Rug_Control", -4.5f, 9.5f, 8.8f, 8.8f, ColorMat(Col(0x3a4f66)));
            Rug("Rug_Lobby", -17f, -10.5f, 9.8f, 6.8f, rugLobby);
            Rug("Rug_Dressing", -7.5f, -10.5f, 8.8f, 6.8f, ColorMat(Col(0xa8607a)));
            Rug("Rug_Break", 2f, -10.5f, 9.8f, 6.8f, rugBreak);
            Rug("Rug_Props", 14.5f, -10.5f, 14.8f, 6.8f, rugCopy);

            // Outer walls: the back ones (z=14, x=22) are high, the front ones are low; the entrance is on the
            // left, into the lobby.
            Wall("OuterBack_Z", -TvHalfX, TvHalfZ, TvHalfX, TvHalfZ, Tall, wallMat);
            Wall("OuterBack_X", TvHalfX, -TvHalfZ, TvHalfX, TvHalfZ, Tall, wallMat);
            Wall("OuterFront_Z", -TvHalfX, -TvHalfZ, TvHalfX, -TvHalfZ, Low, lowMat);
            Wall("OuterFront_X_A", -TvHalfX, -TvHalfZ, -TvHalfX, TvExit.z - 1.2f, Low, lowMat);
            Wall("OuterFront_X_B", -TvHalfX, TvExit.z + 1.2f, -TvHalfX, TvHalfZ, Low, lowMat);

            // The boss's office and the control room: glass between them and the studio.
            WallX("Boss_Front", TvRoomsZ, -TvHalfX, -9f, new[] { -13f }, Tall, glassMat);
            Wall("Boss_Side", -9f, TvRoomsZ, -9f, TvHalfZ, Tall, glassMat);
            WallX("Control_Front", TvRoomsZ, -9f, 0f, new[] { -4.5f }, Divider, lowMat);
            Wall("Control_Side", 0f, TvRoomsZ, 0f, TvHalfZ, Tall, glassMat);

            // Studio: an opening from the newsroom on the left and two doors from the corridor.
            Wall("Studio_Left_A", 0f, TvStudioZ, 0f, 1f, Divider, lowMat);
            Wall("Studio_Left_B", 0f, 3.6f, 0f, TvRoomsZ, Divider, lowMat);
            WallX("Studio_Front", TvStudioZ, 0f, TvHalfX, new[] { 4f, 17f }, Divider, lowMat);

            // Bottom row: the lobby is open, the rest is behind doors.
            WallX("Lower_Front", TvLowerZ, -12f, TvHalfX, new[] { -7.5f, 2f, 14.5f }, Divider, lowMat);
            foreach (float x in new[] { -12f, -3f, 7f })
                Wall("Lower_Side", x, -TvHalfZ, x, TvLowerZ, Divider, lowMat);
        }

        // ---------- studio ----------

        private static void BuildTvStage()
        {
            NewsSet(TvNewsDesk);
            WeatherSet(TvWeather);

            StudioCamera(TvPrompter, 0f, true);
            StudioCamera(new Vector3(10.4f, 0f, 8.2f), -45f, false);
            StudioCamera(new Vector3(15.5f, 0f, 8.2f), 0f, false);

            // Audience: two rows of sofas facing the sets.
            foreach (float z in new[] { 1.2f, 3.4f })
            {
                foreach (float x in new[] { 8.2f, 12.2f })
                {
                    Box("AudienceBench", new Vector3(x, 0.25f, z), new Vector3(3f, 0.5f, 0.8f), ColorMat(Col(0xb0413e)));
                    Deco("AudienceBack", new Vector3(x, 0.7f, z - 0.36f), new Vector3(3f, 0.5f, 0.1f), 0x8a2f2d);
                    foreach (float dx in new[] { -1f, 0f, 1f })
                        AddSeat(new Vector3(x + dx, 0f, z + 0.1f), 0f, SeatKind.Sofa, 0.05f);
                }
            }

            // Cables on the floor from the cameras to the wall.
            foreach (float x in new[] { 6.5f, 10.4f, 15.5f })
                Deco("Cable", new Vector3(x, 0.025f, 6.2f), new Vector3(0.06f, 0.02f, 2f), 0x14141a);
            Deco("Cable", new Vector3(11f, 0.025f, 5.2f), new Vector3(9.1f, 0.02f, 0.06f), 0x14141a);
        }

        // ---------- rooms ----------

        private static void BuildTvBossOffice()
        {
            Box("BossDesk", new Vector3(-16f, 0.4f, 9.4f), new Vector3(3f, 0.8f, 1.4f), deskMat);
            Computer(new Vector3(-16f, 0.8f, 9.4f), 0f, true);
            DeskClutter(new Vector3(-16.5f, 0.8f, 9.4f), 41);
            BuildBossChair(new Vector3(-16f, 0f, 10.5f), 180f);

            // A shelf with awards for the best news.
            Box("AwardShelf", new Vector3(-16f, 0.6f, 13.6f), new Vector3(5f, 1.2f, 0.5f), deskMat);
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(-18f + i, 1.2f, 13.6f);
                DecoCyl("AwardBase", p, 0.12f, 0.1f, 0x23262b);
                DecoCyl("Award", p + Vector3.up * 0.1f, 0.06f, 0.25f + 0.06f * (i % 3), 0xf1c40f);
            }

            Box("BossSofa", new Vector3(-21.2f, 0.25f, 8.6f), new Vector3(0.9f, 0.5f, 2.4f), partMat);
            AddSeat(new Vector3(-21.2f, 0f, 8f), 90f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-21.2f, 0f, 9.2f), 90f, SeatKind.Sofa, 0.05f);
            Plant(new Vector3(-21.2f, 0f, 13.2f));
            Plant(new Vector3(-9.8f, 0f, 13.2f));
            WallScreen(new Vector3(-11.6f, 1.8f, 13.86f), 2f, 1.2f, 0x4f8fd9);
        }

        private static void BuildTvControlRoom()
        {
            // Monitor wall and the director's console: three seats, the middle one is free.
            int[] feeds = { 0x4f8fd9, 0x2ecc71, 0xd9534f, 0xf0ad4e, 0x6b99ab, 0x8a6f9e, 0x4f8fd9, 0xe8e8e8 };
            for (int i = 0; i < feeds.Length; i++)
                WallScreen(new Vector3(-7.2f + (i % 4) * 1.8f, 1.35f + (i / 4) * 0.95f, 13.86f), 1.6f, 0.85f, feeds[i]);

            Box("ControlDesk", new Vector3(-4.5f, 0.375f, 11.6f), new Vector3(7f, 0.75f, 0.9f), ColorMat(Col(0x2b2f36)));
            foreach (float x in new[] { -7f, -4.5f, -2f })
            {
                Computer(new Vector3(x, 0.75f, 11.6f), 180f, true);
                Chair(new Vector3(x, 0f, 10.8f), 0f);
            }
            int[] buttons = { 0xd9261f, 0x2ecc71, 0xf1c40f };
            foreach (float x in new[] { -5.8f, -3.2f })
                for (int i = 0; i < 9; i++)
                    Deco("MixerButton", new Vector3(x - 0.3f + (i % 3) * 0.24f, 0.77f, 11.35f + (i / 3) * 0.2f), new Vector3(0.12f, 0.05f, 0.1f), buttons[i % 3]);

            Box("TapeShelf", new Vector3(-8.6f, 0.9f, 7.6f), new Vector3(0.5f, 1.8f, 2.4f), partMat);
        }

        private static void BuildTvNewsroom()
        {
            foreach (float cx in new[] { -17f, -10f })
            {
                Box("NewsroomPartition", new Vector3(cx, 0.65f, -1f), new Vector3(4f, 1.3f, 0.1f), partMat);
                foreach (float dx in new[] { -1f, 1f })
                {
                    Box("ReporterDesk", new Vector3(cx + dx, 0.375f, -0.5f), new Vector3(1.8f, 0.75f, 0.85f), deskMat);
                    Computer(new Vector3(cx + dx, 0.75f, -0.5f), 0f, true);
                    DeskClutter(new Vector3(cx + dx, 0.75f, -0.5f), (int)((cx + dx) * 10f) + 500);
                    Chair(new Vector3(cx + dx, 0f, 0.3f), 180f);

                    Box("ReporterDesk", new Vector3(cx + dx, 0.375f, -1.5f), new Vector3(1.8f, 0.75f, 0.85f), deskMat);
                    Computer(new Vector3(cx + dx, 0.75f, -1.5f), 180f, true);
                    Chair(new Vector3(cx + dx, 0f, -2.3f), 0f);
                }
            }

            // News editor's desk with a city map.
            Cylinder("AssignmentDesk", new Vector3(-4.3f, 0f, -1f), 1f, 0.8f, deskMat);
            DecoCyl("CityMap", new Vector3(-4.3f, 0.8f, -1f), 0.85f, 0.02f, 0x7d8f6a);
            Deco("MapPin", new Vector3(-4.5f, 0.9f, -0.8f), new Vector3(0.08f, 0.16f, 0.08f), 0xd9261f);
            Deco("MapPin", new Vector3(-4f, 0.9f, -1.3f), new Vector3(0.08f, 0.16f, 0.08f), 0xd9261f);

            Plant(new Vector3(-21.3f, 0f, 4.3f));
            Plant(new Vector3(-8f, 0f, 4.4f));
            Plant(new Vector3(-21.3f, 0f, -6.3f));
            Bin(new Vector3(-13.5f, 0f, -0.4f), 0x555a62);
        }

        private static void BuildTvCorridor()
        {
            // Guests wait for the broadcast on sofas by the studio, show posters are on the right wall.
            foreach (float x in new[] { 8.5f, 12.5f })
            {
                Box("GuestSofa", new Vector3(x, 0.25f, -1.6f), new Vector3(3f, 0.5f, 0.9f), partMat);
                AddSeat(new Vector3(x - 0.7f, 0f, -1.7f), 180f, SeatKind.Sofa, 0.05f);
                AddSeat(new Vector3(x + 0.7f, 0f, -1.7f), 180f, SeatKind.Sofa, 0.05f);
            }
            Plant(new Vector3(10.5f, 0f, -1.6f));
            Plant(new Vector3(21.3f, 0f, -1.7f));

            float wallX = TvHalfX - WallT * 0.5f - 0.03f;
            Frame(new Vector3(wallX, 1.8f, -2.9f), 1.1f, 1.4f, 0xd9534f, true);
            Frame(new Vector3(wallX, 1.8f, -6f), 1.1f, 1.4f, 0x4f8fd9, true);

            // Equipment cases: the player can wait for a guard to pass behind them.
            FlightCase(new Vector3(9.6f, 0f, -6.3f), 2f);
            FlightCase(new Vector3(18.8f, 0f, -6.3f), 2.4f);
            FlightCase(new Vector3(-2.4f, 0f, -6.3f), 1.8f);
        }

        private static void BuildTvDressingRoom()
        {
            // Dressing tables with mirrors along the right wall.
            foreach (float z in new[] { -8.6f, -10.6f, -12.6f })
            {
                Box("Vanity", new Vector3(-3.5f, 0.4f, z), new Vector3(0.7f, 0.8f, 1.4f), ColorMat(Col(0xe8dcc0)));
                Deco("MirrorFrame", new Vector3(-3.2f, 1.4f, z), new Vector3(0.06f, 1f, 1.2f), 0xf1c40f);
                Deco("Mirror", new Vector3(-3.24f, 1.4f, z), new Vector3(0.04f, 0.84f, 1.02f), 0xb9dcea);
                foreach (float side in new[] { -0.55f, 0.55f })
                    for (int i = 0; i < 3; i++)
                        Deco("MirrorBulb", new Vector3(-3.26f, 1.05f + i * 0.35f, z + side), new Vector3(0.07f, 0.09f, 0.09f), 0xfff3c4);
                Chair(new Vector3(-4.3f, 0f, z), 90f);
            }
            CostumeRail(new Vector3(-10.4f, 0f, -7.7f), 2.2f, 0f);
            CostumeRail(new Vector3(-11.3f, 0f, -11f), 2.4f, 90f);
            Box("DressingSofa", new Vector3(-7.5f, 0.25f, -13.3f), new Vector3(3f, 0.5f, 0.9f), ColorMat(Col(0x8a5a8a)));
            AddSeat(new Vector3(-8.2f, 0f, -13.2f), 0f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-6.8f, 0f, -13.2f), 0f, SeatKind.Sofa, 0.05f);
        }

        private static void BuildTvBreakRoom()
        {
            Box("KitchenCounter", new Vector3(5.1f, 0.5f, -7.6f), new Vector3(3.4f, 1f, 0.8f), deskMat);
            Deco("CounterTop", new Vector3(5.1f, 1.02f, -7.6f), new Vector3(3.5f, 0.04f, 0.9f), 0x30343a);
            Box("Fridge", new Vector3(-0.3f, 0.9f, -7.6f), new Vector3(0.9f, 1.8f, 0.9f), wallMat);
            Box("VendingMachine", new Vector3(-1.9f, 1f, -7.6f), new Vector3(1f, 2f, 0.9f), partMat);
            foreach (Vector3 table in new[] { new Vector3(0f, 0f, -11.6f), new Vector3(4.2f, 0f, -11.6f) })
            {
                Cylinder("RoundTable", table, 0.8f, 0.8f, deskMat);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                    ChairFacing(table + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 1.3f, table);
                }
            }
            Cylinder("WaterCooler", new Vector3(6.4f, 0f, -9.6f), 0.3f, 1.1f, coolerMat);
        }

        private static void BuildTvPropStore()
        {
            var rng = new System.Random(33);
            foreach (float z in new[] { -8.9f, -12.3f })
                Rack(new Vector3(21.5f, 0f, z), 90f, 2.4f, rng);
            Box("PropsShelf", new Vector3(10.2f, 0.9f, -7.5f), new Vector3(3f, 1.8f, 0.5f), partMat);
            FlightCase(new Vector3(18.6f, 0f, -7.7f), 2f);
            RubberDuck(new Vector3(11.3f, 0f, -11.6f));
            CardboardCastle(new Vector3(15f, 0f, -13.2f));
            Trolley(new Vector3(8.3f, 0f, -10.4f), 90f, rng);
        }

        private static void BuildTvLobby()
        {
            Box("LobbySofa", new Vector3(-16.5f, 0.25f, -13.3f), new Vector3(3f, 0.5f, 0.9f), partMat);
            AddSeat(new Vector3(-17.2f, 0f, -13.2f), 0f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-15.8f, 0f, -13.2f), 0f, SeatKind.Sofa, 0.05f);
            Plant(new Vector3(-21.2f, 0f, -13.2f));
            Plant(new Vector3(-12.7f, 0f, -13.2f));
            Box("VisitorDesk", new Vector3(-12.9f, 0.55f, -9.6f), new Vector3(0.9f, 1.1f, 2.6f), deskMat);
            Deco("VisitorDeskTop", new Vector3(-12.9f, 1.12f, -9.6f), new Vector3(1f, 0.05f, 2.7f), 0xd9534f);
        }

        // ---------- pranks and NPC points ----------

        private static void BuildTvTargets(List<NpcController> anchors)
        {
            BuildBanana(TvBanana);
            BuildSaltPickup(TvSalt);
            BuildWetSignPickup(TvWetSign);
            BuildBottlePickup("Glue Pickup", TvGlue, ItemKind.Glue, 0xf2f2ea);
            BuildAirHornPickup(TvHorn);

            BuildBroadcast(anchors);
            BuildTeleprompterTarget(TvPrompter);
            BuildWindMachine(TvFan, new Vector3(15.6f, 0f, 12f), new Vector2(4.2f, 1.5f));
            BuildLightConsole(TvLights);

            BuildPrinter(TvPrinter, new Vector3(-2.6f, 0f, 2.9f), new Vector2(2.3f, 0.95f));
            BuildCoffeeTarget(TvCoffee);
            BuildFireAlarm(TvHalfX, TvFireAlarmZ, new Vector3(-19f, 0f, -11f));

            Box("IntercomPost", TvIntercom + Vector3.up * 0.5f, new Vector3(0.3f, 1f, 0.3f), ColorMat(Col(0x555a62)));
            BuildMicrophone(TvIntercom, 1f,
                new[] { "A fan is in the prop store!", "Someone stole the weather!", "Free autographs in the newsroom!" },
                new[] { "Security runs to the bottom right corner.", "Security runs to the weather set.", "Security runs to the far left." },
                new[] { new Vector3(15f, 0f, -9.5f), new Vector3(14f, 0f, 10f), new Vector3(-20.5f, 0f, -1f) });

            AddVenue("Kitchen", new Vector3(2f, 0f, -9.7f), VenueKind.Kitchen, 1.5f);
            AddVenue("Lobby", new Vector3(-17f, 0f, -10.4f), VenueKind.Lobby, 1.8f);
            AddVenue("Studio", new Vector3(12.8f, 0f, 5.9f), VenueKind.Studio, 1.5f);

            AddRoutinePoint("Coffee", new Vector3(TvCoffee.x, 0f, -8.7f), RoutineKind.Coffee, "Need coffee...", "Decaf? On deadline?");
            AddRoutinePoint("Cooler", new Vector3(5.5f, 0f, -9.6f), RoutineKind.Water, "Hydration time.", "My voice needs this.");
        }

        // ---------- characters ----------

        /// <summary>Returns the news anchors: BroadcastStudio watches them.</summary>
        private static List<NpcController> BuildTvNpcs(Transform player)
        {
            NpcProfile guard = GuardProfile(false);
            NpcProfile patrolGuard = WarehouseGuardProfile();
            NpcProfile boss = TvBossProfile();
            NpcProfile manager = StageManagerProfile();
            NpcProfile anchor = AnchorProfile();
            NpcProfile worker = WorkerProfile();
            NpcProfile runner = RunnerProfile();

            // The first guard is awake from the start of the day: walks around the newsroom and the studio
            // corridor.
            BuildNpc("Guard_Patrol",
                new Vector3(-20.3f, 0f, TvAisleZ),
                new[]
                {
                    new Vector3(-20.3f, 0f, TvAisleZ), new Vector3(-6.5f, 0f, TvAisleZ), new Vector3(-1.6f, 0f, -3.5f),
                    new Vector3(19.5f, 0f, -4f), new Vector3(-1.6f, 0f, -4.6f), new Vector3(-20.3f, 0f, -5.2f)
                },
                new[] { 1.5f, 0.5f, 0.3f, 2f, 0.3f, 1.5f },
                90f, GuardLook(), patrolGuard, player, label: "Brock - Security");

            // The second one dozes in the studio, the third at the exit. Both wake up after the first prank.
            BuildNpc("Guard",
                new Vector3(19.6f, 0f, 1f),
                new[]
                {
                    new Vector3(19.6f, 0f, 1f), new Vector3(19.6f, 0f, 9.3f),
                    new Vector3(2f, 0f, 9.3f), new Vector3(2f, 0f, 5.6f), new Vector3(19.6f, 0f, 5.6f)
                },
                new[] { 1.5f, 1.5f, 1.5f, 0.3f, 0.3f },
                270f, GuardLook(), guard, player, label: "Duke - Studio security");
            BuildNpc("Guard_Lobby",
                new Vector3(-15f, 0f, -8f),
                new[]
                {
                    new Vector3(-15f, 0f, -8f), new Vector3(-14.4f, 0f, -11.8f),
                    new Vector3(-19f, 0f, -11.8f), new Vector3(-19.5f, 0f, -5.2f), new Vector3(-9f, 0f, -5.2f)
                },
                new[] { 1.5f, 1.5f, 1f, 1f, 2f },
                225f, GuardLook(), guard, player, label: "Hank - Lobby security");

            // The boss: office, control room, weather set (right in front of the wind machine), coffee and
            // back.
            BuildNpc("Boss",
                new Vector3(-16f, 0f, 7.4f),
                new[]
                {
                    new Vector3(-16f, 0f, 7.4f), new Vector3(-13f, 0f, TvAisleZ), new Vector3(-4.5f, 0f, TvAisleZ),
                    new Vector3(-4.5f, 0f, 8.6f), new Vector3(-4.5f, 0f, TvAisleZ), new Vector3(2.2f, 0f, 2.4f),
                    new Vector3(13f, 0f, 11.3f), new Vector3(4f, 0f, 0.6f), new Vector3(2f, 0f, -5f),
                    new Vector3(TvCoffee.x, 0f, -8.7f), new Vector3(2f, 0f, -5f), new Vector3(-13f, 0f, TvAisleZ)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f, 5f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, BossLook(), boss, player, label: "Mr. Sterling - BOSS");

            // The floor manager keeps the silence between the cameras and the audience.
            BuildNpc("StageManager",
                new Vector3(4f, 0f, 5.4f),
                new[] { new Vector3(4f, 0f, 5.4f), new Vector3(17.8f, 0f, 5.4f), new Vector3(17.8f, 0f, 9.4f), new Vector3(17.8f, 0f, 5.4f) },
                new[] { 4f, 2f, 4f, 0.3f },
                0f, SecretaryLook(), manager, player, label: "Roxy - Stage manager");

            // Anchors at the desk and the weather forecast. They are in place all day.
            var anchors = new List<NpcController>();
            for (int i = 0; i < 2; i++)
            {
                var seat = new Vector3(TvNewsDesk.x + (i == 0 ? -0.9f : 0.9f), 0f, TvNewsDesk.z);
                Transform t = BuildNpc("Anchor" + (i + 1), seat, new[] { seat }, new[] { 1000000f }, 180f,
                    AnchorLook(i), anchor, player, seated: true, label: i == 0 ? "Chip - News anchor" : "Dana - News anchor");
                anchors.Add(t.GetComponent<NpcController>());
            }
            BuildNpc("WeatherAnchor", TvWeather, new[] { TvWeather }, new[] { 1000000f }, 180f,
                AnchorLook(2), anchor, player, label: "Sunny - Weather");

            // Camera operators stand behind the cameras.
            StandingWorker("Camera1", new Vector3(11.3f, 0f, 7.3f), -45f, 5, "Gil - Camera", worker, player);
            StandingWorker("Camera2", new Vector3(15.5f, 0f, 7f), 0f, 1, "Joan - Camera", worker, player);

            // Reporters and the control room (do not notice the player).
            Vector3[] seats =
            {
                new Vector3(-18f, 0f, 0.3f), new Vector3(-9f, 0f, 0.3f), new Vector3(-16f, 0f, -2.3f), new Vector3(-11f, 0f, -2.3f),
                new Vector3(-7f, 0f, 10.8f), new Vector3(-2f, 0f, 10.8f)
            };
            string[] labels =
            {
                "Marge - Reporter", "Theo - Reporter", "Ivy - Fact checker", "Sam - Sports", "Kurt - Director", "Lola - Sound"
            };
            for (int i = 0; i < seats.Length; i++)
                BuildNpc("Worker" + (i + 1), seats[i], new[] { seats[i] }, new[] { 1000000f }, i < 2 ? 180f : 0f,
                    WorkerLook(i), worker, player, seated: true, label: labels[i]);

            // The assistant carries scripts from the printer to the studio, the make-up artist visits the
            // anchors.
            BuildNpc("Runner_Scripts",
                new Vector3(-2.4f, 0f, 3.4f),
                new[] { new Vector3(-2.4f, 0f, 3.4f), new Vector3(3.2f, 0f, 10f), new Vector3(-2.4f, 0f, 3.4f), new Vector3(-13.5f, 0f, 2.2f) },
                new[] { 4f, 4f, 2f, 4f },
                0f, RunnerLook(0), runner, player, label: "Pete - Script runner");
            BuildNpc("Runner_Makeup",
                new Vector3(-6f, 0f, -10f),
                new[] { new Vector3(-6f, 0f, -10f), new Vector3(3.6f, 0f, -3f), new Vector3(3.2f, 0f, 12f), new Vector3(3.6f, 0f, -3f) },
                new[] { 6f, 0.3f, 5f, 0.3f },
                0f, RunnerLook(1), runner, player, label: "Coco - Make-up");
            return anchors;
        }

        private static void StandingWorker(string name, Vector3 pos, float yaw, int look, string label, NpcProfile profile, Transform player)
        {
            BuildNpc(name, pos, new[] { pos }, new[] { 1000000f }, yaw, WorkerLook(look), profile, player, label: label);
        }

        /// <summary>Anchors: bright jackets and perfect hair.</summary>
        private static HumanoidLook AnchorLook(int i)
        {
            Color[] suits = { new Color(0.13f, 0.2f, 0.42f), new Color(0.75f, 0.16f, 0.25f), new Color(0.95f, 0.75f, 0.2f) };
            HeadType[] heads = { HeadType.Square, HeadType.Oval, HeadType.Heart };
            return new HumanoidLook
            {
                shirt = suits[i], pants = new Color(0.14f, 0.15f, 0.22f), skin = Skins[(i * 2 + 1) % Skins.Length],
                hair = Hairs[i == 0 ? 2 : i == 1 ? 4 : 0], eyes = EyeColors[(i + 1) % EyeColors.Length],
                female = i > 0, tie = i == 0, accent = new Color(1f, 0.45f, 0.15f), suit = i < 2, collar = true,
                longSleeves = true, skirt = i == 2, height = i == 0 ? 1.03f : 0.97f, build = i == 0 ? 1.05f : 0.92f,
                face = 31 + i, head = heads[i], hairStyle = i == 0 ? 0 : 4
            };
        }

        // ---------- level data ----------

        private static NpcProfile TvBossProfile()
        {
            NpcProfile p = Profile("TvBoss");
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
                "You! You're not on the call sheet!", "Get out of my shot!", "Who let the intern near the set?!", "Coffee. Black. Now!"
            };
            p.chatterPhrases = new[] { "Ratings, people! Ratings!", "Is that my good side?", "Make the news bigger!" };
            Save(p);
            return p;
        }

        /// <summary>
        /// Floor manager: scolds but does not catch. Has the secretary role: goes to general gatherings, but
        /// not to other events.
        /// </summary>
        private static NpcProfile StageManagerProfile()
        {
            NpcProfile p = Profile("StageManager");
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
            p.scoldPhrases = new[] { "Quiet on set!", "Do you have a studio pass?", "Don't touch that cable!", "We are live in five!" };
            p.chatterPhrases = new[] { "Places, everyone!", "Where is my clipboard?", "Five, four, three..." };
            Save(p);
            return p;
        }

        /// <summary>Anchor: sits on camera all day and never leaves on errands.</summary>
        private static NpcProfile AnchorProfile()
        {
            NpcProfile p = Profile("Anchor");
            p.role = NpcRole.Worker;
            p.speed = 1.6f;
            p.canSeePlayer = false;
            p.slipStockDelta = -3f;
            p.slipLabel = "STAR DOWN!";
            p.routine = NpcRoutineKind.None;
            p.scoldPhrases = new string[0];
            p.chatterPhrases = new[] { "Is my hair okay?", "I read, therefore I am.", "Autographs later, intern.", "Me-me-me-me-meee." };
            Save(p);
            return p;
        }

        private static List<PrankDefinition> TvStudioPranks(params PrankDefinition[] shared)
        {
            // The same ids as in other levels (shared progress), but the hints describe the TV studio.
            var pranks = new List<PrankDefinition>
            {
                Prank(PrankIds.Teleprompter, "Fake News",
                    "While the ON AIR sign is lit, tap the camera in front of the news desk with no item selected and choose what the anchor reads. One text brings the boss to the studio, another empties the offices.",
                    new Color(1f, 0.45f, 0.5f)),
                Prank(PrankIds.WindMachine, "Wind Machine",
                    "With no item selected, tap the big fan next to the weather set. Everyone in front of it is blown off their feet. Wait until the boss comes to watch the forecast. The noise brings security.",
                    new Color(0.55f, 0.85f, 1f)),
                Prank(PrankIds.StudioLights, "Blinding Lights",
                    "With no item selected, tap the light console by the right wall of the studio. For a few seconds nobody in the studio can see you, not even security.",
                    new Color(1f, 0.95f, 0.55f)),
                TvPrank(PrankIds.Banana, "Banana Peel",
                    "Take the banana from the break room counter and place it where the boss walks. If he falls inside the studio while it is ON AIR, the stock drops twice.",
                    new Color(1f, 0.85f, 0.25f)),
                TvPrank(PrankIds.WetFloor, "Wet Floor",
                    "Take the Wet Floor sign from the prop store where you start, select it and place it on a walkway. It catches two victims.",
                    new Color(0.4f, 0.75f, 1f)),
                TvPrank(PrankIds.SaltCoffee, "Salty Coffee",
                    "Take the salt from the break room table, select it and tap the coffee machine. The boss stops here on every round.",
                    new Color(0.95f, 0.6f, 0.35f)),
                TvPrank(PrankIds.Glue, "Glued to the Job",
                    "Take the lash glue from the dressing room, select it and tap the boss's chair while it is free. He gets up with the chair and walks slowly for a while: an easy target.",
                    new Color(0.95f, 0.95f, 0.8f)),
                TvPrank(PrankIds.Printer, "Mad Printer",
                    "With no item selected, tap the printer in the newsroom. Scripts cover the way to the studio, and the first two people who walk over them slip. The noise brings security.",
                    new Color(0.85f, 0.88f, 0.95f)),
                TvPrank(PrankIds.FireAlarm, "Fire Alarm",
                    "With no item selected, tap the red button on the right wall of the corridor. Everyone runs to the exit, but all three guards come to the button.",
                    new Color(1f, 0.45f, 0.4f)),
                TvPrank(PrankIds.Announcement, "Silly Announcement",
                    "With no item selected, tap the intercom in the control room and pick an announcement. All the guards run there and stay for a while. The best way to clear the exit.",
                    new Color(0.55f, 0.8f, 1f))
            };
            pranks.AddRange(shared);
            return pranks;
        }

        private static PrankDefinition TvPrank(string id, string title, string hint, Color accent)
        {
            PrankDefinition d = Prank(id + "_tv", title, hint, accent);
            d.id = id;
            Save(d);
            return d;
        }

        private static OfficePlan TvStudioPlan()
        {
            OfficePlan p = EnsureAsset<OfficePlan>("Assets/_Project/Data/Plans", "Plan_tvstudio");
            p.boundsMin = new Vector2(-TvHalfX, -TvHalfZ);
            p.boundsMax = new Vector2(TvHalfX, TvHalfZ);
            p.rooms = new List<PlanRoom>
            {
                PRoom("BOSS", -15.5f, 9.5f, 13f, 9f, new Color(0.55f, 0.38f, 0.65f, 0.55f)),
                PRoom("CONTROL", -4.5f, 9.5f, 9f, 9f, new Color(0.35f, 0.5f, 0.68f, 0.55f)),
                PRoom("STUDIO", 11f, 6.5f, 22f, 15f, new Color(0.7f, 0.32f, 0.38f, 0.5f)),
                PRoom("NEWSROOM", -11f, -1f, 22f, 12f, new Color(0.45f, 0.5f, 0.62f, 0.45f)),
                PRoom("CORRIDOR", 11f, -4f, 22f, 6f, new Color(0.4f, 0.44f, 0.54f, 0.45f)),
                PRoom("LOBBY", -17f, -10.5f, 10f, 7f, new Color(0.65f, 0.52f, 0.42f, 0.55f)),
                PRoom("DRESSING", -7.5f, -10.5f, 9f, 7f, new Color(0.7f, 0.45f, 0.58f, 0.55f)),
                PRoom("BREAK ROOM", 2f, -10.5f, 10f, 7f, new Color(0.7f, 0.58f, 0.38f, 0.55f)),
                PRoom("PROP STORE", 14.5f, -10.5f, 15f, 7f, new Color(0.5f, 0.52f, 0.5f, 0.55f))
            };
            p.markers = new List<PlanMarker>
            {
                PMark(PlanMarkerKind.Exit, "Main entrance", TvExit.x, TvExit.z,
                    "The exit. You start in the prop store on the other side, and a guard wakes up here after your first prank."),
                PMark(PlanMarkerKind.Item, "Banana", TvBanana.x, TvBanana.z,
                    "On the break room counter. The boss passes the break room, the control room and the studio."),
                PMark(PlanMarkerKind.Item, "Salt shaker", TvSalt.x, TvSalt.z,
                    "On the break room table, right next to the coffee machine."),
                PMark(PlanMarkerKind.Item, "Wet Floor sign", TvWetSign.x, TvWetSign.z,
                    "In the prop store, where you start. Catches two people."),
                PMark(PlanMarkerKind.Item, "Lash glue", TvGlue.x, TvGlue.z,
                    "On a make-up table in the dressing room. Use it on the chair in the boss's office."),
                PMark(PlanMarkerKind.Item, "Air horn", TvHorn.x, TvHorn.z,
                    "On the shelf in the prop store. Hide it under any free seat."),
                PMark(PlanMarkerKind.Target, "Teleprompter", TvPrompter.x, TvPrompter.z,
                    "Works only while the studio is ON AIR. Tap it with no item selected and choose the news."),
                PMark(PlanMarkerKind.Target, "Wind machine", TvFan.x, TvFan.z,
                    "Knocks down everyone on the weather set. The boss stops there to watch the forecast."),
                PMark(PlanMarkerKind.Target, "Light console", TvLights.x, TvLights.z,
                    "Blinds everyone in the studio for a few seconds, guards included."),
                PMark(PlanMarkerKind.Target, "Coffee machine", TvCoffee.x, TvCoffee.z,
                    "Select the salt shaker and tap the machine. The boss drinks here too."),
                PMark(PlanMarkerKind.Target, "Printer", TvPrinter.x, TvPrinter.z,
                    "Tap it with no item selected: paper covers the way from the newsroom to the studio."),
                PMark(PlanMarkerKind.Target, "Intercom", TvIntercom.x, TvIntercom.z,
                    "In the control room. Tap it with no item selected and choose where to send all the guards."),
                PMark(PlanMarkerKind.Target, "Fire alarm", TvHalfX - 0.5f, TvFireAlarmZ,
                    "Everyone runs to the exit, but the guards come to the button."),
                PMark(PlanMarkerKind.Watch, "Studio guard", 19.6f, 1f,
                    "Dozes here until your first prank, then walks around the cameras.")
            };
            p.routes = new List<PlanRoute>
            {
                PRoute("Guard patrol (from the start)", new Color(1f, 0.4f, 0.4f), true,
                    -20.3f, TvAisleZ, -6.5f, TvAisleZ, -1.6f, -3.5f, 19.5f, -4f, -1.6f, -4.6f, -20.3f, -5.2f),
                PRoute("Boss route", new Color(0.8f, 0.55f, 1f), true,
                    -16f, 7.4f, -13f, TvAisleZ, -4.5f, TvAisleZ, -4.5f, 8.6f, -4.5f, TvAisleZ, 2.2f, 2.4f, 13f, 11.3f,
                    4f, 0.6f, 2f, -5f, TvCoffee.x, -8.7f, 2f, -5f, -13f, TvAisleZ)
            };
            EditorUtility.SetDirty(p);
            return p;
        }
    }
}
