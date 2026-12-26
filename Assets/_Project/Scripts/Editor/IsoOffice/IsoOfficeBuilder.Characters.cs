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
    // Часть IsoOfficeBuilder: Characters.
    public static partial class IsoOfficeBuilder
    {
        // ---------- персонажи ----------

        // ---------- человечки ----------

        private struct HumanoidLook
        {
            public Color shirt, pants, skin, hair, accent;
            public bool female, tie, cap, glasses, badge, wig, customizable;
            public float build;      // ширина корпуса, 0 = стандарт (1.0)
            public int hairStyle;    // 0 короткие, 1 лысина, 2 кудри, 3 пучок (для женщин)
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

        /// <summary>Материал по цвету. Одинаковые цвета используют один материал.</summary>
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
                tie = true, glasses = true, wig = true, customizable = true
            };
        }

        private static HumanoidLook GuardLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.8f, 0.2f, 0.2f), pants = new Color(0.15f, 0.15f, 0.2f),
                skin = Skins[2], hair = Hairs[0], cap = true, accent = new Color(0.55f, 0.1f, 0.1f), build = 1.25f
            };
        }

        private static HumanoidLook BossLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.55f, 0.3f, 0.8f), pants = new Color(0.3f, 0.17f, 0.45f),
                skin = Skins[0], hair = Hairs[3], tie = true, accent = new Color(0.95f, 0.8f, 0.2f), build = 1.3f, glasses = true
            };
        }

        private static HumanoidLook SecretaryLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.95f, 0.6f, 0.2f), pants = new Color(0.25f, 0.2f, 0.2f),
                skin = Skins[3], hair = Hairs[2], female = true, glasses = true, hairStyle = 3, build = 0.92f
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

            return new HumanoidLook
            {
                shirt = shirts[i % shirts.Length], pants = pants[i % pants.Length],
                skin = Skins[i % Skins.Length], hair = Hairs[(i * 2) % Hairs.Length],
                female = i % 3 == 1, tie = i % 4 == 0, accent = new Color(0.7f, 0.15f, 0.2f),
                glasses = i % 2 == 0, badge = true, build = 0.9f + 0.12f * (i % 4),
                hairStyle = i % 3 == 1 ? (i % 2 == 0 ? 3 : 0) : (i % 5 == 3 ? 1 : (i % 5 == 2 ? 2 : 0))
            };
        }

        private static HumanoidLook RunnerLook(int i)
        {
            Color[] shirts =
            {
                new Color(0.35f, 0.75f, 0.4f), new Color(0.9f, 0.55f, 0.7f),
                new Color(0.3f, 0.7f, 0.7f), new Color(0.65f, 0.5f, 0.85f)
            };

            return new HumanoidLook
            {
                shirt = shirts[i % shirts.Length], pants = new Color(0.25f, 0.27f, 0.35f),
                skin = Skins[(i + 1) % Skins.Length], hair = Hairs[(i + 3) % Hairs.Length],
                female = i % 2 == 1, build = 0.95f, hairStyle = i % 2 == 1 ? 3 : (i % 3 == 0 ? 2 : 0)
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
        /// Склеивает меши прямых детей узла по материалам: вместо десятков рендереров остаётся по одному на материал.
        /// Дочерние узлы-суставы (руки, ноги, группы аксессуаров) не трогает: они склеиваются отдельно.
        /// Модель персонажа без коллайдеров, поэтому это безопасно и сильно снижает число draw-вызовов.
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

        /// <summary>Строит человечка из кубов и сфер высотой около 1.8 м. Нос смотрит по +Z. Без коллайдеров.</summary>
        private static void BuildHumanoid(Transform parent, HumanoidLook look, bool seated)
        {
            Transform model = new GameObject("Model").transform;
            model.SetParent(parent, false);
            if (seated) model.localPosition = new Vector3(0f, -0.42f, 0f);

            Material shirt = ColorMat(look.shirt);
            Material pants = ColorMat(look.pants);
            Material skin = ColorMat(look.skin);
            Material hair = ColorMat(look.hair);
            Material shoe = ColorMat(new Color(0.1f, 0.1f, 0.12f));
            Material eye = ColorMat(Color.black);

            float bd = look.build > 0f ? look.build : 1f;
            Material white = ColorMat(Color.white);
            Material dark = ColorMat(new Color(0.12f, 0.12f, 0.14f));

            // Корпус: грудь, талия и таз скруглены, плечи шире талии.
            Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.29f, 0f), new Vector3(0.40f * bd, 0.46f, 0.28f * (0.9f + 0.1f * bd)), shirt);
            Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.08f, 0.005f), new Vector3(0.36f * bd, 0.32f, 0.26f * (0.9f + 0.1f * bd)), shirt);
            Part(model, PrimitiveType.Sphere, new Vector3(0f, 0.96f, 0f), new Vector3(0.38f * bd, 0.24f, 0.27f * (0.9f + 0.1f * bd)), pants);

            // Шея, голова (крупная, мультяшная), уши, нос, глаза, рот.
            Part(model, PrimitiveType.Cylinder, new Vector3(0f, 1.52f, 0f), new Vector3(0.11f, 0.05f, 0.11f), skin);
            Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.69f, 0f), new Vector3(0.34f, 0.35f, 0.33f), skin);
            Part(model, PrimitiveType.Sphere, new Vector3(-0.17f, 1.68f, 0f), new Vector3(0.05f, 0.08f, 0.05f), skin);
            Part(model, PrimitiveType.Sphere, new Vector3(0.17f, 1.68f, 0f), new Vector3(0.05f, 0.08f, 0.05f), skin);
            Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.65f, 0.165f), new Vector3(0.06f, 0.06f, 0.06f), skin);
            foreach (float ex in new[] { -0.075f, 0.075f })
            {
                Part(model, PrimitiveType.Sphere, new Vector3(ex, 1.70f, 0.145f), new Vector3(0.085f, 0.095f, 0.05f), white);
                Part(model, PrimitiveType.Sphere, new Vector3(ex, 1.70f, 0.165f), new Vector3(0.045f, 0.055f, 0.03f), dark);
                Part(model, PrimitiveType.Cube, new Vector3(ex, 1.775f, 0.14f), new Vector3(0.09f, 0.018f, 0.03f), hair);
            }
            Part(model, PrimitiveType.Cube, new Vector3(0f, 1.585f, 0.14f), new Vector3(0.08f, 0.016f, 0.03f), ColorMat(new Color(0.55f, 0.25f, 0.25f)));

            // Причёска.
            if (look.hairStyle != 1)
            {
                Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.78f, -0.035f), new Vector3(0.355f, 0.21f, 0.36f), hair);
                Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.67f, -0.1f), new Vector3(0.33f, 0.28f, 0.2f), hair);
            }
            else
            {
                Part(model, PrimitiveType.Sphere, new Vector3(-0.15f, 1.7f, -0.05f), new Vector3(0.07f, 0.12f, 0.1f), hair);
                Part(model, PrimitiveType.Sphere, new Vector3(0.15f, 1.7f, -0.05f), new Vector3(0.07f, 0.12f, 0.1f), hair);
            }

            if (look.hairStyle == 2) Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.84f, -0.03f), new Vector3(0.42f, 0.24f, 0.42f), hair);
            if (look.female)
            {
                if (look.hairStyle == 3)
                    Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.93f, -0.07f), new Vector3(0.15f, 0.15f, 0.15f), hair);
                else
                    Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.52f, -0.1f), new Vector3(0.32f, 0.42f, 0.16f), hair);

                // Юбка.
                Part(model, PrimitiveType.Cylinder, new Vector3(0f, 0.83f, 0f), new Vector3(0.46f * bd, 0.15f, 0.36f), pants);
            }

            Transform glassRoot = look.customizable ? Limb(model, "Glasses", Vector3.zero) : model;
            if (look.glasses)
            {
                Part(glassRoot, PrimitiveType.Cube, new Vector3(0f, 1.70f, 0.172f), new Vector3(0.20f, 0.012f, 0.012f), dark);
                foreach (float gx in new[] { -0.075f, 0.075f })
                {
                    Part(glassRoot, PrimitiveType.Cube, new Vector3(gx, 1.75f, 0.172f), new Vector3(0.105f, 0.012f, 0.012f), dark);
                    Part(glassRoot, PrimitiveType.Cube, new Vector3(gx, 1.65f, 0.172f), new Vector3(0.105f, 0.012f, 0.012f), dark);
                    Part(glassRoot, PrimitiveType.Cube, new Vector3(gx * 1.7f, 1.70f, 0.172f), new Vector3(0.012f, 0.11f, 0.012f), dark);
                    Part(glassRoot, PrimitiveType.Cube, new Vector3(gx * 0.3f, 1.70f, 0.172f), new Vector3(0.012f, 0.11f, 0.012f), dark);
                }
            }

            Transform tieRoot = look.customizable ? Limb(model, "Tie", Vector3.zero) : model;
            if (look.tie)
            {
                Part(tieRoot, PrimitiveType.Cube, new Vector3(0f, 1.45f, 0.14f), new Vector3(0.09f, 0.05f, 0.04f), ColorMat(look.accent));
                Part(tieRoot, PrimitiveType.Cube, new Vector3(0f, 1.30f, 0.15f), new Vector3(0.07f, 0.28f, 0.02f), ColorMat(look.accent));
            }

            if (look.badge)
                Part(model, PrimitiveType.Cube, new Vector3(0.12f * bd, 1.30f, 0.14f), new Vector3(0.07f, 0.09f, 0.012f), white);

            Transform capRoot = look.customizable ? Limb(model, "Cap", Vector3.zero) : model;
            if (look.cap)
            {
                Material capMat = ColorMat(look.accent);
                Part(capRoot, PrimitiveType.Sphere, new Vector3(0f, 1.82f, -0.01f), new Vector3(0.37f, 0.18f, 0.37f), capMat);
                Part(capRoot, PrimitiveType.Cube, new Vector3(0f, 1.78f, 0.2f), new Vector3(0.3f, 0.025f, 0.15f), capMat);
            }

            // Руки: плечо, рукав, предплечье и кисть, вращаются в плече.
            float sx = 0.19f + 0.06f * bd;
            Transform armL = Limb(model, "ArmL", new Vector3(-sx, 1.46f, 0f));
            Transform armR = Limb(model, "ArmR", new Vector3(sx, 1.46f, 0f));
            foreach (Transform arm in new[] { armL, armR })
            {
                Part(arm, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.14f, 0.14f, 0.14f), shirt);
                Part(arm, PrimitiveType.Capsule, new Vector3(0f, -0.17f, 0f), new Vector3(0.115f, 0.19f, 0.115f), shirt);
                Part(arm, PrimitiveType.Capsule, new Vector3(0f, -0.41f, 0f), new Vector3(0.095f, 0.13f, 0.095f), skin);
                Part(arm, PrimitiveType.Sphere, new Vector3(0f, -0.56f, 0f), new Vector3(0.105f, 0.115f, 0.105f), skin);
            }

            // Ноги: бедро, колено, голень, округлый ботинок.
            float hx = 0.07f + 0.04f * bd;
            Transform hipL = Limb(model, "HipL", new Vector3(-hx, 0.95f, 0f));
            Transform hipR = Limb(model, "HipR", new Vector3(hx, 0.95f, 0f));
            Transform kneeL = null, kneeR = null;
            foreach (Transform hip in new[] { hipL, hipR })
            {
                Part(hip, PrimitiveType.Capsule, new Vector3(0f, -0.235f, 0f), new Vector3(0.17f, 0.265f, 0.17f), pants);
                Transform knee = Limb(hip, "Knee", new Vector3(0f, -0.47f, 0f));
                Part(knee, PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f), new Vector3(0.145f, 0.24f, 0.145f), pants);
                Part(knee, PrimitiveType.Sphere, new Vector3(0f, -0.46f, 0.05f), new Vector3(0.17f, 0.1f, 0.3f), shoe);
                if (hip == hipL) kneeL = knee; else kneeR = knee;
            }

            if (look.wig)
            {
                Transform wigRoot = Limb(model, "Wig", Vector3.zero);
                Part(wigRoot, PrimitiveType.Sphere, new Vector3(0f, 1.84f, -0.03f), new Vector3(0.46f, 0.28f, 0.46f), hair);
                Part(wigRoot, PrimitiveType.Sphere, new Vector3(-0.2f, 1.7f, -0.03f), new Vector3(0.18f, 0.2f, 0.2f), hair);
                Part(wigRoot, PrimitiveType.Sphere, new Vector3(0.2f, 1.7f, -0.03f), new Vector3(0.18f, 0.2f, 0.2f), hair);
            }

            // Склейка мешей: по одному рендереру на материал для корпуса, каждой конечности и каждой группы аксессуаров.
            MergeChildMeshes(model);
            foreach (Transform limb in new[] { armL, armR, hipL, hipR, kneeL, kneeR }) MergeChildMeshes(limb);
            foreach (string groupName in new[] { "Cap", "Tie", "Glasses", "Wig" })
            {
                Transform group = model.Find(groupName);
                if (group != null) MergeChildMeshes(group);
            }

            // Игрок: помечаем цветные части, чтобы их можно было перекрасить костюмом в рантайме.
            if (look.customizable)
            {
                foreach (MeshRenderer mr in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material m = mr.sharedMaterial;
                    if (m == shirt) mr.gameObject.AddComponent<CostumePart>().Role = CostumeRole.Shirt;
                    else if (m == pants) mr.gameObject.AddComponent<CostumePart>().Role = CostumeRole.Pants;
                    else if (m == hair) mr.gameObject.AddComponent<CostumePart>().Role = CostumeRole.Hair;
                    else if (m == ColorMat(look.accent)) mr.gameObject.AddComponent<CostumePart>().Role = CostumeRole.Accent;
                }
            }

            model.gameObject.AddComponent<HumanoidAnimator>().Configure(hipL, hipR, kneeL, kneeR, armL, armR, seated);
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
            agent.enabled = false; // включится в Start, уже после запекания NavMesh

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

        /// <summary>NPC с маршрутом: точки и паузы на них. Если canSee, то у него есть конус зрения.</summary>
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

            VisionConeMesh cone = null;
            if (profile.canSeePlayer)
            {
                var coneGo = new GameObject(name + "Cone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeMesh));
                coneGo.transform.SetParent(root, false);
                cone = coneGo.GetComponent<VisionConeMesh>();
            }

            var npc = t.gameObject.AddComponent<NpcController>();
            npc.Configure(steps, player, cone, (LayerMask)(~0));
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

            // Охранник: до первого пранка стоит на посту у левого края и водит взглядом.
            // После пранка начинает патрулировать коридоры open space по кругу.
            BuildNpc("Guard",
                new Vector3(-18.2f, 0f, -4.2f),
                new[]
                {
                    new Vector3(-17f, 0f, 2.5f), new Vector3(17.5f, 0f, 2.5f),
                    new Vector3(17.5f, 0f, -2.8f), new Vector3(-17f, 0f, -2.8f)
                },
                new[] { 1.5f, 1.5f, 1.5f, 1.5f },
                90f, GuardLook(), guard, player);

            // Босс (главная цель): кабинет, коридор, кофемашина на кухне и обратно. Его падение сильно роняет акции.
            BuildNpc("Boss",
                new Vector3(-14f, 0f, 7f),
                new[]
                {
                    new Vector3(-14f, 0f, 7f), new Vector3(-11f, 0f, 2.5f), new Vector3(9.5f, 0f, 2.5f),
                    new Vector3(6.6f, 0f, 12.2f), new Vector3(9.5f, 0f, 2.5f), new Vector3(-11f, 0f, 2.5f)
                },
                new[] { 3f, 0.3f, 0.3f, 4f, 0.3f, 0.3f },
                0f, BossLook(), boss, player);

            // Секретарь: стоит у ресепшена и водит взглядом по лобби.
            BuildNpc("Secretary",
                new Vector3(-12f, 0f, -10.5f),
                new[] { new Vector3(-12f, 0f, -10.5f) },
                new[] { 1000000f },
                45f, SecretaryLook(), secretary, player);

            // Сотрудники, сидящие за компьютерами (не замечают игрока).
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

            // Ходящие сотрудники.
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
