using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// The single OnGUI for all labels and bubbles in the world. One OnGUI goes through the list, because one
    /// per NPC means several calls per frame for each of them.
    /// </summary>
    public class WorldLabelLayer : MonoBehaviour
    {
        internal static readonly List<NameTag> Tags = new List<NameTag>();
        internal static readonly List<SpeechBubble> Bubbles = new List<SpeechBubble>();

        private static WorldLabelLayer instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            Tags.Clear();
            Bubbles.Clear();
        }

        /// <summary>
        /// Called by a label or a bubble when enabled: creates the layer if it does not exist yet.
        /// </summary>
        internal static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("WorldLabelLayer");
            instance = go.AddComponent<WorldLabelLayer>();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            for (int i = 0; i < Tags.Count; i++) Tags[i].DrawLabel();
            for (int i = 0; i < Bubbles.Count; i++) Bubbles[i].DrawBubble();
        }
    }
}
