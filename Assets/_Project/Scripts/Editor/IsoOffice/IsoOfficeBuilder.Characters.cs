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
            public bool female, tie, cap;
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
                skin = Skins[1], hair = Hairs[1], cap = true, accent = new Color(0.1f, 0.4f, 0.7f)
            };
        }

        private static HumanoidLook GuardLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.8f, 0.2f, 0.2f), pants = new Color(0.15f, 0.15f, 0.2f),
                skin = Skins[2], hair = Hairs[0], cap = true, accent = new Color(0.55f, 0.1f, 0.1f)
            };
        }

        private static HumanoidLook BossLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.55f, 0.3f, 0.8f), pants = new Color(0.3f, 0.17f, 0.45f),
                skin = Skins[0], hair = Hairs[3], tie = true, accent = new Color(0.95f, 0.8f, 0.2f)
            };
        }

        private static HumanoidLook SecretaryLook()
        {
            return new HumanoidLook
            {
                shirt = new Color(0.95f, 0.6f, 0.2f), pants = new Color(0.25f, 0.2f, 0.2f),
                skin = Skins[3], hair = Hairs[2], female = true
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
                female = i % 3 == 1, tie = i % 4 == 0, accent = new Color(0.7f, 0.15f, 0.2f)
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
                female = i % 2 == 1
            };
        }

        private static Transform Limb(Transform parent, string name, Vector3 localPos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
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

            // Корпус и таз.
            Part(model, PrimitiveType.Cube, new Vector3(0f, 1.22f, 0f), new Vector3(0.44f, 0.56f, 0.26f), shirt);
            Part(model, PrimitiveType.Cube, new Vector3(0f, 0.97f, 0f), new Vector3(0.38f, 0.16f, 0.25f), pants);

            // Голова, волосы, лицо.
            Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.64f, 0f), new Vector3(0.27f, 0.29f, 0.27f), skin);
            Part(model, PrimitiveType.Sphere, new Vector3(0f, 1.70f, -0.03f), new Vector3(0.285f, 0.19f, 0.27f), hair);
            Part(model, PrimitiveType.Cube, new Vector3(0f, 1.62f, 0.135f), new Vector3(0.05f, 0.05f, 0.07f), skin);
            Part(model, PrimitiveType.Cube, new Vector3(-0.05f, 1.65f, 0.125f), new Vector3(0.035f, 0.035f, 0.02f), eye);
            Part(model, PrimitiveType.Cube, new Vector3(0.05f, 1.65f, 0.125f), new Vector3(0.035f, 0.035f, 0.02f), eye);

            if (look.female)
            {
                Part(model, PrimitiveType.Cube, new Vector3(0f, 1.55f, -0.11f), new Vector3(0.28f, 0.36f, 0.1f), hair);
                Part(model, PrimitiveType.Cube, new Vector3(0f, 0.84f, 0f), new Vector3(0.5f, 0.3f, 0.32f), pants);
            }

            if (look.tie)
                Part(model, PrimitiveType.Cube, new Vector3(0f, 1.28f, 0.135f), new Vector3(0.07f, 0.32f, 0.02f), ColorMat(look.accent));

            if (look.cap)
            {
                Material capMat = ColorMat(look.accent);
                Part(model, PrimitiveType.Cube, new Vector3(0f, 1.78f, 0f), new Vector3(0.3f, 0.08f, 0.3f), capMat);
                Part(model, PrimitiveType.Cube, new Vector3(0f, 1.76f, 0.17f), new Vector3(0.28f, 0.03f, 0.14f), capMat);
            }

            // Руки: рукав цвета рубашки и кисть цвета кожи, вращаются в плече.
            Transform armL = Limb(model, "ArmL", new Vector3(-0.27f, 1.45f, 0f));
            Transform armR = Limb(model, "ArmR", new Vector3(0.27f, 1.45f, 0f));
            foreach (Transform arm in new[] { armL, armR })
            {
                Part(arm, PrimitiveType.Cube, new Vector3(0f, -0.17f, 0f), new Vector3(0.11f, 0.34f, 0.11f), shirt);
                Part(arm, PrimitiveType.Cube, new Vector3(0f, -0.44f, 0f), new Vector3(0.09f, 0.22f, 0.09f), skin);
            }

            // Ноги: бедро и голень с коленом, ботинок.
            Transform hipL = Limb(model, "HipL", new Vector3(-0.11f, 0.95f, 0f));
            Transform hipR = Limb(model, "HipR", new Vector3(0.11f, 0.95f, 0f));
            Transform kneeL = null, kneeR = null;
            foreach (Transform hip in new[] { hipL, hipR })
            {
                Part(hip, PrimitiveType.Cube, new Vector3(0f, -0.235f, 0f), new Vector3(0.16f, 0.47f, 0.16f), pants);
                Transform knee = Limb(hip, "Knee", new Vector3(0f, -0.47f, 0f));
                Part(knee, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.44f, 0.14f), pants);
                Part(knee, PrimitiveType.Cube, new Vector3(0f, -0.46f, 0.05f), new Vector3(0.14f, 0.08f, 0.26f), shoe);
                if (hip == hipL) kneeL = knee; else kneeR = knee;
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
            return t;
        }

        /// <summary>NPC с маршрутом: точки и паузы на них. Если canSee, то у него есть конус зрения.</summary>
        private static void BuildNpc(string name, Vector3 spawn, Vector3[] points, float[] waits, float yaw, HumanoidLook look,
            NpcProfile profile, Transform player, bool seated = false, float speed = -1f)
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

            t.gameObject.AddComponent<NameTag>().Configure(LabelFor(name), player);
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
