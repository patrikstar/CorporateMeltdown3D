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
    // Часть IsoOfficeBuilder: Icons.
    public static partial class IsoOfficeBuilder
    {
        // ---------- иконки предметов ----------

        /// <summary>
        /// Возвращает иконку из Assets/_Project/Art/Icons. Если файла нет, рисует временную и сохраняет в PNG.
        /// Существующий файл не перезаписывается: можно положить свою картинку с тем же именем.
        /// </summary>
        private static Texture2D EnsureIcon(string fileName, System.Action<Texture2D> draw)
        {
            EnsureFolder("Assets/_Project/Art", "Icons");
            string path = "Assets/_Project/Art/Icons/" + fileName + ".png";

            if (!System.IO.File.Exists(path))
            {
                var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
                draw(tex);
                tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Рисует банан: полумесяц жёлтого цвета с тёмной обводкой.</summary>
        private static void DrawBananaIcon(Texture2D tex)
        {
            int size = tex.width;
            var a = new Vector2(64f, 74f);
            const float ra = 50f;
            var b = new Vector2(64f, 96f);
            const float rb = 50f;

            Color yellow = new Color(1f, 0.87f, 0.15f);
            Color outline = new Color(0.45f, 0.3f, 0.05f);
            Color tip = new Color(0.35f, 0.22f, 0.05f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    // Расстояние со знаком до фигуры (круг A минус круг B).
                    float d = Mathf.Max(Vector2.Distance(p, a) - ra, -(Vector2.Distance(p, b) - rb));

                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0f)
                    {
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                        continue;
                    }

                    Color c = d > -3.5f ? outline : yellow;

                    // Тёмные кончики с обеих сторон.
                    if (x < 24 || x > 104) c = tip;
                    // Блик на выпуклой стороне.
                    else if (d < -7f && y > 40 && Vector2.Distance(p, a) > ra - 14f && x < 70) c = Color.Lerp(yellow, Color.white, 0.4f);

                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }
        }
    }
}
