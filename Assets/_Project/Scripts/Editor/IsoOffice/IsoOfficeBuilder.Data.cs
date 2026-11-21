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
    // Часть IsoOfficeBuilder: Data.
    public static partial class IsoOfficeBuilder
    {
        // ---------- ассеты данных ----------

        private static T EnsureAsset<T>(string folder, string fileName) where T : ScriptableObject
        {
            EnsureFolder("Assets/_Project", "Data");
            string sub = folder.Substring(folder.LastIndexOf('/') + 1);
            EnsureFolder("Assets/_Project/Data", sub);

            string path = folder + "/" + fileName + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static NpcProfile Profile(string fileName)
        {
            return EnsureAsset<NpcProfile>("Assets/_Project/Data/Npcs", fileName);
        }

        private static void Save(Object asset)
        {
            EditorUtility.SetDirty(asset);
        }

        private static NpcProfile GuardProfile(bool tutorial)
        {
            NpcProfile p = Profile(tutorial ? "TutorialGuard" : "Guard");
            p.speed = tutorial ? 2f : 2.2f;
            p.canSeePlayer = true;
            p.viewDistance = tutorial ? 5f : 6f;
            p.viewAngle = 70f;
            p.scanAngle = tutorial ? 30f : 35f;
            p.scanSpeed = 0.8f;
            p.dormantUntilPrank = true;
            p.respondsToAlarms = !tutorial;
            p.slipStockDelta = -3f;
            p.slipLabel = "GUARD DOWN!";
            p.scoldsInsteadOfCatching = false;
            p.scoldPhrases = new string[0];
            p.chatterPhrases = ChatterFor("Guard");
            Save(p);
            return p;
        }

        private static NpcProfile BossProfile(bool full)
        {
            NpcProfile p = Profile(full ? "Boss" : "TutorialBoss");
            p.speed = full ? 1.6f : 1.5f;
            p.canSeePlayer = full;
            p.viewDistance = 5f;
            p.viewAngle = 60f;
            p.slipStockDelta = -12f;
            p.slipLabel = "BOSS SLIPPED!";
            p.scoldsInsteadOfCatching = full;
            p.scoldPhrases = full
                ? new[]
                {
                    "Why aren't you working?!",
                    "Intern! Back to work!",
                    "Is this a mop or a vacation?",
                    "I don't pay you to wander around!",
                    "Don't you have floors to clean?"
                }
                : new string[0];
            p.chatterPhrases = ChatterFor("Boss");
            Save(p);
            return p;
        }

        private static NpcProfile SecretaryProfile()
        {
            NpcProfile p = Profile("Secretary");
            p.speed = 1.5f;
            p.canSeePlayer = true;
            p.viewDistance = 6f;
            p.viewAngle = 60f;
            p.scanAngle = 55f;
            p.scanSpeed = 1.2f;
            p.slipStockDelta = -2f;
            p.slipLabel = "SECRETARY DOWN!";
            p.scoldsInsteadOfCatching = true;
            p.scoldPhrases = new[]
            {
                "Do you have an appointment?",
                "Employees only back there!",
                "Where do you think you're going?",
                "Please sign in at the desk!"
            };
            p.chatterPhrases = ChatterFor("Secretary");
            Save(p);
            return p;
        }

        private static NpcProfile WorkerProfile()
        {
            NpcProfile p = Profile("Worker");
            p.speed = 1.5f;
            p.slipStockDelta = -1f;
            p.slipLabel = "OOPS!";
            p.chatterPhrases = ChatterFor("Worker");
            Save(p);
            return p;
        }

        private static NpcProfile RunnerProfile()
        {
            NpcProfile p = Profile("Runner");
            p.speed = 1.6f;
            p.slipStockDelta = -1f;
            p.slipLabel = "OOPS!";
            p.chatterPhrases = ChatterFor("Runner");
            Save(p);
            return p;
        }

        private static PrankDefinition Prank(string id, string title, string hint, Color accent)
        {
            PrankDefinition d = EnsureAsset<PrankDefinition>("Assets/_Project/Data/Pranks", "Prank_" + id);
            d.id = id;
            d.title = title;
            d.hint = hint;
            d.accent = accent;
            Save(d);
            return d;
        }

        /// <summary>Создаёт или обновляет ассеты пранков и базу «какой пранк на каком уровне».</summary>
        private static PrankDatabase BuildPrankDatabase()
        {
            PrankDefinition banana = Prank(PrankIds.Banana, "Banana Peel",
                "Take the banana from the kitchen counter, select it in the inventory and tap the floor on the boss's route. The boss slipping drops the stock the most.",
                new Color(1f, 0.85f, 0.25f));
            PrankDefinition bananaTraining = Prank(PrankIds.Banana + "_training", "Banana Peel",
                "Pick up the banana from the desk, select it in the inventory and tap the floor on the long rug where the boss walks. When he steps on it, he falls.",
                new Color(1f, 0.85f, 0.25f));
            bananaTraining.id = PrankIds.Banana; // тот же прогресс, другой текст подсказки
            Save(bananaTraining);

            PrankDefinition wet = Prank(PrankIds.WetFloor, "Wet Floor",
                "Take the Wet Floor sign in the storage room next to the trolley, select it and place it on a walkway. It catches two victims.",
                new Color(0.4f, 0.75f, 1f));
            PrankDefinition salt = Prank(PrankIds.SaltCoffee, "Salty Coffee",
                "Grab the salt shaker from the kitchen table, select it and tap the coffee machine. The first person who stops for coffee spits it out and falls.",
                new Color(0.95f, 0.6f, 0.35f));
            PrankDefinition cable = Prank(PrankIds.ServerCable, "Server Cable",
                "With no item selected, tap the server rack in the annex (bottom right). Workers panic and the boss goes to check what happened.",
                new Color(0.6f, 0.9f, 0.5f));
            PrankDefinition alarm = Prank(PrankIds.FireAlarm, "Fire Alarm",
                "With no item selected, tap the red button on the right wall. Everyone runs to the exit, but security comes to the button, so flee!",
                new Color(1f, 0.45f, 0.4f));

            PrankDatabase db = EnsureAsset<PrankDatabase>("Assets/_Project/Data/Pranks", "PrankDatabase");
            db.levels = new List<PrankDatabase.LevelEntry>
            {
                new PrankDatabase.LevelEntry { sceneName = SceneNames.Tutorial, pranks = new List<PrankDefinition> { bananaTraining } },
                new PrankDatabase.LevelEntry { sceneName = SceneNames.Office, pranks = new List<PrankDefinition> { banana, wet, salt, cable, alarm } }
            };
            Save(db);
            AssetDatabase.SaveAssets();
            return db;
        }
    }
}
