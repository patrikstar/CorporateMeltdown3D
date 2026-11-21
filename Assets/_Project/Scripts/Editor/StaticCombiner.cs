using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.EditorTools
{
    /// <summary>
    /// Склеивает статичную геометрию сцены (стены, мебель, декор) в крупные меши по материалу и квадрату карты.
    /// Коллайдеры остаются на исходных объектах, поэтому NavMesh и тапы работают как раньше.
    /// Не трогает объекты, у которых сам объект или предок имеет скрипт (двери, пранк-цели, пикапы, персонажи),
    /// прозрачные материалы и объекты с компонентом DoNotCombine.
    /// </summary>
    public static class StaticCombiner
    {
        private const string PrefKey = "CorporateMeltdown.CombineStatic";
        private const float CellSize = 12f;

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        [MenuItem("CorporateMeltdown/Combine Static Meshes (on/off)")]
        private static void Toggle()
        {
            Enabled = !Enabled;
            Debug.Log("Static mesh combining: " + (Enabled ? "ON" : "OFF"));
        }

        [MenuItem("CorporateMeltdown/Combine Static Meshes (on/off)", true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked("CorporateMeltdown/Combine Static Meshes (on/off)", Enabled);
            return true;
        }

        private struct Key
        {
            public Material material;
            public int cx, cz;
        }

        private class KeyComparer : IEqualityComparer<Key>
        {
            public bool Equals(Key a, Key b) { return a.material == b.material && a.cx == b.cx && a.cz == b.cz; }
            public int GetHashCode(Key k) { return (k.material != null ? k.material.GetHashCode() : 0) ^ (k.cx * 73856093) ^ (k.cz * 19349663); }
        }

        public static void Combine(Transform root)
        {
            if (!Enabled || root == null) return;

            MeshRenderer[] all = root.GetComponentsInChildren<MeshRenderer>();
            int before = all.Length;

            var groups = new Dictionary<Key, List<MeshRenderer>>(new KeyComparer());
            foreach (MeshRenderer mr in all)
            {
                if (!CanCombine(mr, root)) continue;

                Vector3 p = mr.bounds.center;
                var key = new Key
                {
                    material = mr.sharedMaterial,
                    cx = Mathf.FloorToInt(p.x / CellSize),
                    cz = Mathf.FloorToInt(p.z / CellSize)
                };
                if (!groups.TryGetValue(key, out List<MeshRenderer> list)) groups[key] = list = new List<MeshRenderer>();
                list.Add(mr);
            }

            Transform holder = new GameObject("CombinedMeshes").transform;
            holder.SetParent(root, false);

            int combinedRenderers = 0;
            var touched = new List<GameObject>();

            foreach (KeyValuePair<Key, List<MeshRenderer>> kv in groups)
            {
                var instances = new List<CombineInstance>();
                foreach (MeshRenderer mr in kv.Value)
                {
                    var mf = mr.GetComponent<MeshFilter>();
                    instances.Add(new CombineInstance { mesh = mf.sharedMesh, transform = mr.localToWorldMatrix });
                }

                var mesh = new Mesh
                {
                    name = "Combined_" + kv.Key.material.name + "_" + kv.Key.cx + "_" + kv.Key.cz,
                    indexFormat = IndexFormat.UInt32
                };
                mesh.CombineMeshes(instances.ToArray(), true, true);

                var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(holder, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = kv.Key.material;
                renderer.shadowCastingMode = ShadowCastingMode.On;

                foreach (MeshRenderer mr in kv.Value)
                {
                    GameObject src = mr.gameObject;
                    var filter = src.GetComponent<MeshFilter>();
                    Object.DestroyImmediate(mr);
                    if (filter != null) Object.DestroyImmediate(filter);
                    touched.Add(src);
                    combinedRenderers++;
                }
            }

            // Удаляем опустевшие объекты: без компонентов (кроме Transform) и без детей. Идём от листьев к корню.
            int removed = 0;
            for (int pass = 0; pass < 6; pass++)
            {
                bool any = false;
                for (int i = touched.Count - 1; i >= 0; i--)
                {
                    GameObject g = touched[i];
                    if (g == null) { touched.RemoveAt(i); continue; }
                    if (g.transform.childCount > 0 || g.GetComponents<Component>().Length > 1) continue;

                    Transform parent = g.transform.parent;
                    Object.DestroyImmediate(g);
                    touched.RemoveAt(i);
                    removed++;
                    any = true;

                    // Пустой родитель-группа (например, «Chair») тоже уходит.
                    if (parent != null && parent != root && parent.childCount == 0 && parent.GetComponents<Component>().Length <= 1
                        && parent.GetComponentInParent<DoNotCombine>() == null)
                    {
                        Object.DestroyImmediate(parent.gameObject);
                        removed++;
                    }
                }
                if (!any) break;
            }

            Debug.Log("StaticCombiner: " + root.name + ": renderers " + before + " -> " + (before - combinedRenderers + groups.Count)
                + " (combined " + combinedRenderers + " into " + groups.Count + " meshes), removed " + removed + " empty objects.");
        }

        private static bool CanCombine(MeshRenderer mr, Transform root)
        {
            if (mr == null || !mr.enabled) return false;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;

            Material m = mr.sharedMaterial;
            if (m == null || m.renderQueue >= 3000) return false;

            // Скрипты на самом объекте или у предков (до корня) запрещают склейку.
            for (Transform t = mr.transform; t != null && t != root; t = t.parent)
            {
                foreach (MonoBehaviour b in t.GetComponents<MonoBehaviour>())
                    if (b != null) return false;
            }
            return true;
        }
    }
}
