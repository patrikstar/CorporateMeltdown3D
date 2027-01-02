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
        // ---------- characters ----------

        // ---------- people ----------

        private struct HumanoidLook
        {
            public Color shirt, pants, skin, hair, accent;
            public Color eyes;       // iris, brown by default
            public bool female, tie, cap, glasses, badge, wig, customizable;
            public bool longSleeves, skirt, collar;
            public bool suit;        // jacket with a white shirt in the opening
            public float build;      // torso width, 0 = standard (1.0)
            public float belly;      // belly, 0..1
            public float height;     // height, 0 = standard (1.0)
            public HeadType head;    // face type: round, long, square and so on
            public int face;         // face number: small differences within the type
            public bool beard, moustache;
            public int hairStyle;    // 0 short, 1 bald, 2 curly, 3 bun (for women), 4 crew cut or bob
        }

        private static readonly Dictionary<string, Material> colorMats = new Dictionary<string, Material>();

        private static readonly Color[] Skins =
        {
            new Color(0.96f, 0.80f, 0.69f), new Color(0.87f, 0.68f, 0.52f),
            new Color(0.69f, 0.48f, 0.34f), new Color(0.45f, 0.30f, 0.22f)
        };

        private static readonly Color[] Hairs =
        {
            new Color(0.12f, 0.10f, 0.09f), new Color(0.30f, 0.20f, 0.12f), new Color(0.55f, 0.25f, 0.12f),
            new Color(0.70f, 0.70f, 0.72f), new Color(0.85f, 0.70f, 0.30f)
        };

        private static readonly Color[] EyeColors =
        {
            new Color(0.30f, 0.18f, 0.10f), new Color(0.27f, 0.45f, 0.65f), new Color(0.33f, 0.45f, 0.25f), new Color(0.45f, 0.30f, 0.14f)
        };

        /// <summary>Material by colour. Equal colours share one material.</summary>
        private static Material ColorMat(Color c)
        {
            string name = "Auto_" + ColorUtility.ToHtmlStringRGB(c);
            if (colorMats.TryGetValue(name, out Material cached) && cached != null) return cached;

            Material m = Mat(name, c, false);
            colorMats[name] = m;
            return m;
        }

        private static HumanoidLook PlayerLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.2f, 0.75f, 0.95f), pants = new Color(0.15f, 0.2f, 0.4f),
                skin = Skins[1], hair = Hairs[1], cap = true, accent = new Color(0.1f, 0.4f, 0.7f),
                tie = true, glasses = true, wig = true, customizable = true, eyes = EyeColors[2], collar = true
            };
        }

        private static HumanoidLook GuardLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.8f, 0.2f, 0.2f), pants = new Color(0.15f, 0.15f, 0.2f),
                skin = Skins[2], hair = Hairs[0], cap = true, accent = new Color(0.55f, 0.1f, 0.1f), build = 1.2f, height = 1.05f, collar = true, face = 22, head = HeadType.Square
            };
        }

        private static HumanoidLook BossLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.55f, 0.3f, 0.8f), pants = new Color(0.3f, 0.17f, 0.45f),
                skin = Skins[0], hair = Hairs[3], tie = true, accent = new Color(0.95f, 0.8f, 0.2f), build = 1.2f, belly = 1f,
                glasses = true, longSleeves = true, suit = true, collar = true, eyes = EyeColors[1], face = 21, head = HeadType.Heavy, moustache = true, height = 1.02f
            };
        }

        private static HumanoidLook SecretaryLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.95f, 0.6f, 0.2f), pants = new Color(0.25f, 0.2f, 0.2f),
                skin = Skins[3], hair = Hairs[2], female = true, glasses = true, hairStyle = 3, build = 0.92f,
                longSleeves = true, skirt = true, height = 0.95f, face = 23, head = HeadType.Heart
            };
        }

        private static HumanoidLook WorkerLook(int i)
        {
            Color[] shirts =
            {
                new Color(0.55f, 0.65f, 0.6f), new Color(0.75f, 0.7f, 0.5f), new Color(0.6f, 0.6f, 0.78f),
                new Color(0.8f, 0.8f, 0.82f), new Color(0.5f, 0.7f, 0.8f)
            };
            Color[] pants =
            {
                new Color(0.3f, 0.3f, 0.34f), new Color(0.38f, 0.3f, 0.24f), new Color(0.2f, 0.22f, 0.3f)
            };

            HeadType[] heads =
            {
                HeadType.Long, HeadType.Oval, HeadType.Round, HeadType.Square, HeadType.Broad, HeadType.Gaunt, HeadType.Heavy, HeadType.Heart
            };

            return new HumanoidLook
            {
                shirt = shirts[i % shirts.Length], pants = pants[i % pants.Length],
                skin = Skins[i % Skins.Length], eyes = EyeColors[i % 2 == 0 ? (i / 2 + 1) % 4 : 0], hair = Hairs[(i * 2) % Hairs.Length],
                female = i % 3 == 1, tie = i % 4 == 0, accent = new Color(0.7f, 0.15f, 0.2f),
                glasses = i % 2 == 0, badge = true, build = 0.92f + 0.08f * (i % 4), belly = i % 4 == 3 ? 0.7f : 0f,
                longSleeves = i % 4 == 0 || i % 3 == 1, skirt = i % 6 == 4, collar = i % 5 != 2,
                face = i + 1, head = heads[i % heads.Length], beard = i % 8 == 3, moustache = i % 8 == 6,
                height = (i % 3 == 1 ? 0.94f : 0.98f) + 0.02f * (i % 4),
                hairStyle = i % 3 == 1 ? (i % 2 == 0 ? 3 : i % 4 == 3 ? 4 : 0) : (i % 6 == 5 ? 4 : i % 5 == 3 ? 1 : (i % 5 == 2 ? 2 : 0))
            };
        }

        private static HumanoidLook RunnerLook(int i)
        {
            Color[] shirts =
            {
                new Color(0.35f, 0.75f, 0.4f), new Color(0.9f, 0.55f, 0.7f),
                new Color(0.3f, 0.7f, 0.7f), new Color(0.65f, 0.5f, 0.85f)
            };

            HeadType[] heads = { HeadType.Gaunt, HeadType.Round, HeadType.Broad, HeadType.Long };

            return new HumanoidLook
            {
                shirt = shirts[i % shirts.Length], pants = new Color(0.25f, 0.27f, 0.35f),
                skin = Skins[(i + 1) % Skins.Length], eyes = EyeColors[(i + 3) % 4], hair = Hairs[(i + 3) % Hairs.Length],
                female = i % 2 == 1, build = 0.95f, longSleeves = i % 2 == 0, height = i % 2 == 1 ? 0.95f : 1.01f, face = 11 + i, head = heads[i % heads.Length], beard = i == 2, hairStyle = i % 4 == 3 ? 4 : i % 2 == 1 ? 3 : (i % 3 == 0 ? 2 : 0)
            };
        }

        private static Transform Limb(Transform parent, string name, Vector3 localPos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        /// <summary>
        /// Merges the meshes of the node's direct children by material: one renderer per material instead of
        /// dozens. Child joint nodes (arms, legs, accessory groups) are not touched, they are merged
        /// separately. The character model has no colliders, so this is safe and greatly reduces the number of
        /// draw calls.
        /// </summary>
        private static void MergeChildMeshes(Transform node)
        {
            var groups = new Dictionary<Material, List<MeshFilter>>();
            foreach (Transform child in node)
            {
                var mf = child.GetComponent<MeshFilter>();
                var mr = child.GetComponent<MeshRenderer>();
                if (mf == null || mr == null || mf.sharedMesh == null) continue;

                if (!groups.TryGetValue(mr.sharedMaterial, out List<MeshFilter> list))
                {
                    list = new List<MeshFilter>();
                    groups[mr.sharedMaterial] = list;
                }
                list.Add(mf);
            }

            Matrix4x4 toNode = node.worldToLocalMatrix;
            foreach (KeyValuePair<Material, List<MeshFilter>> g in groups)
            {
                var combine = new CombineInstance[g.Value.Count];
                for (int i = 0; i < combine.Length; i++)
                {
                    combine[i].mesh = g.Value[i].sharedMesh;
                    combine[i].transform = toNode * g.Value[i].transform.localToWorldMatrix;
                }

                var mesh = new Mesh { name = "CharacterMerged" };
                mesh.CombineMeshes(combine, true, true);

                var go = new GameObject("Merged_" + g.Key.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(node, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = g.Key;

                foreach (MeshFilter mf in g.Value) Object.DestroyImmediate(mf.gameObject);
            }
        }

        /// <summary>
        /// Builds a person about 1.8 m tall (see IsoOfficeBuilder.Body.cs). The nose points along +Z. No
        /// colliders. Bones: Spine (Head with Eyes, ArmL/ArmR with Elbow) and HipL/HipR (Knee, Foot).
        /// HumanoidAnimator rotates them.
        /// </summary>
        private static void BuildHumanoid(Transform parent, HumanoidLook look, bool seated)
        {
            Transform model = new GameObject("Model").transform;
            model.SetParent(parent, false);

            float bd = look.build > 0f ? look.build : 1f;
            float shoulderX = look.female ? 0.120f + 0.030f * bd : 0.130f + 0.042f * bd;
            float hipX = look.female ? 0.085f : 0.05f + 0.038f * bd;
            var tinted = look.customizable ? new[] { look.shirt, look.pants, look.hair, look.accent } : new Color[0];
            var rig = new BodyRig(model, shoulderX, hipX, tinted);

            DressBody(rig, look);
            Renderer[] near = rig.Flush("Near", SkinQuality.Bone4);
            Renderer[] skins = near;

            // There are many NPCs in the frame, and at the usual zoom each takes about 100 pixels: a simplified
            // model is enough.
            if (!look.customizable)
            {
                bodyDetail = FarDetail;
                try { DressBody(rig, look); }
                finally { bodyDetail = 1f; }
                Renderer[] far = rig.Flush("Far", SkinQuality.Bone2);

                var lod = model.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.2f, near), new LOD(0.001f, far) });
                lod.localReferencePoint = new Vector3(0f, 0.95f, 0f);
                lod.size = 1.9f;
                skins = new[] { near[0], far[0] };
            }

            rig.Relax();
            Transform head = rig.Bone(BodyBone.Head);
            foreach (string groupName in new[] { "Spine/Tie", "Spine/Head/Cap", "Spine/Head/Glasses", "Spine/Head/Wig", "Spine/Head/Quiff" })
            {
                Transform group = model.Find(groupName);
                if (group != null) MergeChildMeshes(group);
            }

            // Player: mark the coloured parts so that the costume can repaint them at runtime.
            if (look.customizable)
            {
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                {
                    Material m = r.sharedMaterial;
                    if (m == ColorMat(look.shirt)) r.gameObject.AddComponent<CostumePart>().Role = CostumeRole.Shirt;
                    else if (m == ColorMat(look.pants)) r.gameObject.AddComponent<CostumePart>().Role = CostumeRole.Pants;
                    else if (m == ColorMat(look.hair)) r.gameObject.AddComponent<CostumePart>().Role = CostumeRole.Hair;
                    else if (m == ColorMat(look.accent)) r.gameObject.AddComponent<CostumePart>().Role = CostumeRole.Accent;
                }
            }

            float height = look.height > 0f ? look.height : 1f;
            model.localScale = Vector3.one * height;
            if (seated) model.localPosition = HumanoidAnimator.SeatedOffset(height);

            var joints = new HumanoidAnimator.Joints
            {
                spine = rig.Bone(BodyBone.Spine), head = head, eyes = rig.Bone(BodyBone.Eyes),
                armL = rig.Bone(BodyBone.ArmL), armR = rig.Bone(BodyBone.ArmR),
                elbowL = rig.Bone(BodyBone.ElbowL), elbowR = rig.Bone(BodyBone.ElbowR),
                hipL = rig.Bone(BodyBone.HipL), hipR = rig.Bone(BodyBone.HipR),
                kneeL = rig.Bone(BodyBone.KneeL), kneeR = rig.Bone(BodyBone.KneeR),
                footL = rig.Bone(BodyBone.FootL), footR = rig.Bone(BodyBone.FootR)
            };
            model.gameObject.AddComponent<HumanoidAnimator>().Configure(joints, skins, seated);
        }

        /// <summary>Builds the body, clothes and head with the current bodyDetail.</summary>
        private static void DressBody(BodyRig rig, HumanoidLook look)
        {
            float bd = look.build > 0f ? look.build : 1f;
            float thick = look.female ? 0.84f : 0.8f + 0.2f * bd;
            BodyRing[] torso = TorsoRings(bd, look.belly, look.female);
            Color white = Color.white;
            var dark = new Color(0.12f, 0.12f, 0.14f);

            BuildTorso(rig, look, torso, thick, look.shirt, look.skin, look.pants, white, dark, look.accent);
            BuildLegs(rig, look, torso, look.pants, look.skin);
            BuildArm(rig, BodyBone.ArmL, -1f, thick, look.longSleeves, look.skin);
            BuildArm(rig, BodyBone.ArmR, 1f, thick, look.longSleeves, look.skin);
            BuildShoe(rig, BodyBone.FootL, -1f, look.female, dark);
            BuildShoe(rig, BodyBone.FootR, 1f, look.female, dark);
            BuildHead(rig, look, look.skin, look.hair, white, dark);
            BuildHair(rig, look, look.hair);

            // The player's accessories are in separate nodes that PlayerCostume turns on. For NPCs they are
            // part of the shared mesh.
            Transform head = rig.Bone(BodyBone.Head);
            if (look.glasses) BuildGlasses(rig, look.customizable ? Limb(head, "Glasses", Vector3.zero) : null, dark);
            if (look.cap) BuildCap(rig, look.customizable ? Limb(head, "Cap", Vector3.zero) : null, look.accent);
            if (look.wig) BuildWig(rig, Limb(head, "Wig", Vector3.zero), look.hair);
        }

        private static Transform BuildCharacter(string name, Vector3 pos, HumanoidLook look, bool seated = false)
        {
            var go = new GameObject(name);
            go.transform.position = pos;

            BuildHumanoid(go.transform, look, seated);

            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.angularSpeed = 720f;
            agent.acceleration = 20f;
            agent.stoppingDistance = 0f;
            agent.enabled = false; // turned on in Start, after the NavMesh is baked

            return go.transform;
        }

        private static Transform BuildPlayer(Vector3 pos)
        {
            Transform t = BuildCharacter("Player", pos, PlayerLook());
            t.GetComponent<NavMeshAgent>().speed = 3.5f;
            t.gameObject.AddComponent<PlayerController>().Configure(bananaMat, wetMat);
            t.gameObject.AddComponent<PlayerCostume>();
            return t;
        }

        /// <summary>An NPC with a route: points and pauses at them.</summary>
        private static Transform BuildNpc(string name, Vector3 spawn, Vector3[] points, float[] waits, float yaw, HumanoidLook look,
            NpcProfile profile, Transform player, bool seated = false, float speed = -1f, string label = null)
        {
            Transform t = BuildCharacter(name, spawn, look, seated);
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            t.GetComponent<NavMeshAgent>().speed = speed > 0f ? speed : profile.speed;

            Transform patrol = new GameObject(name + "Patrol").transform;
            patrol.SetParent(root, false);

            var steps = new List<NpcController.PatrolStep>();
            for (int i = 0; i < points.Length; i++)
            {
                var p = new GameObject("P" + i).transform;
                p.SetParent(patrol, false);
                p.position = points[i];
                steps.Add(new NpcController.PatrolStep { point = p, waitSeconds = waits[i] });
            }

            var npc = t.gameObject.AddComponent<NpcController>();
            npc.Configure(steps, player, (LayerMask)(~0));
            npc.ApplyProfile(profile);

            if (profile.routine != NpcRoutineKind.None)
                t.gameObject.AddComponent<NpcRoutine>().Configure(profile.routine, profile.routineMinInterval, profile.routineMaxInterval);

            t.gameObject.AddComponent<NameTag>().Configure(label ?? LabelFor(name), player);
            return t;
        }

        private static void BuildNpcs(Transform player)
        {
            NpcProfile guard = GuardProfile(false);
            NpcProfile boss = BossProfile(true);
            NpcProfile secretary = SecretaryProfile();
            NpcProfile worker = WorkerProfile();
            NpcProfile runner = RunnerProfile();

            // Guard: until the first prank stands at the post by the left edge and looks around. After a prank
            // patrols the open space corridors in a circle.
            BuildNpc("Guard",
                new Vector3(-18.2f, 0f, -4.2f),
                new[]
                {
                    new Vector3(-17f, 0f, 2.5f), new Vector3(17.5f, 0f, 2.5f),
                    new Vector3(17.5f, 0f, -2.8f), new Vector3(-17f, 0f, -2.8f)
                },
                new[] { 1.5f, 1.5f, 1.5f, 1.5f },
                90f, GuardLook(), guard, player);

            // The boss (main target): office, corridor, coffee machine in the kitchen and back. A fall lowers
            // the stock a lot.
            BuildNpc("Boss",
                new Vector3(-14f, 0f, 7f),
                new[]
                {
                    new Vector3(-14f, 0f, 7f), new Vector3(-11f, 0f, 2.5f), new Vector3(9.5f, 0f, 2.5f),
                    new Vector3(6.6f, 0f, 12.2f), new Vector3(9.5f, 0f, 2.5f), new Vector3(-11f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, BossLook(), boss, player);

            // Secretary: stands at the reception and looks around the lobby.
            BuildNpc("Secretary",
                new Vector3(-12f, 0f, -10.5f),
                new[] { new Vector3(-12f, 0f, -10.5f) },
                new[] { 1000000f },
                45f, SecretaryLook(), secretary, player);

            // Employees at their computers (do not notice the player).
            Vector3[] seats =
            {
                new Vector3(-14f, 0f, 0.6f), new Vector3(1f, 0f, 0.6f), new Vector3(12f, 0f, 0.6f),
                new Vector3(-12f, 0f, -4.4f), new Vector3(-1f, 0f, -4.4f), new Vector3(14f, 0f, -4.4f),
                new Vector3(3.5f, 0f, -11.7f), new Vector3(14f, 0f, -11.7f)
            };
            for (int i = 0; i < seats.Length; i++)
            {
                BuildNpc("Worker" + (i + 1), seats[i], new[] { seats[i] }, new[] { 1000000f }, 180f,
                    WorkerLook(i), worker, player, seated: true);
            }

            // Walking employees.
            BuildNpc("Runner_Coffee",
                new Vector3(-2f, 0f, 6.5f),
                new[]
                {
                    new Vector3(-2f, 0f, 6.5f), new Vector3(-2f, 0f, 2.5f), new Vector3(9.5f, 0f, 2.5f),
                    new Vector3(7.2f, 0f, 12.2f), new Vector3(9.5f, 0f, 2.5f), new Vector3(-2f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, RunnerLook(0), runner, player, speed: 1.6f);

            BuildNpc("Runner_Copy",
                new Vector3(17f, 0f, 6.5f),
                new[]
                {
                    new Vector3(17f, 0f, 6.5f), new Vector3(17f, 0f, 2.5f), new Vector3(17.5f, 0f, -2.8f),
                    new Vector3(-17f, 0f, -2.8f), new Vector3(17.5f, 0f, -2.8f), new Vector3(17f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 1f, 0.3f, 0.3f },
                0f, RunnerLook(1), runner, player, speed: 1.7f);

            BuildNpc("Runner_Toilet2",
                new Vector3(-12f, 0f, -6.8f),
                new[]
                {
                    new Vector3(-12f, 0f, -6.8f), new Vector3(-2f, 0f, -6.8f),
                    new Vector3(-2.5f, 0f, -11f), new Vector3(-2f, 0f, -6.8f)
                },
                new[] { 3f, 0.2f, 6f, 0.2f },
                0f, RunnerLook(3), runner, player, speed: 1.5f);

            BuildNpc("Runner_Toilet",
                new Vector3(-6.5f, 0f, -11f),
                new[]
                {
                    new Vector3(-6.5f, 0f, -11f), new Vector3(-6f, 0f, -6.8f),
                    new Vector3(-17f, 0f, -6.8f), new Vector3(-6f, 0f, -6.8f)
                },
                new[] { 5f, 0.2f, 2f, 0.2f },
                0f, RunnerLook(2), runner, player, speed: 1.6f);
        }
    }
}
