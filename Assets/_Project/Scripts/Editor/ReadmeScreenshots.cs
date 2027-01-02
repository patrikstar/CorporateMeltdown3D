using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using CorporateMeltdown.Core;
using CorporateMeltdown.Gameplay;
using Object = UnityEngine.Object;

namespace CorporateMeltdown.EditorTools
{
    /// <summary>
    /// Menu CorporateMeltdown -> Take README Screenshots. Starts Play, goes through the scenes, saves the Game
    /// view (with the HUD and IMGUI) to docs/screenshots and leaves Play. It does not change the player's
    /// progress (PlayerPrefs): pranks are not recorded here, and the stock drop is shown only in this run.
    /// </summary>
    [InitializeOnLoad]
    public static class ReadmeScreenshots
    {
        private const string MenuPath = "CorporateMeltdown/Take README Screenshots";
        private const string OutputFolder = "docs/screenshots";
        private const string TempFolder = "Temp/ReadmeScreenshots";

        // SessionState survives the domain reload on entering Play.
        private const string ActiveKey = "ReadmeScreenshots.Active";
        private const string StartSceneKey = "ReadmeScreenshots.PreviousStartScene";

        private const uint Width = 1920;
        private const uint Height = 1080;
        private const double StepTimeout = 60.0;

        private static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        private static readonly Queue<KeyValuePair<string, IEnumerator>> shots = new Queue<KeyValuePair<string, IEnumerator>>();
        private static readonly List<string> saved = new List<string>();
        private static readonly List<string> failed = new List<string>();
        private static string current;
        private static double shotDeadline;

        static ReadmeScreenshots()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem(MenuPath)]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Project/Scenes/MainMenu.unity");
            if (menu == null)
            {
                Debug.LogError("README screenshots: MainMenu.unity not found. Run Build ALL Scenes first.");
                return;
            }

            if (PlayModeWindow.GetViewType() != PlayModeWindow.PlayModeViewTypes.GameView)
                PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            PlayModeWindow.SetCustomRenderingResolution(Width, Height, "README");

            SceneAsset previous = EditorSceneManager.playModeStartScene;
            SessionState.SetString(StartSceneKey, previous != null ? AssetDatabase.GetAssetPath(previous) : "");
            SessionState.SetBool(ActiveKey, true);
            EditorSceneManager.playModeStartScene = menu;
            EditorApplication.EnterPlaymode();
        }

        [MenuItem(MenuPath, true)]
        private static bool CanRun()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;

            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                Begin();
            }
            else if (change == PlayModeStateChange.ExitingPlayMode)
            {
                EditorApplication.update -= Tick;
                Time.timeScale = 1f;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(ActiveKey, false);
                string path = SessionState.GetString(StartSceneKey, "");
                EditorSceneManager.playModeStartScene = path.Length > 0 ? AssetDatabase.LoadAssetAtPath<SceneAsset>(path) : null;
            }
        }

        // ---------- capture flow ----------

        private static void Begin()
        {
            stack.Clear();
            shots.Clear();
            saved.Clear();
            failed.Clear();
            current = null;
            DebugPanel.Hidden = true;
            Loc.UseForThisRun(Language.English); // the README is in English even if the editor uses another language
            Directory.CreateDirectory(OutputFolder);
            Directory.CreateDirectory(TempFolder);

            Add("menu", MenuShot());
            Add("apartment", ApartmentShot());
            Add("plan", PlanShot());
            Add("office", OfficeShot());
            Add("hacking", HackingShot());
            Add("event", EventShot());

            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Add(string name, IEnumerator steps)
        {
            shots.Enqueue(new KeyValuePair<string, IEnumerator>(name, steps));
        }

        /// <summary>One step per editor update. An error in one shot does not stop the others.</summary>
        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPaused) return;

            if (stack.Count == 0)
            {
                if (shots.Count == 0)
                {
                    Finish();
                    return;
                }

                KeyValuePair<string, IEnumerator> next = shots.Dequeue();
                current = next.Key;
                shotDeadline = EditorApplication.timeSinceStartup + StepTimeout;
                Time.timeScale = 1f;
                stack.Push(next.Value);
            }

            try
            {
                if (EditorApplication.timeSinceStartup > shotDeadline) throw new TimeoutException("took too long");

                IEnumerator top = stack.Peek();
                if (!top.MoveNext()) stack.Pop();
                else if (top.Current is IEnumerator inner) stack.Push(inner);
            }
            catch (Exception e)
            {
                Debug.LogWarning("README screenshots: \"" + current + "\" skipped: " + e.Message);
                failed.Add(current);
                stack.Clear();
            }
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            string report = "Saved to " + OutputFolder + ": " + string.Join(", ", saved)
                + (failed.Count > 0 ? ". Skipped: " + string.Join(", ", failed) : "");
            Debug.Log("README screenshots done. " + report);
            EditorApplication.ExitPlaymode();
        }

        // ---------- shots ----------

        private static IEnumerator MenuShot()
        {
            yield return Wait(1f);
            yield return Capture();
        }

        private static IEnumerator ApartmentShot()
        {
            yield return OpenApartment();
            yield return Capture();
        }

        private static IEnumerator PlanShot()
        {
            yield return OpenApartment();
            ApartmentFlow.RequestPlan();
            yield return Wait(0.3f);
            if (!PlanViewer.IsOpen) throw new InvalidOperationException("the office plan did not open");
            yield return Capture();
        }

        /// <summary>Office: the player stands next to an employee who has just slipped.</summary>
        private static IEnumerator OfficeShot()
        {
            yield return OpenOffice();

            NpcController victim = null;
            while (victim == null)
            {
                victim = WalkingRunner();
                yield return null;
            }

            WarpPlayer(victim.transform.position - victim.transform.forward * 2.5f);
            yield return Wait(0.8f);

            victim.Slip(6f);
            GameEvents.RaisePrankScored(victim.SlipStockDelta, victim.SlipLabel);
            yield return Wait(1f);
            yield return Capture();
        }

        /// <summary>The player at an office computer with the memory mini-game open.</summary>
        private static IEnumerator HackingShot()
        {
            yield return OpenOffice();

            Seat seat = FreeComputerSeat();
            if (seat == null) throw new InvalidOperationException("no free computer");
            Player().Sit(seat);
            yield return Wait(1f);

            // No callback: the result of the mini-game is not recorded.
            HackTerminal.OpenMemory("COPYING DATA", 3, 2, 2, null);
            yield return Wait(1.4f); // the first button of the sequence is lit
            yield return Capture();
        }

        /// <summary>The staff have gathered for the event of the day.</summary>
        private static IEnumerator EventShot()
        {
            yield return OpenOffice();

            NewsDirector director = NewsDirector.Instance;
            if (director == null || director.Today.Count == 0) throw new InvalidOperationException("no events today");
            NewsEvent ev = director.Today[0];

            SetClock(ev.start - 16f);
            Time.timeScale = 4f;
            while (director.Clock.Absolute < ev.start + 5f) yield return null;
            Time.timeScale = 1f;

            EventVenue venue = EventVenue.Find(ev.template.venue);
            var rig = Object.FindAnyObjectByType<IsoCameraRig>();
            if (venue != null && rig != null) rig.FocusOn(venue.transform.position);
            yield return Wait(1.2f);
            yield return Capture();
        }

        // ---------- helpers ----------

        private static IEnumerator OpenApartment()
        {
            CompanyDatabase db = CompanyDatabase.Instance;
            if (db == null || db.companies.Count == 0) throw new InvalidOperationException("no companies, run Build ALL Scenes");
            GameSession.Selected = db.ForScene(SceneNames.Office);
            yield return Load(SceneNames.Apartment);
            yield return Wait(1.5f);
        }

        private static IEnumerator OpenOffice()
        {
            GameSession.Selected = null;
            GameManager.ResetLives();
            yield return Load(SceneNames.Office);

            // The staff must not catch the player, otherwise "CAUGHT!" covers the shot. Only the running scene
            // changes.
            foreach (NpcController npc in NpcController.All)
            {
                var so = new SerializedObject(npc);
                so.FindProperty("canSeePlayer").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            yield return Wait(2f);
        }

        private static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            while (SceneManager.GetActiveScene().name != scene) yield return null;

            int frame = Time.frameCount;
            while (Time.frameCount < frame + 3) yield return null;

            // A random click on the window must not interfere with the capture.
            var input = Object.FindAnyObjectByType<GameInput>();
            if (input != null) input.enabled = false;
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }

        private static IEnumerator Capture()
        {
            string temp = TempFolder + "/" + current + "_" + DateTime.Now.Ticks + ".png";
            ScreenCapture.CaptureScreenshot(temp);

            double deadline = EditorApplication.timeSinceStartup + 10.0;
            while (!File.Exists(temp) || new FileInfo(temp).Length == 0)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException("no image, make sure the Game tab is visible");
                yield return null;
            }

            yield return Wait(0.3f); // the file is still being written
            File.Copy(temp, OutputFolder + "/" + current + ".png", true);
            saved.Add(current);
        }

        private static PlayerController Player()
        {
            PlayerController player = PlayerController.Instance;
            if (player == null) throw new InvalidOperationException("no player in the scene");
            return player;
        }

        private static void WarpPlayer(Vector3 position)
        {
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) position = hit.position;
            Player().GetComponent<NavMeshAgent>().Warp(position);
        }

        /// <summary>An employee who walks around the open space (not by the far walls).</summary>
        private static NpcController WalkingRunner()
        {
            foreach (NpcController npc in NpcController.All)
            {
                if (!npc.name.StartsWith("Runner") || npc.State != NpcState.Patrol) continue;
                Vector3 p = npc.transform.position;
                if (Mathf.Abs(p.x) > 11f || p.z < -4f || p.z > 3.5f) continue;
                if (npc.GetComponent<NavMeshAgent>().velocity.magnitude > 0.5f) return npc;
            }
            return null;
        }

        /// <summary>The free chair at a computer that is closest to the centre of the office.</summary>
        private static Seat FreeComputerSeat()
        {
            Seat best = null;
            float bestDistance = float.MaxValue;
            foreach (ComputerTarget computer in Object.FindObjectsByType<ComputerTarget>())
            {
                foreach (Seat seat in Seat.All)
                {
                    if (seat.Kind != SeatKind.Chair || seat.IsOccupied) continue;
                    Vector3 d = seat.transform.position - computer.transform.position;
                    d.y = 0f;
                    if (d.magnitude > 1.6f) continue;

                    float distance = seat.transform.position.magnitude;
                    if (distance >= bestDistance) continue;
                    best = seat;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private static void SetClock(float minutes)
        {
            FieldInfo field = typeof(GameClock).GetField("absolute", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException("GameClock.absolute");
            field.SetValue(GameClock.Instance, minutes);
        }
    }
}
