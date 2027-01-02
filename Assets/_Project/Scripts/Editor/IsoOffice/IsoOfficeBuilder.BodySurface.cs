using System;
using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.EditorTools
{
    // Smooth surfaces from a distance function, and the skeleton with skinning.
    public static partial class IsoOfficeBuilder
    {
        // ---------- distance functions: negative inside the body, positive outside ----------

        /// <summary>Distance to a body given by sections from bottom to top.</summary>
        private static float RingDistance(BodyRing[] rings, Vector3 p)
        {
            int last = rings.Length - 1;
            int i = 0;
            while (i < last - 1 && p.y > rings[i + 1].y) i++;
            BodyRing a = rings[i];
            BodyRing b = rings[i + 1];
            BodyRing before = rings[Mathf.Max(i - 1, 0)];
            BodyRing after = rings[Mathf.Min(i + 2, last)];
            float t = Mathf.InverseLerp(a.y, b.y, p.y);

            float x = p.x - Mathf.Lerp(a.x, b.x, t);
            float z = p.z - Mathf.Lerp(a.z, b.z, t);
            float rx = Curve(before.width, a.width, b.width, after.width, t);
            float rz = z >= 0f
                ? Curve(before.front, a.front, b.front, after.front, t)
                : Curve(before.back, a.back, b.back, after.back, t);
            float side = EllipseDistance(x, z, Mathf.Max(rx, 0.001f), Mathf.Max(rz, 0.001f));
            float cap = Mathf.Max(rings[0].y - p.y, p.y - rings[last].y);
            // The edge is rounded: on a sharp edge the mesh comes out ragged.
            return SmoothMax(side, cap, 0.022f);
        }

        /// <summary>A smooth curve through the sections (Catmull-Rom), without a kink at every ring.</summary>
        private static float Curve(float p0, float p1, float p2, float p3, float t)
        {
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
        }

        private static float EllipseDistance(float x, float z, float rx, float rz)
        {
            float k0 = Mathf.Sqrt(x * x / (rx * rx) + z * z / (rz * rz));
            float k1 = Mathf.Sqrt(x * x / (rx * rx * rx * rx) + z * z / (rz * rz * rz * rz));
            return k1 < 0.0001f ? -Mathf.Min(rx, rz) : k0 * (k0 - 1f) / k1;
        }

        private static float EllipsoidDistance(Vector3 p, Vector3 center, Vector3 r)
        {
            Vector3 d = p - center;
            var a = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z);
            var b = new Vector3(a.x / r.x, a.y / r.y, a.z / r.z);
            float k1 = b.magnitude;
            return k1 < 0.0001f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : a.magnitude * (a.magnitude - 1f) / k1;
        }

        /// <summary>Union of two bodies with a smooth joint of width k.</summary>
        private static float Blend(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        private static float SmoothMax(float a, float b, float k)
        {
            return -Blend(-a, -b, k);
        }

        /// <summary>Cuts the body cut out of the body d with a smooth edge.</summary>
        private static float Carve(float d, float cut, float k)
        {
            return SmoothMax(d, -cut, k);
        }

        /// <summary>
        /// Builds a mesh of the surface where distance = 0 (surface nets). step is the cell size, the number of
        /// vertices depends on it. The mesh is symmetric along X: the bounds go from -max.x to max.x.
        /// </summary>
        private static Mesh Surface(Func<Vector3, float> distance, Vector3 min, Vector3 max, float step)
        {
            step /= bodyDetail;
            int half = Mathf.CeilToInt(max.x / step);
            int nx = half * 2 + 1;
            int ny = Mathf.CeilToInt((max.y - min.y) / step) + 1;
            int nz = Mathf.CeilToInt((max.z - min.z) / step) + 1;
            var origin = new Vector3(-half * step, min.y, min.z);

            var value = new float[nx, ny, nz];
            for (int x = 0; x < nx; x++)
                for (int y = 0; y < ny; y++)
                    for (int z = 0; z < nz; z++)
                        value[x, y, z] = distance(origin + new Vector3(x, y, z) * step);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var cell = new int[nx, ny, nz];

            // One vertex per cell that the surface passes through.
            for (int x = 0; x < nx - 1; x++)
            {
                for (int y = 0; y < ny - 1; y++)
                {
                    for (int z = 0; z < nz - 1; z++)
                    {
                        cell[x, y, z] = -1;
                        Vector3 sum = Vector3.zero;
                        int crossings = 0;
                        for (int a = 0; a < 8; a++)
                        {
                            for (int axis = 1; axis <= 4; axis <<= 1)
                            {
                                if ((a & axis) != 0) continue;
                                int b = a | axis;
                                float va = value[x + (a & 1), y + ((a >> 1) & 1), z + (a >> 2)];
                                float vb = value[x + (b & 1), y + ((b >> 1) & 1), z + (b >> 2)];
                                if (va < 0f == vb < 0f) continue;
                                var pa = new Vector3(a & 1, (a >> 1) & 1, a >> 2);
                                var pb = new Vector3(b & 1, (b >> 1) & 1, b >> 2);
                                sum += Vector3.Lerp(pa, pb, va / (va - vb));
                                crossings++;
                            }
                        }
                        if (crossings == 0) continue;

                        // Snap the vertex to the surface, take the normal from the function itself.
                        Vector3 p = origin + (new Vector3(x, y, z) + sum / crossings) * step;
                        for (int k = 0; k < 2; k++)
                            p -= Gradient(distance, p, step * 0.2f) * Mathf.Clamp(distance(p), -step * 0.5f, step * 0.5f);
                        cell[x, y, z] = vertices.Count;
                        vertices.Add(p);
                        normals.Add(Gradient(distance, p, step * 0.35f));
                    }
                }
            }

            // Every grid edge with a sign change gives a quad from its four neighbouring cells.
            var triangles = new List<int>();
            for (int x = 1; x < nx - 1; x++)
            {
                for (int y = 1; y < ny - 1; y++)
                {
                    for (int z = 1; z < nz - 1; z++)
                    {
                        bool inside = value[x, y, z] < 0f;
                        if (inside != value[x + 1, y, z] < 0f)
                            AddQuad(vertices, normals, triangles, cell[x, y - 1, z - 1], cell[x, y, z - 1], cell[x, y, z], cell[x, y - 1, z]);
                        if (inside != value[x, y + 1, z] < 0f)
                            AddQuad(vertices, normals, triangles, cell[x - 1, y, z - 1], cell[x, y, z - 1], cell[x, y, z], cell[x - 1, y, z]);
                        if (inside != value[x, y, z + 1] < 0f)
                            AddQuad(vertices, normals, triangles, cell[x - 1, y - 1, z], cell[x, y - 1, z], cell[x, y, z], cell[x - 1, y, z]);
                    }
                }
            }

            var mesh = new Mesh { name = "BodySurface" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private static Vector3 Gradient(Func<Vector3, float> distance, Vector3 p, float e)
        {
            var g = new Vector3(
                distance(p + new Vector3(e, 0f, 0f)) - distance(p - new Vector3(e, 0f, 0f)),
                distance(p + new Vector3(0f, e, 0f)) - distance(p - new Vector3(0f, e, 0f)),
                distance(p + new Vector3(0f, 0f, e)) - distance(p - new Vector3(0f, 0f, e)));
            return g.sqrMagnitude > 1e-12f ? (g * 1000f).normalized : Vector3.up;
        }

        private static void AddQuad(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, int a, int b, int c, int d)
        {
            Vector3 face = Vector3.Cross(vertices[c] - vertices[a], vertices[d] - vertices[b]);
            bool outward = Vector3.Dot(face, normals[a] + normals[b] + normals[c] + normals[d]) >= 0f;
            AddTriangle(triangles, a, b, c, outward);
            AddTriangle(triangles, a, c, d, outward);
        }

        // ---------- skeleton ----------

        private enum BodyBone { Hips, Spine, Head, Eyes, ArmL, ElbowL, ArmR, ElbowR, HipL, KneeL, FootL, HipR, KneeR, FootR }

        /// <summary>
        /// The character's skeleton and the meshes bound to its bones. All parts go into one
        /// SkinnedMeshRenderer with a shared palette material. Only the colours that the player's costume
        /// repaints are separate. Meshes are built in the bind pose: arms to the sides, legs slightly apart, so
        /// that body parts do not stick together. Vertex coordinates are in model space (floor 0, +Z forward).
        /// </summary>
        private class BodyRig
        {
            private const float ArmBindAngle = 48f;
            private const float LegBindAngle = 7f;

            private class Part
            {
                public readonly List<Vector3> vertices = new List<Vector3>();
                public readonly List<Vector3> normals = new List<Vector3>();
                public readonly List<int> triangles = new List<int>();
                public readonly List<BoneWeight> weights = new List<BoneWeight>();
                public readonly List<Vector2> uv = new List<Vector2>();
            }

            private readonly Transform model;
            private readonly Transform[] bones;
            private readonly Matrix4x4[] toBone;
            private readonly Matrix4x4[] toModel;
            private readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();

            private readonly Color[] tinted;

            /// <summary>
            /// tinted: colours that need their own material so that they can be repainted in the game.
            /// </summary>
            public BodyRig(Transform model, float shoulderX, float hipX, Color[] tinted)
            {
                this.model = model;
                this.tinted = tinted;
                bones = new Transform[Enum.GetValues(typeof(BodyBone)).Length];
                Set(BodyBone.Hips, model);
                Transform spine = Set(BodyBone.Spine, Limb(model, "Spine", new Vector3(0f, SpineY, 0f)));
                Transform head = Set(BodyBone.Head, Limb(spine, "Head", new Vector3(0f, HeadPivotY - SpineY, 0f)));
                Set(BodyBone.Eyes, Limb(head, "Eyes", new Vector3(0f, (1.662f - HeadPivotY) * HeadScale, 0.09f * HeadScale)));
                AddArm(spine, "ArmL", BodyBone.ArmL, -1f, shoulderX);
                AddArm(spine, "ArmR", BodyBone.ArmR, 1f, shoulderX);
                AddLeg("HipL", BodyBone.HipL, -1f, hipX);
                AddLeg("HipR", BodyBone.HipR, 1f, hipX);

                toBone = new Matrix4x4[bones.Length];
                toModel = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    toBone[i] = bones[i].worldToLocalMatrix * model.localToWorldMatrix;
                    toModel[i] = model.worldToLocalMatrix * bones[i].localToWorldMatrix;
                }
            }

            private Transform Set(BodyBone bone, Transform t)
            {
                bones[(int)bone] = t;
                return t;
            }

            private void AddArm(Transform spine, string name, BodyBone bone, float side, float x)
            {
                Transform arm = Set(bone, Limb(spine, name, new Vector3(side * x, ShoulderY - SpineY, -0.005f)));
                arm.localRotation = Quaternion.Euler(0f, 0f, side * ArmBindAngle);
                Set(bone + 1, Limb(arm, "Elbow", new Vector3(0f, -ElbowDrop, 0f)));
            }

            private void AddLeg(string name, BodyBone bone, float side, float x)
            {
                Transform hip = Set(bone, Limb(model, name, new Vector3(side * x, HipY, 0f)));
                hip.localRotation = Quaternion.Euler(0f, 0f, side * LegBindAngle);
                Transform knee = Set(bone + 1, Limb(hip, "Knee", new Vector3(0f, -ThighDrop, 0f)));
                Set(bone + 2, Limb(knee, "Foot", new Vector3(0f, -AnkleDrop, 0f)));
            }

            public Transform Bone(BodyBone bone) => bones[(int)bone];
            public Matrix4x4 ToModel(BodyBone bone) => toModel[(int)bone];
            public Vector3 ToBone(BodyBone bone, Vector3 p) => toBone[(int)bone].MultiplyPoint3x4(p);

            /// <summary>
            /// A shade of the fabric. Repaintable parts keep the same colour, otherwise the detail would not
            /// change with the costume.
            /// </summary>
            public Color Shade(Color color, float k)
            {
                return Array.IndexOf(tinted, color) >= 0 ? color : new Color(color.r * k, color.g * k, color.b * k);
            }

            /// <summary>
            /// Adds a mesh. place moves its vertices into model space, weights assigns them to bones.
            /// </summary>
            public void Add(Mesh mesh, Matrix4x4 place, Color color, Func<Vector3, BoneWeight> weights)
            {
                Material mat = Array.IndexOf(tinted, color) >= 0 ? ColorMat(color) : PaletteMaterial();
                Vector2 uv = PaletteUv(color);
                if (!parts.TryGetValue(mat, out Part part)) parts[mat] = part = new Part();
                int offset = part.vertices.Count;
                foreach (Vector3 v in mesh.vertices)
                {
                    Vector3 p = place.MultiplyPoint3x4(v);
                    part.vertices.Add(p);
                    part.weights.Add(weights(p));
                    part.uv.Add(uv);
                }
                foreach (Vector3 n in mesh.normals) part.normals.Add(place.MultiplyVector(n).normalized);
                foreach (int t in mesh.triangles) part.triangles.Add(offset + t);
                UnityEngine.Object.DestroyImmediate(mesh);
            }

            /// <summary>
            /// Creates renderers from the added meshes and clears the list, so the next model can be built.
            /// </summary>
            public Renderer[] Flush(string name, SkinQuality quality)
            {
                var renderers = new List<Renderer>();
                foreach (KeyValuePair<Material, Part> kv in parts)
                {
                    Part part = kv.Value;
                    var mesh = new Mesh { name = "CharacterSkin" };
                    mesh.SetVertices(part.vertices);
                    mesh.SetNormals(part.normals);
                    mesh.SetUVs(0, part.uv);
                    mesh.SetTriangles(part.triangles, 0);
                    mesh.boneWeights = part.weights.ToArray();
                    mesh.bindposes = toBone;
                    mesh.RecalculateBounds();
                    mesh.Optimize();

                    var go = new GameObject(name + "_" + kv.Key.name, typeof(SkinnedMeshRenderer));
                    go.transform.SetParent(model, false);
                    var renderer = go.GetComponent<SkinnedMeshRenderer>();
                    renderer.sharedMesh = mesh;
                    renderer.sharedMaterial = kv.Key;
                    renderer.bones = bones;
                    renderer.rootBone = model;
                    renderer.quality = quality;
                    renderer.skinnedMotionVectors = false;
                    renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    // With a margin for raised arms and a wide step, so that the character does not vanish at
                    // the edge of the screen.
                    renderer.localBounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(1.8f, 2.4f, 1.8f));
                    renderers.Add(renderer);
                }
                parts.Clear();
                return renderers.ToArray();
            }

            /// <summary>Returns the bones from the bind pose to the usual one.</summary>
            public void Relax()
            {
                foreach (BodyBone b in new[] { BodyBone.ArmL, BodyBone.ArmR, BodyBone.HipL, BodyBone.HipR })
                    Bone(b).localRotation = Quaternion.identity;
            }

            // ---------- weights ----------

            public static Func<Vector3, BoneWeight> Rigid(BodyBone bone)
            {
                return p => new BoneWeight { boneIndex0 = (int)bone, weight0 = 1f };
            }

            private static BoneWeight Mix(BodyBone a, BodyBone b, float t)
            {
                // The bone with the larger weight goes first: Unity expects that.
                return t <= 0.5f
                    ? new BoneWeight { boneIndex0 = (int)a, weight0 = 1f - t, boneIndex1 = (int)b, weight1 = t }
                    : new BoneWeight { boneIndex0 = (int)b, weight0 = t, boneIndex1 = (int)a, weight1 = 1f - t };
            }

            public static float Smooth(float from, float to, float v)
            {
                float t = Mathf.InverseLerp(from, to, v);
                return t * t * (3f - 2f * t);
            }

            public BoneWeight TorsoWeights(Vector3 p)
            {
                BodyBone arm = p.x < 0f ? BodyBone.ArmL : BodyBone.ArmR;
                Vector3 l = ToBone(arm, p);
                float along = -l.y;
                float across = Mathf.Sqrt(l.x * l.x + l.z * l.z);
                float w = Smooth(-0.05f, 0.09f, along) * (1f - Smooth(0.07f, 0.135f, across));
                if (along > 0.18f && w > 0.5f) return Mix(arm, arm + 1, Smooth(ElbowDrop - 0.05f, ElbowDrop + 0.05f, along));
                if (w > 0f) return Mix(BodyBone.Spine, arm, w);
                return Mix(BodyBone.Hips, BodyBone.Spine, Smooth(1.01f, 1.17f, p.y));
            }

            public Func<Vector3, BoneWeight> ArmWeights(BodyBone arm)
            {
                return p => Mix(arm, arm + 1, Smooth(ElbowDrop - 0.05f, ElbowDrop + 0.05f, -ToBone(arm, p).y));
            }

            public BoneWeight NeckWeights(Vector3 p)
            {
                return Mix(BodyBone.Spine, BodyBone.Head, Smooth(1.47f, 1.56f, p.y));
            }

            public BoneWeight PantsWeights(Vector3 p)
            {
                BodyBone hip = p.x < 0f ? BodyBone.HipL : BodyBone.HipR;
                float along = -ToBone(hip, p).y;
                if (along > 0.3f) return Mix(hip, hip + 1, Smooth(ThighDrop - 0.06f, ThighDrop + 0.06f, along));
                return Mix(BodyBone.Hips, hip, Smooth(-0.06f, 0.11f, along) * Smooth(0f, 0.045f, Mathf.Abs(p.x)));
            }

            /// <summary>The hem follows both legs: the middle shares the weight equally.</summary>
            public BoneWeight SkirtWeights(Vector3 p)
            {
                float legs = Smooth(HipY + 0.05f, HipY - 0.13f, p.y);
                float right = Smooth(-0.09f, 0.09f, p.x);
                var w = new[]
                {
                    (BodyBone.Hips, 1f - legs), (BodyBone.HipL, legs * (1f - right)), (BodyBone.HipR, legs * right)
                };
                Array.Sort(w, (a, b) => b.Item2.CompareTo(a.Item2));
                return new BoneWeight
                {
                    boneIndex0 = (int)w[0].Item1, weight0 = w[0].Item2,
                    boneIndex1 = (int)w[1].Item1, weight1 = w[1].Item2,
                    boneIndex2 = (int)w[2].Item1, weight2 = w[2].Item2
                };
            }
        }
    }
}
