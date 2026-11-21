using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CorporateMeltdown.EditorTools
{
    /// <summary>
    /// Перед сборкой добавляет в Always Included Shaders шейдеры, которые код ищет через Shader.Find
    /// (иначе в билде они вырезаются, и конусы зрения пропадают).
    /// </summary>
    public class BuildShaderGuard : IPreprocessBuildWithReport
    {
        private static readonly string[] Required =
        {
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Lit",
            "Sprites/Default"
        };

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            Ensure();
        }

        [MenuItem("CorporateMeltdown/Ensure Always Included Shaders")]
        public static void Ensure()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");

            var present = new HashSet<Shader>();
            for (int i = 0; i < list.arraySize; i++)
                present.Add(list.GetArrayElementAtIndex(i).objectReferenceValue as Shader);

            int added = 0;
            foreach (string name in Required)
            {
                Shader s = Shader.Find(name);
                if (s == null || present.Contains(s)) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = s;
                added++;
            }

            if (added > 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            Debug.Log("Always Included Shaders: added " + added);
        }
    }
}
