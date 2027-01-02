using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.EditorTools
{
    // TV studio items: sets, cameras, lights, wind machine, props.
    public static partial class IsoOfficeBuilder
    {
        /// <summary>A screen on the back wall: a frame and a bright picture.</summary>
        private static void WallScreen(Vector3 center, float w, float h, int rgb)
        {
            Deco("ScreenFrame", center, new Vector3(w, h, 0.06f), 0x14141a);
            Deco("ScreenPicture", center + new Vector3(0f, 0f, -0.035f), new Vector3(w - 0.14f, h - 0.14f, 0.02f), rgb);
            Deco("ScreenCaption", center + new Vector3(0f, -h * 0.28f, -0.05f), new Vector3(w * 0.7f, h * 0.12f, 0.02f), 0xf4f4f0);
        }

        /// <summary>
        /// News set: a podium, the anchors' desk and a backdrop with the city. seats: the middle between the
        /// anchors.
        /// </summary>
        private static void NewsSet(Vector3 seats)
        {
            DecoCyl("NewsPodium", seats + new Vector3(0f, 0.022f, -0.4f), 2.5f, 0.02f, 0x2e5f8f);
            DecoCyl("NewsPodiumInner", seats + new Vector3(0f, 0.044f, -0.4f), 2.25f, 0.01f, 0x3a78b5);

            Vector3 desk = seats + new Vector3(0f, 0f, -0.95f);
            Box("NewsDesk", desk + Vector3.up * 0.4f, new Vector3(3.6f, 0.8f, 0.7f), ColorMat(Col(0xf4f4f0)));
            Deco("NewsDeskTop", desk + Vector3.up * 0.83f, new Vector3(3.8f, 0.06f, 0.85f), 0x1b1e24);
            Deco("NewsDeskStripe", desk + new Vector3(0f, 0.45f, -0.36f), new Vector3(3.6f, 0.2f, 0.03f), 0xd9261f);
            foreach (float x in new[] { -0.9f, 0.9f })
            {
                Chair(new Vector3(seats.x + x, 0f, seats.z), 180f);
                Deco("AnchorPapers", desk + new Vector3(x, 0.87f, 0.1f), new Vector3(0.4f, 0.02f, 0.28f), 0xfafaf5);
                DecoCyl("AnchorMug", desk + new Vector3(x + 0.35f, 0.86f, 0f), 0.05f, 0.11f, 0xd9261f);
            }

            // Backdrop: the city at night and a red headline bar.
            var back = new Vector3(seats.x, 0f, 13.84f);
            Deco("NewsBackdrop", back + Vector3.up * 1.4f, new Vector3(7.4f, 2.6f, 0.08f), 0x1d2a4a);
            var rng = new System.Random(4);
            for (int i = 0; i < 14; i++)
            {
                float h = 0.5f + (float)rng.NextDouble() * 0.9f;
                Deco("Skyline", back + new Vector3(-3.4f + i * 0.52f, 0.5f + h * 0.5f, -0.05f), new Vector3(0.44f, h, 0.03f), i % 2 == 0 ? 0x3a5a8c : 0x2e4870);
                Deco("SkylineWindow", back + new Vector3(-3.4f + i * 0.52f, 0.35f + h, -0.07f), new Vector3(0.1f, 0.1f, 0.02f), 0xf2d15c);
            }
            Deco("NewsBanner", back + new Vector3(0f, 2.35f, -0.06f), new Vector3(6.4f, 0.36f, 0.04f), 0xd9261f);
            Deco("NewsBannerText", back + new Vector3(0f, 2.35f, -0.09f), new Vector3(4.4f, 0.12f, 0.02f), 0xf4f4f0);
        }

        /// <summary>Weather set: a green screen with a map, the sun and clouds.</summary>
        private static void WeatherSet(Vector3 presenter)
        {
            var back = new Vector3(presenter.x + 0.1f, 0f, 13.84f);
            Deco("GreenScreen", back + Vector3.up * 1.4f, new Vector3(7.6f, 2.7f, 0.06f), 0x2ecc71);
            Deco("GreenFloor", new Vector3(back.x, 0.026f, 12f), new Vector3(7.6f, 0.02f, 3.6f), 0x27ae60);

            // The country map is made of several rectangles.
            Deco("MapPiece", back + new Vector3(-1.9f, 1.3f, -0.05f), new Vector3(1.8f, 1.3f, 0.03f), 0xe8dcc0);
            Deco("MapPiece", back + new Vector3(-2.7f, 1.6f, -0.05f), new Vector3(0.9f, 0.9f, 0.03f), 0xe8dcc0);
            Deco("MapPiece", back + new Vector3(-1f, 1.05f, -0.05f), new Vector3(0.8f, 0.6f, 0.03f), 0xe8dcc0);

            DecoDiscZ("WeatherSun", back + new Vector3(2.4f, 2f, -0.06f), 0.9f, 0xf5c518);
            foreach (Vector2 cloud in new[] { new Vector2(1.2f, 1.5f), new Vector2(-2.3f, 1.9f) })
            {
                DecoDiscZ("Cloud", back + new Vector3(cloud.x, cloud.y, -0.09f), 0.5f, 0xf4f4f0);
                DecoDiscZ("Cloud", back + new Vector3(cloud.x + 0.3f, cloud.y + 0.08f, -0.1f), 0.6f, 0xf4f4f0);
                DecoDiscZ("Cloud", back + new Vector3(cloud.x + 0.62f, cloud.y, -0.09f), 0.45f, 0xf4f4f0);
            }
        }

        /// <summary>
        /// A studio camera on a pedestal, the lens points along yaw. prompter: teleprompter glass in front of
        /// the lens.
        /// </summary>
        private static void StudioCamera(Vector3 floorPos, float yaw, bool prompter)
        {
            Transform g = Group("StudioCamera", floorPos, yaw);
            Material dark = ColorMat(Col(0x23262b));
            Material grey = ColorMat(Col(0x555a62));
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.8f, 0.1f, 0.8f), dark);
            Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 0f), new Vector3(0.18f, 0.5f, 0.18f), grey);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 1.25f, -0.05f), new Vector3(0.4f, 0.42f, 0.8f), dark);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 1.53f, -0.2f), new Vector3(0.3f, 0.16f, 0.3f), grey);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 1.25f, 0.42f), new Vector3(0.24f, 0.24f, 0.2f), grey);
            Part(g, PrimitiveType.Cube, new Vector3(0.21f, 1.3f, -0.1f), new Vector3(0.02f, 0.12f, 0.4f), ColorMat(Col(0xd9261f)));
            foreach (float x in new[] { -0.3f, 0.3f })
                Part(g, PrimitiveType.Cube, new Vector3(x, 1.1f, -0.55f), new Vector3(0.05f, 0.05f, 0.5f), grey);

            if (prompter)
            {
                GameObject glass = Part(g, PrimitiveType.Cube, new Vector3(0f, 1.35f, 0.72f), new Vector3(0.8f, 0.6f, 0.03f), ColorMat(Col(0x4cb2b2)));
                glass.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
                Part(g, PrimitiveType.Cube, new Vector3(0f, 1.02f, 0.68f), new Vector3(0.84f, 0.06f, 0.5f), ColorMat(Col(0xf2832b)));
            }

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(0.7f, 1.6f, 0.9f);
        }

        private static void BuildTeleprompterTarget(Vector3 cameraPos)
        {
            var go = new GameObject("Teleprompter Target");
            go.transform.SetParent(root, false);
            go.transform.position = cameraPos;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0.2f);
            trigger.size = new Vector3(1.2f, 2f, 1.6f);
            go.AddComponent<TeleprompterTarget>();
        }

        /// <summary>
        /// ON AIR signs above the doors and on the back wall, the broadcast timer and the studio bounds.
        /// </summary>
        private static void BuildBroadcast(List<NpcController> anchors)
        {
            var go = new GameObject("BroadcastStudio");
            go.transform.SetParent(root, false);

            var signs = new List<Renderer>();
            foreach (float x in new[] { 5.5f, 18.5f })
            {
                Deco("OnAirPole", new Vector3(x, 1.1f, TvStudioZ), new Vector3(0.1f, 2.2f, 0.1f), 0x3a3f47);
                signs.Add(OnAirSign(go.transform, new Vector3(x, 2.3f, TvStudioZ), 1.1f, 0.4f));
            }
            signs.Add(OnAirSign(go.transform, new Vector3(11.1f, 2.5f, 13.8f), 1.3f, 0.5f));

            go.AddComponent<BroadcastStudio>().Configure(signs.ToArray(), anchors, TvNewsDesk,
                new Vector2(0f, TvStudioZ), new Vector2(TvHalfX, TvHalfZ), new Vector3(11.1f, 3.5f, 13.8f));
        }

        private static Renderer OnAirSign(Transform parent, Vector3 pos, float w, float h)
        {
            Deco("OnAirFrame", pos + new Vector3(0f, 0f, 0.03f), new Vector3(w + 0.12f, h + 0.12f, 0.1f), 0x14141a);
            GameObject face = Part(parent, PrimitiveType.Cube, pos + new Vector3(0f, 0f, -0.03f), new Vector3(w, h, 0.04f), ColorMat(Col(0x4c1a1a)));
            face.name = "OnAirFace";
            Deco("OnAirText", pos + new Vector3(0f, 0f, -0.06f), new Vector3(w * 0.7f, h * 0.22f, 0.02f), 0xf4f4f0);
            return face.GetComponent<Renderer>();
        }

        /// <summary>A large fan that blows towards -X at the area center ± half.</summary>
        private static void BuildWindMachine(Vector3 floorPos, Vector3 center, Vector2 half)
        {
            var go = new GameObject("WindMachine Target");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, 270f, 0f)); // local +Z points towards -X

            Material cage = ColorMat(Col(0xf1c40f));
            Material dark = ColorMat(Col(0x23262b));
            Transform frame = Limb(go.transform, "Frame", Vector3.zero);
            Part(frame, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(1.5f, 0.16f, 0.9f), dark);
            foreach (float x in new[] { -0.8f, 0.8f })
                Part(frame, PrimitiveType.Cube, new Vector3(x, 1.05f, 0f), new Vector3(0.12f, 2f, 0.4f), cage);
            foreach (float y in new[] { 0.25f, 1.95f })
                Part(frame, PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(1.7f, 0.12f, 0.4f), cage);
            Part(frame, PrimitiveType.Cube, new Vector3(0f, 1.1f, -0.25f), new Vector3(0.4f, 0.4f, 0.4f), dark);
            MergeChildMeshes(frame);

            Transform blades = Limb(go.transform, "Blades", new Vector3(0f, 1.1f, 0.05f));
            Material metal = ColorMat(Col(0xb8c0c8));
            for (int i = 0; i < 3; i++)
            {
                GameObject blade = Part(blades, PrimitiveType.Cube, Vector3.zero, new Vector3(1.4f, 0.2f, 0.03f), metal);
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
            }
            Part(blades, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.24f, 0.24f, 0.16f), ColorMat(Col(0xd9261f)));
            MergeChildMeshes(blades);

            GameObject sheet = Part(go.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.27f, 0.01f, 0.37f), ColorMat(Col(0xfafaf5)));
            sheet.name = "Sheet";
            sheet.SetActive(false);

            var solid = new GameObject("Solid");
            solid.transform.SetParent(go.transform, false);
            var solidBox = solid.AddComponent<BoxCollider>();
            solidBox.center = new Vector3(0f, 1f, 0f);
            solidBox.size = new Vector3(1.7f, 2f, 0.9f);

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.05f, 0f);
            trigger.size = new Vector3(1.9f, 2.2f, 1.2f);
            go.AddComponent<WindMachineTarget>().Configure(blades, sheet.transform, center, half);
        }

        /// <summary>Light console by the right wall and spotlights on trusses above the sets.</summary>
        private static void BuildLightConsole(Vector3 floorPos)
        {
            Box("LightConsole", floorPos + Vector3.up * 0.45f, new Vector3(0.9f, 0.9f, 2f), ColorMat(Col(0x3a3f47)));
            Deco("LightConsoleTop", floorPos + new Vector3(-0.05f, 0.93f, 0f), new Vector3(0.8f, 0.06f, 1.9f), 0x1b1e24);
            int[] faders = { 0xf1c40f, 0xe67e22, 0xd9261f, 0x2ecc71, 0x3a78b5 };
            for (int i = 0; i < 10; i++)
                Deco("LightFader", floorPos + new Vector3(-0.25f + (i / 5) * 0.3f, 0.98f, -0.7f + (i % 5) * 0.35f), new Vector3(0.12f, 0.06f, 0.1f), faders[i % 5]);

            var go = new GameObject("StudioLights Target");
            go.transform.SetParent(root, false);
            go.transform.position = floorPos;

            // Trusses are under the ceiling along the back wall so that they do not cover people.
            var lamps = new List<Renderer>();
            Deco("LightTruss", new Vector3(11f, 3.15f, 12.9f), new Vector3(21.6f, 0.1f, 0.1f), 0x3a3f47);
            Deco("LightTruss", new Vector3(11f, 3.35f, 12.9f), new Vector3(21.6f, 0.06f, 0.06f), 0x3a3f47);
            foreach (float x in new[] { 3.2f, 5.4f, 7.6f, 9.8f, 12.8f, 15f, 17.2f, 19.4f })
            {
                Deco("LampBody", new Vector3(x, 2.95f, 12.9f), new Vector3(0.34f, 0.34f, 0.36f), 0x23262b);
                GameObject lens = Part(go.transform, PrimitiveType.Cube, new Vector3(x, 2.9f, 12.7f) - floorPos, new Vector3(0.28f, 0.28f, 0.06f), ColorMat(Col(0xf2c766)));
                lens.name = "LampLens";
                lamps.Add(lens.GetComponent<Renderer>());
            }

            var lightGo = new GameObject("Flash");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.position = new Vector3(11f, 6f, 7f);
            Light flash = lightGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 18f;
            flash.intensity = 60f;
            flash.shadows = LightShadows.None;
            flash.enabled = false;

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.7f, 0f);
            trigger.size = new Vector3(1.1f, 1.4f, 2.2f);
            go.AddComponent<StudioLightsTarget>().Configure(lamps.ToArray(), flash);
        }

        // ---------- props ----------

        /// <summary>
        /// A black case on wheels with metal corners, above chest height: blocks the guards' view.
        /// </summary>
        private static void FlightCase(Vector3 floorPos, float length)
        {
            Box("FlightCase", floorPos + Vector3.up * 0.68f, new Vector3(length, 1.16f, 0.8f), ColorMat(Col(0x2b2f36)));
            foreach (float y in new[] { 0.12f, 0.9f, 1.26f })
                Deco("FlightCaseEdge", floorPos + Vector3.up * y, new Vector3(length + 0.04f, 0.06f, 0.84f), 0x9aa0a8);
            Deco("FlightCaseLabel", floorPos + new Vector3(0f, 0.55f, -0.41f), new Vector3(0.5f, 0.3f, 0.02f), 0xf1c40f);
        }

        /// <summary>A rack with costumes.</summary>
        private static void CostumeRail(Vector3 floorPos, float l, float yaw)
        {
            Transform g = Group("CostumeRail", floorPos, yaw);
            Material steel = ColorMat(Col(0x9aa0a8));
            foreach (float x in new[] { -l * 0.5f, l * 0.5f })
                Part(g, PrimitiveType.Cube, new Vector3(x, 0.85f, 0f), new Vector3(0.05f, 1.7f, 0.05f), steel);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 1.7f, 0f), new Vector3(l, 0.05f, 0.05f), steel);

            int[] clothes = { 0xd9534f, 0xf5c518, 0x3a78b5, 0x8e5bd0, 0x2ecc71, 0xf4f4f0, 0xff8fc7, 0x23262b };
            int n = Mathf.FloorToInt((l - 0.2f) / 0.25f);
            for (int i = 0; i < n; i++)
                Part(g, PrimitiveType.Cube, new Vector3(-l * 0.5f + 0.2f + i * 0.25f, 1.15f - 0.06f * (i % 3), 0f),
                    new Vector3(0.14f, 0.95f + 0.1f * (i % 3), 0.44f), ColorMat(Col(clothes[i % clothes.Length])));

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.85f, 0f);
            col.size = new Vector3(l, 1.7f, 0.5f);
        }

        /// <summary>A giant rubber duck from a children's show.</summary>
        private static void RubberDuck(Vector3 floorPos)
        {
            Transform g = Group("RubberDuck", floorPos, 205f);
            Material yellow = ColorMat(Col(0xf5c518));
            Material orange = ColorMat(Col(0xf2832b));
            Material black = ColorMat(Col(0x14141a));
            Part(g, PrimitiveType.Sphere, new Vector3(0f, 0.6f, 0f), new Vector3(1.3f, 1.15f, 1.7f), yellow);
            Part(g, PrimitiveType.Sphere, new Vector3(0f, 1.45f, 0.4f), new Vector3(0.9f, 0.9f, 0.9f), yellow);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 1.38f, 0.9f), new Vector3(0.42f, 0.12f, 0.36f), orange);
            Part(g, PrimitiveType.Sphere, new Vector3(0f, 0.85f, -0.8f), new Vector3(0.5f, 0.5f, 0.5f), yellow);
            foreach (float x in new[] { -0.22f, 0.22f })
                Part(g, PrimitiveType.Sphere, new Vector3(x, 1.6f, 0.77f), new Vector3(0.14f, 0.18f, 0.1f), black);
            foreach (float x in new[] { -0.62f, 0.62f })
                Part(g, PrimitiveType.Sphere, new Vector3(x, 0.7f, -0.1f), new Vector3(0.2f, 0.5f, 0.9f), yellow);

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(1.3f, 1.8f, 1.7f);
        }

        /// <summary>A cardboard castle for a history show.</summary>
        private static void CardboardCastle(Vector3 floorPos)
        {
            Transform g = Group("CardboardCastle", floorPos, 0f);
            Material card = ColorMat(CartonColors[2]);
            Material dark = ColorMat(CartonColors[1]);
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 1f, 0.3f), card);
            for (int i = 0; i < 4; i++)
                Part(g, PrimitiveType.Cube, new Vector3(-0.75f + i * 0.5f, 1.1f, 0f), new Vector3(0.26f, 0.22f, 0.3f), card);
            foreach (float x in new[] { -1.35f, 1.35f })
            {
                Part(g, PrimitiveType.Cube, new Vector3(x, 0.75f, 0f), new Vector3(0.6f, 1.5f, 0.5f), dark);
                Part(g, PrimitiveType.Cube, new Vector3(x, 1.6f, 0f), new Vector3(0.74f, 0.2f, 0.6f), card);
                Part(g, PrimitiveType.Cube, new Vector3(x + 0.16f, 2.05f, 0f), new Vector3(0.3f, 0.2f, 0.02f), ColorMat(Col(0xd9261f)));
                Part(g, PrimitiveType.Cube, new Vector3(x, 1.95f, 0f), new Vector3(0.03f, 0.5f, 0.03f), dark);
            }
            Part(g, PrimitiveType.Cube, new Vector3(0f, 0.35f, 0.16f), new Vector3(0.6f, 0.7f, 0.02f), ColorMat(Col(0x4a3b2f)));

            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(3.3f, 1.5f, 0.6f);
        }
    }
}
