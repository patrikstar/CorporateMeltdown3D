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
    /// <summary>
    /// The player's apartment: an 18x12 studio. The player returns here after every level. Interaction points:
    /// the door (to work), the board with the office plan, the gear closet.
    /// </summary>
    public static partial class IsoOfficeBuilder
    {
        private const string ApartmentPath = "Assets/_Project/Scenes/Apartment.unity";

        private const float ApHalfX = 9f;
        private const float ApHalfZ = 6f;

        [MenuItem("CorporateMeltdown/Scenes/Build Apartment Scene")]
        public static void BuildApartment()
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
            root = new GameObject("Apartment").transform;

            Box("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(ApHalfX * 2f, 0.1f, ApHalfZ * 2f), ColorMat(Col(0x9b7b5a)));
            Rug("Rug_Living", -3f, 2.2f, 5.6f, 3.6f, ColorMat(Col(0x5b6b8c)));
            Rug("Rug_Bed", 5.3f, 3.4f, 3.4f, 4.6f, ColorMat(Col(0x7d8f6a)));

            Wall("Back_Z", -ApHalfX, ApHalfZ, ApHalfX, ApHalfZ, Tall, wallMat);
            Wall("Back_X", ApHalfX, -ApHalfZ, ApHalfX, ApHalfZ, Tall, wallMat);
            Wall("Front_Z", -ApHalfX, -ApHalfZ, ApHalfX, -ApHalfZ, Low, lowMat);
            Wall("Front_X", -ApHalfX, -ApHalfZ, -ApHalfX, ApHalfZ, Low, lowMat);

            BuildApartmentFurniture();
            BuildApartmentHotspots();

            Transform player = BuildPlayer(new Vector3(-1f, 0f, -0.5f));
            BuildCameraAndLight(player, ApHalfX, ApHalfZ);

            var systems = new GameObject("Systems");
            systems.AddComponent<GameInput>();
            systems.AddComponent<ApartmentHud>();
            systems.AddComponent<WardrobeViewer>();
            systems.AddComponent<StashViewer>().SetIcons(new List<Inventory.ItemIconEntry>
            {
                new Inventory.ItemIconEntry { kind = ItemKind.BananaPeel, icon = EnsureIcon("banana_peel", DrawBananaIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.WetFloorSign, icon = EnsureIcon("wet_floor_sign", DrawWetSignIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.SaltShaker, icon = EnsureIcon("salt_shaker", DrawSaltIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.BlankDrive, icon = EnsureIcon("blank_drive", DrawBlankDriveIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.FlashDrive, icon = EnsureIcon("flash_drive", DrawFlashDriveIcon) }
            });

            var navGo = new GameObject("NavMesh");
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navGo.AddComponent<NavMeshBootstrap>().Configure(surface);

            StaticCombiner.Combine(root);

            EditorSceneManager.SaveScene(scene, ApartmentPath);
            SetBuildOrder();
            AssetDatabase.SaveAssets();
            Debug.Log("Apartment built: " + ApartmentPath);
        }

        private static void BuildApartmentFurniture()
        {
            Material white = ColorMat(Col(0xf2f2ee));
            Material dark = ColorMat(Col(0x3b2a1c));

            // Front door in the z=6 wall.
            Box("DoorFrame", new Vector3(-6f, 1.15f, 5.88f), new Vector3(1.5f, 2.3f, 0.12f), dark);
            Box("DoorLeaf", new Vector3(-6f, 1.1f, 5.8f), new Vector3(1.2f, 2.1f, 0.1f), doorMat);
            Box("DoorKnob", new Vector3(-5.6f, 1.05f, 5.72f), new Vector3(0.1f, 0.1f, 0.1f), ColorMat(Col(0xd4af37)));
            Rug("DoorMat", -6f, 4.9f, 1.6f, 1f, exitMat);

            // Desk with a computer, above it a cork board with the office plan.
            Box("Desk", new Vector3(0f, 0.375f, 5.2f), new Vector3(2.4f, 0.75f, 0.9f), deskMat);
            Computer(new Vector3(0f, 0.75f, 5.2f), 180f);
            Chair(new Vector3(0f, 0f, 4.3f), 0f);
            Box("PlanBoard", new Vector3(0f, 1.95f, 5.9f), new Vector3(3.2f, 1.5f, 0.08f), ColorMat(Col(0xb98a5a)));
            Box("PlanSheet", new Vector3(-0.5f, 1.95f, 5.84f), new Vector3(1.6f, 1f, 0.02f), ColorMat(Col(0xcfe3f2)));
            Box("PlanNote_A", new Vector3(0.95f, 2.2f, 5.84f), new Vector3(0.5f, 0.4f, 0.02f), ColorMat(Col(0xf5e26a)));
            Box("PlanNote_B", new Vector3(1.0f, 1.65f, 5.84f), new Vector3(0.45f, 0.35f, 0.02f), ColorMat(Col(0xf29a9a)));
            foreach (var pin in new[] { new Vector3(-1.1f, 2.4f, 5.82f), new Vector3(0.1f, 1.5f, 5.82f), new Vector3(0.95f, 2.4f, 5.82f) })
                Box("Pin", pin, new Vector3(0.06f, 0.06f, 0.04f), ColorMat(Col(0xd23a3a)));

            // Living room: a sofa in front of the TV.
            Box("TVStand", new Vector3(-3f, 0.3f, 5.55f), new Vector3(1.8f, 0.6f, 0.5f), deskMat);
            Box("TV", new Vector3(-3f, 1.1f, 5.7f), new Vector3(1.5f, 0.85f, 0.08f), monitorMat);
            Box("Sofa", new Vector3(-3f, 0.3f, 1.4f), new Vector3(3f, 0.6f, 1f), ColorMat(Col(0x7a5c7a)));
            Box("SofaBack", new Vector3(-3f, 0.75f, 0.95f), new Vector3(3f, 0.9f, 0.22f), ColorMat(Col(0x6a4d6a)));
            AddSeat(new Vector3(-3.7f, 0f, 1.45f), 0f, SeatKind.Sofa, 0.05f);
            AddSeat(new Vector3(-2.3f, 0f, 1.45f), 0f, SeatKind.Sofa, 0.05f);
            Cylinder("CoffeeTable", new Vector3(-3f, 0f, 3.2f), 0.55f, 0.4f, deskMat);

            // Bedroom area by the window.
            Box("Bed", new Vector3(5.3f, 0.3f, 3.6f), new Vector3(2.2f, 0.6f, 3.2f), ColorMat(Col(0x4a6a8a)));
            AddSeat(new Vector3(4.7f, 0f, 3.0f), 270f, SeatKind.Bed, 0.2f);
            AddSeat(new Vector3(4.7f, 0f, 4.2f), 270f, SeatKind.Bed, 0.2f);
            Box("Pillow", new Vector3(5.3f, 0.68f, 4.9f), new Vector3(1.4f, 0.16f, 0.5f), white);
            Box("Blanket", new Vector3(5.3f, 0.64f, 3.1f), new Vector3(2.1f, 0.08f, 2f), ColorMat(Col(0x8aa7c7)));
            Box("Nightstand", new Vector3(8.3f, 0.3f, 5f), new Vector3(0.8f, 0.6f, 0.8f), deskMat);
            Cylinder("NightLamp", new Vector3(8.3f, 0.6f, 5f), 0.12f, 0.35f, ColorMat(Col(0xf5d77a)));
            GameObject window = Box("Window", new Vector3(5f, 1.7f, 5.93f), new Vector3(2f, 1.3f, 0.05f), glassMat);
            Object.DestroyImmediate(window.GetComponent<Collider>());

            // Gear closet and the bag.
            Box("Wardrobe", new Vector3(8.3f, 1.15f, -0.2f), new Vector3(1.2f, 2.3f, 2.4f), ColorMat(Col(0x6b4f3a)));
            Box("WardrobeSeam", new Vector3(7.69f, 1.15f, -0.2f), new Vector3(0.02f, 2.1f, 0.03f), dark);
            Box("WardrobeHandleA", new Vector3(7.68f, 1.1f, -0.35f), new Vector3(0.03f, 0.3f, 0.03f), ColorMat(Col(0xb8c0c8)));
            Box("WardrobeHandleB", new Vector3(7.68f, 1.1f, -0.05f), new Vector3(0.03f, 0.3f, 0.03f), ColorMat(Col(0xb8c0c8)));
            Box("Duffel", new Vector3(7.2f, 0.2f, -1.9f), new Vector3(0.9f, 0.4f, 0.5f), ColorMat(Col(0x2f4f6f)));

            // Kitchen corner.
            Box("KitchenCounter", new Vector3(8.4f, 0.5f, -4.4f), new Vector3(1f, 1f, 2f), deskMat);
            Box("Fridge", new Vector3(8.4f, 0.9f, -2.7f), new Vector3(0.9f, 1.8f, 0.9f), wallMat);

            // Wardrobe: by the east wall, away from the gear closet (the bed is moved to the window).
            Box("ClothesWardrobe", new Vector3(8.3f, 1.15f, 3.3f), new Vector3(1.2f, 2.3f, 0.9f), ColorMat(Col(0x8a5a8a)));
            Box("ClothesWardrobeTop", new Vector3(8.3f, 2.33f, 3.3f), new Vector3(1.3f, 0.06f, 0.95f), ColorMat(Col(0x6e466e)));
            Box("ClothesWardrobeSeam", new Vector3(7.69f, 1.15f, 3.3f), new Vector3(0.02f, 2.1f, 0.03f), dark);
            Box("ClothesHandleA", new Vector3(7.68f, 1.1f, 3.2f), new Vector3(0.03f, 0.3f, 0.03f), ColorMat(Col(0xb8c0c8)));
            Box("ClothesHandleB", new Vector3(7.68f, 1.1f, 3.4f), new Vector3(0.03f, 0.3f, 0.03f), ColorMat(Col(0xb8c0c8)));
            Box("ClothesSleeve", new Vector3(7.68f, 0.42f, 3.52f), new Vector3(0.03f, 0.5f, 0.2f), ColorMat(Col(0xf1c40f)));

            Plant(new Vector3(-8.2f, 0f, 5.2f));
            Plant(new Vector3(3.2f, 0f, 5.3f));
            Plant(new Vector3(-8.2f, 0f, -4.5f));
        }

        private static void BuildApartmentHotspots()
        {
            // Door: to work.
            Hotspot("Hotspot_Door", new Vector3(-6f, 0f, 4.7f), HotspotKind.Door, "DOOR: GO TO WORK",
                new Color(0.45f, 1f, 0.55f), new Vector3(0f, 2.7f, 1f), 2f,
                new Vector3(0f, 1.2f, 0.7f), new Vector3(1.8f, 2.4f, 1.6f));

            // Board with the office plan.
            Hotspot("Hotspot_Plan", new Vector3(1.9f, 0f, 4.3f), HotspotKind.PlanBoard, "OFFICE PLAN",
                new Color(0.5f, 0.8f, 1f), new Vector3(-1.9f, 3.1f, 1.5f), 2.4f,
                new Vector3(-1.9f, 2.0f, 1.5f), new Vector3(3.4f, 1.5f, 0.6f));

            // Home computer on the desk: a mini-game, the reward is a virus flash drive.
            Hotspot("Hotspot_Computer", new Vector3(0f, 0f, 3.7f), HotspotKind.Computer, "COMPUTER: BUILD VIRUS",
                new Color(0.4f, 1f, 0.55f), new Vector3(0f, 1.7f, 1.2f), 2.0f,
                new Vector3(0f, 1.0f, 1.5f), new Vector3(2.0f, 1.2f, 1.2f));

            // Wardrobe: costume selection.
            Hotspot("Hotspot_Wardrobe", new Vector3(7.0f, 0f, 3.3f), HotspotKind.Wardrobe, "WARDROBE: OUTFITS",
                new Color(0.9f, 0.6f, 1f), new Vector3(1.3f, 2.9f, 0f), 2.2f,
                new Vector3(1.3f, 1.2f, 0f), new Vector3(1.7f, 2.4f, 0.9f));

            // Gear closet.
            Hotspot("Hotspot_Stash", new Vector3(6.6f, 0f, -0.2f), HotspotKind.Stash, "GEAR CLOSET",
                new Color(1f, 0.7f, 0.4f), new Vector3(1.7f, 2.7f, 0f), 2.4f,
                new Vector3(1.6f, 1.2f, 0f), new Vector3(2.4f, 2.4f, 2.4f));
        }

        private static void Hotspot(string name, Vector3 pos, HotspotKind kind, string label, Color accent,
            Vector3 labelOffset, float reach, Vector3 colliderCenter, Vector3 colliderSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;

            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = colliderCenter;
            col.size = colliderSize;

            go.AddComponent<ApartmentHotspot>().Configure(kind, label, accent, labelOffset, reach);
        }
    }
}
