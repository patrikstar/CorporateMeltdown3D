using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CorporateMeltdown.EditorTools
{
    // Часть IsoOfficeBuilder: Palette. Все цвета персонажей лежат в одной маленькой текстуре.
    // Вершина ссылается на свой цвет через UV, поэтому всем NPC хватает одного материала и одного draw-вызова на человека.
    public static partial class IsoOfficeBuilder
    {
        private const int PaletteSize = 16;

        private static Texture2D paletteTexture;
        private static Material paletteMaterial;
        private static readonly List<Color32> paletteColors = new List<Color32>();

        private static Material PaletteMaterial()
        {
            if (paletteTexture != null && paletteMaterial != null) return paletteMaterial;

            string texturePath = MatFolder + "/CharacterPalette.asset";
            string materialPath = MatFolder + "/CharacterPalette.mat";

            // Ассеты не пересоздаются, цвета только дописываются: ими пользуются уже собранные сцены.
            paletteColors.Clear();
            paletteTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (paletteTexture == null)
            {
                paletteTexture = new Texture2D(PaletteSize, PaletteSize, TextureFormat.RGBA32, false)
                {
                    name = "CharacterPalette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                WritePalette();
                AssetDatabase.CreateAsset(paletteTexture, texturePath);
            }
            else
            {
                foreach (Color32 c in paletteTexture.GetPixels32())
                {
                    if (c.a == 0) break;
                    paletteColors.Add(c);
                }
            }

            paletteMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (paletteMaterial == null)
            {
                paletteMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                paletteMaterial.SetTexture("_BaseMap", paletteTexture);
                paletteMaterial.SetColor("_BaseColor", Color.white);
                paletteMaterial.SetFloat("_Smoothness", 0.1f);
                AssetDatabase.CreateAsset(paletteMaterial, materialPath);
            }
            return paletteMaterial;
        }

        /// <summary>Центр клетки палитры с этим цветом. Нового цвета ещё нет: занимает следующую клетку.</summary>
        private static Vector2 PaletteUv(Color color)
        {
            PaletteMaterial();
            Color32 c = color;
            c.a = 255;

            int index = 0;
            int best = int.MaxValue;
            for (int i = 0; i < paletteColors.Count; i++)
            {
                Color32 p = paletteColors[i];
                int d = Mathf.Abs(p.r - c.r) + Mathf.Abs(p.g - c.g) + Mathf.Abs(p.b - c.b);
                if (d >= best) continue;
                best = d;
                index = i;
            }

            if (best > 0 && paletteColors.Count < PaletteSize * PaletteSize)
            {
                index = paletteColors.Count;
                paletteColors.Add(c);
                WritePalette();
                EditorUtility.SetDirty(paletteTexture);
            }
            return new Vector2((index % PaletteSize + 0.5f) / PaletteSize, (index / PaletteSize + 0.5f) / PaletteSize);
        }

        private static void WritePalette()
        {
            var pixels = new Color32[PaletteSize * PaletteSize];
            for (int i = 0; i < paletteColors.Count; i++) pixels[i] = paletteColors[i];
            paletteTexture.SetPixels32(pixels);
            paletteTexture.Apply(false, false);
        }
    }
}
