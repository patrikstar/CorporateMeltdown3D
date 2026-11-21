using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Описание пранка для списка: название, подсказка и цвет акцента. Ассеты в Assets/_Project/Data/Pranks.</summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/Prank Definition", fileName = "Prank")]
    public class PrankDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string hint;
        public Color accent = Color.white;
    }
}
