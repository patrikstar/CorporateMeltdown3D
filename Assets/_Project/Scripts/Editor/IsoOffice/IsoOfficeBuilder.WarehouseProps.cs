using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using CorporateMeltdown.Core;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.EditorTools
{
    // Warehouse items: racks, gates, conveyor, loose stacks, forklift.
    public static partial class IsoOfficeBuilder
    {
        /// <summary>Shelf height of the top level, where a pallet for the forks is placed.</summary>
        private const float RackShelfTop = 0.95f;

        /// <summary>
        /// A two-level warehouse rack with pallets, the long side is along X. It is 1.65 m high: above the
        /// guards' eyes (1.4 m), so it blocks their view, but low enough for the camera to see people in the
        /// aisle behind it. freeTop: the middle of the top level is empty, a pallet for the forks goes there.
        /// </summary>
        private static Collider PalletRack(Vector3 floorPos, float length, System.Random rng, bool freeTop = false)
        {
            const float depth = 1.1f;
            const float height = 1.65f;
            Transform g = Group("PalletRack", floorPos, 0f);
            Material steel = ColorMat(Col(0x2e5f8f));
            Material beam = ColorMat(Col(0xe67e22));
            Material wood = ColorMat(new Color(0.7f, 0.52f, 0.3f));

            int bays = Mathf.Max(1, Mathf.RoundToInt(length / 2.3f));
            float bay = length / bays;

            for (int i = 0; i <= bays; i++)
                foreach (float z in new[] { -depth * 0.5f + 0.05f, depth * 0.5f - 0.05f })
                    Part(g, PrimitiveType.Cube, new Vector3(-length * 0.5f + i * bay, height * 0.5f, z), new Vector3(0.09f, height, 0.09f), steel);

            foreach (float y in new[] { 0.06f, 0.9f })
            {
                foreach (float z in new[] { -depth * 0.5f + 0.05f, depth * 0.5f - 0.05f })
                    Part(g, PrimitiveType.Cube, new Vector3(0f, y, z), new Vector3(length, 0.1f, 0.06f), beam);

                for (int i = 0; i < bays; i++)
                {
                    if (freeTop && y > 0.5f && i == bays / 2) continue;
                    float cx = -length * 0.5f + (i + 0.5f) * bay;
                    foreach (float side in new[] { -bay * 0.24f, bay * 0.24f })
                    {
                        if (rng.NextDouble() < 0.1) continue; // free spot

                        Part(g, PrimitiveType.Cube, new Vector3(cx + side, y + 0.09f, 0f), new Vector3(0.95f, 0.08f, 0.9f), wood);
                        float h = 0.35f + (float)rng.NextDouble() * 0.2f;
                        if (rng.NextDouble() < 0.5)
                        {
                            Part(g, PrimitiveType.Cube, new Vector3(cx + side, y + 0.13f + h * 0.5f, 0f), new Vector3(0.88f, h, 0.82f), RandomCarton(rng));
                        }
                        else
                        {
                            foreach (float dx in new[] { -0.225f, 0.225f })
                                Part(g, PrimitiveType.Cube, new Vector3(cx + side + dx, y + 0.13f + h * 0.5f, 0f), new Vector3(0.43f, h, 0.8f), RandomCarton(rng));
                        }
                    }
                }
            }

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.size = new Vector3(length + 0.1f, height, depth);
            return col;
        }

        /// <summary>
        /// Loading gate on the right wall. open: the shutter is up and the truck body is visible.
        /// </summary>
        private static void DockGate(float z, bool open)
        {
            float x = WhHalfX - WallT * 0.5f;
            const float w = 3f;
            const float h = 2.6f;

            foreach (float side in new[] { -1f, 1f })
            {
                Deco("GatePost", new Vector3(x - 0.08f, h * 0.5f, z + side * (w * 0.5f + 0.1f)), new Vector3(0.18f, h, 0.2f), 0xf1c40f);
                Deco("GateBumper", new Vector3(x - 0.14f, 0.3f, z + side * (w * 0.5f - 0.2f)), new Vector3(0.22f, 0.5f, 0.24f), 0x1a1a1a);
            }
            Deco("GateHeader", new Vector3(x - 0.08f, h + 0.1f, z), new Vector3(0.18f, 0.2f, w + 0.4f), 0xf1c40f);

            if (open)
            {
                Deco("TruckInside", new Vector3(x - 0.02f, h * 0.5f, z), new Vector3(0.04f, h, w), 0x23262b);
                Deco("GateRolled", new Vector3(x - 0.1f, h - 0.18f, z), new Vector3(0.2f, 0.36f, w), 0x9aa0a8);
                Deco("TruckCargo", new Vector3(x - 0.06f, 0.55f, z + 0.7f), new Vector3(0.06f, 1.1f, 1.1f), 0xb0824f);
                Deco("TruckCargo", new Vector3(x - 0.06f, 0.4f, z - 0.6f), new Vector3(0.06f, 0.8f, 0.9f), 0x9b7b5a);
            }
            else
            {
                Deco("GatePanel", new Vector3(x - 0.03f, h * 0.5f, z), new Vector3(0.06f, h, w), 0xb0b5bb);
                for (int i = 1; i < 6; i++)
                    Deco("GateSeam", new Vector3(x - 0.07f, h * i / 6f, z), new Vector3(0.02f, 0.04f, w), 0x8a9099);
            }

            // Signal lamp: green at open gates, red at closed ones.
            Deco("GateLamp", new Vector3(x - 0.12f, h + 0.02f, z + w * 0.5f + 0.35f), new Vector3(0.14f, 0.2f, 0.14f), open ? 0x2ecc71 : 0xd9261f);
            FloorLine("GateLine", WhHalfX - 2.4f, z - w * 0.5f - 0.1f, 4f, 0.1f);
            FloorLine("GateLine", WhHalfX - 2.4f, z + w * 0.5f + 0.1f, 4f, 0.1f);
        }

        /// <summary>
        /// A loose stack: a pallet with two stable layers and two top ones that fall at landing. The top boxes
        /// are slightly shifted so that the stack stands out among the usual ones.
        /// </summary>
        private static void LooseStack(Vector3 floorPos, Vector3 landing, System.Random rng)
        {
            Pallet(floorPos, 0f, 2, rng);

            var go = new GameObject("LooseStack Target");
            go.transform.SetParent(root, false);
            go.transform.position = floorPos;

            var boxes = new List<Transform>();
            for (int layer = 0; layer < 2; layer++)
            {
                float y = 0.11f + 0.8f + layer * 0.4f + 0.2f;
                foreach (float x in new[] { -0.3f, 0.3f })
                {
                    foreach (float z in new[] { -0.26f, 0.26f })
                    {
                        var jitter = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.14f, 0f, ((float)rng.NextDouble() - 0.5f) * 0.14f);
                        GameObject box = Part(go.transform, PrimitiveType.Cube, new Vector3(x, y, z) + jitter, new Vector3(0.54f, 0.38f, 0.46f), RandomCarton(rng));
                        box.name = "LooseBox";
                        box.transform.localRotation = Quaternion.Euler(0f, ((float)rng.NextDouble() - 0.5f) * 24f, 0f);
                        boxes.Add(box.transform);
                    }
                }
            }

            // A red tape on the top layer hints that the stack can be pushed.
            Transform top = boxes[boxes.Count - 1];
            Part(top, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), new Vector3(1.02f, 1.02f, 0.2f), ColorMat(Col(0xd23a3a)));

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.9f, 0f);
            trigger.size = new Vector3(1.4f, 1.9f, 1.2f);
            go.AddComponent<LooseStackTarget>().Configure(boxes.ToArray(), landing);
        }

        /// <summary>A conveyor along X between two housings, with the console to its right.</summary>
        private static void BuildConveyor(Vector3 from, Vector3 to)
        {
            const float beltTop = 0.8f;
            Vector3 mid = (from + to) * 0.5f;
            float length = to.x - from.x;

            Box("ConveyorFrame", mid + Vector3.up * 0.38f, new Vector3(length, 0.76f, 0.9f), ColorMat(Col(0x3a3f47)));
            Deco("ConveyorBelt", mid + Vector3.up * (beltTop - 0.02f), new Vector3(length, 0.04f, 0.74f), 0x1d1d1d);
            foreach (float z in new[] { -0.43f, 0.43f })
                Deco("ConveyorRail", mid + new Vector3(0f, beltTop + 0.03f, z), new Vector3(length, 0.1f, 0.06f), 0xf1c40f);

            // The housings at the ends hide how parcels appear and disappear.
            foreach (Vector3 end in new[] { from, to })
            {
                Box("ConveyorHousing", end + Vector3.up * 0.75f, new Vector3(1.3f, 1.5f, 1.2f), ColorMat(Col(0x4a6a8a)));
                Deco("ConveyorHousingStripe", end + Vector3.up * 1.52f, new Vector3(1.32f, 0.06f, 1.22f), 0xf1c40f);
            }

            var rng = new System.Random(12);
            var parcels = new List<Transform>();
            var go = new GameObject("Conveyor Target");
            go.transform.SetParent(root, false);
            go.transform.position = WhConveyorPanel;
            for (int i = 0; i < 9; i++)
            {
                var size = new Vector3(0.4f + (float)rng.NextDouble() * 0.25f, 0.25f + (float)rng.NextDouble() * 0.2f, 0.4f);
                Vector3 pos = Vector3.Lerp(from, to, i / 9f) + Vector3.up * (beltTop + size.y * 0.5f) - WhConveyorPanel;
                GameObject parcel = Part(go.transform, PrimitiveType.Cube, pos, size, RandomCarton(rng));
                parcel.name = "Parcel";
                parcels.Add(parcel.transform);
            }

            // Console: post, slanted panel, indicator.
            Box("ConveyorPanelPost", WhConveyorPanel + Vector3.up * 0.5f, new Vector3(0.3f, 1f, 0.3f), ColorMat(Col(0x555a62)));
            Deco("ConveyorPanelTop", WhConveyorPanel + Vector3.up * 1.1f, new Vector3(0.7f, 0.25f, 0.45f), 0xe6a626);
            Deco("ConveyorPanelButton", WhConveyorPanel + new Vector3(0.18f, 1.25f, 0f), new Vector3(0.16f, 0.08f, 0.16f), 0xd9261f);
            GameObject lamp = Part(go.transform, PrimitiveType.Sphere, new Vector3(-0.15f, 1.32f, 0f), new Vector3(0.22f, 0.22f, 0.22f), ColorMat(Col(0x2ecc71)));

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.75f, 0f);
            trigger.size = new Vector3(1.1f, 1.5f, 1.1f);

            Vector3 up = Vector3.up * beltTop;
            go.AddComponent<ConveyorTarget>().Configure(parcels.ToArray(), from + up, to + up,
                WhConveyorPanel + new Vector3(0f, 0f, -1.6f), lamp.GetComponent<Renderer>());
        }

        // ---------- forklift ----------

        /// <summary>
        /// A forklift, the forks point along +Z. No colliders. loaded: there is a pallet with boxes on the
        /// forks. carriage: a separate node for the forks if they have to rise.
        /// </summary>
        private static void ForkliftModel(Transform parent, bool loaded, Transform carriage = null)
        {
            Transform g = Limb(parent, "Forklift", Vector3.zero);
            Material body = ColorMat(Col(0xe6a626));
            Material dark = ColorMat(Col(0x23262b));
            Material steel = ColorMat(Col(0x8a9099));

            // Frame, counterweight, cab floor, seat, front panel.
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.3f, -0.2f), new Vector3(0.95f, 0.24f, 1.5f), dark);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.6f, -0.75f), new Vector3(0.98f, 0.62f, 0.5f), body);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.6f, -0.32f), new Vector3(0.6f, 0.36f, 0.4f), dark);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.46f), new Vector3(0.92f, 0.5f, 0.14f), body);
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.98f, 0.36f), new Vector3(0.3f, 0.02f, 0.3f), dark);

            // Wheels.
            foreach (float x in new[] { -0.46f, 0.46f })
            {
                foreach (float z in new[] { -0.7f, 0.4f })
                {
                    GameObject wheel = Part(g, PrimitiveType.Cylinder, new Vector3(x, 0.22f, z), new Vector3(0.44f, 0.08f, 0.44f), dark);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }

            // Roof on posts, made of two beams so that the driver is visible from above.
            foreach (float x in new[] { -0.42f, 0.42f })
            {
                foreach (float z in new[] { -0.85f, 0.46f })
                    Part(g, PrimitiveType.Cube, new Vector3(x, 1.4f, z), new Vector3(0.06f, 1.3f, 0.06f), dark);
                Part(g, PrimitiveType.Cube, new Vector3(x, 2.05f, -0.2f), new Vector3(0.08f, 0.06f, 1.4f), dark);
            }
            Part(g, PrimitiveType.Cube, new Vector3(0f, 2.05f, -0.85f), new Vector3(0.9f, 0.06f, 0.08f), dark);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 2.05f, 0.46f), new Vector3(0.9f, 0.06f, 0.08f), dark);
            Part(g, PrimitiveType.Sphere, new Vector3(0f, 2.14f, -0.85f), new Vector3(0.16f, 0.16f, 0.16f), ColorMat(Col(0xf29933)));

            // Mast and forks.
            foreach (float x in new[] { -0.28f, 0.28f })
            {
                Part(g, PrimitiveType.Cube, new Vector3(x, 1.05f, 0.62f), new Vector3(0.08f, 2f, 0.1f), steel);
                Part(carriage != null ? carriage : g, PrimitiveType.Cube, new Vector3(x, 0.16f, 1.1f), new Vector3(0.12f, 0.05f, 0.95f), steel);
            }
            Part(g, PrimitiveType.Cube, new Vector3(0f, 1.95f, 0.62f), new Vector3(0.6f, 0.08f, 0.08f), steel);

            if (carriage != null)
            {
                foreach (float y in new[] { 0.2f, 0.62f })
                    Part(carriage, PrimitiveType.Cube, new Vector3(0f, y, 0.69f), new Vector3(0.86f, 0.07f, 0.05f), dark);
                MergeChildMeshes(carriage);
            }

            if (loaded)
            {
                Part(g, PrimitiveType.Cube, new Vector3(0f, 0.23f, 1.15f), new Vector3(1f, 0.08f, 0.85f), ColorMat(new Color(0.7f, 0.52f, 0.3f)));
                Part(g, PrimitiveType.Cube, new Vector3(-0.24f, 0.5f, 1.15f), new Vector3(0.46f, 0.46f, 0.75f), ColorMat(CartonColors[0]));
                Part(g, PrimitiveType.Cube, new Vector3(0.24f, 0.44f, 1.15f), new Vector3(0.44f, 0.34f, 0.7f), ColorMat(CartonColors[2]));
            }

            MergeChildMeshes(g);
        }

        /// <summary>
        /// A free forklift: the player takes the wheel with a tap. Drives like the tug but slower, and carries
        /// pallets.
        /// </summary>
        private static void BuildPlayerForklift(Vector3 floorPos, float yaw)
        {
            var go = new GameObject("PlayerForklift");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));

            Transform carriage = Limb(go.transform, "Forks", Vector3.zero);
            ForkliftModel(go.transform, false, carriage);
            carriage.localPosition = new Vector3(0f, ForkliftForks.LoweredY, 0f);

            NavMeshObstacle obstacle = MovingBody(go.transform, new Vector3(1f, 0.85f, 2f));
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.05f, 0.2f);
            trigger.size = new Vector3(1.4f, 2.1f, 2.8f);

            var vehicle = go.AddComponent<DriveableVehicle>();
            vehicle.Configure(new Vector2(0.5f, 1f), new Vector3(0f, 0f, -0.3f), 0.3f, null, obstacle, PrankIds.Forklift, "FORKLIFTED!");
            vehicle.SetSpeed(4.6f, 2.4f);
            go.AddComponent<ForkliftForks>().Configure(carriage); // after the vehicle: otherwise RequireComponent adds a second one
        }

        /// <summary>
        /// A pallet that the forks can lift. Green straps set it apart from the usual ones. rack: the rack it
        /// stands on, or null.
        /// </summary>
        private static void BuildCargoPallet(Vector3 floorPos, float yaw, System.Random rng, Collider rack = null)
        {
            var go = new GameObject("CargoPallet");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));

            Material wood = ColorMat(new Color(0.7f, 0.52f, 0.3f));
            Material strap = ColorMat(Col(0x2ecc71));
            Transform deck = Limb(go.transform, "Deck", Vector3.zero);
            foreach (float z in new[] { -0.42f, 0f, 0.42f })
                Part(deck, PrimitiveType.Cube, new Vector3(0f, 0.04f, z), new Vector3(1.2f, 0.08f, 0.12f), wood);
            Part(deck, PrimitiveType.Cube, new Vector3(0f, 0.095f, 0f), new Vector3(1.2f, 0.03f, 1f), wood);
            MergeChildMeshes(deck);

            var boxes = new List<Transform>();
            for (int layer = 0; layer < 2; layer++)
            {
                foreach (float x in new[] { -0.3f, 0.3f })
                {
                    foreach (float z in new[] { -0.26f, 0.26f })
                    {
                        GameObject box = Part(go.transform, PrimitiveType.Cube, new Vector3(x, 0.31f + layer * 0.4f, z), new Vector3(0.58f, 0.38f, 0.48f), RandomCarton(rng));
                        box.name = "CargoBox";
                        Part(box.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.16f, 1.03f, 1.03f), strap);
                        boxes.Add(box.transform);
                    }
                }
            }

            NavMeshObstacle obstacle = MovingBody(go.transform, new Vector3(1.2f, 0.91f, 1f));
            go.AddComponent<CargoPallet>().Configure(boxes.ToArray(), obstacle.GetComponent<Collider>(), obstacle, rack);
        }

        /// <summary>
        /// A forklift with a driver: a regular NPC with a route. The person's animator is removed and the
        /// driver is frozen in a sitting pose, so NpcController moves and tips over the whole vehicle.
        /// </summary>
        private static void BuildForkliftNpc(Vector3 spawn, Vector3[] points, float[] waits, float yaw, NpcProfile profile, Transform player)
        {
            var look = new HumanoidLook
            {
                shirt = new Color(1f, 0.55f, 0.1f), pants = new Color(0.24f, 0.28f, 0.36f),
                skin = Skins[1], hair = Hairs[1], cap = true, accent = new Color(1f, 0.85f, 0.15f)
            };
            Transform t = BuildNpc("Forklift", spawn, points, waits, yaw, look, profile, player, seated: true, label: "Dino - Forklift driver");

            Transform model = t.Find("Model");
            Object.DestroyImmediate(model.GetComponent<HumanoidAnimator>());
            model.localPosition = new Vector3(0f, -0.12f, -0.3f);
            foreach (string hip in new[] { "HipL", "HipR" })
            {
                model.Find(hip).localRotation = Quaternion.Euler(-90f, 0f, 0f);
                model.Find(hip + "/Knee").localRotation = Quaternion.Euler(70f, 0f, 0f);
            }
            foreach (string arm in new[] { "Spine/ArmL", "Spine/ArmR" })
            {
                model.Find(arm).localRotation = Quaternion.Euler(-30f, 0f, 0f);
                model.Find(arm + "/Elbow").localRotation = Quaternion.Euler(-45f, 0f, 0f);
            }

            ForkliftModel(t, true);

            var agent = t.GetComponent<NavMeshAgent>();
            agent.radius = 0.6f;
            agent.acceleration = 6f;
            agent.avoidancePriority = 20; // others give way
        }
    }
}
