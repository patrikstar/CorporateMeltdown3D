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
    // Часть IsoOfficeBuilder: RoomDetails.
    public static partial class IsoOfficeBuilder
    {
        // ---------- детали остальных комнат ----------

        private static Color Col(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }

        /// <summary>Декор без коллайдера (не влияет на NavMesh).</summary>
        private static GameObject Deco(string name, Vector3 center, Vector3 size, int rgb)
        {
            GameObject go = Box(name, center, size, ColorMat(Col(rgb)));
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject DecoCyl(string name, Vector3 basePos, float radius, float height, int rgb)
        {
            GameObject go = Cylinder(name, basePos, radius, height, ColorMat(Col(rgb)));
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Круглая плоская деталь, повёрнутая лицом по оси Z (часы, ручки).</summary>
        private static void DecoDiscZ(string name, Vector3 center, float diameter, int rgb)
        {
            GameObject go = Cylinder(name, center, 0.5f, 1f, ColorMat(Col(rgb)));
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(diameter, 0.02f, diameter);
        }

        /// <summary>Рамка с картинкой на стене. alongX = true для стены x=20 (смотрит в -X), иначе стена z=14 (смотрит в -Z).</summary>
        private static void Frame(Vector3 center, float w, float h, int inner, bool alongX)
        {
            Vector3 outer = alongX ? new Vector3(0.05f, h, w) : new Vector3(w, h, 0.05f);
            Vector3 inn = alongX ? new Vector3(0.06f, h - 0.12f, w - 0.12f) : new Vector3(w - 0.12f, h - 0.12f, 0.06f);
            Deco("Frame", center, outer, 0x3b2a1e);
            Vector3 shift = alongX ? new Vector3(-0.005f, 0f, 0f) : new Vector3(0f, 0f, -0.005f);
            Deco("FrameArt", center + shift, inn, inner);
        }

        private static float BackZ => HalfZ - WallT * 0.5f - 0.03f;
        private static float SideX => HalfX - WallT * 0.5f - 0.03f;

        private static void DeskClutter(Vector3 top, int seed)
        {
            var r = new System.Random(seed);
            int[] mugs = { 0xd9534f, 0x4f8fd9, 0xe8e8e8, 0x5cb85c, 0xf0ad4e };
            Deco("Papers", top + new Vector3(-0.5f, 0.02f, 0.12f), new Vector3(0.28f, 0.03f, 0.36f), 0xf4f4ef);
            Deco("Papers2", top + new Vector3(-0.46f, 0.045f, 0.1f), new Vector3(0.26f, 0.02f, 0.3f), 0xe4e6ea);
            DecoCyl("Mug", top + new Vector3(-0.68f, 0f, -0.12f), 0.05f, 0.1f, mugs[r.Next(mugs.Length)]);
            Deco("Phone", top + new Vector3(0.45f, 0.02f, 0.2f), new Vector3(0.16f, 0.04f, 0.2f), 0x222428);
            if (r.Next(2) == 0)
            {
                DecoCyl("LampBase", top + new Vector3(0.7f, 0f, 0.15f), 0.07f, 0.03f, 0x333333);
                DecoCyl("LampPole", top + new Vector3(0.7f, 0.03f, 0.15f), 0.012f, 0.35f, 0x333333);
                Deco("LampHead", top + new Vector3(0.7f, 0.4f, 0.1f), new Vector3(0.18f, 0.05f, 0.14f), 0xf2d15c);
            }
            Deco("Sticky", top + new Vector3(0.25f, 0.34f, -0.17f), new Vector3(0.08f, 0.08f, 0.01f), r.Next(2) == 0 ? 0xffe36e : 0xff9ec4);
        }

        private static void Bin(Vector3 pos, int rgb)
        {
            DecoCyl("Bin", pos, 0.17f, 0.4f, rgb);
            DecoCyl("BinRim", pos + Vector3.up * 0.4f, 0.18f, 0.03f, 0x222222);
        }

        private static void BuildRoomDetails()
        {
            // ----- Open space: мелочи на столах и корзины -----
            foreach (float rowOffset in new[] { 1.5f, -3.5f })
            {
                foreach (float cx in new[] { -13f, 0f, 13f })
                {
                    int seed = (int)(cx * 7f + rowOffset * 13f) + 100;
                    DeskClutter(new Vector3(cx - 1f, 0.75f, rowOffset - 1.7f), seed);
                    DeskClutter(new Vector3(cx + 1f, 0.75f, rowOffset - 1.7f), seed + 1);
                    Bin(new Vector3(cx, 0f, rowOffset - 2.05f), 0x4a4f57);
                }
            }

            // ----- Кабинет босса -----
            Deco("BossDeskPad", new Vector3(-14f, 0.805f, 9.05f), new Vector3(1.3f, 0.015f, 0.6f), 0x2a2420);
            Deco("BossNameplate", new Vector3(-14f, 0.84f, 8.45f), new Vector3(0.5f, 0.07f, 0.1f), 0xd4af37);
            DecoCyl("BossPenCup", new Vector3(-12.9f, 0.8f, 9.1f), 0.05f, 0.1f, 0x333333);
            Deco("BossPapers", new Vector3(-15.1f, 0.82f, 9f), new Vector3(0.4f, 0.04f, 0.3f), 0xf4f4ef);
            DecoCyl("BossLampBase", new Vector3(-15.4f, 0.8f, 9.3f), 0.08f, 0.03f, 0xb8860b);
            DecoCyl("BossLampPole", new Vector3(-15.4f, 0.83f, 9.3f), 0.015f, 0.4f, 0xb8860b);
            Deco("BossLampShade", new Vector3(-15.4f, 1.28f, 9.3f), new Vector3(0.28f, 0.16f, 0.28f), 0x2f6b4f);
            Deco("BossChairTop", new Vector3(-14f, 1.15f, 10.62f), new Vector3(0.62f, 0.7f, 0.1f), 0x5b2222);
            Deco("BossChairSeat", new Vector3(-14f, 0.5f, 10.3f), new Vector3(0.62f, 0.12f, 0.6f), 0x5b2222);
            ChairFacing(new Vector3(-15.4f, 0f, 7.7f), new Vector3(-15.4f, 0f, 9f));
            ChairFacing(new Vector3(-12.6f, 0f, 7.7f), new Vector3(-12.6f, 0f, 9f));

            // Диван и журнальный столик у левой стены.
            Box("BossSofa", new Vector3(-19.2f, 0.25f, 11f), new Vector3(1f, 0.5f, 2.6f), ColorMat(Col(0x4a3b2f)));
            Deco("BossSofaBack", new Vector3(-19.7f, 0.7f, 11f), new Vector3(0.2f, 0.6f, 2.6f), 0x3a2e24);
            Deco("BossSofaArmA", new Vector3(-19.2f, 0.55f, 9.8f), new Vector3(1f, 0.25f, 0.2f), 0x3a2e24);
            Deco("BossSofaArmB", new Vector3(-19.2f, 0.55f, 12.2f), new Vector3(1f, 0.25f, 0.2f), 0x3a2e24);
            Deco("BossSofaCushion", new Vector3(-19.0f, 0.55f, 10.4f), new Vector3(0.7f, 0.12f, 0.8f), 0x6b5642);
            Deco("BossSofaCushion2", new Vector3(-19.0f, 0.55f, 11.6f), new Vector3(0.7f, 0.12f, 0.8f), 0x6b5642);
            Box("BossCoffeeTable", new Vector3(-17.9f, 0.2f, 11f), new Vector3(0.7f, 0.4f, 1.3f), ColorMat(Col(0x6b4a2f)));
            Deco("BossTableGlass", new Vector3(-17.9f, 0.41f, 11f), new Vector3(0.74f, 0.02f, 1.34f), 0xa8c6d9);

            // Книги на полке и шкаф с наградами.
            int[] bookCols = { 0xc0392b, 0x2e86c1, 0x27ae60, 0xf1c40f, 0x8e44ad, 0xe67e22, 0x1abc9c, 0xecf0f1 };
            var br = new System.Random(21);
            foreach (float y in new[] { 0.55f, 1.05f, 1.55f })
            {
                float x = -18.7f;
                while (x < -15.4f)
                {
                    float w = 0.08f + (float)br.NextDouble() * 0.08f;
                    float h = 0.28f + (float)br.NextDouble() * 0.14f;
                    Deco("Book", new Vector3(x, y - 0.05f + h * 0.5f, 13.18f), new Vector3(w, h, 0.18f), bookCols[br.Next(bookCols.Length)]);
                    x += w + 0.01f;
                }
            }
            Deco("ShelfBoardA", new Vector3(-17f, 0.5f, 13.17f), new Vector3(4f, 0.03f, 0.22f), 0x4a3a2a);
            Deco("ShelfBoardB", new Vector3(-17f, 1f, 13.17f), new Vector3(4f, 0.03f, 0.22f), 0x4a3a2a);
            Deco("ShelfBoardC", new Vector3(-17f, 1.5f, 13.17f), new Vector3(4f, 0.03f, 0.22f), 0x4a3a2a);
            Deco("Trophy", new Vector3(-14.9f, 2.1f, 13.2f), new Vector3(0.14f, 0.28f, 0.14f), 0xd4af37);

            // Дипломы на задней стене и глобус.
            Frame(new Vector3(-14f, 2f, BackZ), 0.8f, 0.55f, 0xe8dcc0, false);
            Frame(new Vector3(-12.6f, 2f, BackZ), 0.8f, 0.55f, 0xc9d6e3, false);
            Frame(new Vector3(-11.2f, 2f, BackZ), 0.55f, 0.55f, 0xd9a8a0, false);
            DecoCyl("GlobeStand", new Vector3(-9.2f, 0f, 12.4f), 0.04f, 0.9f, 0x333333);
            DecoCyl("GlobeBase", new Vector3(-9.2f, 0f, 12.4f), 0.22f, 0.05f, 0x333333);
            GameObject globe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            globe.name = "Globe";
            globe.transform.SetParent(root, false);
            globe.transform.position = new Vector3(-9.2f, 1.15f, 12.4f);
            globe.transform.localScale = Vector3.one * 0.5f;
            globe.GetComponent<MeshRenderer>().sharedMaterial = ColorMat(Col(0x3a78b5));
            Object.DestroyImmediate(globe.GetComponent<Collider>());
            Bin(new Vector3(-16.2f, 0f, 9.2f), 0x2e2e2e);

            // ----- Переговорная -----
            foreach (float x in new[] { -4f, -2f, 0f })
            {
                Deco("ConfPaperA", new Vector3(x, 0.805f, 8.35f), new Vector3(0.4f, 0.01f, 0.3f), 0xf4f4ef);
                Deco("ConfPaperB", new Vector3(x, 0.805f, 9.65f), new Vector3(0.4f, 0.01f, 0.3f), 0xf4f4ef);
                Deco("ConfLaptopA", new Vector3(x - 0.55f, 0.84f, 8.3f), new Vector3(0.35f, 0.04f, 0.25f), 0x9aa0a8);
                DecoCyl("ConfCupB", new Vector3(x + 0.55f, 0.8f, 9.7f), 0.045f, 0.09f, 0xffffff);
            }
            Deco("ConfPhone", new Vector3(-2f, 0.82f, 9f), new Vector3(0.3f, 0.04f, 0.3f), 0x222428);
            DecoCyl("ConfJug", new Vector3(-1.2f, 0.8f, 9f), 0.09f, 0.28f, 0x9fd3e8);
            DecoCyl("ConfJug2", new Vector3(-2.8f, 0.8f, 9f), 0.09f, 0.28f, 0x9fd3e8);

            // Доска: рамка, лоток, пометки и часы.
            Deco("WhiteboardFrame", new Vector3(-2f, 1.2f, 13.6f), new Vector3(4.15f, 1.75f, 0.06f), 0x9aa0a8);
            Deco("WhiteboardGlass", new Vector3(-2f, 1.2f, 13.58f), new Vector3(3.95f, 1.55f, 0.03f), 0xf7f9fb);
            Deco("WhiteboardTray", new Vector3(-2f, 0.35f, 13.5f), new Vector3(3.2f, 0.05f, 0.15f), 0x9aa0a8);
            Deco("BoardLine1", new Vector3(-2.6f, 1.7f, 13.55f), new Vector3(1.4f, 0.04f, 0.01f), 0x2e86c1);
            Deco("BoardLine2", new Vector3(-2.4f, 1.5f, 13.55f), new Vector3(1.0f, 0.04f, 0.01f), 0xc0392b);
            Deco("BoardLine3", new Vector3(-1.2f, 1.1f, 13.55f), new Vector3(1.8f, 0.04f, 0.01f), 0x27ae60);
            Deco("BoardChart", new Vector3(-2.7f, 0.95f, 13.55f), new Vector3(0.9f, 0.5f, 0.01f), 0xdfe9f3);
            Deco("BoardBar1", new Vector3(-3f, 0.8f, 13.54f), new Vector3(0.12f, 0.2f, 0.01f), 0x2e86c1);
            Deco("BoardBar2", new Vector3(-2.7f, 0.87f, 13.54f), new Vector3(0.12f, 0.35f, 0.01f), 0xc0392b);
            Deco("BoardBar3", new Vector3(-2.4f, 0.93f, 13.54f), new Vector3(0.12f, 0.45f, 0.01f), 0x27ae60);
            DecoDiscZ("WallClock", new Vector3(1.2f, 2.3f, BackZ), 0.5f, 0xf2f2f2);
            DecoDiscZ("WallClockRim", new Vector3(1.2f, 2.3f, BackZ + 0.01f), 0.56f, 0x222222);

            // Сервант, флипчарт и корзина.
            Box("ConfCredenza", new Vector3(3.5f, 0.45f, 9f), new Vector3(0.6f, 0.9f, 3f), ColorMat(Col(0x7a5a3a)));
            DecoCyl("Thermos1", new Vector3(3.5f, 0.9f, 8.3f), 0.07f, 0.3f, 0xb0b5bb);
            DecoCyl("Thermos2", new Vector3(3.5f, 0.9f, 8.7f), 0.07f, 0.3f, 0xb0b5bb);
            for (int i = 0; i < 5; i++)
                DecoCyl("CupStack", new Vector3(3.4f, 0.9f + i * 0.07f, 9.6f), 0.05f, 0.07f, 0xffffff);
            Deco("Snacks", new Vector3(3.5f, 0.95f, 10.2f), new Vector3(0.35f, 0.1f, 0.5f), 0xe9c46a);
            Deco("FlipchartLegA", new Vector3(-7.4f, 0.8f, 12f), new Vector3(0.05f, 1.6f, 0.05f), 0x333333);
            Deco("FlipchartLegB", new Vector3(-6.6f, 0.8f, 12f), new Vector3(0.05f, 1.6f, 0.05f), 0x333333);
            Deco("FlipchartPad", new Vector3(-7f, 1.35f, 11.95f), new Vector3(0.85f, 0.95f, 0.04f), 0xf7f7f2);
            Deco("FlipchartMark", new Vector3(-7f, 1.45f, 11.93f), new Vector3(0.5f, 0.05f, 0.01f), 0xc0392b);
            Deco("FlipchartMark2", new Vector3(-7f, 1.25f, 11.93f), new Vector3(0.4f, 0.05f, 0.01f), 0x2e86c1);
            Bin(new Vector3(3.3f, 0f, 12.6f), 0x4a4f57);

            // ----- Кухня -----
            Deco("CounterTop", new Vector3(9f, 1.02f, 13.3f), new Vector3(6.1f, 0.04f, 0.9f), 0x30343a);
            Deco("SinkBasin", new Vector3(11.2f, 1.045f, 13.3f), new Vector3(0.7f, 0.02f, 0.5f), 0xb8c0c8);
            DecoCyl("Faucet", new Vector3(11.2f, 1.04f, 13.6f), 0.02f, 0.3f, 0xb8c0c8);
            Deco("FaucetNeck", new Vector3(11.2f, 1.34f, 13.5f), new Vector3(0.04f, 0.04f, 0.22f), 0xb8c0c8);
            Deco("Microwave", new Vector3(7.3f, 1.25f, 13.3f), new Vector3(0.6f, 0.38f, 0.45f), 0xc8ccd2);
            Deco("MicrowaveDoor", new Vector3(7.2f, 1.25f, 13.07f), new Vector3(0.38f, 0.28f, 0.02f), 0x1d2a33);
            Deco("CoffeeMachine", new Vector3(6.4f, 1.27f, 13.3f), new Vector3(0.36f, 0.5f, 0.36f), 0x2b2b2b);
            Deco("CoffeeMachineRed", new Vector3(6.4f, 1.4f, 13.11f), new Vector3(0.3f, 0.08f, 0.02f), 0xc0392b);
            DecoCyl("CoffeePot", new Vector3(6.4f, 1.04f, 13.12f), 0.07f, 0.16f, 0x1d1d1d);
            Deco("Toaster", new Vector3(8.2f, 1.1f, 13.3f), new Vector3(0.3f, 0.14f, 0.2f), 0xcfd3d8);
            Deco("DishRack", new Vector3(10.2f, 1.1f, 13.3f), new Vector3(0.5f, 0.14f, 0.35f), 0xe4e6ea);
            Deco("UpperCabinetA", new Vector3(7.2f, 2.2f, 13.62f), new Vector3(2.2f, 0.8f, 0.5f), 0xb0824f);
            Deco("UpperCabinetB", new Vector3(10.8f, 2.2f, 13.62f), new Vector3(2.2f, 0.8f, 0.5f), 0xb0824f);
            Deco("CabHandleA", new Vector3(7.2f, 1.95f, 13.36f), new Vector3(0.6f, 0.03f, 0.03f), 0x333333);
            Deco("CabHandleB", new Vector3(10.8f, 1.95f, 13.36f), new Vector3(0.6f, 0.03f, 0.03f), 0x333333);
            Deco("CabDoorLine", new Vector3(7.2f, 2.2f, 13.36f), new Vector3(0.02f, 0.78f, 0.02f), 0x6b4a2f);
            Deco("CabDoorLine2", new Vector3(10.8f, 2.2f, 13.36f), new Vector3(0.02f, 0.78f, 0.02f), 0x6b4a2f);

            // Торговый автомат и холодильник.
            Deco("VendingPanel", new Vector3(5f, 1.35f, 12.83f), new Vector3(0.75f, 1.05f, 0.03f), 0x9fd3e8);
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 3; col++)
                    Deco("VendItem", new Vector3(4.75f + col * 0.25f, 1.7f - row * 0.25f, 12.81f), new Vector3(0.15f, 0.14f, 0.02f), (row + col) % 2 == 0 ? 0xe74c3c : 0xf1c40f);
            Deco("VendSlot", new Vector3(5f, 0.45f, 12.83f), new Vector3(0.6f, 0.2f, 0.03f), 0x1a1a1a);
            Deco("FridgeHandle", new Vector3(12.65f, 1.1f, 12.12f), new Vector3(0.05f, 0.5f, 0.05f), 0x9aa0a8);
            Deco("FreezerLine", new Vector3(13f, 1.35f, 12.14f), new Vector3(0.9f, 0.02f, 0.02f), 0x777777);
            Deco("FridgeMagnet", new Vector3(13.2f, 1.55f, 12.12f), new Vector3(0.1f, 0.1f, 0.01f), 0xe74c3c);
            Deco("FridgeNote", new Vector3(13.0f, 1.0f, 12.12f), new Vector3(0.14f, 0.18f, 0.01f), 0xffe36e);

            // Обеденные столы: скатерти, подносы, кружки.
            foreach (Vector3 t in new[] { new Vector3(8f, 0f, 8f), new Vector3(11f, 0f, 8f) })
            {
                DecoCyl("TableTop", t + Vector3.up * 0.8f, 0.85f, 0.03f, 0xf3ead2);
                DecoCyl("Tray", t + new Vector3(0.2f, 0.83f, 0.15f), 0.2f, 0.02f, 0xe67e22);
                DecoCyl("LunchCup", t + new Vector3(-0.3f, 0.83f, -0.2f), 0.05f, 0.1f, 0xffffff);
                Deco("Napkins", t + new Vector3(-0.1f, 0.85f, 0.3f), new Vector3(0.15f, 0.04f, 0.15f), 0xf1f1f1);
            }
            Bin(new Vector3(13.3f, 0f, 7f), 0x3b3f45);
            Bin(new Vector3(13.3f, 0f, 6.3f), 0x2e86c1);
            Frame(new Vector3(12.5f, 2.4f, BackZ), 0.9f, 0.6f, 0xf4c27a, false);

            // ----- Лобби -----
            Deco("ReceptionTop", new Vector3(-12f, 1.12f, -12f), new Vector3(5.1f, 0.05f, 1.1f), 0x7a5a3a);
            Deco("ReceptionFront", new Vector3(-12f, 0.55f, -11.47f), new Vector3(4.6f, 0.75f, 0.04f), 0x2e5f8f);
            Deco("ReceptionLogo", new Vector3(-12f, 0.65f, -11.44f), new Vector3(0.9f, 0.35f, 0.02f), 0xf1c40f);
            Deco("ReceptionLogo2", new Vector3(-12f, 0.65f, -11.43f), new Vector3(0.4f, 0.15f, 0.02f), 0x2e5f8f);
            Deco("ReceptionPhone", new Vector3(-10.8f, 1.17f, -12f), new Vector3(0.2f, 0.06f, 0.25f), 0x222428);
            DecoCyl("ReceptionBell", new Vector3(-13.4f, 1.15f, -11.8f), 0.07f, 0.05f, 0xd4af37);
            Deco("Brochures", new Vector3(-13.8f, 1.2f, -12.2f), new Vector3(0.3f, 0.08f, 0.22f), 0xe8dcc0);
            Deco("ReceptionPapers", new Vector3(-11.6f, 1.16f, -12.2f), new Vector3(0.35f, 0.03f, 0.3f), 0xf4f4ef);
            DecoCyl("ReceptionPen", new Vector3(-12.5f, 1.15f, -12.3f), 0.04f, 0.1f, 0x333333);

            // Диван с подлокотниками, подушки, журнальный столик.
            Deco("LobbySofaBack", new Vector3(-17f, 0.75f, -8.55f), new Vector3(3f, 0.55f, 0.15f), 0x3d4f66);
            Deco("LobbySofaArmL", new Vector3(-18.45f, 0.55f, -9f), new Vector3(0.15f, 0.3f, 0.9f), 0x3d4f66);
            Deco("LobbySofaArmR", new Vector3(-15.55f, 0.55f, -9f), new Vector3(0.15f, 0.3f, 0.9f), 0x3d4f66);
            Deco("LobbyCushionA", new Vector3(-17.7f, 0.54f, -9.05f), new Vector3(0.8f, 0.1f, 0.7f), 0x5a7191);
            Deco("LobbyCushionB", new Vector3(-16.3f, 0.54f, -9.05f), new Vector3(0.8f, 0.1f, 0.7f), 0x5a7191);
            Box("LobbyTable", new Vector3(-15.9f, 0.2f, -10.2f), new Vector3(0.9f, 0.4f, 0.5f), ColorMat(Col(0x6b4a2f)));
            Deco("LobbyMagazine", new Vector3(-16.1f, 0.41f, -10.2f), new Vector3(0.28f, 0.02f, 0.2f), 0xe74c3c);
            Deco("LobbyMagazine2", new Vector3(-15.7f, 0.41f, -10.15f), new Vector3(0.26f, 0.02f, 0.2f), 0x2e86c1);

            // Скамья у стены, вешалка, зонтичница.
            Box("LobbyBench", new Vector3(-8.7f, 0.25f, -10f), new Vector3(0.6f, 0.5f, 2f), ColorMat(Col(0x6b4a2f)));
            Deco("LobbyBenchPad", new Vector3(-8.7f, 0.52f, -10f), new Vector3(0.55f, 0.06f, 1.9f), 0x5a7191);
            DecoCyl("CoatRackPole", new Vector3(-19.4f, 0f, -13.2f), 0.03f, 1.7f, 0x3a2e24);
            DecoCyl("CoatRackBase", new Vector3(-19.4f, 0f, -13.2f), 0.2f, 0.04f, 0x3a2e24);
            Deco("CoatA", new Vector3(-19.4f, 1.3f, -13.2f), new Vector3(0.35f, 0.7f, 0.12f), 0x5a5f66);
            Deco("CoatB", new Vector3(-19.2f, 1.4f, -13.0f), new Vector3(0.3f, 0.5f, 0.12f), 0x8c3b3b);
            DecoCyl("UmbrellaStand", new Vector3(-18.5f, 0f, -13.3f), 0.15f, 0.4f, 0x333333);
            Deco("Umbrella", new Vector3(-18.5f, 0.55f, -13.3f), new Vector3(0.03f, 0.4f, 0.03f), 0x222222);
            Deco("DoorMat", new Vector3(-18.8f, 0.015f, -11f), new Vector3(1.1f, 0.03f, 1.8f), 0x4a3b2f);

            // ----- Annex -----
            foreach (float x in new[] { 5.25f, 15.75f })
                Deco("AnnexDivider", new Vector3(x, 0.9f, -12.5f), new Vector3(0.08f, 0.8f, 1.1f), 0x7d8fa3);
            foreach (float x in new[] { 3.5f, 7f, 14f, 17.5f })
                DeskClutter(new Vector3(x, 0.75f, -12.5f), (int)(x * 10f));
            foreach (float x in new[] { 1.0f, 1.7f })
                Box("FilingCabinet", new Vector3(x, 0.65f, -13.5f), new Vector3(0.6f, 1.3f, 0.6f), ColorMat(Col(0x8a9099)));
            foreach (float x in new[] { 1.0f, 1.7f })
                foreach (float y in new[] { 0.3f, 0.65f, 1.0f })
                {
                    Deco("DrawerLine", new Vector3(x, y + 0.17f, -13.19f), new Vector3(0.56f, 0.015f, 0.01f), 0x555a62);
                    Deco("DrawerHandle", new Vector3(x, y, -13.18f), new Vector3(0.18f, 0.03f, 0.02f), 0x333333);
                }
            foreach (float y in new[] { 0.4f, 0.8f, 1.2f })
            {
                Deco("AnnexDrawerLine", new Vector3(10f, y + 0.2f, -13.24f), new Vector3(2.4f, 0.015f, 0.01f), 0x555a62);
                Deco("AnnexHandleA", new Vector3(9.4f, y, -13.23f), new Vector3(0.25f, 0.03f, 0.02f), 0x333333);
                Deco("AnnexHandleB", new Vector3(10.6f, y, -13.23f), new Vector3(0.25f, 0.03f, 0.02f), 0x333333);
            }
            Deco("AnnexBinders", new Vector3(10f, 1.7f, -13.5f), new Vector3(1.6f, 0.2f, 0.3f), 0x2e86c1);

            // IT-стойка у правой стены.
            Box("ServerRack", new Vector3(19.3f, 0.95f, -13.3f), new Vector3(0.9f, 1.9f, 0.8f), ColorMat(Col(0x23262b)));
            for (int i = 0; i < 8; i++)
            {
                Deco("RackUnit", new Vector3(18.84f, 0.3f + i * 0.2f, -13.3f), new Vector3(0.02f, 0.14f, 0.7f), 0x353a41);
                Deco("RackLed", new Vector3(18.83f, 0.3f + i * 0.2f, -13.5f), new Vector3(0.02f, 0.04f, 0.04f), i % 3 == 0 ? 0xe74c3c : 0x2ecc71);
            }
            // Пробковая доска и рамки на стене x=20.
            Deco("Corkboard", new Vector3(SideX, 1.9f, -11f), new Vector3(0.05f, 1.0f, 2.2f), 0xb98b5b);
            Deco("CorkFrameTop", new Vector3(SideX - 0.005f, 2.43f, -11f), new Vector3(0.06f, 0.06f, 2.3f), 0x6b4a2f);
            Deco("CorkFrameBot", new Vector3(SideX - 0.005f, 1.37f, -11f), new Vector3(0.06f, 0.06f, 2.3f), 0x6b4a2f);
            Deco("CorkNoteA", new Vector3(SideX - 0.03f, 2.1f, -11.6f), new Vector3(0.02f, 0.3f, 0.25f), 0xffffff);
            Deco("CorkNoteB", new Vector3(SideX - 0.03f, 1.9f, -10.9f), new Vector3(0.02f, 0.25f, 0.3f), 0xffe36e);
            Deco("CorkNoteC", new Vector3(SideX - 0.03f, 2.15f, -10.4f), new Vector3(0.02f, 0.3f, 0.22f), 0xff9ec4);
            Deco("CorkNoteD", new Vector3(SideX - 0.03f, 1.7f, -11.8f), new Vector3(0.02f, 0.22f, 0.22f), 0x9fd3e8);
            Frame(new Vector3(SideX, 2.0f, -9f), 0.8f, 0.55f, 0xc9d6e3, true);
            Bin(new Vector3(8.6f, 0f, -12.7f), 0x4a4f57);
            Bin(new Vector3(15.2f, 0f, -12.7f), 0x4a4f57);
        }
    }
}
