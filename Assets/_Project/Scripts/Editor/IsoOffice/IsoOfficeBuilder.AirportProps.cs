using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using CorporateMeltdown.Core;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.EditorTools
{
    public static partial class IsoOfficeBuilder
    {
        private static readonly int[] SuitcaseColors =
        {
            0xd9534f, 0x3a78b5, 0xf5c518, 0x2e8b6f, 0x8e5bd0, 0xe67e22, 0x23262b, 0xff8fc7
        };

        // ---------- vehicles ----------

        /// <summary>
        /// Solid body of a moving object. It is not baked into the NavMesh: while the object stands, people
        /// walk around it thanks to NavMeshObstacle. Lower than 1 m so that it does not block the guards' view.
        /// </summary>
        private static NavMeshObstacle MovingBody(Transform parent, Vector3 size)
        {
            var go = new GameObject("Solid");
            go.transform.SetParent(parent, false);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            box.size = size;
            go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = size;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            return obstacle;
        }

        /// <summary>An invisible stop for vehicles: people walk through it, a vehicle does not.</summary>
        private static void VehicleStop(Vector3 center, Vector3 size)
        {
            var go = new GameObject("VehicleStop");
            go.transform.SetParent(root, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
            go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }

        /// <summary>Baggage tug, its nose points along +Z. The player takes the wheel with a tap.</summary>
        private static void BuildTug(Vector3 floorPos, float yaw)
        {
            var go = new GameObject("BaggageTug");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));

            Material body = ColorMat(Col(0xf5a623));
            Material dark = ColorMat(Col(0x23262b));
            Material light = ColorMat(Col(0xfff3c4));
            Material red = ColorMat(Col(0xd9261f));

            Transform g = Limb(go.transform, "Model", Vector3.zero);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(1.04f, 0.16f, 2.06f), dark);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.56f, 0.66f), new Vector3(1f, 0.42f, 0.74f), body);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.79f, 0.6f), new Vector3(0.8f, 0.05f, 0.5f), dark);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.48f, -0.42f), new Vector3(0.66f, 0.26f, 0.5f), dark);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.82f, -0.7f), new Vector3(0.6f, 0.42f, 0.08f), dark);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.5f, -0.88f), new Vector3(1f, 0.32f, 0.3f), body);
            foreach (float x in new[] { -0.46f, 0.46f })
                Part(g, PrimitiveType.Cube, new Vector3(x, 0.44f, -0.1f), new Vector3(0.1f, 0.2f, 1.3f), body);
            foreach (float x in new[] { -0.34f, 0.34f })
            {
                Part(g, PrimitiveType.Cube, new Vector3(x, 0.6f, 1.035f), new Vector3(0.2f, 0.14f, 0.03f), light);
                Part(g, PrimitiveType.Cube, new Vector3(x, 0.54f, -1.035f), new Vector3(0.18f, 0.1f, 0.03f), red);
            }

            // A black and yellow bumper: it is clear at once what the ram is for.
            for (int i = 0; i < 5; i++)
                Part(g, PrimitiveType.Cube, new Vector3(-0.42f + i * 0.21f, 0.34f, 1.045f), new Vector3(0.21f, 0.16f, 0.05f), i % 2 == 0 ? dark : body);

            foreach (float x in new[] { -0.5f, 0.5f })
            {
                foreach (float z in new[] { -0.65f, 0.65f })
                {
                    GameObject wheel = Part(g, PrimitiveType.Cylinder, new Vector3(x, 0.22f, z), new Vector3(0.44f, 0.08f, 0.44f), dark);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }

            // Beacon on a post and the hook.
            Part(g, PrimitiveType.Cylinder, new Vector3(-0.42f, 0.95f, -0.9f), new Vector3(0.04f, 0.35f, 0.04f), dark);
            Part(g, PrimitiveType.Sphere, new Vector3(-0.42f, 1.34f, -0.9f), new Vector3(0.18f, 0.18f, 0.18f), ColorMat(Col(0xff8c1a)));
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.32f, -1.12f), new Vector3(0.1f, 0.08f, 0.22f), dark);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.86f, 0.28f), new Vector3(0.05f, 0.24f, 0.05f), dark);
            MergeChildMeshes(g);

            Transform wheelRoot = Limb(go.transform, "SteeringWheel", new Vector3(0f, 0.99f, 0.24f));
            Part(wheelRoot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.38f, 0.015f, 0.38f), dark);
            Part(wheelRoot, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.1f), new Vector3(0.06f, 0.02f, 0.14f), body);
            MergeChildMeshes(wheelRoot);

            NavMeshObstacle obstacle = MovingBody(go.transform, new Vector3(1.1f, 0.85f, 2.1f));
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.7f, 0f);
            trigger.size = new Vector3(1.5f, 1.4f, 2.5f);

            go.AddComponent<DriveableVehicle>().Configure(new Vector2(0.55f, 1.05f), new Vector3(0f, 0f, -0.4f), 0.16f, wheelRoot, obstacle,
                PrankIds.Tug, "ROAD RAGE!");
            go.AddComponent<BaggageTrain>(); // after the vehicle: otherwise RequireComponent adds a second one
        }

        /// <summary>Baggage cart with suitcases, with a drawbar at both ends.</summary>
        private static void BuildCart(Vector3 floorPos, float yaw, System.Random rng)
        {
            var go = new GameObject("BaggageCart");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));

            Material steel = ColorMat(Col(0x8a9099));
            Material dark = ColorMat(Col(0x23262b));
            Transform g = Limb(go.transform, "Model", Vector3.zero);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), new Vector3(1f, 0.08f, 1.7f), ColorMat(Col(0x3a78b5)));
            foreach (float z in new[] { -1f, 1f })
            {
                Part(g, PrimitiveType.Cube, new Vector3(0f, 0.3f, z), new Vector3(0.07f, 0.06f, 0.34f), dark);
                Part(g, PrimitiveType.Cube, new Vector3(0f, 0.86f, z * 0.82f), new Vector3(0.96f, 0.05f, 0.05f), steel);
                foreach (float x in new[] { -0.46f, 0.46f })
                {
                    Part(g, PrimitiveType.Cube, new Vector3(x, 0.6f, z * 0.82f), new Vector3(0.05f, 0.56f, 0.05f), steel);
                    GameObject wheel = Part(g, PrimitiveType.Cylinder, new Vector3(x, 0.16f, z * 0.55f), new Vector3(0.32f, 0.05f, 0.32f), dark);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }
            MergeChildMeshes(g);

            Transform cargo = Limb(go.transform, "Cargo", Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                bool top = i >= 4;
                float h = 0.3f + (float)rng.NextDouble() * 0.14f;
                var pos = new Vector3(top ? 0f : (i % 2 == 0 ? -0.23f : 0.23f), (top ? 0.76f : 0.36f) + h * 0.5f, top ? (i == 4 ? -0.35f : 0.35f) : (i < 2 ? -0.38f : 0.38f));
                Part(cargo, PrimitiveType.Cube, pos, new Vector3(top ? 0.66f : 0.42f, h, 0.64f), ColorMat(Col(SuitcaseColors[rng.Next(SuitcaseColors.Length)])));
            }
            MergeChildMeshes(cargo);

            NavMeshObstacle obstacle = MovingBody(go.transform, new Vector3(1f, 0.9f, 1.7f));
            go.AddComponent<BaggageCart>().Configure(obstacle, cargo);
        }

        // ---------- baggage ----------

        private static Transform Suitcase(Transform parent, Vector3 localPos, Vector3 size, int rgb)
        {
            GameObject bag = Part(parent, PrimitiveType.Cube, localPos, size, ColorMat(Col(rgb)));
            bag.name = "Suitcase";
            Part(bag.transform, PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), new Vector3(0.4f, 0.12f, 0.3f), ColorMat(Col(0x23262b)));
            return bag.transform;
        }

        /// <summary>
        /// A pile of suitcases, 2.4 x 1.6 m and 1.4 m high: above the guards' eye level, so the player can hide
        /// behind it.
        /// </summary>
        private static void BuildLuggagePile(Vector3 floorPos, int seed)
        {
            var rng = new System.Random(seed);
            var go = new GameObject("LuggagePile");
            go.transform.SetParent(root, false);
            go.transform.position = floorPos;

            var bags = new List<Transform>();
            int[] perLayer = { 6, 4, 2 };
            float y = 0f;
            for (int layer = 0; layer < perLayer.Length; layer++)
            {
                const float h = 0.46f;
                int half = perLayer[layer] / 2;
                for (int i = 0; i < perLayer[layer]; i++)
                {
                    float x = (i % half - (half - 1) * 0.5f) * 0.78f + ((float)rng.NextDouble() - 0.5f) * 0.08f;
                    float z = (i < half ? -0.36f : 0.36f) * (layer == 2 ? 0.7f : 1f);
                    Transform bag = Suitcase(go.transform, new Vector3(x, y + h * 0.5f, z), new Vector3(0.7f, h - 0.02f, 0.5f - 0.1f * (float)rng.NextDouble()),
                        SuitcaseColors[rng.Next(SuitcaseColors.Length)]);
                    bag.localRotation = Quaternion.Euler(0f, ((float)rng.NextDouble() - 0.5f) * 22f, 0f);
                    bags.Add(bag);
                }
                y += h;
            }

            var solid = new GameObject("Solid");
            solid.transform.SetParent(go.transform, false);
            var box = solid.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.7f, 0f);
            box.size = new Vector3(2.4f, 1.4f, 1.5f);
            go.AddComponent<LuggagePile>().Configure(bags.ToArray(), box);
        }

        /// <summary>
        /// The belt along X from sorting (from, right) to baggage claim (to, left). The player gets off towards
        /// +Z.
        /// </summary>
        private static void BuildBaggageBelt(Vector3 from, Vector3 to)
        {
            const float top = 0.72f;
            Vector3 mid = (from + to) * 0.5f;
            float length = from.x - to.x;

            Box("BeltFrame", mid + Vector3.up * 0.34f, new Vector3(length, 0.68f, 0.96f), ColorMat(Col(0x3a3f47)));
            Deco("BeltSurface", mid + Vector3.up * (top - 0.02f), new Vector3(length, 0.04f, 0.8f), 0x1d1d1d);
            foreach (float z in new[] { -0.46f, 0.46f })
                Deco("BeltRail", mid + new Vector3(0f, top + 0.02f, z), new Vector3(length, 0.1f, 0.06f), 0x9aa0a8);

            foreach (Vector3 end in new[] { from, to })
            {
                Box("BeltHousing", end + Vector3.up * 0.8f, new Vector3(1.2f, 1.6f, 1.3f), ColorMat(Col(0x4a6a8a)));
                Deco("BeltHousingStripe", end + Vector3.up * 1.62f, new Vector3(1.22f, 0.06f, 1.32f), 0xf5c518);
            }

            // Yellow arrows on the floor: the player can climb on here.
            for (int i = 0; i < 3; i++)
                FloorLine("BeltBoarding", from.x - 2f - i * 0.6f, from.z + 1f, 0.35f, 0.5f);

            var go = new GameObject("BaggageBelt");
            go.transform.SetParent(root, false);
            go.transform.position = from + new Vector3(-2.6f, 0f, 0f);

            var rng = new System.Random(8);
            var parcels = new List<Transform>();
            const int count = 13;
            for (int i = 0; i < count; i++)
            {
                var size = new Vector3(0.5f + (float)rng.NextDouble() * 0.25f, 0.28f + (float)rng.NextDouble() * 0.22f, 0.42f);
                Vector3 pos = Vector3.Lerp(from, to, (float)i / count) + Vector3.up * (top + size.y * 0.5f) - go.transform.position;
                parcels.Add(Suitcase(go.transform, pos, size, SuitcaseColors[rng.Next(SuitcaseColors.Length)]));
            }

            // Suitcases around the hidden player: in front, behind and at the side.
            Transform cover = Limb(go.transform, "HidingBags", Vector3.zero);
            Part(cover, PrimitiveType.Cube, new Vector3(0f, 0.3f, 0.78f), new Vector3(0.72f, 0.6f, 0.3f), ColorMat(Col(SuitcaseColors[1])));
            Part(cover, PrimitiveType.Cube, new Vector3(0f, 0.34f, -0.62f), new Vector3(0.74f, 0.68f, 0.32f), ColorMat(Col(SuitcaseColors[0])));
            Part(cover, PrimitiveType.Cube, new Vector3(0.34f, 0.24f, 0.1f), new Vector3(0.14f, 0.48f, 0.8f), ColorMat(Col(SuitcaseColors[2])));
            MergeChildMeshes(cover);
            cover.gameObject.SetActive(false); // appear together with the player

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.8f, 0.1f);
            trigger.size = new Vector3(4f, 1.6f, 1.3f);
            Vector3 up = Vector3.up * top;
            go.AddComponent<BaggageBelt>().Configure(parcels.ToArray(), cover, from + up, to + up, Vector3.forward);
        }

        // ---------- terminal ----------

        /// <summary>Departures board on two posts, facing the camera (-Z).</summary>
        private static void BuildDeparturesBoard(Vector3 floorPos, string[] gates, string[] notes, Vector3[] spots, List<NpcController> passengers)
        {
            foreach (float x in new[] { -1.6f, 1.6f })
                Box("BoardPost", floorPos + new Vector3(x, 1.5f, 0f), new Vector3(0.14f, 3f, 0.14f), ColorMat(Col(0x3a3f47)));
            Deco("BoardBody", floorPos + Vector3.up * 2.5f, new Vector3(3.6f, 1.5f, 0.16f), 0x14161c);
            Deco("BoardHeader", floorPos + new Vector3(0f, 3.12f, -0.1f), new Vector3(3.4f, 0.18f, 0.04f), 0xf5c518);

            var go = new GameObject("DeparturesBoard Target");
            go.transform.SetParent(root, false);
            go.transform.position = floorPos;

            var rows = new List<Renderer>();
            int[] status = { 0x2ecc71, 0xf0ad4e, 0xd9534f, 0xf0ad4e, 0xd9534f };
            for (int i = 0; i < 5; i++)
            {
                float y = 2.88f - i * 0.22f;
                Deco("BoardFlight", floorPos + new Vector3(-1f, y, -0.1f), new Vector3(1.2f, 0.09f, 0.03f), 0xf4f4f0);
                Deco("BoardTime", floorPos + new Vector3(0.15f, y, -0.1f), new Vector3(0.5f, 0.09f, 0.03f), 0x9fd0ff);
                GameObject row = Part(go.transform, PrimitiveType.Cube, new Vector3(1.05f, y, -0.1f), new Vector3(0.8f, 0.11f, 0.03f), ColorMat(Col(status[i])));
                row.name = "BoardStatus";
                rows.Add(row.GetComponent<Renderer>());
            }

            // The console under the board shows where to come up.
            Box("BoardConsole", floorPos + new Vector3(0f, 0.5f, -0.1f), new Vector3(0.7f, 1f, 0.4f), ColorMat(Col(0x555a62)));
            Deco("BoardConsoleTop", floorPos + new Vector3(0f, 1.03f, -0.1f), new Vector3(0.74f, 0.06f, 0.44f), 0x3a78b5);

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.6f, -0.1f);
            trigger.size = new Vector3(3.6f, 3.2f, 0.8f);
            go.AddComponent<DeparturesBoardTarget>().Configure(gates, notes, spots, passengers, rows.ToArray(), floorPos + new Vector3(0f, 0f, -1.6f));
        }

        /// <summary>A gate: a window with a plane, a desk, a row of seats and a coloured sign.</summary>
        private static void BuildGate(float cx, int rgb)
        {
            // A window across the whole wall: sky, concrete and a plane.
            var wall = new Vector3(cx, 0f, AirHalfZ - 0.14f);
            Deco("GateWindow", wall + Vector3.up * 1.6f, new Vector3(8.4f, 2f, 0.06f), 0x9fd3f2);
            Deco("GateApron", wall + new Vector3(0f, 0.8f, -0.02f), new Vector3(8.4f, 0.4f, 0.06f), 0x8a9099);
            Deco("PlaneBody", wall + new Vector3(0.2f, 1.45f, -0.05f), new Vector3(5f, 0.55f, 0.05f), 0xfafaf5);
            DecoDiscZ("PlaneNose", wall + new Vector3(-2.3f, 1.45f, -0.05f), 0.55f, 0xfafaf5);
            Deco("PlaneTail", wall + new Vector3(2.5f, 1.95f, -0.05f), new Vector3(0.6f, 0.8f, 0.05f), rgb);
            Deco("PlaneWing", wall + new Vector3(0.5f, 1.28f, -0.08f), new Vector3(1.7f, 0.12f, 0.05f), 0xb8c0c8);
            DecoDiscZ("PlaneEngine", wall + new Vector3(0.1f, 1.1f, -0.1f), 0.32f, rgb);
            for (int i = 0; i < 9; i++)
                Deco("PlaneWindow", wall + new Vector3(-1.7f + i * 0.45f, 1.55f, -0.09f), new Vector3(0.16f, 0.16f, 0.02f), 0x2b4a66);
            foreach (float x in new[] { -4.2f, -1.4f, 1.4f, 4.2f })
                Deco("WindowPost", wall + new Vector3(x, 1.6f, -0.1f), new Vector3(0.1f, 2.1f, 0.08f), 0x3a3f47);

            Box("GateDesk", new Vector3(cx, 0.55f, AirGateDeskZ), new Vector3(2.2f, 1.1f, 0.7f), deskMat);
            Deco("GateDeskStripe", new Vector3(cx, 0.6f, AirGateDeskZ - 0.36f), new Vector3(2.2f, 0.3f, 0.03f), rgb);
            Deco("GateDeskTop", new Vector3(cx, 1.12f, AirGateDeskZ), new Vector3(2.3f, 0.05f, 0.8f), 0xf4f4f0);

            // Seats face the window. People walk around them like chairs, the tug is stopped by them.
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float dx in new[] { 1.9f, 2.75f, 3.6f })
                    Chair(new Vector3(cx + side * dx, 0f, AirGateSeatZ), 0f);
                VehicleStop(new Vector3(cx + side * 2.75f, 0.3f, AirGateSeatZ), new Vector3(2.4f, 0.6f, 0.6f));
            }

            // A coloured stripe on the floor leads from the hall to the desk.
            Deco("GateStripe", new Vector3(cx, 0.024f, 10.4f), new Vector3(1.1f, 0.012f, 6.4f), rgb);
        }

        /// <summary>A billboard taller than a person: blocks the guards' view.</summary>
        private static void AdStand(Vector3 floorPos, float yaw, int rgb)
        {
            Transform g = Group("AdStand", floorPos, yaw);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.85f, 0f), new Vector3(2.6f, 1.7f, 0.3f), ColorMat(Col(0x2b2f36)));
            foreach (float z in new[] { -0.16f, 0.16f })
            {
                Part(g, PrimitiveType.Cube, new Vector3(0f, 0.95f, z), new Vector3(2.4f, 1.3f, 0.02f), ColorMat(Col(rgb)));
                Part(g, PrimitiveType.Sphere, new Vector3(-0.6f, 1.05f, z), new Vector3(0.7f, 0.7f, 0.03f), ColorMat(Col(0xffe36e)));
                Part(g, PrimitiveType.Cube, new Vector3(0.5f, 0.75f, z * 1.06f), new Vector3(1f, 0.14f, 0.02f), ColorMat(Col(0xf4f4f0)));
                Part(g, PrimitiveType.Cube, new Vector3(0.5f, 1.05f, z * 1.06f), new Vector3(0.8f, 0.14f, 0.02f), ColorMat(Col(0xf4f4f0)));
            }
            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.85f, 0f);
            col.size = new Vector3(2.6f, 1.7f, 0.4f);
        }

        /// <summary>Metal detector frame: the way through is free.</summary>
        private static void MetalDetector(Vector3 floorPos, float width)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Box("DetectorPost", floorPos + new Vector3(side * width * 0.5f, 1.15f, 0f), new Vector3(0.2f, 2.3f, 0.5f), ColorMat(Col(0xd8dde3)));
                Deco("DetectorLight", floorPos + new Vector3(side * width * 0.5f, 1.9f, -0.26f), new Vector3(0.1f, 0.3f, 0.03f), 0x2ecc71);
            }
            Deco("DetectorTop", floorPos + new Vector3(0f, 2.38f, 0f), new Vector3(width + 0.2f, 0.18f, 0.5f), 0x3a78b5);
        }
    }
}
