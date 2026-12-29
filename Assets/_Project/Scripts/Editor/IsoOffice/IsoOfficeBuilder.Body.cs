using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.EditorTools
{
    // Часть IsoOfficeBuilder: Body. Форма тела: меши строятся по сечениям (кольцам) вдоль вертикальной оси.
    public static partial class IsoOfficeBuilder
    {
        private const float ShoulderY = 1.425f;
        private const float ElbowDrop = 0.28f;
        private const float HeadPivotY = 1.5f;

        // Голова чуть крупнее реальной: с изометрической камеры лицо должно читаться.
        private const float HeadScale = 1.14f;

        /// <summary>Сечение тела: полуширина по X и отдельные радиусы вперёд (+Z) и назад (-Z).</summary>
        private struct BodyRing
        {
            public float x, y, z, width, front, back;

            public BodyRing(float y, float width, float front, float back, float x = 0f, float z = 0f)
            {
                this.x = x;
                this.y = y;
                this.z = z;
                this.width = width;
                this.front = front;
                this.back = back;
            }
        }

        // ---------- построение мешей ----------

        /// <summary>
        /// Натягивает гладкую поверхность на сечения и закрывает торцы. Сечения идут снизу вверх или сверху вниз.
        /// power: 2 = эллипс, больше = ближе к прямоугольнику.
        /// </summary>
        private static Mesh Loft(IList<BodyRing> rings, int segments, float power = 2f)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            bool up = rings[rings.Count - 1].y > rings[0].y;

            foreach (BodyRing r in rings)
            {
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    float c = Mathf.Cos(a);
                    float s = Mathf.Sin(a);
                    float px = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / power);
                    float pz = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2f / power);
                    vertices.Add(new Vector3(r.x + px * r.width, r.y, r.z + pz * (pz >= 0f ? r.front : r.back)));
                }
            }

            for (int k = 0; k < rings.Count - 1; k++)
            {
                for (int i = 0; i < segments; i++)
                {
                    int a = k * segments + i;
                    int b = k * segments + (i + 1) % segments;
                    AddTriangle(triangles, a, a + segments, b, up);
                    AddTriangle(triangles, b, a + segments, b + segments, up);
                }
            }

            int last = (rings.Count - 1) * segments;
            int first = vertices.Count;
            vertices.Add(new Vector3(rings[0].x, rings[0].y, rings[0].z));
            vertices.Add(new Vector3(rings[rings.Count - 1].x, rings[rings.Count - 1].y, rings[rings.Count - 1].z));
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                AddTriangle(triangles, first, i, next, up);
                AddTriangle(triangles, first + 1, last + next, last + i, up);
            }

            var mesh = new Mesh { name = "BodyPart" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddTriangle(List<int> triangles, int a, int b, int c, bool up)
        {
            triangles.Add(a);
            triangles.Add(up ? b : c);
            triangles.Add(up ? c : b);
        }

        /// <summary>Эллипсоид с радиусами r. Намного легче стандартной сферы Unity (515 вершин).</summary>
        private static Mesh Ellipsoid(Vector3 center, Vector3 r, int segments = 10, int rows = 6)
        {
            var rings = new BodyRing[rows + 1];
            for (int i = 0; i <= rows; i++)
            {
                // Полюса чуть не доходят до края: торец закрывает Loft.
                float a = Mathf.Lerp(-0.47f, 0.47f, i / (float)rows) * Mathf.PI;
                float k = Mathf.Cos(a);
                rings[i] = new BodyRing(center.y + Mathf.Sin(a) * r.y, r.x * k, r.z * k, r.z * k, center.x, center.z);
            }
            return Loft(rings, segments);
        }

        private static Transform BodyMesh(Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject("BodyPart", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        // ---------- корпус ----------

        /// <summary>Рубашка от пояса до ворота. У мужчин шире плечи, у женщин уже талия и плечи, шире бёдра.</summary>
        private static BodyRing[] TorsoRings(float build, float belly, bool female)
        {
            var rings = new[]
            {
                new BodyRing(1.000f, 0.148f, 0.100f, 0.100f),
                new BodyRing(1.050f, 0.144f, 0.099f, 0.090f),
                new BodyRing(1.110f, 0.145f, 0.101f, 0.085f),
                new BodyRing(1.180f, 0.154f, 0.108f, 0.092f),
                new BodyRing(1.250f, 0.166f, 0.118f, 0.104f),
                new BodyRing(1.310f, 0.176f, 0.122f, 0.111f),
                new BodyRing(1.370f, 0.186f, 0.114f, 0.112f),
                new BodyRing(1.415f, 0.190f, 0.098f, 0.106f),
                new BodyRing(1.450f, 0.168f, 0.078f, 0.094f),
                new BodyRing(1.477f, 0.112f, 0.063f, 0.078f),
                new BodyRing(1.493f, 0.070f, 0.058f, 0.068f),
                new BodyRing(1.508f, 0.062f, 0.056f, 0.064f)
            };
            float[] femaleWidth = { 1.04f, 0.92f, 0.84f, 0.84f, 0.86f, 0.87f, 0.87f, 0.87f, 0.88f, 0.9f, 0.9f, 0.9f };
            float[] femaleFront = { 0.92f, 0.88f, 0.86f, 0.92f, 1.10f, 1.20f, 1.08f, 0.95f, 0.9f, 0.9f, 0.9f, 0.9f };
            float[] bellyShape = { 0.55f, 0.9f, 1f, 0.8f, 0.4f, 0.12f, 0f, 0f, 0f, 0f, 0f, 0f };

            float depth = 0.65f + 0.35f * build;
            for (int i = 0; i < rings.Length; i++)
            {
                // Ворот почти не зависит от комплекции: шея у всех близкой толщины.
                float neck = Mathf.InverseLerp(1.44f, 1.5f, rings[i].y);
                rings[i].width *= Mathf.Lerp(build, 1f, neck) * (female ? femaleWidth[i] : 1f);
                rings[i].front *= Mathf.Lerp(depth, 1f, neck) * (female ? femaleFront[i] : 1f);
                rings[i].back *= Mathf.Lerp(depth, 1f, neck) * (female ? 0.9f : 1f);
                rings[i].front += bellyShape[i] * belly * 0.075f;
                rings[i].width += bellyShape[i] * belly * 0.02f;
            }
            return rings;
        }

        private static BodyRing[] PelvisRings(BodyRing[] torso, bool female)
        {
            BodyRing w = torso[0];
            float hips = female ? 1.1f : 1.04f;
            return new[]
            {
                new BodyRing(0.845f, w.width * 0.5f, 0.05f, 0.06f),
                new BodyRing(0.870f, w.width * 0.86f, 0.082f, 0.100f),
                new BodyRing(0.910f, w.width * hips, 0.098f, 0.120f),
                new BodyRing(0.950f, w.width * hips, Mathf.Lerp(0.1f, w.front, 0.6f), 0.118f),
                new BodyRing(1.010f, w.width * 1.0f, w.front, w.back)
            };
        }

        private static BodyRing[] BeltRings(BodyRing[] torso)
        {
            BodyRing w = torso[0];
            const float e = 0.010f;
            return new[]
            {
                new BodyRing(0.988f, w.width + e, w.front + e, w.back + e),
                new BodyRing(1.020f, w.width + e, w.front + e, w.back + e)
            };
        }

        private static BodyRing[] NeckRings(bool female)
        {
            float k = female ? 0.86f : 1f;
            return new[]
            {
                new BodyRing(1.44f, 0.062f * k, 0.05f, 0.06f, 0f, -0.004f),
                new BodyRing(1.50f, 0.053f * k, 0.046f, 0.054f, 0f, -0.002f),
                new BodyRing(1.58f, 0.052f * k, 0.044f, 0.056f, 0f, 0.002f)
            };
        }

        /// <summary>Z поверхности груди в точке (x, y): чтобы галстук и бейдж лежали на теле.</summary>
        private static float TorsoFront(BodyRing[] torso, float x, float y)
        {
            for (int i = 0; i < torso.Length - 1; i++)
            {
                if (y > torso[i + 1].y) continue;
                float t = Mathf.InverseLerp(torso[i].y, torso[i + 1].y, y);
                float width = Mathf.Lerp(torso[i].width, torso[i + 1].width, t);
                float front = Mathf.Lerp(torso[i].front, torso[i + 1].front, t);
                return front * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (width * width)));
            }
            return torso[torso.Length - 1].front;
        }

        private static BodyRing[] OnChest(BodyRing[] torso, float[] ys, float[] widths, float lift)
        {
            var rings = new BodyRing[ys.Length];
            for (int i = 0; i < ys.Length; i++)
                rings[i] = new BodyRing(ys[i], widths[i], lift, 0.02f, 0f, TorsoFront(torso, 0f, ys[i]));
            return rings;
        }

        private static BodyRing[] TieRings(BodyRing[] torso)
        {
            return OnChest(torso,
                new[] { 1.035f, 1.07f, 1.18f, 1.31f, 1.42f, 1.465f, 1.47f, 1.505f },
                new[] { 0.004f, 0.034f, 0.031f, 0.025f, 0.017f, 0.014f, 0.022f, 0.026f }, 0.011f);
        }

        private static BodyRing[] ShirtFrontRings(BodyRing[] torso)
        {
            return OnChest(torso,
                new[] { 1.13f, 1.2f, 1.31f, 1.41f, 1.47f, 1.515f },
                new[] { 0.004f, 0.028f, 0.052f, 0.062f, 0.055f, 0.045f }, 0.005f);
        }

        // ---------- голова ----------

        // Координаты головы ниже записаны в росте человека (подбородок 1.51, макушка 1.80),
        // HeadMesh переносит их в узел Head и увеличивает в HeadScale раз.
        private static void HeadMesh(Transform head, Mesh mesh, Material mat)
        {
            Transform t = BodyMesh(head, mesh, mat);
            t.localPosition = new Vector3(0f, -HeadPivotY * HeadScale, 0f);
            t.localScale = Vector3.one * HeadScale;
        }

        private static void HeadBall(Transform head, float x, float y, float z, float rx, float ry, float rz, Material mat)
        {
            HeadMesh(head, Ellipsoid(new Vector3(x, y, z), new Vector3(rx, ry, rz)), mat);
        }

        private static void BuildHead(Transform head, HumanoidLook look, Material skin, Material hair, Material white, Material dark)
        {
            // Череп: подбородок, скулы, лоб и вытянутый назад затылок. У женщин челюсть уже.
            float jaw = look.female ? 0.86f : 1f;
            HeadMesh(head, Loft(new[]
            {
                new BodyRing(1.508f, 0.026f * jaw, 0.082f, 0.000f),
                new BodyRing(1.516f, 0.044f * jaw, 0.098f, 0.020f),
                new BodyRing(1.535f, 0.060f * jaw, 0.105f, 0.042f),
                new BodyRing(1.565f, 0.074f * jaw, 0.105f, 0.072f),
                new BodyRing(1.600f, 0.085f * Mathf.Lerp(jaw, 1f, 0.5f), 0.106f, 0.098f),
                new BodyRing(1.640f, 0.092f, 0.106f, 0.112f),
                new BodyRing(1.680f, 0.094f, 0.108f, 0.118f),
                new BodyRing(1.720f, 0.092f, 0.104f, 0.117f),
                new BodyRing(1.755f, 0.082f, 0.088f, 0.104f),
                new BodyRing(1.782f, 0.060f, 0.062f, 0.076f),
                new BodyRing(1.797f, 0.028f, 0.028f, 0.038f)
            }, 18), skin);

            Color lipColor = Color.Lerp(look.skin, new Color(0.62f, 0.18f, 0.2f), look.female ? 0.65f : 0.35f);
            Material lips = ColorMat(lipColor);
            HeadBall(head, 0f, 1.572f, 0.101f, 0.026f, 0.007f, 0.009f, lips);

            // Нос: переносица и кончик.
            HeadBall(head, 0f, 1.638f, 0.106f, 0.011f, 0.030f, 0.013f, skin);
            HeadBall(head, 0f, 1.618f, 0.114f, 0.017f, 0.012f, 0.016f, skin);

            foreach (float side in new[] { -1f, 1f })
            {
                // Приподнятые уголки губ, ухо, глаз со зрачком, бровь.
                HeadBall(head, side * 0.025f, 1.576f, 0.0965f, 0.009f, 0.0045f, 0.007f, lips);
                HeadBall(head, side * 0.093f, 1.640f, -0.006f, 0.010f, 0.029f, 0.018f, skin);
                HeadBall(head, side * 0.037f, 1.662f, 0.0935f, 0.0205f, 0.0150f, 0.011f, white);
                HeadBall(head, side * 0.036f, 1.662f, 0.1000f, 0.0105f, 0.0120f, 0.0070f, dark);
                HeadBall(head, side * 0.038f, 1.692f, 0.0975f, 0.023f, look.female ? 0.0035f : 0.0055f, 0.007f, hair);
            }

            BuildHair(head, look, hair);
        }

        private static void BuildHair(Transform head, HumanoidLook look, Material hair)
        {
            if (look.hairStyle == 1)
            {
                // Лысина: волосы только венчиком по бокам и сзади.
                HeadMesh(head, Loft(new[]
                {
                    new BodyRing(1.570f, 0.070f, 0.000f, 0.082f, 0f, -0.012f),
                    new BodyRing(1.610f, 0.094f, 0.005f, 0.102f, 0f, -0.012f),
                    new BodyRing(1.670f, 0.102f, 0.020f, 0.115f, 0f, -0.012f),
                    new BodyRing(1.715f, 0.097f, 0.010f, 0.110f, 0f, -0.012f),
                    new BodyRing(1.735f, 0.080f, 0.000f, 0.095f, 0f, -0.012f)
                }, 18), hair);
                return;
            }

            // Шапка волос: сзади спускается до шеи, спереди заканчивается линией роста над лбом.
            HeadMesh(head, Loft(new[]
            {
                new BodyRing(1.560f, 0.064f, 0.000f, 0.082f, 0f, -0.010f),
                new BodyRing(1.600f, 0.090f, 0.004f, 0.104f, 0f, -0.010f),
                new BodyRing(1.650f, 0.099f, 0.018f, 0.118f, 0f, -0.010f),
                new BodyRing(1.695f, 0.103f, 0.040f, 0.126f, 0f, -0.010f),
                new BodyRing(1.722f, 0.103f, 0.108f, 0.126f, 0f, -0.006f),
                new BodyRing(1.755f, 0.097f, 0.110f, 0.120f, 0f, -0.004f),
                new BodyRing(1.788f, 0.078f, 0.088f, 0.098f, 0f, -0.004f),
                new BodyRing(1.810f, 0.046f, 0.052f, 0.060f, 0f, -0.004f),
                new BodyRing(1.817f, 0.016f, 0.018f, 0.022f, 0f, -0.004f)
            }, 18), hair);

            if (look.hairStyle == 2) Curls(head, 0.1f, 0.036f, 1.685f, hair);

            if (look.female && look.hairStyle == 3)
            {
                HeadBall(head, 0f, 1.800f, -0.090f, 0.048f, 0.046f, 0.046f, hair);
            }
            else if (look.female)
            {
                // Длинные волосы до плеч.
                HeadMesh(head, Loft(new[]
                {
                    new BodyRing(1.425f, 0.060f, 0.020f, 0.026f, 0f, -0.090f),
                    new BodyRing(1.450f, 0.090f, 0.034f, 0.040f, 0f, -0.086f),
                    new BodyRing(1.530f, 0.104f, 0.062f, 0.056f, 0f, -0.074f),
                    new BodyRing(1.620f, 0.108f, 0.080f, 0.066f, 0f, -0.062f),
                    new BodyRing(1.700f, 0.104f, 0.080f, 0.066f, 0f, -0.056f)
                }, 16), hair);
            }
            else if (look.hairStyle == 0 && !look.cap)
            {
                // Чёлка набок.
                HeadBall(head, 0.020f, 1.762f, 0.070f, 0.074f, 0.030f, 0.044f, hair);
            }
        }

        /// <summary>Кудри: шарики на поверхности головы выше minY, кроме лица.</summary>
        private static void Curls(Transform head, float radius, float size, float minY, Material mat)
        {
            const int count = 34;
            for (int i = 0; i < count; i++)
            {
                // Равномерные точки на сфере (спираль Фибоначчи).
                float v = 1f - 2f * (i + 0.5f) / count;
                float r = Mathf.Sqrt(1f - v * v);
                float a = i * 2.39996f;
                var p = new Vector3(Mathf.Cos(a) * r * radius, 1.7f + v * radius, Mathf.Sin(a) * r * radius * 1.1f - 0.012f);
                bool face = p.z > 0.02f && p.y < 1.745f;
                if (p.y < minY || face) continue;
                HeadMesh(head, Ellipsoid(p, Vector3.one * size, 7, 4), mat);
            }
        }

        private static void BuildWig(Transform wig, Material mat)
        {
            Curls(wig, 0.128f, 0.058f, 1.62f, mat);
        }

        private static void BuildGlasses(Transform root, Material dark)
        {
            // Оправа из тонких брусков: две рамки, переносица и дужки к ушам.
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * 0.040f;
                GlassBar(root, x, 1.683f, 0.114f, 0.054f, 0.005f, 0.006f, dark);
                GlassBar(root, x, 1.643f, 0.114f, 0.054f, 0.005f, 0.006f, dark);
                GlassBar(root, x - 0.026f, 1.663f, 0.114f, 0.005f, 0.040f, 0.006f, dark);
                GlassBar(root, x + 0.026f, 1.663f, 0.114f, 0.005f, 0.040f, 0.006f, dark);
                GlassBar(root, side * 0.083f, 1.680f, 0.110f, 0.036f, 0.005f, 0.006f, dark);
                GlassBar(root, side * 0.101f, 1.680f, 0.052f, 0.005f, 0.005f, 0.120f, dark);
            }
            GlassBar(root, 0f, 1.670f, 0.120f, 0.028f, 0.005f, 0.006f, dark);
        }

        private static void GlassBar(Transform root, float x, float y, float z, float w, float h, float d, Material mat)
        {
            Part(root, PrimitiveType.Cube, new Vector3(x, y - HeadPivotY, z) * HeadScale, new Vector3(w, h, d) * HeadScale, mat);
        }

        private static void BuildCap(Transform cap, Material mat)
        {
            HeadMesh(cap, Loft(new[]
            {
                new BodyRing(1.712f, 0.110f, 0.120f, 0.134f, 0f, -0.004f),
                new BodyRing(1.750f, 0.109f, 0.120f, 0.133f, 0f, -0.004f),
                new BodyRing(1.790f, 0.094f, 0.104f, 0.114f, 0f, -0.004f),
                new BodyRing(1.820f, 0.062f, 0.068f, 0.076f, 0f, -0.004f),
                new BodyRing(1.832f, 0.022f, 0.024f, 0.026f, 0f, -0.004f)
            }, 18), mat);

            // Козырёк.
            HeadMesh(cap, Loft(new[]
            {
                new BodyRing(1.710f, 0.092f, 0.102f, 0.020f, 0f, 0.092f),
                new BodyRing(1.722f, 0.092f, 0.100f, 0.020f, 0f, 0.092f)
            }, 16, 2.4f), mat);
        }

        // ---------- руки и ноги ----------

        /// <summary>Рука: плечо в узле руки, предплечье с кистью в узле Elbow. Большой палец смотрит вперёд, ладонь к телу.</summary>
        private static Transform BuildArm(Transform arm, float side, float k, bool longSleeves, Material shirt, Material skin)
        {
            BodyMesh(arm, Loft(new[]
            {
                new BodyRing(0.030f, 0.024f * k, 0.028f * k, 0.028f * k, -side * 0.018f),
                new BodyRing(0.020f, 0.044f * k, 0.046f * k, 0.046f * k, -side * 0.012f),
                new BodyRing(-0.008f, 0.058f * k, 0.059f * k, 0.059f * k, -side * 0.004f),
                new BodyRing(-0.050f, 0.060f * k, 0.060f * k, 0.060f * k),
                new BodyRing(-0.120f, 0.053f * k, 0.055f * k, 0.054f * k),
                new BodyRing(-0.200f, 0.047f * k, 0.049f * k, 0.047f * k),
                new BodyRing(longSleeves ? -0.265f : -0.235f, longSleeves ? 0.043f * k : 0.050f * k, 0.047f * k, 0.047f * k),
                new BodyRing(longSleeves ? -0.300f : -0.240f, longSleeves ? 0.028f * k : 0.046f * k, 0.030f * k, 0.030f * k)
            }, 12), shirt);

            Transform elbow = Limb(arm, "Elbow", new Vector3(0f, -ElbowDrop, 0f));
            float cuff = longSleeves ? 1.12f : 1f;
            BodyMesh(elbow, Loft(new[]
            {
                new BodyRing(0.055f, 0.026f * k, 0.028f * k, 0.028f * k),
                new BodyRing(0.030f, 0.039f * k, 0.041f * k, 0.041f * k),
                new BodyRing(-0.010f, 0.042f * k, 0.043f * k, 0.043f * k),
                new BodyRing(-0.070f, 0.043f * k, 0.044f * k, 0.041f * k),
                new BodyRing(-0.150f, 0.034f * k * cuff, 0.037f * k * cuff, 0.034f * k * cuff),
                new BodyRing(-0.232f, 0.025f * k * cuff, 0.030f * k * cuff, 0.029f * k * cuff)
            }, 12), longSleeves ? shirt : skin);

            // Кисть: запястье и ладонь, четыре пальца и большой палец.
            BodyMesh(elbow, Loft(new[]
            {
                new BodyRing(-0.215f, 0.021f, 0.027f, 0.026f),
                new BodyRing(-0.245f, 0.020f, 0.028f, 0.027f),
                new BodyRing(-0.275f, 0.021f, 0.038f, 0.036f),
                new BodyRing(-0.310f, 0.020f, 0.040f, 0.038f),
                new BodyRing(-0.335f, 0.015f, 0.036f, 0.036f)
            }, 10), skin);
            float[] fingerZ = { 0.029f, 0.010f, -0.010f, -0.028f };
            float[] fingerTip = { -0.392f, -0.402f, -0.396f, -0.376f };
            for (int i = 0; i < 4; i++)
            {
                BodyMesh(elbow, Loft(new[]
                {
                    new BodyRing(-0.322f, 0.010f, 0.010f, 0.010f, 0f, fingerZ[i]),
                    new BodyRing(-0.360f, 0.010f, 0.0095f, 0.0095f, -side * 0.005f, fingerZ[i]),
                    new BodyRing(fingerTip[i], 0.006f, 0.006f, 0.006f, -side * 0.016f, fingerZ[i])
                }, 6), skin);
            }
            BodyMesh(elbow, Loft(new[]
            {
                new BodyRing(-0.262f, 0.011f, 0.012f, 0.014f, -side * 0.006f, 0.026f),
                new BodyRing(-0.300f, 0.012f, 0.012f, 0.012f, -side * 0.013f, 0.048f),
                new BodyRing(-0.342f, 0.007f, 0.007f, 0.007f, -side * 0.018f, 0.054f)
            }, 6), skin);
            return elbow;
        }

        /// <summary>Нога: бедро в узле таза, голень и ботинок в узле Knee. Юбка сшита из двух широких штанин, поэтому сидит вместе с ногами.</summary>
        private static Transform BuildLeg(Transform hip, float side, HumanoidLook look, Material pants, Material skin, Material shoe)
        {
            float bd = look.build > 0f ? look.build : 1f;
            float k = look.female ? 0.96f : 0.7f + 0.3f * bd;

            // Юбка: половинки сдвинуты к центру и сплющены, поэтому стоя смотрятся одним целым.
            float cx = -side * 0.022f;
            BodyMesh(hip, look.skirt
                ? Loft(new[]
                {
                    new BodyRing(0.040f, 0.050f, 0.060f, 0.070f, cx),
                    new BodyRing(0.000f, 0.098f, 0.092f, 0.108f, cx),
                    new BodyRing(-0.080f, 0.108f, 0.098f, 0.114f, cx),
                    new BodyRing(-0.200f, 0.106f, 0.094f, 0.100f, cx),
                    new BodyRing(-0.330f, 0.098f, 0.086f, 0.086f, cx),
                    new BodyRing(-0.390f, 0.095f, 0.084f, 0.084f, cx),
                    new BodyRing(-0.392f, 0.060f, 0.060f, 0.060f, cx)
                }, 16, 2.8f)
                : Loft(new[]
                {
                    new BodyRing(0.050f, 0.046f * k, 0.056f * k, 0.062f * k),
                    new BodyRing(0.010f, 0.076f * k, 0.084f * k, 0.098f * k),
                    new BodyRing(-0.060f, 0.084f * k, 0.088f * k, 0.098f * k),
                    new BodyRing(-0.160f, 0.080f * k, 0.084f * k, 0.082f * k),
                    new BodyRing(-0.300f, 0.067f * k, 0.071f * k, 0.066f * k),
                    new BodyRing(-0.430f, 0.058f * k, 0.062f * k, 0.056f * k),
                    new BodyRing(-0.490f, 0.054f * k, 0.058f * k, 0.052f * k),
                    new BodyRing(-0.520f, 0.034f * k, 0.036f * k, 0.034f * k)
                }, 14), pants);

            if (look.skirt)
            {
                BodyMesh(hip, Loft(new[]
                {
                    new BodyRing(-0.340f, 0.056f, 0.060f, 0.054f),
                    new BodyRing(-0.430f, 0.050f, 0.056f, 0.050f),
                    new BodyRing(-0.490f, 0.047f, 0.051f, 0.046f),
                    new BodyRing(-0.515f, 0.028f, 0.030f, 0.028f)
                }, 12), skin);
            }

            Transform knee = Limb(hip, "Knee", new Vector3(0f, -0.47f, 0f));

            // Голень: икра сзади. Штанина шире и доходит до ботинка, у юбки голень открыта.
            BodyMesh(knee, look.skirt
                ? Loft(new[]
                {
                    new BodyRing(0.045f, 0.028f, 0.030f, 0.028f),
                    new BodyRing(0.020f, 0.045f, 0.049f, 0.044f),
                    new BodyRing(-0.010f, 0.046f, 0.050f, 0.044f),
                    new BodyRing(-0.080f, 0.045f, 0.042f, 0.056f),
                    new BodyRing(-0.160f, 0.044f, 0.040f, 0.060f),
                    new BodyRing(-0.270f, 0.034f, 0.034f, 0.042f),
                    new BodyRing(-0.370f, 0.027f, 0.030f, 0.032f),
                    new BodyRing(-0.430f, 0.029f, 0.034f, 0.034f)
                }, 12)
                : Loft(new[]
                {
                    new BodyRing(0.050f, 0.034f * k, 0.036f * k, 0.034f * k),
                    new BodyRing(0.020f, 0.053f * k, 0.057f * k, 0.051f * k),
                    new BodyRing(-0.060f, 0.056f * k, 0.057f * k, 0.062f * k),
                    new BodyRing(-0.150f, 0.056f * k, 0.055f * k, 0.070f * k),
                    new BodyRing(-0.270f, 0.052f * k, 0.054f * k, 0.061f * k),
                    new BodyRing(-0.390f, 0.050f * k, 0.057f * k, 0.057f * k),
                    new BodyRing(-0.425f, 0.050f * k, 0.060f * k, 0.057f * k)
                }, 12), look.skirt ? skin : pants);

            // Ботинок: сечения вдоль стопы от пятки к носку. После поворота на 90° front это низ (подошва), back это верх.
            const float sole = 0.03f;
            float f = look.female ? 0.86f : 1f;
            Transform foot = BodyMesh(knee, Loft(new[]
            {
                new BodyRing(-0.068f, 0.022f * f, sole, 0.020f),
                new BodyRing(-0.058f, 0.036f * f, sole, 0.044f),
                new BodyRing(-0.020f, 0.041f * f, sole, 0.062f),
                new BodyRing(0.030f, 0.041f * f, sole, 0.058f),
                new BodyRing(0.080f, 0.044f * f, sole, 0.034f),
                new BodyRing(0.130f, 0.048f * f, sole, 0.018f, side * 0.004f),
                new BodyRing(0.170f, 0.042f * f, sole, 0.010f, side * 0.003f),
                new BodyRing(0.195f, 0.024f * f, sole * 0.9f, 0.000f)
            }, 12, 2.8f), shoe);
            foot.localPosition = new Vector3(0f, -0.48f + sole, 0f);
            foot.localRotation = Quaternion.Euler(90f, side * 7f, 0f);
            return knee;
        }
    }
}
