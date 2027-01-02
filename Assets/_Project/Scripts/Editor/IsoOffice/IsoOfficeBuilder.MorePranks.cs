using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CorporateMeltdown.Core;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.EditorTools
{
    // Часть IsoOfficeBuilder: кресло босса, кулер, микрофон, стол с этикетками, бутылочки и рожок.
    public static partial class IsoOfficeBuilder
    {
        private static readonly Vector3 OfficeLaxative = new Vector3(15.45f, 0.95f, 13.4f);
        private static readonly Vector3 OfficeGlue = new Vector3(3.45f, 1.1f, 9.15f);
        private static readonly Vector3 OfficeHorn = new Vector3(1.35f, 1.5f, -13.5f);
        private static readonly Vector3 OfficeMicrophone = new Vector3(-10.1f, 0f, -12f);
        private static readonly Vector3 GarageGlue = new Vector3(8.8f, 1.8f, -7.4f);
        private static readonly Vector3 GarageHorn = new Vector3(10.2f, 1.8f, -7.4f);
        private static readonly Vector3 WhGlue = new Vector3(-2.2f, 2f, 13.6f);
        private static readonly Vector3 WhHorn = new Vector3(-1f, 2f, 13.6f);
        private static readonly Vector3 WhIntercom = new Vector3(-13.6f, 0f, -12.4f);
        private static readonly Vector3 WhLabelDesk = new Vector3(13.2f, 0f, -2.95f);

        /// <summary>Кресло босса: на него можно сесть, его можно намазать клеем. Модель отдельная, чтобы она могла уйти вместе с боссом.</summary>
        private static void BuildBossChair(Vector3 floorPos, float yaw)
        {
            AddSeat(floorPos, yaw, SeatKind.Chair, 0f);
            Seat seat = root.GetChild(root.childCount - 1).GetComponent<Seat>();

            var go = new GameObject("BossChair Target");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));

            Transform chair = Limb(go.transform, "Chair", Vector3.zero);
            Material leather = ColorMat(Col(0x5b2222));
            Part(chair, PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(0.62f, 0.12f, 0.6f), leather);
            Part(chair, PrimitiveType.Cube, new Vector3(0f, 0.95f, -0.3f), new Vector3(0.62f, 0.95f, 0.1f), leather);
            Part(chair, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.08f, 0.2f, 0.08f), chairMat);
            Part(chair, PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(0.5f, 0.03f, 0.5f), chairMat);
            MergeChildMeshes(chair);

            GameObject glue = Part(chair, PrimitiveType.Cylinder, new Vector3(0f, 0.525f, 0.03f), new Vector3(0.42f, 0.008f, 0.4f), ColorMat(Col(0xf7f7e8)));
            glue.name = "Glue";
            glue.SetActive(false);

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.75f, 0f);
            trigger.size = new Vector3(1f, 1.5f, 1f);
            go.AddComponent<GlueChairTarget>().Configure(seat, chair, glue);
        }

        private static void BuildCoolerTarget(Vector3 cooler, Vector3 drinkSpot, Vector3 queueStart)
        {
            var go = new GameObject("Cooler Target");
            go.transform.SetParent(root, false);
            go.transform.position = cooler;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.7f, 0f);
            trigger.size = new Vector3(1f, 1.4f, 1f);
            go.AddComponent<CoolerTarget>().Configure(drinkSpot, queueStart);
        }

        /// <summary>Микрофон громкой связи на подставке высотой top.</summary>
        private static void BuildMicrophone(Vector3 floorPos, float top, string[] texts, string[] notes, Vector3[] places)
        {
            Deco("MicBase", floorPos + Vector3.up * (top + 0.05f), new Vector3(0.34f, 0.1f, 0.26f), 0x2b2f36);
            Deco("MicButton", floorPos + new Vector3(0.09f, top + 0.12f, -0.03f), new Vector3(0.09f, 0.05f, 0.09f), 0xd9261f);
            DecoCyl("MicStem", floorPos + new Vector3(-0.07f, top + 0.1f, 0f), 0.02f, 0.3f, 0x9aa0a8);
            DecoCyl("MicHead", floorPos + new Vector3(-0.07f, top + 0.38f, 0f), 0.065f, 0.14f, 0xf1c40f);

            var go = new GameObject("Microphone Target");
            go.transform.SetParent(root, false);
            go.transform.position = floorPos;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, top + 0.2f, 0f);
            trigger.size = new Vector3(0.9f, 0.9f, 0.9f);
            go.AddComponent<MicrophoneTarget>().Configure(texts, notes, places);
        }

        /// <summary>Стол с принтером этикеток. wrongAddress: куда погрузчик отвезёт груз.</summary>
        private static void BuildLabelDesk(Vector3 floorPos, Vector3 wrongAddress)
        {
            Box("LabelDesk", floorPos + Vector3.up * 0.4f, new Vector3(1.1f, 0.8f, 0.7f), deskMat);
            Deco("LabelPrinter", floorPos + new Vector3(-0.28f, 0.92f, 0f), new Vector3(0.34f, 0.24f, 0.34f), 0x3a78b5);
            Deco("LabelStrip", floorPos + new Vector3(-0.28f, 0.86f, -0.24f), new Vector3(0.18f, 0.02f, 0.2f), 0xfafaf5);
            int[] labels = { 0xf5c518, 0xd9261f, 0x2ecc71 };
            for (int i = 0; i < labels.Length; i++)
                DecoCyl("LabelRoll", floorPos + new Vector3(0.05f + i * 0.2f, 0.8f, 0.05f), 0.08f, 0.12f, labels[i]);

            var go = new GameObject("LabelSwap Target");
            go.transform.SetParent(root, false);
            go.transform.position = floorPos;

            var rng = new System.Random(17);
            var boxes = new List<Transform>();
            for (int i = 0; i < 8; i++)
            {
                GameObject box = Part(go.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.54f, 0.38f, 0.46f), RandomCarton(rng));
                box.name = "WrongCargo";
                box.SetActive(false);
                boxes.Add(box.transform);
            }

            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.7f, 0f);
            trigger.size = new Vector3(1.4f, 1.4f, 1.1f);
            go.AddComponent<LabelSwapTarget>().Configure(boxes.ToArray(), wrongAddress);
        }

        // ---------- предметы ----------

        private static void PrankPickup(string name, Vector3 pos, ItemKind kind, Transform visual)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            visual.SetParent(go.transform, false);
            var trigger = go.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.5f;
            go.AddComponent<Pickup>().Configure(kind, visual);
        }

        private static void BuildBottlePickup(string name, Vector3 pos, ItemKind kind, int rgb)
        {
            Transform visual = new GameObject("Visual").transform;
            Part(visual, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.18f, 0.13f, 0.18f), ColorMat(Col(rgb)));
            Part(visual, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.185f, 0.05f, 0.185f), ColorMat(Col(0x3a78b5)));
            Part(visual, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.09f, 0.06f, 0.09f), ColorMat(Col(0xd9261f)));
            PrankPickup(name, pos, kind, visual);
        }

        private static void BuildAirHornPickup(Vector3 pos)
        {
            Transform visual = new GameObject("Visual").transform;
            Part(visual, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.17f, 0.14f, 0.17f), ColorMat(Col(0xe0261f)));
            GameObject tube = Part(visual, PrimitiveType.Cylinder, new Vector3(0.1f, 0.2f, 0f), new Vector3(0.08f, 0.14f, 0.08f), ColorMat(Col(0xf4f4f0)));
            tube.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            GameObject bell = Part(visual, PrimitiveType.Cylinder, new Vector3(0.26f, 0.2f, 0f), new Vector3(0.2f, 0.03f, 0.2f), ColorMat(Col(0xf4f4f0)));
            bell.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            PrankPickup("AirHorn Pickup", pos, ItemKind.AirHorn, visual);
        }

        // ---------- иконки ----------

        private static readonly Color IconInk = new Color(0.12f, 0.13f, 0.17f);

        /// <summary>Рисует иконку: paint возвращает цвет точки или прозрачный.</summary>
        private static void PaintIcon(Texture2D tex, System.Func<float, float, Color> paint)
        {
            for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                    tex.SetPixel(x, y, paint(x + 0.5f, y + 0.5f));
        }

        private static Color BottlePixel(float x, float y, Color body, Color label, bool drop)
        {
            float m = Mathf.Abs(x - 64f);
            if (y > 92f && y < 114f && m < 13f) return m > 9.5f || y > 110f ? IconInk : new Color(0.85f, 0.15f, 0.12f);

            float half = y < 78f ? 30f : 30f - (y - 78f) * 1.3f; // плечики сужаются к крышке
            if (y < 12f || y > 92f || m > half) return Color.clear;
            if (m > half - 4f || y < 16f) return IconInk;
            if (y < 28f || y > 66f) return body;

            // Капля или молния на этикетке.
            float dy = y - 44f;
            bool mark = drop
                ? m * m + dy * dy < 100f || (dy > 0f && dy < 18f && m < (18f - dy) * 0.6f)
                : Mathf.Abs(x - 64f - (dy > 0f ? 4f : -4f) + dy * -0.4f) < 5f && Mathf.Abs(dy) < 15f;
            return mark ? Color.white : label;
        }

        private static void DrawLaxativeIcon(Texture2D tex)
        {
            PaintIcon(tex, (x, y) => BottlePixel(x, y, new Color(0.56f, 0.36f, 0.82f), new Color(0.23f, 0.47f, 0.71f), false));
        }

        private static void DrawGlueIcon(Texture2D tex)
        {
            PaintIcon(tex, (x, y) => BottlePixel(x, y, new Color(0.95f, 0.95f, 0.9f), new Color(0.95f, 0.6f, 0.15f), true));
        }

        /// <summary>Красный баллон с белым раструбом вправо.</summary>
        private static void DrawAirHornIcon(Texture2D tex)
        {
            PaintIcon(tex, (x, y) =>
            {
                float can = Mathf.Abs(x - 42f);
                if (y >= 12f && y <= 82f && can <= 21f)
                {
                    if (can > 17f || y < 16f || y > 78f) return IconInk;
                    return y > 34f && y < 50f ? Color.white : new Color(0.88f, 0.15f, 0.12f);
                }

                float half = x < 78f ? 8f : 8f + (x - 78f) * 0.6f;
                float d = Mathf.Abs(y - 88f);
                if (x < 32f || x > 116f || d > half) return Color.clear;
                return d > half - 4f || x < 36f || x > 112f ? IconInk : new Color(0.93f, 0.94f, 0.96f);
            });
        }
    }
}
