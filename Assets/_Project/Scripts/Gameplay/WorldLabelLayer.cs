using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Единственный OnGUI для всех подписей и облачков в мире. Раньше у каждого NPC был свой OnGUI
    /// (несколько вызовов за кадр на каждого), теперь один обходит список.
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

        /// <summary>Вызывается подписью или облачком при включении: создаёт слой, если его ещё нет.</summary>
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
