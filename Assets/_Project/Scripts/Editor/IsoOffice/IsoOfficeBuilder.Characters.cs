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
            public bool longSleeves, skirt, suit;   // suit: пиджак с белой рубашкой в вырезе
            public float build;      // ширина корпуса, 0 = стандарт (1.0)
            public float belly;      // живот, 0..1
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
                skin = Skins[2], hair = Hairs[0], cap = true, accent = new Color(0.55f, 0.1f, 0.1f), build = 1.2f
            };
        }

        private static HumanoidLook BossLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.55f, 0.3f, 0.8f), pants = new Color(0.3f, 0.17f, 0.45f),
                skin = Skins[0], hair = Hairs[3], tie = true, accent = new Color(0.95f, 0.8f, 0.2f), build = 1.2f, belly = 1f,
                glasses = true, longSleeves = true, suit = true
            };
        }

        private static HumanoidLook SecretaryLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.95f, 0.6f, 0.2f), pants = new Color(0.25f, 0.2f, 0.2f),
                skin = Skins[3], hair = Hairs[2], female = true, glasses = true, hairStyle = 3, build = 0.92f,
                longSleeves = true, skirt = true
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
                glasses = i % 2 == 0, badge = true, build = 0.92f + 0.08f * (i % 4), belly = i % 4 == 3 ? 0.7f : 0f,
                longSleeves = i % 4 == 0 || i % 3 == 1, skirt = i % 6 == 4,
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
                female = i % 2 == 1, build = 0.95f, longSleeves = i % 2 == 0, hairStyle = i % 2 == 1 ? 3 : (i % 3 == 0 ? 2 : 0)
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

        /// <summary>
        /// Строит человека высотой около 1.8 м из сглаженных мешей (см. IsoOfficeBuilder.Body.cs). Нос смотрит по +Z. Без коллайдеров.
        /// Суставы: HipL/HipR с Knee, ArmL/ArmR с Elbow и Head. Их крутит HumanoidAnimator.
        /// </summary>
        private static void BuildHumanoid(Transform parent, HumanoidLook look, bool seated)
        {
            Transform model = new GameObject("Model").transform;
            model.SetParent(parent, false);
            if (seated) model.localPosition = new Vector3(0f, -0.42f, 0f);

            Material shirt = ColorMat(look.shirt);
            Material pants = ColorMat(look.pants);
            Material skin = ColorMat(look.skin);
            Material hair = ColorMat(look.hair);
            Material accent = ColorMat(look.accent);
            Material white = ColorMat(Color.white);
            Material dark = ColorMat(new Color(0.12f, 0.12f, 0.14f));

            float bd = look.build > 0f ? look.build : 1f;
            BodyRing[] torso = TorsoRings(bd, look.belly, look.female);

            BodyMesh(model, Loft(torso, 20), shirt);
            BodyMesh(model, Loft(PelvisRings(torso, look.female), 18), pants);
            BodyMesh(model, Loft(NeckRings(look.female), 12), skin);
            if (look.skirt) BodyMesh(model, Loft(BeltRings(torso), 18), pants);
            else BodyMesh(model, Loft(BeltRings(torso), 18), dark);

            Transform head = Limb(model, "Head", new Vector3(0f, HeadPivotY, 0f));
            BuildHead(head, look, skin, hair, white, dark);

            Transform glassRoot = look.customizable ? Limb(head, "Glasses", Vector3.zero) : head;
            if (look.glasses) BuildGlasses(glassRoot, dark);

            Transform capRoot = look.customizable ? Limb(head, "Cap", Vector3.zero) : head;
            if (look.cap) BuildCap(capRoot, accent);

            if (look.wig) BuildWig(Limb(head, "Wig", Vector3.zero), hair);

            // Пиджак: белая рубашка в вырезе, поверх неё галстук.
            if (look.suit) BodyMesh(model, Loft(ShirtFrontRings(torso), 8), white);
            Transform tieRoot = look.customizable ? Limb(model, "Tie", Vector3.zero) : model;
            if (look.tie) BodyMesh(tieRoot, Loft(TieRings(torso), 8), accent);

            if (look.badge)
            {
                float bx = 0.075f * bd;
                Part(model, PrimitiveType.Cube, new Vector3(bx, 1.27f, TorsoFront(torso, bx, 1.27f) + 0.010f), new Vector3(0.05f, 0.07f, 0.01f), white);
            }

            // Руки: плечо, локоть, кисть.
            float sx = look.female ? 0.135f + 0.03f * bd : 0.15f + 0.042f * bd;
            float thick = look.female ? 0.86f : 0.8f + 0.2f * bd;
            Transform armL = Limb(model, "ArmL", new Vector3(-sx, ShoulderY, -0.005f));
            Transform armR = Limb(model, "ArmR", new Vector3(sx, ShoulderY, -0.005f));
            Transform elbowL = BuildArm(armL, -1f, thick, look.longSleeves, shirt, skin);
            Transform elbowR = BuildArm(armR, 1f, thick, look.longSleeves, shirt, skin);

            // Ноги: бедро, колено, ботинок. Высоты суставов прежние: под них подогнаны стулья и диваны.
            float hx = look.female ? 0.085f : 0.05f + 0.038f * bd;
            Transform hipL = Limb(model, "HipL", new Vector3(-hx, 0.95f, 0f));
            Transform hipR = Limb(model, "HipR", new Vector3(hx, 0.95f, 0f));
            Material shoe = ColorMat(new Color(0.1f, 0.1f, 0.12f));
            Transform kneeL = BuildLeg(hipL, -1f, look, pants, skin, shoe);
            Transform kneeR = BuildLeg(hipR, 1f, look, pants, skin, shoe);

            // Склейка мешей: по одному рендереру на материал для корпуса, каждого сустава и каждой группы аксессуаров.
            MergeChildMeshes(model);
            foreach (Transform joint in new[] { head, armL, armR, elbowL, elbowR, hipL, hipR, kneeL, kneeR }) MergeChildMeshes(joint);
            foreach (string groupName in new[] { "Tie", "Head/Cap", "Head/Glasses", "Head/Wig" })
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
                    else if (m == accent) mr.gameObject.AddComponent<CostumePart>().Role = CostumeRole.Accent;
                }
            }

            model.gameObject.AddComponent<HumanoidAnimator>().Configure(hipL, hipR, kneeL, kneeR, armL, armR, elbowL, elbowR, head, seated);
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

        /// <summary>NPC с маршрутом: точки и паузы на них.</summary>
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
