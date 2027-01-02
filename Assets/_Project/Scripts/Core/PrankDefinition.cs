using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// A prank for the list: name, hint and accent colour. Assets are in Assets/_Project/Data/Pranks.
    /// </summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/Prank Definition", fileName = "Prank")]
    public class PrankDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string hint;
        public Color accent = Color.white;
    }
}
