using System;
using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.EditorTools
{
    // Body shape. Parts are described by sections (rings) and ellipsoids, IsoOfficeBuilder.BodySurface.cs makes
    // the smooth joints between them.
    public static partial class IsoOfficeBuilder
    {
        private const float ShoulderY = 1.425f;
        private const float ElbowDrop = 0.28f;
        private const float HeadPivotY = 1.5f;
        private const float SpineY = 1.04f;
        private const float HipY = 0.95f;
        private const float ThighDrop = 0.47f;
        private const float AnkleDrop = 0.4f;

        // Mesh detail: 1 up close, less for the distant model.
        private const float FarDetail = 0.5f;
        private static float bodyDetail = 1f;
        private static bool FarModel => bodyDetail < 1f;

        // The head is slightly larger than in real life: the face must be readable from the isometric camera.
        private const float HeadScale = 1.14f;

        /// <summary>A body section: half-width along X and separate radii forward (+Z) and back (-Z).</summary>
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

        // ---------- mesh building ----------

        /// <summary>
        /// Stretches a smooth surface over the sections and closes the ends. Sections go from bottom to top or
        /// from top to bottom. power: 2 is an ellipse, a larger value is closer to a rectangle.
        /// </summary>
        private static Mesh Loft(IList<BodyRing> rings, int segments, float power = 2f)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            bool up = rings[rings.Count - 1].y > rings[0].y;
            segments = Mathf.Max(5, Mathf.RoundToInt(segments * bodyDetail));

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

            return MakeMesh(vertices, triangles);
        }

        private static Mesh MakeMesh(List<Vector3> vertices, List<int> triangles)
        {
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

        /// <summary>
        /// An ellipsoid with radii r. Much lighter than the standard Unity sphere (515 vertices).
        /// </summary>
        private static Mesh Ellipsoid(Vector3 center, Vector3 r, int segments = 10, int rows = 6)
        {
            rows = Mathf.Max(3, Mathf.RoundToInt(rows * bodyDetail));
            var rings = new BodyRing[rows + 1];
            for (int i = 0; i <= rows; i++)
            {
                // The poles stop just short of the edge: Loft closes the end.
                float a = Mathf.Lerp(-0.47f, 0.47f, i / (float)rows) * Mathf.PI;
                float k = Mathf.Cos(a);
                rings[i] = new BodyRing(center.y + Mathf.Sin(a) * r.y, r.x * k, r.z * k, r.z * k, center.x, center.z);
            }
            return Loft(rings, segments);
        }

        /// <summary>A box with sharp edges.</summary>
        private static Mesh Box(Vector3 center, Vector3 size)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (Vector3 axis in new[] { new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f), new Vector3(0f, 0f, 1f) })
            {
                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector3 n = axis * sign;
                    var u = new Vector3(axis.z, axis.x, axis.y);
                    Vector3 v = Vector3.Cross(n, u);
                    int o = vertices.Count;
                    foreach (Vector3 c in new[] { n - u - v, n + u - v, n + u + v, n - u + v })
                        vertices.Add(center + Vector3.Scale(c, size) * 0.5f);
                    AddTriangle(triangles, o, o + 1, o + 2, true);
                    AddTriangle(triangles, o, o + 2, o + 3, true);
                }
            }
            return MakeMesh(vertices, triangles);
        }

        private static Transform BodyMesh(Transform parent, Mesh mesh, Color color)
        {
            var go = new GameObject("BodyPart", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = ColorMat(color);
            return go.transform;
        }

        // ---------- torso ----------

        /// <summary>
        /// The shirt from the belt to the collar. Men have wider shoulders; women have a narrower waist and
        /// shoulders and wider hips.
        /// </summary>
        private static BodyRing[] TorsoRings(float build, float belly, bool female)
        {
            var rings = new[]
            {
                new BodyRing(0.985f, 0.148f, 0.100f, 0.100f),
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
                // The collar hardly depends on the build: everyone's neck is about equally thick.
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
            float hips = female ? 1.12f : 1.04f;
            return new[]
            {
                new BodyRing(0.850f, w.width * 0.55f, 0.055f, 0.070f),
                new BodyRing(0.875f, w.width * 0.86f, 0.080f, 0.100f),
                new BodyRing(0.910f, w.width * hips, 0.096f, 0.118f),
                new BodyRing(0.950f, w.width * hips, Mathf.Lerp(0.1f, w.front, 0.6f), 0.116f),
                new BodyRing(1.025f, w.width, w.front, w.back)
            };
        }

        /// <summary>A jacket: the torso goes on below the belt and loosely covers the hips.</summary>
        private static BodyRing[] JacketRings(BodyRing[] torso)
        {
            BodyRing w = torso[0];
            var rings = new List<BodyRing>
            {
                new BodyRing(0.880f, w.width * 1.13f, w.front * 1.02f + 0.008f, w.back + 0.038f),
                new BodyRing(0.950f, w.width * 1.10f, w.front * 1.03f + 0.008f, w.back + 0.032f)
            };
            for (int i = 0; i < torso.Length; i++)
            {
                BodyRing r = torso[i];
                r.width += 0.006f;
                r.front += 0.006f;
                r.back += 0.006f;
                rings.Add(r);
            }
            return rings.ToArray();
        }

        private static BodyRing[] BeltRings(BodyRing[] torso)
        {
            BodyRing w = torso[0];
            const float e = 0.007f;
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

        /// <summary>A smooth bump: 1 at center, 0 further than radius.</summary>
        private static float Bump(float v, float center, float radius)
        {
            float t = Mathf.Clamp01(1f - Mathf.Abs(v - center) / radius);
            return t * t * (3f - 2f * t);
        }

        private static BodyRing[] OnChest(Func<Vector3, float> torso, float[] ys, float[] widths, float lift)
        {
            var rings = new BodyRing[ys.Length];
            for (int i = 0; i < ys.Length; i++)
                rings[i] = new BodyRing(ys[i], widths[i], lift, 0.02f, 0f, FrontZ(torso, 0f, ys[i]));
            return rings;
        }

        private static BodyRing[] TieRings(Func<Vector3, float> torso)
        {
            return OnChest(torso,
                new[] { 1.035f, 1.07f, 1.13f, 1.19f, 1.25f, 1.31f, 1.37f, 1.42f, 1.460f, 1.466f, 1.498f },
                new[] { 0.004f, 0.034f, 0.033f, 0.030f, 0.028f, 0.025f, 0.021f, 0.017f, 0.014f, 0.022f, 0.026f }, 0.012f);
        }

        private static BodyRing[] ShirtFrontRings(Func<Vector3, float> torso)
        {
            return OnChest(torso,
                new[] { 1.13f, 1.2f, 1.26f, 1.31f, 1.36f, 1.41f, 1.45f, 1.475f, 1.512f },
                new[] { 0.004f, 0.028f, 0.042f, 0.052f, 0.060f, 0.064f, 0.062f, 0.056f, 0.030f }, 0.005f);
        }

        // ---------- head ----------

        // Head coordinates are written at a person's height (chin 1.51, crown 1.80). HeadPart moves them into
        // the Head node and scales them by HeadScale.
        private static void HeadPart(BodyRig rig, Transform group, Mesh mesh, Color mat, BodyBone bone = BodyBone.Head)
        {
            ShapeHead(mesh);
            Matrix4x4 place = Matrix4x4.TRS(new Vector3(0f, -HeadPivotY * HeadScale, 0f), Quaternion.identity, Vector3.one * HeadScale);
            if (group == null)
            {
                rig.Add(mesh, rig.ToModel(BodyBone.Head) * place, mat, BodyRig.Rigid(bone));
                return;
            }

            // The player's removable accessory: a separate node, PlayerCostume turns it on.
            Transform t = BodyMesh(group, mesh, mat);
            t.localPosition = new Vector3(0f, -HeadPivotY * HeadScale, 0f);
            t.localScale = Vector3.one * HeadScale;
        }

        private static Mesh HeadBall(float x, float y, float z, float rx, float ry, float rz)
        {
            return Ellipsoid(new Vector3(x, y, z), new Vector3(rx, ry, rz));
        }

        /// <summary>
        /// Eyelid: the part of the ellipsoid above (or below, if top = false) the fraction cut of its height.
        /// </summary>
        private static Mesh Eyelid(Vector3 center, Vector3 r, float cut, bool top)
        {
            const int rows = 4;
            var rings = new BodyRing[rows + 1];
            float from = Mathf.Asin(cut);
            float to = (top ? 0.47f : -0.47f) * Mathf.PI;
            for (int i = 0; i <= rows; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)rows);
                float k = Mathf.Cos(a);
                rings[i] = new BodyRing(center.y + Mathf.Sin(a) * r.y, r.x * k, r.z * k, r.z * k, center.x, center.z);
            }
            return Loft(rings, 14);
        }

        /// <summary>
        /// Face type. Sets the head shape and the main features, look.face adds small differences.
        /// </summary>
        private enum HeadType { Oval, Round, Long, Square, Heart, Gaunt, Broad, Heavy }

        /// <summary>
        /// Head shape and facial features. Almost all numbers are multipliers, 1 is an ordinary face.
        /// </summary>
        private struct FaceShape
        {
            // Head: width of the jaw, cheekbones and forehead, length of the lower face, crown height, how far
            // the chin sticks out (m).
            public float jaw, cheeks, forehead, length, crown, chinOut, chin;
            // Nose: width, length, how far the tip sticks out (m), hump (m), wings.
            public float nose, noseLength, noseOut, hump, nostrils;
            // Eyes, eyebrows (thickness and end offsets in metres), mouth.
            public float eye, eyeGap, brow, browInner, browOuter, mouth, lips, smile, ears;
        }

        // Head shape of the character being built now. HeadPart deforms all head parts with it.
        private static FaceShape headShape;

        private static FaceShape HeadShape(HeadType type)
        {
            var f = new FaceShape
            {
                jaw = 1f, cheeks = 1f, forehead = 1f, length = 1f, crown = 1f, chin = 1f, nose = 1f, nostrils = 1f,
                eye = 1f, eyeGap = 1f, brow = 1f, mouth = 1f, lips = 1f, smile = 0.0022f, ears = 1f
            };
            switch (type)
            {
                case HeadType.Round:
                    f.jaw = 1.20f; f.cheeks = 1.13f; f.forehead = 1.05f; f.length = 0.90f; f.crown = 0.95f; f.chin = 0.8f; f.chinOut = -0.003f;
                    f.nose = 1.12f; f.noseLength = -0.007f; f.noseOut = -0.002f; f.eye = 1.10f; f.browOuter = -0.002f; f.browInner = 0.002f; f.smile = 0.0045f; f.mouth = 1.06f;
                    break;
                case HeadType.Long:
                    f.jaw = 0.93f; f.cheeks = 0.92f; f.forehead = 0.94f; f.length = 1.15f; f.crown = 1.14f; f.chin = 1.1f; f.chinOut = 0.004f;
                    f.nose = 0.90f; f.noseLength = 0.007f; f.noseOut = 0.004f; f.hump = 0.002f; f.eyeGap = 0.95f; f.mouth = 0.90f; f.ears = 1.15f; f.browInner = 0.002f;
                    break;
                case HeadType.Square:
                    f.jaw = 1.27f; f.cheeks = 1.04f; f.forehead = 1.03f; f.length = 1.04f; f.crown = 0.93f; f.chin = 1.25f; f.chinOut = 0.004f;
                    f.nose = 1.20f; f.nostrils = 1.15f; f.eye = 0.92f; f.brow = 1.35f; f.browInner = -0.002f; f.mouth = 1.12f; f.lips = 0.85f; f.smile = 0.0010f;
                    break;
                case HeadType.Heart:
                    f.jaw = 0.80f; f.cheeks = 1.04f; f.forehead = 1.08f; f.length = 1.02f; f.crown = 1.04f; f.chin = 0.75f; f.chinOut = 0.002f;
                    f.nose = 0.82f; f.noseLength = -0.005f; f.noseOut = 0.001f; f.eye = 1.08f; f.eyeGap = 1.04f; f.browOuter = 0.003f; f.lips = 1.30f; f.mouth = 0.92f; f.smile = 0.0035f;
                    break;
                case HeadType.Gaunt:
                    f.jaw = 0.82f; f.cheeks = 0.99f; f.forehead = 0.97f; f.length = 1.10f; f.crown = 1.03f; f.chin = 1.2f; f.chinOut = 0.006f;
                    f.nose = 0.95f; f.noseLength = 0.006f; f.noseOut = 0.008f; f.hump = 0.006f; f.eye = 0.93f; f.eyeGap = 0.95f; f.brow = 1.15f; f.lips = 0.70f; f.mouth = 1.05f; f.ears = 1.2f; f.smile = 0.0004f;
                    break;
                case HeadType.Broad:
                    f.jaw = 1.08f; f.cheeks = 1.12f; f.forehead = 0.98f; f.length = 0.98f; f.crown = 1.02f; f.chin = 1.1f;
                    f.nose = 1.35f; f.nostrils = 1.40f; f.noseOut = -0.003f; f.eyeGap = 1.06f; f.lips = 1.50f; f.mouth = 1.15f; f.smile = 0.0035f;
                    break;
                case HeadType.Heavy:
                    f.jaw = 1.34f; f.cheeks = 1.08f; f.forehead = 0.96f; f.length = 1.03f; f.crown = 0.98f; f.chin = 1.2f;
                    f.nose = 1.35f; f.noseLength = 0.004f; f.noseOut = 0.005f; f.nostrils = 1.25f; f.eye = 0.92f; f.brow = 1.35f; f.lips = 0.80f; f.ears = 1.2f; f.smile = 0.0002f;
                    break;
            }
            return f;
        }

        private static FaceShape FaceOf(HumanoidLook look)
        {
            float Vary(int salt, float amount)
            {
                float v = Mathf.Sin(look.face * 12.9898f + salt * 78.233f) * 43758.5453f;
                return look.face == 0 ? 0f : ((v - Mathf.Floor(v)) * 2f - 1f) * amount;
            }

            FaceShape f = HeadShape(look.head);
            f.jaw = f.jaw * (look.female ? 0.92f : 1f) + Vary(1, 0.03f);
            f.length += Vary(7, 0.02f);
            f.nose = f.nose * (look.female ? 0.86f : 1f) + Vary(2, 0.08f);
            f.noseLength += Vary(3, 0.002f);
            f.noseOut *= look.female ? 0.6f : 1f;
            f.hump *= look.female ? 0.4f : 1f;
            f.brow = f.brow * (look.female ? 0.0036f : 0.0054f) + Vary(4, 0.0006f);
            f.eye = f.eye * (look.female ? 1.06f : 1f) + Vary(5, 0.03f);
            f.lips *= look.female ? 1.2f : 1f;
            f.smile += Vary(6, 0.0010f);
            return f;
        }

        /// <summary>
        /// Stretches an ordinary head to the face type. Hair, glasses and the cap go through the same function,
        /// so they fit any head. The eye line stays in place.
        /// </summary>
        private static Vector3 ShapeHead(Vector3 p)
        {
            FaceShape f = headShape;
            float low = 1f - BodyRig.Smooth(1.535f, 1.625f, p.y);
            float high = BodyRig.Smooth(1.640f, 1.745f, p.y);
            float width = f.cheeks + (f.jaw - f.cheeks) * low + (f.forehead - f.cheeks) * high;
            // Eyes, nose and mouth stretch less than the outline of the face.
            float side = Mathf.Lerp(0.3f, 1f, BodyRig.Smooth(0.025f, 0.080f, Mathf.Abs(p.x)));
            float x = p.x * (1f + (width - 1f) * side);

            float y = p.y;
            if (p.y < 1.640f) y -= (1.640f - Mathf.Max(p.y, 1.500f)) * (f.length - 1f);
            else if (p.y > 1.700f) y += (p.y - 1.700f) * (f.crown - 1f);

            float z = p.z + f.chinOut * (1f - BodyRig.Smooth(1.520f, 1.590f, p.y)) * BodyRig.Smooth(0f, 0.06f, p.z);
            return new Vector3(x, y, z);
        }

        private static void ShapeHead(Mesh mesh)
        {
            const float e = 0.001f;
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                // Normal: deform two tangents and take the perpendicular to them.
                Vector3 n = normals[i];
                Vector3 a = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                Vector3 b = Vector3.Cross(n, a);
                Vector3 p = ShapeHead(vertices[i]);
                Vector3 da = ShapeHead(vertices[i] + a * e) - p;
                Vector3 db = ShapeHead(vertices[i] + b * e) - p;
                normals[i] = Vector3.Cross(da * 1000f, db * 1000f).normalized;
                vertices[i] = p;
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// A patch on the front of the body: lips, eyebrows, pocket, placket. map turns u, v from 0..1 into a
        /// point (x, y), the depth is taken from the surface itself. The edges are sunk, the middle is raised
        /// by lift.
        /// </summary>
        private static Mesh Patch(Func<Vector3, float> distance, Func<float, float, Vector2> map, int nu, int nv, float lift, float edge = -0.0012f)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int j = 0; j <= nv; j++)
            {
                for (int i = 0; i <= nu; i++)
                {
                    Vector2 p = map(i / (float)nu, j / (float)nv);
                    bool border = i == 0 || j == 0 || i == nu || j == nv;
                    vertices.Add(new Vector3(p.x, p.y, FrontZ(distance, p.x, p.y) + (border ? edge : lift)));
                    if (i == 0 || j == 0) continue;
                    int b = vertices.Count - 1;
                    int a = b - nu - 2;
                    // The front side faces forward (+Z) for any direction of u.
                    bool forward = map(1f, 0.5f).x < map(0f, 0.5f).x;
                    AddTriangle(triangles, a, a + 1, b, forward);
                    AddTriangle(triangles, a, b, b - 1, forward);
                }
            }
            return MakeMesh(vertices, triangles);
        }

        /// <summary>Z of the front surface at the point (x, y).</summary>
        private static float FrontZ(Func<Vector3, float> distance, float x, float y)
        {
            const float step = 0.006f;
            float z = 0.26f;
            while (z > -0.05f && distance(new Vector3(x, y, z)) > 0f) z -= step;
            float inside = z;
            float outside = z + step;
            for (int i = 0; i < 8; i++)
            {
                float mid = (inside + outside) * 0.5f;
                if (distance(new Vector3(x, y, mid)) > 0f) outside = mid;
                else inside = mid;
            }
            return inside;
        }

        /// <summary>
        /// An ordinary skull: chin, cheekbones, forehead and a back of the head that extends backwards.
        /// ShapeHead changes it for the face type.
        /// </summary>
        private static BodyRing[] SkullRings()
        {
            return new[]
            {
                new BodyRing(1.504f, 0.030f, 0.072f, 0.000f),
                new BodyRing(1.516f, 0.047f, 0.088f, 0.022f),
                new BodyRing(1.538f, 0.063f, 0.095f, 0.046f),
                new BodyRing(1.568f, 0.076f, 0.097f, 0.074f),
                new BodyRing(1.602f, 0.086f, 0.099f, 0.098f),
                new BodyRing(1.640f, 0.092f, 0.101f, 0.112f),
                new BodyRing(1.680f, 0.094f, 0.104f, 0.118f),
                new BodyRing(1.720f, 0.092f, 0.101f, 0.117f),
                new BodyRing(1.755f, 0.082f, 0.088f, 0.104f),
                new BodyRing(1.782f, 0.060f, 0.062f, 0.076f),
                new BodyRing(1.797f, 0.030f, 0.030f, 0.040f)
            };
        }

        private static void BuildHead(BodyRig rig, HumanoidLook look, Color skin, Color hair, Color white, Color dark)
        {
            FaceShape shape = FaceOf(look);
            headShape = shape;
            BodyRing[] skull = SkullRings();
            float man = look.female ? 0f : 1f;

            float Face(Vector3 p)
            {
                // The face is symmetric, so only the right half is computed.
                var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);
                float d = RingDistance(skull, p);
                // Cheekbones are high under the eyes and barely visible, below them the face narrows evenly to
                // the chin.
                d = Blend(d, EllipsoidDistance(q, new Vector3(0.050f, 1.634f, 0.044f), new Vector3(0.030f, 0.026f, 0.030f)), 0.045f);
                // The chin and a soft bulge around the mouth that the lips lie on.
                d = Blend(d, EllipsoidDistance(q, new Vector3(0f, 1.526f, 0.076f), new Vector3((0.020f + 0.008f * man) * shape.chin, 0.015f, 0.019f)), 0.024f);
                d = Blend(d, EllipsoidDistance(q, new Vector3(0f, 1.576f, 0.064f), new Vector3(0.034f, 0.026f, 0.034f)), 0.040f);
                // Brow ridge and shallow eye sockets.
                d = Blend(d, EllipsoidDistance(q, new Vector3(0.030f, 1.694f, 0.082f), new Vector3(0.032f, 0.010f, 0.016f + 0.004f * man)), 0.020f);
                d = Carve(d, EllipsoidDistance(q, new Vector3(0.036f, 1.663f, 0.112f), new Vector3(0.020f, 0.012f, 0.012f)), 0.020f);
                // Nose: bridge, tip, wings. Blends smoothly into the face.
                float nose = shape.nose;
                float tip = 1.622f - shape.noseLength;
                d = Blend(d, EllipsoidDistance(q, new Vector3(0f, 1.652f, 0.094f + shape.hump), new Vector3(0.010f * nose, 0.032f, 0.016f)), 0.016f);
                d = Blend(d, EllipsoidDistance(q, new Vector3(0f, tip, 0.105f + shape.noseOut), new Vector3(0.0125f * nose, 0.0115f, 0.0165f)), 0.014f);
                d = Blend(d, EllipsoidDistance(q, new Vector3(0.012f * nose, tip - 0.004f, 0.099f + shape.noseOut * 0.6f), new Vector3(0.0085f * shape.nostrils, 0.0075f, 0.010f)), 0.010f);
                // Ears.
                d = Blend(d, EllipsoidDistance(q, new Vector3(0.095f, 1.642f, -0.006f), new Vector3(0.010f, 0.030f, 0.018f) * shape.ears), 0.008f);
                return d;
            }

            HeadPart(rig, null, Surface(Face, new Vector3(0.115f, 1.49f, -0.13f), new Vector3(0.120f, 1.81f, 0.15f), 0.0105f), skin);

            // Lips: the upper one is thinner with a dip in the middle, the lower one is fuller. The corners are
            // raised.
            Color lips = Color.Lerp(look.skin, new Color(0.62f, 0.18f, 0.2f), look.female ? 0.50f : 0.26f);
            Color mouth = Color.Lerp(look.skin, new Color(0.25f, 0.06f, 0.06f), 0.7f);
            float full = shape.lips;
            float Line(float u) => 1.5755f + shape.smile * (2f * u - 1f) * (2f * u - 1f);
            float Taper(float u) => Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(2f * u - 1f, 2f)));
            float LipX(float u) => (u - 0.5f) * 0.047f * shape.mouth;
            HeadPart(rig, null, Patch(Face, (u, v) => new Vector2(LipX(u),
                Line(u) + v * full * Taper(u) * (0.0062f - 0.0014f * Mathf.Exp(-Mathf.Pow((u - 0.5f) * 12f, 2f)))), 12, 3, 0.0020f), lips);
            HeadPart(rig, null, Patch(Face, (u, v) => new Vector2(LipX(u), Line(u) - (1f - v) * full * Taper(u) * 0.0078f), 12, 3, 0.0026f), lips);
            HeadPart(rig, null, Patch(Face, (u, v) => new Vector2(LipX(u) * 1.06f, Line(u) + (v - 0.5f) * 0.0022f * (0.4f + 0.6f * Taper(u))), 12, 2, 0.0024f, 0.0004f), mouth);

            if (look.moustache)
                HeadPart(rig, null, Patch(Face, (u, v) =>
                {
                    float w = 2f * u - 1f;
                    return new Vector2(w * 0.031f, 1.5845f - 0.007f * w * w + v * 0.0125f * Mathf.Sqrt(Mathf.Max(0f, 1f - w * w)));
                }, 14, 4, 0.0065f), look.hair);

            Color iris = look.eyes.a > 0f ? look.eyes : new Color(0.30f, 0.18f, 0.10f);
            foreach (float side in new[] { -1f, 1f })
            {
                // Eye: white, iris, pupil and highlight. They blink together with the Eyes node.
                float x = side * 0.0355f * shape.eyeGap;
                var eye = new Vector3(x, 1.662f, 0.0845f);
                HeadPart(rig, null, Ellipsoid(eye, new Vector3(0.0190f, 0.0150f, 0.0150f) * shape.eye, 14, 8), white, BodyBone.Eyes);
                HeadPart(rig, null, HeadBall(x, 1.6615f, eye.z + 0.0110f * shape.eye, 0.0100f * shape.eye, 0.0108f * shape.eye, 0.0055f * shape.eye), iris, BodyBone.Eyes);
                HeadPart(rig, null, HeadBall(x, 1.6615f, eye.z + 0.0140f * shape.eye, 0.0058f * shape.eye, 0.0064f * shape.eye, 0.0036f * shape.eye), dark, BodyBone.Eyes);
                if (!FarModel) HeadPart(rig, null, Ellipsoid(new Vector3(x + 0.0035f, 1.6655f, eye.z + 0.0165f * shape.eye), Vector3.one * 0.0024f, 6, 4), white, BodyBone.Eyes);

                // Eyelids wrap the eye from above and below.
                var lid = new Vector3(0.0208f, 0.0168f, 0.0168f) * shape.eye;
                HeadPart(rig, null, Eyelid(eye, lid, 0.42f, true), skin);
                HeadPart(rig, null, Eyelid(eye, lid, -0.62f, false), skin);

                // An arched eyebrow: thicker at the nose, fading towards the temple.
                HeadPart(rig, null, Patch(Face, (u, v) =>
                {
                    float arch = Mathf.Sin(u * 2.7f) * 0.0040f - u * 0.0022f + Mathf.Lerp(shape.browInner, shape.browOuter, u);
                    float height = shape.brow * (1f - 0.65f * u);
                    return new Vector2(side * Mathf.Lerp(0.0155f, 0.0560f, u), 1.6900f + arch + (v - 0.5f) * 2f * height);
                }, 9, 3, 0.0030f), hair);
            }

            if (look.beard)
            {
                // Beard: a thin layer along the jaw with a cutout around the mouth.
                float Beard(Vector3 p)
                {
                    var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);
                    float d = Face(p) - Mathf.Lerp(-0.002f, 0.0075f, Mathf.Clamp01((p.z - 0.005f) / 0.045f));
                    d = SmoothMax(d, p.y - (1.580f + q.x * 0.36f), 0.008f);
                    d = Carve(d, EllipsoidDistance(q, new Vector3(0f, 1.577f, 0.110f), new Vector3(0.028f, 0.0135f, 0.034f)), 0.010f);
                    return SmoothMax(d, 0.002f - p.z, 0.012f);
                }
                HeadPart(rig, null, Surface(Beard, new Vector3(0.115f, 1.47f, -0.03f), new Vector3(0.115f, 1.66f, 0.15f), 0.0085f), hair);
            }
        }

        /// <summary>
        /// Hair: a layer over the skull with a cutout for the face and ears, plus the volume of the hairstyle.
        /// </summary>
        private static void BuildHair(BodyRig rig, HumanoidLook look, Color hair)
        {
            BodyRing[] skull = SkullRings();
            bool bald = look.hairStyle == 1;
            bool curly = look.hairStyle == 2;
            bool bun = look.female && look.hairStyle == 3;
            bool longHair = look.female && !bun && !bald;
            bool bob = longHair && look.hairStyle == 4;
            bool buzz = !look.female && look.hairStyle == 4;
            // Hair under a cap is flat, otherwise it pokes through.
            bool flat = look.cap;

            var tail = new[]
            {
                new BodyRing(1.395f, 0.060f, 0.012f, 0.018f, 0f, -0.104f),
                new BodyRing(1.430f, 0.096f, 0.026f, 0.030f, 0f, -0.102f),
                new BodyRing(1.520f, 0.108f, 0.046f, 0.046f, 0f, -0.084f),
                new BodyRing(1.620f, 0.108f, 0.070f, 0.056f, 0f, -0.066f),
                new BodyRing(1.700f, 0.100f, 0.080f, 0.060f, 0f, -0.050f)
            };

            float Hair(Vector3 p)
            {
                var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);
                float d = RingDistance(skull, p) - (bald ? 0.007f : flat || buzz ? 0.0115f : curly ? 0.026f : 0.012f);
                if (curly) d -= 0.009f * Mathf.Sin(p.x * 95f) * Mathf.Sin(p.y * 95f + 1f) * Mathf.Sin(p.z * 95f);
                if (!bald && !buzz && !flat && !curly)
                    d = Blend(d, EllipsoidDistance(p, new Vector3(0f, 1.755f, -0.010f), new Vector3(0.088f, 0.062f, 0.112f)), 0.03f);

                // Face: an oval, men have a higher open forehead. The parting is slightly to the side.
                float brow = look.female ? 1.632f : 1.640f;
                d = Carve(d, EllipsoidDistance(p, new Vector3(0.010f, brow, 0.120f), new Vector3(0.090f, 0.098f, 0.108f)), 0.026f);
                if (!longHair) d = Carve(d, EllipsoidDistance(q, new Vector3(0.105f, 1.628f, 0.004f), new Vector3(0.030f, 0.040f, 0.028f)), 0.010f);
                // No hair in front of the ears, only short sideburns.
                d = Carve(d, Mathf.Max((longHair ? 0.034f : 0.014f) - p.z, p.y - 1.695f), 0.022f);
                d = SmoothMax(d, 1.572f - p.y + (longHair ? -1f : 0f), 0.014f);

                if (bald) return SmoothMax(d, p.y - 1.705f, 0.012f);
                if (longHair)
                {
                    // Strands cover the ears.
                    d = Blend(d, EllipsoidDistance(q, new Vector3(0.094f, 1.640f, -0.010f), new Vector3(0.021f, 0.046f, 0.032f)), 0.02f);
                    d = Blend(d, RingDistance(tail, p), 0.02f);
                    if (bob) d = SmoothMax(d, 1.510f - p.y, 0.020f);
                }
                if (bun) d = Blend(d, EllipsoidDistance(p, new Vector3(0f, 1.812f, -0.080f), new Vector3(0.046f, 0.044f, 0.046f)), 0.010f);
                if (look.hairStyle == 0 && !flat && !look.female) d = Blend(d, QuiffDistance(p), 0.018f);
                return d;
            }

            HeadPart(rig, null, Surface(Hair, new Vector3(0.14f, 1.38f, -0.17f), new Vector3(0.14f, 1.88f, 0.15f), curly ? 0.0145f : 0.0165f), hair);

            // Player: the fringe is visible only without a cap or a wig, PlayerCostume hides it.
            if (look.customizable)
            {
                Mesh quiff = Surface(QuiffDistance, new Vector3(0.12f, 1.72f, -0.06f), new Vector3(0.12f, 1.86f, 0.15f), 0.012f);
                HeadPart(rig, Limb(rig.Bone(BodyBone.Head), "Quiff", Vector3.zero), quiff, hair);
            }
        }

        /// <summary>A fringe combed to the side.</summary>
        private static float QuiffDistance(Vector3 p)
        {
            float d = EllipsoidDistance(p, new Vector3(0.022f, 1.775f, 0.060f), new Vector3(0.062f, 0.026f, 0.046f));
            return Blend(d, EllipsoidDistance(p, new Vector3(-0.034f, 1.768f, 0.050f), new Vector3(0.044f, 0.024f, 0.044f)), 0.016f);
        }

        private static void BuildWig(BodyRig rig, Transform wig, Color mat)
        {
            // Curls: balls on the surface of the head except the face, placed along a Fibonacci spiral.
            const int count = 34;
            const float radius = 0.128f;
            for (int i = 0; i < count; i++)
            {
                float v = 1f - 2f * (i + 0.5f) / count;
                float r = Mathf.Sqrt(1f - v * v);
                float a = i * 2.39996f;
                var p = new Vector3(Mathf.Cos(a) * r * radius, 1.7f + v * radius, Mathf.Sin(a) * r * radius * 1.1f - 0.012f);
                bool face = p.z > 0.02f && p.y < 1.745f;
                if (p.y < 1.62f || face) continue;
                HeadPart(rig, wig, Ellipsoid(p, Vector3.one * 0.058f, 8, 5), mat);
            }
        }

        private static void BuildGlasses(BodyRig rig, Transform group, Color dark)
        {
            // Frame of thin bars: two rims, a bridge and temples to the ears.
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * 0.039f;
                GlassBar(rig, group, x, 1.682f, 0.116f, 0.050f, 0.005f, 0.005f, dark);
                GlassBar(rig, group, x, 1.644f, 0.116f, 0.050f, 0.004f, 0.005f, dark);
                GlassBar(rig, group, x - 0.025f, 1.663f, 0.116f, 0.004f, 0.042f, 0.005f, dark);
                GlassBar(rig, group, x + 0.025f, 1.663f, 0.116f, 0.004f, 0.042f, 0.005f, dark);
                GlassBar(rig, group, side * 0.079f, 1.679f, 0.113f, 0.032f, 0.005f, 0.005f, dark);
                GlassBar(rig, group, side * 0.0955f, 1.679f, 0.054f, 0.004f, 0.005f, 0.122f, dark);
            }
            GlassBar(rig, group, 0f, 1.670f, 0.120f, 0.028f, 0.004f, 0.005f, dark);
        }

        private static void GlassBar(BodyRig rig, Transform group, float x, float y, float z, float w, float h, float d, Color mat)
        {
            HeadPart(rig, group, Box(new Vector3(x, y, z), new Vector3(w, h, d)), mat);
        }

        private static void BuildCap(BodyRig rig, Transform group, Color mat)
        {
            HeadPart(rig, group, Loft(new[]
            {
                new BodyRing(1.712f, 0.110f, 0.120f, 0.134f, 0f, -0.004f),
                new BodyRing(1.750f, 0.109f, 0.119f, 0.133f, 0f, -0.004f),
                new BodyRing(1.777f, 0.101f, 0.108f, 0.121f, 0f, -0.004f),
                new BodyRing(1.799f, 0.084f, 0.088f, 0.099f, 0f, -0.004f),
                new BodyRing(1.814f, 0.054f, 0.057f, 0.063f, 0f, -0.004f),
                new BodyRing(1.820f, 0.020f, 0.021f, 0.023f, 0f, -0.004f)
            }, 20), mat);
            HeadPart(rig, group, Ellipsoid(new Vector3(0f, 1.821f, -0.004f), new Vector3(0.010f, 0.006f, 0.010f), 8, 4), mat);

            // Visor.
            HeadPart(rig, group, Loft(new[]
            {
                new BodyRing(1.708f, 0.092f, 0.112f, 0.020f, 0f, 0.092f),
                new BodyRing(1.713f, 0.097f, 0.118f, 0.020f, 0f, 0.092f),
                new BodyRing(1.720f, 0.092f, 0.112f, 0.020f, 0f, 0.092f)
            }, 18, 2.4f), mat);
        }

        // ---------- torso and clothes ----------

        private static void BuildTorso(BodyRig rig, HumanoidLook look, BodyRing[] torso, float thick, Color shirt, Color skin, Color pants, Color white, Color dark, Color accent)
        {
            BodyRing[] body = look.suit ? JacketRings(torso) : torso;
            BodyRing[] sleeve = SleeveRings(thick, look.longSleeves);
            float shoulder = look.female ? 0.035f : 0.045f;
            float broad = torso[6].width / 0.186f;
            float man = look.female ? 0f : 1f;
            // From afar the folds are smaller than a grid cell, they are not needed there.
            float fold = FarModel ? 0f : 1f;

            float Sleeve(BodyBone arm, Vector3 p)
            {
                Vector3 l = rig.ToBone(arm, p);
                float d = RingDistance(sleeve, l);
                // The deltoid rounds the shoulder.
                d = Blend(d, EllipsoidDistance(l, new Vector3(0f, -0.055f, 0f), new Vector3(0.056f, 0.074f, 0.059f) * thick), 0.03f);
                if (d > 0.04f || fold <= 0f) return d;
                float along = -l.y;
                float turn = Mathf.Atan2(l.z, l.x);
                // Folds: slanted at the elbow bend, soft at the cuff.
                float crease = look.longSleeves ? Bump(along, 0.275f, 0.09f) * 0.0026f + Bump(along, 0.47f, 0.05f) * 0.0026f : Bump(along, 0.15f, 0.06f) * 0.0022f;
                return d - crease * Mathf.Sin(along * 115f + Mathf.Sin(turn + 0.6f) * 2.8f);
            }

            // The torso is built from parts: rib cage, trapezius, chest, shoulder blades and shoulders. The
            // fabric smooths the joints.
            float Shirt(Vector3 p)
            {
                var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);
                float d = RingDistance(body, p);
                d = Blend(d, EllipsoidDistance(q, new Vector3(0.075f * broad, 1.452f, -0.018f), new Vector3(0.075f * broad, 0.030f, 0.048f)), 0.03f);
                d = Blend(d, EllipsoidDistance(q, new Vector3(0.080f * broad, 1.325f + 0.025f * man, 0.074f - 0.018f * man), new Vector3(0.072f * broad, 0.054f, 0.040f + 0.012f * man * (broad - 0.6f))), 0.05f);
                d = Blend(d, EllipsoidDistance(q, new Vector3(0.085f * broad, 1.340f, -0.080f), new Vector3(0.060f, 0.075f, 0.035f)), 0.04f);
                d = Blend(d, Sleeve(BodyBone.ArmL, p), shoulder);
                d = Blend(d, Sleeve(BodyBone.ArmR, p), shoulder);
                if (d > 0.04f || fold <= 0f) return d;

                // Fabric: an overhang above the belt and slanted folds on the sides.
                float turn = Mathf.Atan2(p.z, p.x);
                float waist = Bump(p.y, look.suit ? 1.12f : 1.055f, 0.075f);
                d -= waist * 0.0032f * Mathf.Sin(turn * 9f + Mathf.Sin(turn * 4f + 1f) * 1.6f + p.y * 22f);
                float flank = Bump(p.y, 1.19f, 0.10f) * Mathf.Clamp01(q.x * 9f - 0.5f);
                return d - flank * 0.0030f * Mathf.Sin(p.y * 105f + q.x * 60f + (p.x > 0f ? 0f : 1.3f));
            }
            float bottom = body[0].y;
            rig.Add(Surface(Shirt, new Vector3(0.64f, bottom - 0.03f, -0.24f), new Vector3(0.64f, 1.55f, 0.27f), 0.0180f), Matrix4x4.identity, shirt, rig.TorsoWeights);

            rig.Add(Loft(NeckRings(look.female), 14), Matrix4x4.identity, skin, rig.NeckWeights);
            if (!look.suit) rig.Add(Loft(BeltRings(torso), 20), Matrix4x4.identity, look.skirt ? pants : dark, BodyRig.Rigid(BodyBone.Hips));

            if (!look.suit && !look.skirt)
            {
                // Belt buckle.
                float z = torso[0].front + 0.012f;
                rig.Add(Box(new Vector3(0f, 1.004f, z), new Vector3(0.042f, 0.030f, 0.010f)), Matrix4x4.identity, new Color(0.72f, 0.70f, 0.64f), BodyRig.Rigid(BodyBone.Hips));
            }

            // Shirt: a placket with buttons and a chest pocket.
            if (look.collar && !look.suit && !FarModel && (!look.tie || look.customizable))
            {
                Color trim = rig.Shade(shirt, 0.9f);
                rig.Add(Patch(Shirt, (u, v) => new Vector2((u - 0.5f) * 0.030f, Mathf.Lerp(1.03f, 1.475f, v)), 3, 16, 0.0030f), Matrix4x4.identity, trim, rig.TorsoWeights);
                for (float y = 1.09f; y < 1.45f; y += 0.075f)
                    rig.Add(Ellipsoid(new Vector3(0f, y, FrontZ(Shirt, 0f, y) + 0.003f), new Vector3(0.0062f, 0.0062f, 0.0030f), 8, 4), Matrix4x4.identity, rig.Shade(shirt, 0.6f), rig.TorsoWeights);
                if (!look.badge)
                    rig.Add(Patch(Shirt, (u, v) => new Vector2(-0.055f - u * 0.062f * broad, 1.262f + v * 0.078f - (1f - v) * 0.010f * (1f - Mathf.Abs(2f * u - 1f))), 6, 5, 0.0034f), Matrix4x4.identity, trim, rig.TorsoWeights);
            }

            if (!look.collar)
            {
                // Sweater: ribbing at the neck.
                BodyRing n = torso[10];
                rig.Add(Loft(new[]
                {
                    new BodyRing(1.488f, n.width + 0.006f, n.front + 0.005f, n.back + 0.004f),
                    new BodyRing(1.500f, n.width + 0.009f, n.front + 0.008f, n.back + 0.006f),
                    new BodyRing(1.514f, n.width - 0.002f, n.front, n.back - 0.002f)
                }, 18), Matrix4x4.identity, rig.Shade(shirt, 0.88f), BodyRig.Rigid(BodyBone.Spine));
            }

            if (look.collar) rig.Add(Collar(look.female ? 0.92f : 1f), Matrix4x4.identity, look.suit ? white : shirt, BodyRig.Rigid(BodyBone.Spine));

            if (look.suit)
            {
                rig.Add(Loft(ShirtFrontRings(Shirt), 10), Matrix4x4.identity, white, BodyRig.Rigid(BodyBone.Spine));
                foreach (float side in new[] { -1f, 1f })
                    rig.Add(Loft(LapelRings(Shirt, side), 8), Matrix4x4.identity, pants, BodyRig.Rigid(BodyBone.Spine));
            }

            if (look.tie)
            {
                Mesh tie = Loft(TieRings(Shirt), 8);
                if (look.customizable)
                {
                    Transform t = BodyMesh(Limb(rig.Bone(BodyBone.Spine), "Tie", Vector3.zero), tie, accent);
                    t.localPosition = new Vector3(0f, -SpineY, 0f);
                }
                else rig.Add(tie, Matrix4x4.identity, accent, BodyRig.Rigid(BodyBone.Spine));
            }

            if (look.badge)
            {
                float x = torso[5].width * 0.45f;
                var at = new Vector3(x, 1.27f, FrontZ(Shirt, x, 1.27f) + 0.011f);
                rig.Add(Box(Vector3.zero, new Vector3(0.05f, 0.068f, 0.012f)), Matrix4x4.TRS(at, Quaternion.Euler(0f, 22f, 0f), Vector3.one), white, BodyRig.Rigid(BodyBone.Spine));
            }
        }

        private static BodyRing[] LapelRings(Func<Vector3, float> torso, float side)
        {
            float[] ys = { 1.13f, 1.18f, 1.26f, 1.35f, 1.40f, 1.45f, 1.49f };
            float[] xs = { 0.004f, 0.026f, 0.048f, 0.066f, 0.074f, 0.070f, 0.062f };
            float[] ws = { 0.004f, 0.012f, 0.017f, 0.022f, 0.026f, 0.016f, 0.010f };
            var rings = new BodyRing[ys.Length];
            for (int i = 0; i < ys.Length; i++)
                rings[i] = new BodyRing(ys[i], ws[i], 0.010f, 0.02f, side * xs[i], FrontZ(torso, xs[i], ys[i]) - 0.002f);
            return rings;
        }

        /// <summary>Turn-down collar: a band around the neck with a slit and corners in front.</summary>
        private static Mesh Collar(float k)
        {
            const int steps = 18;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float a = Mathf.Lerp(97f, 443f, t) * Mathf.Deg2Rad;
                float tip = Mathf.Pow(Mathf.Abs(2f * t - 1f), 6f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float low = 0.079f * k + tip * 0.004f;
                vertices.Add(dir * low + Vector3.up * (1.492f - tip * 0.034f));
                vertices.Add(dir * (0.064f * k) + Vector3.up * (1.532f - tip * 0.012f));
                vertices.Add(dir * (0.055f * k) + Vector3.up * (1.526f - tip * 0.012f));
                vertices.Add(dir * (low - 0.010f) + Vector3.up * (1.484f - tip * 0.030f));
                if (i == 0) continue;
                for (int c = 0; c < 4; c++)
                {
                    int a0 = (i - 1) * 4 + c;
                    int b0 = (i - 1) * 4 + (c + 1) % 4;
                    AddTriangle(triangles, a0, b0, a0 + 4, true);
                    AddTriangle(triangles, a0 + 4, b0, b0 + 4, true);
                }
            }
            int e = steps * 4;
            AddTriangle(triangles, 0, 2, 1, true);
            AddTriangle(triangles, 0, 3, 2, true);
            AddTriangle(triangles, e, e + 1, e + 2, true);
            AddTriangle(triangles, e, e + 2, e + 3, true);
            return MakeMesh(vertices, triangles);
        }

        // ---------- arms and legs ----------

        // Sections of arms and legs are written in the joint node: the arm and the leg hang along -Y as one
        // piece, without a gap at the elbow and the knee.

        private static BodyRing[] SleeveRings(float k, bool longSleeves)
        {
            return longSleeves
                ? new[]
                {
                    new BodyRing(-0.505f, 0.031f * k, 0.036f * k, 0.035f * k),
                    new BodyRing(-0.430f, 0.037f * k, 0.040f * k, 0.038f * k),
                    new BodyRing(-0.350f, 0.043f * k, 0.045f * k, 0.042f * k),
                    new BodyRing(-0.280f, 0.044f * k, 0.045f * k, 0.045f * k),
                    new BodyRing(-0.200f, 0.047f * k, 0.049f * k, 0.047f * k),
                    new BodyRing(-0.110f, 0.053f * k, 0.055f * k, 0.053f * k),
                    new BodyRing(-0.030f, 0.056f * k, 0.057f * k, 0.057f * k),
                    new BodyRing(0.010f, 0.045f * k, 0.048f * k, 0.048f * k)
                }
                : new[]
                {
                    new BodyRing(-0.215f, 0.054f * k, 0.056f * k, 0.053f * k),
                    new BodyRing(-0.110f, 0.055f * k, 0.057f * k, 0.055f * k),
                    new BodyRing(-0.030f, 0.056f * k, 0.057f * k, 0.057f * k),
                    new BodyRing(0.010f, 0.045f * k, 0.048f * k, 0.048f * k)
                };
        }

        /// <summary>
        /// Skin of the arm from the sleeve to the fingertips. The thumb points forward, the palm faces the
        /// body.
        /// </summary>
        private static void BuildArm(BodyRig rig, BodyBone arm, float side, float k, bool longSleeves, Color skin)
        {
            Matrix4x4 at = rig.ToModel(arm);
            const float e = ElbowDrop;
            var rings = new List<BodyRing>();
            if (!longSleeves)
            {
                rings.Add(new BodyRing(-0.170f, 0.043f * k, 0.045f * k, 0.043f * k));
                rings.Add(new BodyRing(-0.230f, 0.040f * k, 0.042f * k, 0.041f * k));
                rings.Add(new BodyRing(-0.262f, 0.038f * k, 0.040f * k, 0.041f * k));
                rings.Add(new BodyRing(-0.290f, 0.039f * k, 0.040f * k, 0.040f * k));
                rings.Add(new BodyRing(-0.320f, 0.041f * k, 0.042f * k, 0.040f * k));
                rings.Add(new BodyRing(-0.360f, 0.041f * k, 0.042f * k, 0.039f * k));
                rings.Add(new BodyRing(-0.430f, 0.033f * k, 0.036f * k, 0.034f * k));
            }
            rings.Add(new BodyRing(-e - 0.205f, 0.023f, 0.028f, 0.027f));
            rings.Add(new BodyRing(-e - 0.235f, 0.020f, 0.027f, 0.026f));
            rings.Add(new BodyRing(-e - 0.270f, 0.021f, 0.037f, 0.035f));
            rings.Add(new BodyRing(-e - 0.305f, 0.020f, 0.040f, 0.038f));
            rings.Add(new BodyRing(-e - 0.332f, 0.015f, 0.037f, 0.036f));
            rig.Add(Loft(rings, 12), at, skin, rig.ArmWeights(arm));

            if (FarModel)
            {
                // Fingers are not visible from afar: a mitten is enough.
                rig.Add(Loft(new[]
                {
                    new BodyRing(-e - 0.320f, 0.014f, 0.037f, 0.036f),
                    new BodyRing(-e - 0.370f, 0.011f, 0.034f, 0.033f, -side * 0.008f),
                    new BodyRing(-e - 0.398f, 0.006f, 0.022f, 0.022f, -side * 0.015f)
                }, 12), at, skin, rig.ArmWeights(arm));
                return;
            }

            float[] fingerZ = { 0.029f, 0.010f, -0.010f, -0.028f };
            float[] fingerTip = { -0.390f, -0.402f, -0.396f, -0.374f };
            for (int i = 0; i < 4; i++)
            {
                rig.Add(Loft(new[]
                {
                    new BodyRing(-e - 0.320f, 0.0105f, 0.0105f, 0.0105f, 0f, fingerZ[i]),
                    new BodyRing(-e - 0.355f, 0.0100f, 0.0098f, 0.0098f, -side * 0.004f, fingerZ[i]),
                    new BodyRing(-e + fingerTip[i] + 0.008f, 0.0085f, 0.0085f, 0.0085f, -side * 0.013f, fingerZ[i]),
                    new BodyRing(-e + fingerTip[i], 0.0045f, 0.0045f, 0.0045f, -side * 0.016f, fingerZ[i])
                }, 7), at, skin, rig.ArmWeights(arm));
            }
            rig.Add(Loft(new[]
            {
                new BodyRing(-e - 0.255f, 0.012f, 0.012f, 0.016f, -side * 0.004f, 0.022f),
                new BodyRing(-e - 0.290f, 0.0125f, 0.013f, 0.013f, -side * 0.012f, 0.043f),
                new BodyRing(-e - 0.330f, 0.0095f, 0.0095f, 0.0095f, -side * 0.018f, 0.053f),
                new BodyRing(-e - 0.342f, 0.0050f, 0.0050f, 0.0050f, -side * 0.019f, 0.054f)
            }, 8), at, skin, rig.ArmWeights(arm));
        }

        /// <summary>
        /// Trousers as one body: the pelvis and both legs. Skirt: the pelvis and a shared hem, bare legs under
        /// it.
        /// </summary>
        private static void BuildLegs(BodyRig rig, HumanoidLook look, BodyRing[] torso, Color pants, Color skin)
        {
            float bd = look.build > 0f ? look.build : 1f;
            float k = look.female ? 0.95f : 0.7f + 0.3f * bd;
            BodyRing[] pelvis = PelvisRings(torso, look.female);

            if (look.skirt)
            {
                float w = pelvis[3].width;
                var skirt = new[]
                {
                    // The legs are apart in the bind pose, so the hem is wider here than in the game.
                    new BodyRing(0.560f, w * 1.06f + 0.036f, 0.104f, 0.108f),
                    new BodyRing(0.700f, w * 1.10f + 0.030f, 0.108f, 0.114f),
                    new BodyRing(0.850f, w * 1.06f, 0.104f, 0.120f),
                    new BodyRing(0.950f, w, pelvis[3].front, 0.116f),
                    new BodyRing(1.025f, torso[0].width, torso[0].front, torso[0].back)
                };
                rig.Add(Surface(p => RingDistance(skirt, p), new Vector3(0.27f, 0.53f, -0.17f), new Vector3(0.27f, 1.05f, 0.19f), 0.024f), Matrix4x4.identity, pants, rig.SkirtWeights);

                var bare = new[]
                {
                    new BodyRing(-0.320f, 0.056f, 0.062f, 0.056f),
                    new BodyRing(-0.360f, 0.055f, 0.060f, 0.054f),
                    new BodyRing(-0.430f, 0.048f, 0.054f, 0.047f),
                    new BodyRing(-0.470f, 0.046f, 0.052f, 0.044f),
                    new BodyRing(-0.510f, 0.044f, 0.047f, 0.045f),
                    new BodyRing(-0.560f, 0.045f, 0.042f, 0.054f),
                    new BodyRing(-0.630f, 0.044f, 0.040f, 0.059f),
                    new BodyRing(-0.740f, 0.034f, 0.034f, 0.042f),
                    new BodyRing(-0.840f, 0.026f, 0.029f, 0.031f),
                    new BodyRing(-0.900f, 0.029f, 0.034f, 0.034f)
                };
                foreach (BodyBone leg in new[] { BodyBone.HipL, BodyBone.HipR })
                    rig.Add(Loft(bare, 14), rig.ToModel(leg), skin, rig.PantsWeights);
                return;
            }

            var trouser = new[]
            {
                new BodyRing(-0.898f, 0.050f * k, 0.060f * k, 0.057f * k),
                new BodyRing(-0.860f, 0.049f * k, 0.057f * k, 0.056f * k),
                new BodyRing(-0.740f, 0.051f * k, 0.054f * k, 0.060f * k),
                new BodyRing(-0.620f, 0.055f * k, 0.055f * k, 0.069f * k),
                new BodyRing(-0.530f, 0.055f * k, 0.057f * k, 0.062f * k),
                new BodyRing(-0.470f, 0.056f * k, 0.061f * k, 0.055f * k),
                new BodyRing(-0.400f, 0.060f * k, 0.064f * k, 0.058f * k),
                new BodyRing(-0.300f, 0.067f * k, 0.071f * k, 0.066f * k),
                new BodyRing(-0.160f, 0.079f * k, 0.083f * k, 0.081f * k),
                new BodyRing(-0.060f, 0.083f * k, 0.086f * k, 0.095f * k),
                new BodyRing(0.010f, 0.076f * k, 0.082f * k, 0.095f * k)
            };
            float Leg(BodyBone hip, Vector3 p)
            {
                Vector3 l = rig.ToBone(hip, p);
                float d = RingDistance(trouser, l);
                if (d > 0.04f || FarModel) return d;
                float along = -l.y;
                float turn = Mathf.Atan2(l.z, l.x);
                // Folds under the knee and bunched fabric above the shoe.
                float crease = Bump(along, 0.50f, 0.10f) * 0.0026f * (0.35f + 0.65f * Mathf.Clamp01(-l.z * 25f)) + Bump(along, 0.845f, 0.075f) * 0.0048f + Bump(along, 0.07f, 0.07f) * 0.0024f;
                d -= crease * Mathf.Sin(along * 108f + Mathf.Sin(turn - 0.5f) * 2.8f + (hip == BodyBone.HipL ? 0f : 1.1f));
                // Front crease.
                return d - 0.0028f * Bump(turn, Mathf.PI * 0.5f, 0.45f) * Bump(along, 0.45f, 0.38f);
            }

            float Pants(Vector3 p)
            {
                var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);
                float legs = Blend(Leg(BodyBone.HipL, p), Leg(BodyBone.HipR, p), 0.012f);
                float d = Blend(RingDistance(pelvis, p), legs, 0.03f);
                // Buttocks.
                return Blend(d, EllipsoidDistance(q, new Vector3(0.066f, 0.905f, -0.066f), new Vector3(0.066f, 0.066f, 0.058f)), 0.03f);
            }
            rig.Add(Surface(Pants, new Vector3(0.36f, 0.02f, -0.17f), new Vector3(0.36f, 1.06f, 0.22f), 0.0190f), Matrix4x4.identity, pants, rig.PantsWeights);
        }

        private static void BuildShoe(BodyRig rig, BodyBone foot, float side, bool female, Color shoe)
        {
            // Sections along the foot from heel to toe. After the 90° turn front is the bottom (sole) and back
            // is the top.
            const float sole = 0.03f;
            float f = female ? 0.86f : 1f;
            Mesh mesh = Loft(new[]
            {
                new BodyRing(-0.068f, 0.022f * f, sole, 0.020f),
                new BodyRing(-0.058f, 0.036f * f, sole, 0.044f),
                new BodyRing(-0.020f, 0.041f * f, sole, 0.062f),
                new BodyRing(0.030f, 0.041f * f, sole, 0.058f),
                new BodyRing(0.080f, 0.044f * f, sole, 0.034f),
                new BodyRing(0.130f, 0.048f * f, sole, 0.018f, side * 0.004f),
                new BodyRing(0.170f, 0.042f * f, sole, 0.010f, side * 0.003f),
                new BodyRing(0.195f, 0.024f * f, sole * 0.9f, 0.000f)
            }, 14, 2.8f);
            float drop = HipY - ThighDrop - AnkleDrop;
            Matrix4x4 place = Matrix4x4.TRS(new Vector3(0f, sole - drop, 0f), Quaternion.Euler(90f, side * 7f, 0f), Vector3.one);
            rig.Add(mesh, rig.ToModel(foot) * place, shoe, BodyRig.Rigid(foot));

            // The sole is lighter and slightly wider than the top, with laces above.
            Matrix4x4 flat = rig.ToModel(foot) * Matrix4x4.TRS(new Vector3(0f, -drop, 0f), Quaternion.Euler(0f, side * 7f, 0f), Vector3.one);
            rig.Add(Loft(new[]
            {
                new BodyRing(0f, 0.045f * f, 0.188f, 0.066f),
                new BodyRing(0.014f, 0.049f * f, 0.194f, 0.071f),
                new BodyRing(0.018f, 0.046f * f, 0.190f, 0.068f)
            }, 16, 2.6f), flat, new Color(0.34f, 0.31f, 0.28f), BodyRig.Rigid(foot));
            if (female || FarModel) return;
            for (int i = 0; i < 3; i++)
                rig.Add(Ellipsoid(new Vector3(0f, 0.082f - i * 0.011f, 0.052f + i * 0.017f), new Vector3(0.020f, 0.0035f, 0.0045f), 8, 4), flat, new Color(0.45f, 0.45f, 0.47f), BodyRig.Rigid(foot));
        }
    }
}
