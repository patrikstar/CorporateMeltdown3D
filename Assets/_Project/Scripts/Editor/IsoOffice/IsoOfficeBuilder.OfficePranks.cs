using UnityEditor;
using UnityEngine;
using CorporateMeltdown.Core;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.EditorTools
{
    public static partial class IsoOfficeBuilder
    {
        private static readonly Vector3 OfficePrinter = new Vector3(1.9f, 0f, 3.5f);
        private static readonly Vector3 GaragePrinter = new Vector3(2.4f, 0f, 1.5f);
        private static readonly Vector3 OfficeLaptop = new Vector3(-4.55f, 0.8f, 9f);
        private static readonly Vector3 OfficeMemeDrive = new Vector3(11.05f, 0f, -13.5f);

        /// <summary>
        /// A large printer by the wall, facing the camera. paperCenter and paperHalf: the part of the passage
        /// it covers with paper.
        /// </summary>
        private static void BuildPrinter(Vector3 floorPos, Vector3 paperCenter, Vector2 paperHalf)
        {
            var go = new GameObject("Printer Target");
            go.transform.SetParent(root, false);
            go.transform.position = floorPos;

            // The body shakes while printing, so the collider for the NavMesh is separate.
            var solid = new GameObject("Solid");
            solid.transform.SetParent(go.transform, false);
            var solidBox = solid.AddComponent<BoxCollider>();
            solidBox.center = new Vector3(0f, 0.55f, 0f);
            solidBox.size = new Vector3(0.95f, 1.1f, 0.65f);

            Transform body = Limb(go.transform, "Body", Vector3.zero);
            Material light = ColorMat(Col(0xd8dbe0));
            Material dark = ColorMat(Col(0x2b2f36));
            Material paper = ColorMat(Col(0xfafaf5));
            Part(body, PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), new Vector3(0.95f, 0.64f, 0.62f), light);
            Part(body, PrimitiveType.Cube, new Vector3(0f, 0.72f, 0.04f), new Vector3(0.95f, 0.08f, 0.54f), dark);
            Part(body, PrimitiveType.Cube, new Vector3(0f, 0.92f, 0.04f), new Vector3(0.95f, 0.32f, 0.54f), light);
            Part(body, PrimitiveType.Cube, new Vector3(0f, 1.1f, 0.04f), new Vector3(0.97f, 0.05f, 0.56f), dark);
            foreach (float y in new[] { 0.2f, 0.36f, 0.52f })
                Part(body, PrimitiveType.Cube, new Vector3(0f, y, -0.315f), new Vector3(0.4f, 0.03f, 0.02f), dark);
            Part(body, PrimitiveType.Cube, new Vector3(0f, 0.74f, -0.3f), new Vector3(0.5f, 0.03f, 0.3f), dark);
            Part(body, PrimitiveType.Cube, new Vector3(0f, 0.765f, -0.3f), new Vector3(0.3f, 0.02f, 0.26f), paper);
            Part(body, PrimitiveType.Cube, new Vector3(0.25f, 0.98f, -0.235f), new Vector3(0.3f, 0.14f, 0.02f), ColorMat(Col(0x3a78b5)));
            MergeChildMeshes(body);

            GameObject lamp = Part(go.transform, PrimitiveType.Sphere, new Vector3(-0.36f, 1.17f, -0.1f), new Vector3(0.15f, 0.15f, 0.15f), ColorMat(Col(0x2ecc71)));
            lamp.name = "Lamp";

            GameObject sheet = Part(go.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.27f, 0.006f, 0.37f), paper);
            sheet.name = "Sheet";
            sheet.SetActive(false);

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.7f, 0f);
            trigger.size = new Vector3(1.15f, 1.4f, 0.85f);
            go.AddComponent<PrinterTarget>().Configure(body, sheet.transform, lamp.GetComponent<Renderer>(), paperCenter, paperHalf);
        }

        /// <summary>
        /// The screen on the back wall of the meeting room and the speaker's laptop at the left edge of the
        /// table.
        /// </summary>
        private static void BuildPresentation()
        {
            var screenPos = new Vector3(-5.95f, 1.85f, 13.8f);
            Deco("PresentationFrame", screenPos + new Vector3(0f, 0f, 0.05f), new Vector3(2.56f, 1.5f, 0.06f), 0x1b1e24);

            // The object is on the floor to the left of the table: the player comes here. The tap trigger
            // covers the laptop.
            var go = new GameObject("SlideSwap Target");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(-5.8f, 0f, OfficeLaptop.z);
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(OfficeLaptop.x - go.transform.position.x, 1.05f, 0f);
            trigger.size = new Vector3(0.9f, 0.7f, 0.9f);

            // The Quad is visible from -Z, that is, from the room.
            GameObject screen = Part(go.transform, PrimitiveType.Quad, screenPos - go.transform.position, new Vector3(2.4f, 1.35f, 1f), ColorMat(Color.white));
            screen.name = "PresentationScreen";

            Transform laptop = Limb(go.transform, "Laptop", OfficeLaptop - go.transform.position);
            Material metal = ColorMat(Col(0xc3c8cf));
            Part(laptop, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.03f, 0.5f), metal);
            Part(laptop, PrimitiveType.Cube, new Vector3(-0.02f, 0.037f, 0f), new Vector3(0.2f, 0.01f, 0.42f), ColorMat(Col(0x2b2f36)));
            foreach (bool front in new[] { false, true })
            {
                GameObject lid = Part(laptop, PrimitiveType.Cube, new Vector3(front ? 0.205f : 0.22f, 0.2f, 0f),
                    front ? new Vector3(0.01f, 0.29f, 0.45f) : new Vector3(0.02f, 0.34f, 0.5f), front ? ColorMat(Col(0xff8fc7)) : metal);
                lid.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            }
            // An orange cable to the screen sets this laptop apart from the others.
            Part(laptop, PrimitiveType.Cube, new Vector3(0.05f, 0.012f, 0.5f), new Vector3(0.03f, 0.02f, 0.55f), ColorMat(Col(0xf2832b)));
            MergeChildMeshes(laptop);

            go.AddComponent<SlideSwapTarget>().Configure(screen.GetComponent<Renderer>());
        }

        private static void BuildMemeDrivePickup(Vector3 pos)
        {
            var go = new GameObject("MemeDrive Pickup");
            go.transform.SetParent(root, false);
            go.transform.position = pos;

            Transform visual = Limb(go.transform, "Visual", Vector3.zero);
            Part(visual, PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.2f, 0.32f, 0.08f), ColorMat(Col(0xff8fc7)));
            Part(visual, PrimitiveType.Cube, new Vector3(0f, 0.21f, 0f), new Vector3(0.12f, 0.12f, 0.05f), ColorMat(Col(0xb8c0c8)));

            var trigger = go.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.6f;
            go.AddComponent<Pickup>().Configure(ItemKind.MemeDrive, visual);
        }

        /// <summary>Icon of the meme flash drive: a pink body and a laughing face.</summary>
        private static void DrawMemeDriveIcon(Texture2D tex)
        {
            DrawDriveIcon(tex, new Color(1f, 0.56f, 0.78f), false);

            Color yellow = new Color(1f, 0.87f, 0.25f);
            Color ink = new Color(0.12f, 0.13f, 0.17f);
            for (int y = 24; y <= 68; y++)
            {
                for (int x = 42; x <= 86; x++)
                {
                    float dx = x - 64f, dy = y - 46f;
                    if (dx * dx + dy * dy > 20f * 20f) continue;

                    Color c = dx * dx + dy * dy > 17.5f * 17.5f ? ink : yellow;
                    float ex = Mathf.Abs(dx) - 7f;
                    if (ex * ex + (dy - 6f) * (dy - 6f) < 9f) c = ink;
                    if (dy < -1f && dx * dx / 121f + (dy + 1f) * (dy + 1f) / 100f < 1f) c = ink;
                    tex.SetPixel(x, y, c);
                }
            }
        }
    }
}
