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
    public static partial class IsoOfficeBuilder
    {
        // ---------- pranks: items and objects ----------

        private static void BuildPrankItems()
        {
            // The wet floor sign is by the cart in the storage room.
            BuildWetSignPickup(new Vector3(18.5f, 0.7f, 6.5f));

            // The salt shaker is on the dining table in the kitchen.
            BuildSaltPickup(new Vector3(11.4f, 1.0f, 7.6f));
        }

        private static void BuildSaltPickup(Vector3 pos)
        {
            var salt = new GameObject("SaltShaker Pickup");
            salt.transform.SetParent(root, false);
            salt.transform.position = pos;
            Transform saltVisual = new GameObject("Visual").transform;
            saltVisual.SetParent(salt.transform, false);
            Part(saltVisual, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.17f, 0.12f, 0.17f), ColorMat(Col(0xf4f4f0)));
            Part(saltVisual, PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), new Vector3(0.18f, 0.03f, 0.18f), ColorMat(Col(0x8a9099)));
            var saltTrigger = salt.AddComponent<SphereCollider>();
            saltTrigger.isTrigger = true;
            saltTrigger.radius = 0.6f;
            salt.AddComponent<Pickup>().Configure(ItemKind.SaltShaker, saltVisual);
        }

        private static void BuildWetSignPickup(Vector3 pos)
        {
            var sign = new GameObject("WetFloorSign Pickup");
            sign.transform.SetParent(root, false);
            sign.transform.position = pos;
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
        }

        private static void BuildPrankTargets()
        {
            AddVenue("Conference", new Vector3(-2f, 0f, 9f), VenueKind.Conference, 2.2f);
            AddVenue("Kitchen", new Vector3(9.5f, 0f, 6.0f), VenueKind.Kitchen, 1.8f);
            AddVenue("Lobby", new Vector3(0f, 0f, -2.3f), VenueKind.Lobby, 2.5f);

            AddRoutinePoint("Coffee", new Vector3(6.4f, 0f, 12.2f), RoutineKind.Coffee, "Need coffee...", "Mmm, caffeine.");
            AddRoutinePoint("Cooler", new Vector3(13.2f, 0f, 4.3f), RoutineKind.Water, "Hydration time.", "Ahh, cold water.");

            // Coffee machine: a tap trigger, the indicator changes colour while there is salt inside.
            var coffee = new GameObject("CoffeeMachine Target");
            coffee.transform.SetParent(root, false);
            coffee.transform.position = new Vector3(6.4f, 1.25f, 13.3f);
            var coffeeBox = coffee.AddComponent<BoxCollider>();
            coffeeBox.isTrigger = true;
            coffeeBox.size = new Vector3(1.1f, 1.4f, 1.1f);
            Transform led = root.Find("CoffeeMachineRed");
            coffee.AddComponent<CoffeeMachineTarget>().Configure(led != null ? led.GetComponent<Renderer>() : null);

            // Server rack: a tap without an item pulls out a cable.
            var rack = new GameObject("ServerRack Target");
            rack.transform.SetParent(root, false);
            rack.transform.position = new Vector3(19.3f, 1.0f, -13.3f);
            var rackBox = rack.AddComponent<BoxCollider>();
            rackBox.isTrigger = true;
            rackBox.size = new Vector3(1.3f, 2.2f, 1.2f);
            rack.AddComponent<ServerRackTarget>();

            // Fire alarm button on the right wall: a red box, a white handle, a siren above.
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

        /// <summary>
        /// Coffee machine on a counter 1 m high: the model, the indicator and the target for salt. counter: the
        /// point on the floor under it.
        /// </summary>
        private static void BuildCoffeeTarget(Vector3 counter)
        {
            Deco("CoffeeMachine", counter + Vector3.up * 1.27f, new Vector3(0.36f, 0.5f, 0.36f), 0x2b2b2b);
            DecoCyl("CoffeePot", counter + new Vector3(0f, 1.04f, -0.18f), 0.07f, 0.16f, 0x1d1d1d);
            GameObject led = Deco("CoffeeLed", counter + new Vector3(0f, 1.4f, -0.19f), new Vector3(0.3f, 0.08f, 0.02f), 0xc0392b);
            led.AddComponent<DoNotCombine>();

            var coffee = new GameObject("CoffeeMachine Target");
            coffee.transform.SetParent(root, false);
            coffee.transform.position = counter + Vector3.up * 1.25f;
            var box = coffee.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.1f, 1.4f, 1.1f);
            coffee.AddComponent<CoffeeMachineTarget>().Configure(led.GetComponent<Renderer>());
        }

        /// <summary>
        /// Fire alarm button on the right wall of a level halfX * 2 wide. assemblyPoint: where the staff run.
        /// </summary>
        private static void BuildFireAlarm(float halfX, float z, Vector3 assemblyPoint)
        {
            float wallX = halfX - WallT * 0.5f - 0.03f;
            Deco("FireAlarmBox", new Vector3(wallX - 0.04f, 1.4f, z), new Vector3(0.1f, 0.34f, 0.24f), 0xc0392b);
            Deco("FireAlarmPlate", new Vector3(wallX - 0.1f, 1.4f, z), new Vector3(0.03f, 0.2f, 0.14f), 0xf4f4f0);
            Deco("FireAlarmLever", new Vector3(wallX - 0.13f, 1.42f, z), new Vector3(0.03f, 0.1f, 0.05f), 0x8e1b12);
            Deco("FireAlarmSiren", new Vector3(wallX - 0.06f, 1.72f, z), new Vector3(0.14f, 0.12f, 0.14f), 0xff8c1a);

            var assembly = new GameObject("FireAssembly");
            assembly.transform.SetParent(root, false);
            assembly.transform.position = assemblyPoint;

            var fire = new GameObject("FireAlarm Target");
            fire.transform.SetParent(root, false);
            fire.transform.position = new Vector3(halfX - 0.5f, 1.2f, z);
            var box = fire.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.0f, 1.4f, 1.2f);
            fire.AddComponent<FireAlarmTarget>().Configure(assembly.transform);
        }

        /// <summary>
        /// Main entrance: glass doors in the left wall of the lobby and an EXIT sign. The player leaves the
        /// level through them.
        /// </summary>
        private static void BuildEntrance(float x = -20f, float zc = -11f)
        {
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

        /// <summary>Sign icon: a yellow A-shaped figure with an exclamation mark.</summary>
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

        /// <summary>Salt shaker icon: a white body with a grey lid and holes.</summary>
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

        /// <summary>
        /// Flash drive icon: a body with a metal connector. accent sets the body colour (empty is blue, virus
        /// is red).
        /// </summary>
        private static void DrawDriveIcon(Texture2D tex, Color accent, bool skull)
        {
            int size = tex.width;
            Color outline = new Color(0.12f, 0.13f, 0.17f);
            Color metal = new Color(0.78f, 0.8f, 0.84f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    float dx = Mathf.Abs(x - 64f);

                    bool body = y >= 12 && y <= 82 && dx <= 28f;
                    bool plug = y > 82 && y <= 112 && dx <= 17f;
                    if (!body && !plug) continue;

                    Color c = plug ? metal : accent;
                    if (body && (dx > 24f || y < 16 || y > 78)) c = outline;
                    if (plug && (dx > 14f || y > 108)) c = outline;
                    if (plug && y > 92 && y < 104 && (Mathf.Abs(x - 57f) < 3f || Mathf.Abs(x - 71f) < 3f)) c = outline;

                    // A skull on the virus drive: a white circle with two eyes.
                    if (skull && body)
                    {
                        float sx = x - 64f, sy = y - 44f;
                        if (sx * sx + sy * sy < 17f * 17f) c = Color.white;
                        if ((x - 57f) * (x - 57f) + (y - 47f) * (y - 47f) < 16f || (x - 71f) * (x - 71f) + (y - 47f) * (y - 47f) < 16f) c = outline;
                    }
                    tex.SetPixel(x, y, c);
                }
            }
        }

        private static void DrawBlankDriveIcon(Texture2D tex) { DrawDriveIcon(tex, new Color(0.3f, 0.55f, 0.95f), false); }

        private static void DrawFlashDriveIcon(Texture2D tex) { DrawDriveIcon(tex, new Color(0.9f, 0.25f, 0.25f), true); }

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
            go.AddComponent<DoNotCombine>();
            return go.transform;
        }
    }
}
