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
    public static partial class IsoOfficeBuilder
    {
        // ---------- data assets ----------

        private static T EnsureAsset<T>(string folder, string fileName) where T : ScriptableObject
        {
            EnsureFolder("Assets/_Project", "Data");
            string sub = folder.Substring(folder.LastIndexOf('/') + 1);
            EnsureFolder("Assets/_Project/Data", sub);

            return LoadOrCreate<T>(folder + "/" + fileName + ".asset");
        }

        /// <summary>
        /// Loads an asset or creates a new one. If the file exists but its script was not found (the class was
        /// moved between files), the old file is deleted and created again.
        /// </summary>
        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            if (System.IO.File.Exists(path)) AssetDatabase.DeleteAsset(path);
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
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
            p.role = NpcRole.Guard;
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
            p.role = NpcRole.Boss;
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

        /// <summary>The boss of the warm-up level: does not notice the player, just walks and falls.</summary>
        private static NpcProfile WarmupBossProfile()
        {
            NpcProfile p = Profile("WarmupBoss");
            p.role = NpcRole.Boss;
            p.speed = 1.4f;
            p.canSeePlayer = false;
            p.slipStockDelta = -12f;
            p.slipLabel = "BOSS SLIPPED!";
            p.scoldsInsteadOfCatching = false;
            p.scoldPhrases = new string[0];
            p.chatterPhrases = ChatterFor("Boss");
            Save(p);
            return p;
        }

        private static NpcProfile SecretaryProfile()
        {
            NpcProfile p = Profile("Secretary");
            p.role = NpcRole.Secretary;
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
            p.role = NpcRole.Worker;
            p.speed = 1.5f;
            p.slipStockDelta = -1f;
            p.slipLabel = "OOPS!";
            p.routine = NpcRoutineKind.Worker;
            p.routineMinInterval = 25f;
            p.routineMaxInterval = 60f;
            p.chatterPhrases = ChatterFor("Worker");
            Save(p);
            return p;
        }

        private static NpcProfile RunnerProfile()
        {
            NpcProfile p = Profile("Runner");
            p.role = NpcRole.Runner;
            p.speed = 1.6f;
            p.slipStockDelta = -1f;
            p.slipLabel = "OOPS!";
            p.routine = NpcRoutineKind.Walker;
            p.routineMinInterval = 20f;
            p.routineMaxInterval = 45f;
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

        /// <summary>
        /// Creates or updates the prank assets and the database of which prank is in which level.
        /// </summary>
        private static PrankDatabase BuildPrankDatabase()
        {
            PrankDefinition banana = Prank(PrankIds.Banana, "Banana Peel",
                "Take the banana from the kitchen counter, select it in the inventory and tap the floor on the boss's route. The boss slipping drops the stock the most.",
                new Color(1f, 0.85f, 0.25f));
            PrankDefinition bananaTraining = Prank(PrankIds.Banana + "_training", "Banana Peel",
                "Pick up the banana from the desk, select it in the inventory and tap the floor on the long rug where the boss walks. When he steps on it, he falls.",
                new Color(1f, 0.85f, 0.25f));
            bananaTraining.id = PrankIds.Banana; // the same progress, a different hint text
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

            PrankDefinition hack = Prank(PrankIds.Hack, "Hack Attack",
                "Build a virus drive at your home computer. At work, select it and tap an empty office computer: you sit down, upload the virus, and the next employee who comes back panics.",
                new Color(0.4f, 1f, 0.55f));
            PrankDefinition copy = Prank(PrankIds.Copy, "Data Theft",
                "Take a blank drive from the gear closet, select it and tap an empty office computer. Win the memory game to copy the company data and drop the stock.",
                new Color(0.4f, 0.65f, 1f));

            PrankDefinition email = Prank(PrankIds.BossEmail, "Email from the Boss",
                "With no item selected, tap an empty office computer and send a letter as the boss. Staff go to the lobby, to the kitchen or home, and the rooms you need are empty for a while.",
                new Color(0.65f, 0.95f, 1f));
            PrankDefinition slides = Prank(PrankIds.SlideSwap, "Wrong Slides",
                "Take the meme drive from the cabinet in the annex, select it and tap the laptop in the conference room. The memes start at the next board meeting or investor presentation.",
                new Color(1f, 0.6f, 0.85f));
            PrankDefinition printer = Prank(PrankIds.Printer, "Mad Printer",
                "With no item selected, tap the printer in the hallway. Paper covers the floor, and the first two people who walk over it slip. The noise brings security.",
                new Color(0.85f, 0.88f, 0.95f));

            PrankDefinition laxative = Prank(PrankIds.Laxative, "Bathroom Rush",
                "Take the bottle from the printer table in the storage room, select it and tap the water cooler in the kitchen. Thirsty staff drink, then run for the restrooms.",
                new Color(0.72f, 0.55f, 0.95f));
            PrankDefinition glue = Prank(PrankIds.Glue, "Glued to the Job",
                "Find the glue, select it and tap the boss's chair while it is free. The boss sits down, gets up with the chair and walks slowly for a while: an easy target.",
                new Color(0.95f, 0.95f, 0.8f));
            PrankDefinition horn = Prank(PrankIds.AirHorn, "Air Horn",
                "Find the air horn, select it and tap a free chair or sofa. When someone sits down, everyone nearby jumps. The noise brings security.",
                new Color(1f, 0.5f, 0.35f));
            PrankDefinition speaker = Prank(PrankIds.Announcement, "Silly Announcement",
                "With no item selected, tap the microphone in the lobby and pick an announcement. Security runs to that part of the map and stays there for a while.",
                new Color(0.55f, 0.8f, 1f));

            PrankDatabase db = EnsureAsset<PrankDatabase>("Assets/_Project/Data/Pranks", "PrankDatabase");
            db.levels = new List<PrankDatabase.LevelEntry>
            {
                new PrankDatabase.LevelEntry { sceneName = SceneNames.Tutorial, pranks = new List<PrankDefinition> { bananaTraining } },
                new PrankDatabase.LevelEntry { sceneName = SceneNames.Warmup, pranks = new List<PrankDefinition> { banana, wet, printer, glue, horn, email, hack, copy } },
                new PrankDatabase.LevelEntry { sceneName = SceneNames.Office, pranks = new List<PrankDefinition> { banana, wet, salt, cable, alarm, printer, slides, laxative, glue, horn, speaker, email, hack, copy } },
                new PrankDatabase.LevelEntry { sceneName = SceneNames.Warehouse, pranks = WarehousePranks(glue, horn, speaker, email, hack, copy) },
                new PrankDatabase.LevelEntry { sceneName = SceneNames.TvStudio, pranks = TvStudioPranks(horn, email, hack, copy) },
                new PrankDatabase.LevelEntry { sceneName = SceneNames.Airport, pranks = AirportPranks(horn, email, hack, copy) }
            };
            Save(db);
            AssetDatabase.SaveAssets();
            return db;
        }

        /// <summary>
        /// PanelSettings for UI Toolkit with a real theme (Resources/HudPanelSettings). If the project has no
        /// theme, Ui.cs creates the settings at runtime with an empty one.
        /// </summary>
        public static void EnsurePanelSettings()
        {
            const string path = "Assets/_Project/Resources/HudPanelSettings.asset";
            // The theme is a regular .tss that imports the built-in Unity theme.
            const string themePath = "Assets/_Project/UI/HudTheme.tss";
            EnsureFolder("Assets/_Project", "UI");
            if (!System.IO.File.Exists(themePath))
            {
                System.IO.File.WriteAllText(themePath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(themePath, ImportAssetOptions.ForceUpdate);
            }

            var theme = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>(themePath);
            if (theme == null)
            {
                Debug.LogWarning("HudTheme.tss could not be loaded as ThemeStyleSheet: HUD will use an empty runtime theme.");
                return;
            }

            EnsureFolder("Assets/_Project", "Resources");
            var ps = LoadOrCreate<UnityEngine.UIElements.PanelSettings>(path);
            ps.themeStyleSheet = theme;
            ps.scaleMode = UnityEngine.UIElements.PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = UnityEngine.UIElements.PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 1f;
            ps.sortingOrder = 50f;
            Save(ps);
            AssetDatabase.SaveAssets();
        }

        // ---------- companies ----------

        private static CompanyDefinition Company(string id, string name, string tagline, string description, int difficulty,
            Color accent, string sceneName)
        {
            CompanyDefinition c = EnsureAsset<CompanyDefinition>("Assets/_Project/Data/Companies", "Company_" + id);
            c.id = id;
            c.displayName = name;
            c.tagline = tagline;
            c.description = description;
            c.difficulty = difficulty;
            c.accent = accent;
            c.sceneName = sceneName;
            Save(c);
            return c;
        }

        /// <summary>
        /// Creates or updates the companies and the CompanyDatabase list in Assets/_Project/Resources.
        /// </summary>
        public static CompanyDatabase EnsureCompanyDatabase()
        {
            CompanyDefinition garage = Company("garage", "Startup Garage",
                "Warm-up shift",
                "A tiny startup run from a rented garage: three rooms, four sleepy employees and one very confident boss. A perfect place to learn the basics of office pranking.",
                1, new Color(0.45f, 0.85f, 0.55f), SceneNames.Warmup);
            CompanyDefinition acme = Company("acme", "ACME Corp",
                "The big league",
                "A full-size corporate office with security, a secretary at the front desk and a boss who never sits still. Plenty of room for creative mischief, and plenty of ways to get caught.",
                3, new Color(1f, 0.55f, 0.35f), SceneNames.Office);

            CompanyDefinition warehouse = Company("warehouse", "Big Box Logistics",
                "Handle with care",
                "A busy warehouse with long racks, a conveyor and a forklift that never slows down. Another one is charging, and nobody is watching it. One guard is on patrol from the first minute, so use the aisles to stay out of sight.",
                4, new Color(0.95f, 0.78f, 0.25f), SceneNames.Warehouse);

            CompanyDefinition tvStudio = Company("tvstudio", "Newsflash TV",
                "Live in three, two, one",
                "A TV station that is on air all day. Whatever goes wrong in the studio, the whole country sees it. Three guards, a stage manager and a boss who hates surprises.",
                5, new Color(1f, 0.4f, 0.5f), SceneNames.TvStudio);

            CompanyDefinition airport = Company("airport", "Delay Airways",
                "Your patience is important to us",
                "A busy airport terminal where the keys are still in the baggage tug. Hook up the carts, bowl over the luggage and drive out through the front door. The engine is loud, though, and security has good ears.",
                5, new Color(0.45f, 0.75f, 1f), SceneNames.Airport);

            garage.newsEventsMin = 1;
            garage.newsEventsMax = 2;
            acme.newsEventsMin = 4;
            acme.newsEventsMax = 6;
            warehouse.newsEventsMin = 3;
            warehouse.newsEventsMax = 5;

            tvStudio.newsEventsMin = 4;
            tvStudio.newsEventsMax = 6;
            airport.newsEventsMin = 4;
            airport.newsEventsMax = 6;

            garage.plan = GaragePlan();
            acme.plan = AcmePlan();
            warehouse.plan = WarehousePlan();
            tvStudio.plan = TvStudioPlan();
            airport.plan = AirportPlan();
            Save(garage);
            Save(acme);
            Save(warehouse);
            Save(tvStudio);
            Save(airport);

            EnsureFolder("Assets/_Project", "Resources");
            const string path = "Assets/_Project/Resources/CompanyDatabase.asset";
            CompanyDatabase db = LoadOrCreate<CompanyDatabase>(path);
            db.companies = new List<CompanyDefinition> { garage, acme, warehouse, tvStudio, airport };
            Save(db);
            AssetDatabase.SaveAssets();
            return db;
        }
    }
}
