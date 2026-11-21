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
    // Часть IsoOfficeBuilder: Npcs.
    public static partial class IsoOfficeBuilder
    {
        private static void BuildToiletZones(Transform player)
        {
            foreach (float x in new[] { -6f, -2f })
            {
                var zone = new GameObject(x < -4f ? "Toilet_M_Zone" : "Toilet_W_Zone");
                zone.transform.SetParent(root, false);
                zone.transform.position = new Vector3(x, 0f, -11f);
                zone.AddComponent<ToiletZone>().Configure(player, new Vector2(3.6f, 5.8f));
            }
        }

        /// <summary>Подпись над головой: имя и должность.</summary>
        private static string LabelFor(string npcName)
        {
            string[] workers =
            {
                "Ben - Accountant", "Carla - Sales", "Dmitri - Analyst", "Elena - Designer",
                "Frank - IT Support", "Gina - Marketing", "Hugo - Legal", "Iris - HR"
            };

            switch (npcName)
            {
                case "Guard": return "Gus - Security";
                case "Boss": return "Mr. Hale - BOSS";
                case "Secretary": return "Dolores - Reception";
                case "Runner_Coffee": return "Leo - Assistant";
                case "Runner_Copy": return "Mia - Clerk";
                case "Runner_Toilet": return "Omar - Sales";
                case "Runner_Toilet2": return "Nina - Designer";
            }

            if (npcName.StartsWith("Worker") && int.TryParse(npcName.Substring(6), out int n) && n >= 1 && n <= workers.Length)
                return workers[n - 1];

            return npcName;
        }

        /// <summary>Случайные фразы, которые NPC говорит, когда игрок проходит рядом.</summary>
        private static string[] ChatterFor(string npcName)
        {
            if (npcName == "Guard")
                return new[] { "Keep it moving, intern.", "Nothing to see here.", "I'm watching you.", "Slow day..." };
            if (npcName == "Boss")
                return new[] { "Where is my coffee?", "Synergy, people!", "Hustle, hustle!" };
            if (npcName == "Secretary")
                return new[] { "Good morning!", "Please hold.", "Mr. Hale is busy." };

            return new[]
            {
                "Hi, intern!", "Is it Friday yet?", "Don't touch my coffee.", "Mind the cables.",
                "Have you seen my stapler?", "The printer is broken again.", "Meeting could have been an email.",
                "Shh, deadline!", "Lunch? It's 10 a.m.", "Nice weather, if we had windows."
            };
        }
    }
}
