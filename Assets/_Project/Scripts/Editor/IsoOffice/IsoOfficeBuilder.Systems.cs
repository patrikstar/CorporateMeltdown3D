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
    // Часть IsoOfficeBuilder: Systems.
    public static partial class IsoOfficeBuilder
    {
        // ---------- камера, свет, системы ----------

        private static void BuildCameraAndLight(Transform player, float halfX = HalfX, float halfZ = HalfZ)
        {
            var rigGo = new GameObject("IsoCameraRig");
            rigGo.transform.position = new Vector3(player.position.x, 0f, player.position.z);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rigGo.transform, false);

            Camera cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 250f;

            var rig = rigGo.AddComponent<IsoCameraRig>();
            rig.Configure(cam, player, new Vector2(-halfX, -halfZ), new Vector2(halfX, halfZ));
            rig.ApplyRig();

            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.1f;
            l.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.6f);
        }

        private static void BuildSystems(Transform player, Transform exit)
        {
            var systems = new GameObject("Systems");
            systems.AddComponent<GameInput>();

            var inventory = systems.AddComponent<Inventory>();
            inventory.SetIcons(new List<Inventory.ItemIconEntry>
            {
                new Inventory.ItemIconEntry { kind = ItemKind.BananaPeel, icon = EnsureIcon("banana_peel", DrawBananaIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.WetFloorSign, icon = EnsureIcon("wet_floor_sign", DrawWetSignIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.SaltShaker, icon = EnsureIcon("salt_shaker", DrawSaltIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.BlankDrive, icon = EnsureIcon("blank_drive", DrawBlankDriveIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.FlashDrive, icon = EnsureIcon("flash_drive", DrawFlashDriveIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.MemeDrive, icon = EnsureIcon("meme_drive", DrawMemeDriveIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.Laxative, icon = EnsureIcon("laxative", DrawLaxativeIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.Glue, icon = EnsureIcon("glue", DrawGlueIcon) },
                new Inventory.ItemIconEntry { kind = ItemKind.AirHorn, icon = EnsureIcon("air_horn", DrawAirHornIcon) }
            });

            systems.AddComponent<StockTicker>();
            systems.AddComponent<PrankList>().Configure(BuildPrankDatabase());

            var gm = systems.AddComponent<GameManager>();
            gm.Configure(player, exit);

            var navGo = new GameObject("NavMesh");
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            var boot = navGo.AddComponent<NavMeshBootstrap>();
            boot.Configure(surface);
        }
    }
}
