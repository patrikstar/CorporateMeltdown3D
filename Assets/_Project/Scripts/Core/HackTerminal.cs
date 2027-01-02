using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// The "hacking terminal": a panel at the bottom of the screen with three modes. Memory: repeat a sequence
    /// of coloured buttons (crafting a flash drive at home, copying data in the office). Progress: a loading
    /// bar (the virus is uploaded to a computer). Choice: up to three cards to pick from (which email to send),
    /// the result is the card index. The panel does not cover the character and does not pause the game. The
    /// callback gets the number of mistakes (0 or more) on success, -1 on failure or cancel.
    /// </summary>
    public class HackTerminal : MonoBehaviour
    {
        private enum Mode { Memory, Progress, Choice }
        private enum Phase { Intro, Showing, Input, Between, Result }

        private static HackTerminal active;
        private static int consumedFrame = -1;
        private static int closedFrame = -1;

        private static readonly Color[] PadColors =
        {
            new Color(0.92f, 0.28f, 0.28f), new Color(0.3f, 0.85f, 0.4f),
            new Color(0.3f, 0.52f, 0.95f), new Color(1f, 0.85f, 0.25f)
        };

        private bool open;
        private Mode mode;
        private Phase phase;
        private string title;
        private Action<int> onDone;

        // Memory.
        private int rounds, startLength, maxMistakes;
        private int round, mistakes;
        private readonly List<int> sequence = new List<int>();
        private int showIndex, inputIndex;
        private float stepStart, phaseUntil;
        private int flashPad = -1;
        private float flashUntil;

        // Progress.
        private float duration, progress;
        private string doneText;

        // Choice.
        private string prompt;
        private string[] options, notes;

        private int resultValue;
        private string resultText;
        private float resultUntil;

        public static bool IsOpen => active != null && active.open;
        public static bool BlocksPause => IsOpen || closedFrame == Time.frameCount;

        public static bool ConsumesTap(Vector2 screenPosition)
        {
            return active != null && (active.open || consumedFrame == Time.frameCount);
        }

        private static HackTerminal Ensure()
        {
            if (active != null) return active;
            var go = new GameObject("HackTerminal");
            active = go.AddComponent<HackTerminal>();
            return active;
        }

        /// <summary>Memory mini-game. Callback: number of mistakes on success, or -1.</summary>
        public static void OpenMemory(string title, int rounds, int startLength, int maxMistakes, Action<int> onDone)
        {
            HackTerminal t = Ensure();
            if (t.open) return;
            t.Begin(Mode.Memory, title, onDone);
            t.rounds = rounds;
            t.startLength = startLength;
            t.maxMistakes = maxMistakes;
            t.round = 0;
            t.mistakes = 0;
            t.phase = Phase.Intro;
            t.phaseUntil = Time.time + 0.9f;
        }

        /// <summary>
        /// A loading bar for the given number of seconds. Callback: 0 on success, or -1 on cancel.
        /// </summary>
        public static void OpenProgress(string title, float seconds, Action<int> onDone, string doneText = "VIRUS UPLOADED")
        {
            HackTerminal t = Ensure();
            if (t.open) return;
            t.Begin(Mode.Progress, title, onDone);
            t.duration = Mathf.Max(0.5f, seconds);
            t.progress = 0f;
            t.doneText = doneText;
            t.phase = Phase.Input;
        }

        /// <summary>
        /// A choice of cards with a title and a note on each. Callback: card index, or -1 on cancel.
        /// </summary>
        public static void OpenChoice(string title, string prompt, string[] options, string[] notes, Action<int> onDone)
        {
            HackTerminal t = Ensure();
            if (t.open) return;
            t.Begin(Mode.Choice, title, onDone);
            t.prompt = prompt;
            t.options = options;
            t.notes = notes;
            t.phase = Phase.Input;
        }

        private void Begin(Mode m, string heading, Action<int> callback)
        {
            mode = m;
            title = heading;
            onDone = callback;
            open = true;
            flashPad = -1;
            consumedFrame = Time.frameCount;
        }

        private void OnEnable()
        {
            active = this;
            GameInput.Tapped += OnTapped;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            if (active == this) active = null;
        }

        // ---------- logic ----------

        private void Close(int result)
        {
            Action<int> callback = onDone;
            onDone = null;
            open = false;
            closedFrame = Time.frameCount;
            if (callback != null) callback(result);
        }

        private void Finish(bool success, string text)
        {
            phase = Phase.Result;
            resultValue = success ? (mode == Mode.Memory ? mistakes : 0) : -1;
            resultText = text;
            resultUntil = Time.time + 1.1f;
        }

        private void StartRound()
        {
            sequence.Clear();
            int length = startLength + round;
            for (int i = 0; i < length; i++) sequence.Add(UnityEngine.Random.Range(0, 4));
            showIndex = 0;
            stepStart = Time.time + 0.3f;
            phase = Phase.Showing;
        }

        private void Update()
        {
            if (!open) return;

            // The game ended (caught) or the player cancelled.
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
            {
                Close(-1);
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && phase != Phase.Result)
            {
                Close(-1);
                return;
            }

            if (phase == Phase.Result)
            {
                if (Time.time >= resultUntil) Close(resultValue);
                return;
            }

            if (mode == Mode.Choice) return;

            if (mode == Mode.Progress)
            {
                progress += Time.deltaTime / duration;
                if (progress >= 1f)
                {
                    progress = 1f;
                    Finish(true, doneText);
                }
                return;
            }

            switch (phase)
            {
                case Phase.Intro:
                    if (Time.time >= phaseUntil) StartRound();
                    break;

                case Phase.Showing:
                    if (Time.time - stepStart > 0.65f)
                    {
                        showIndex++;
                        stepStart = Time.time;
                        if (showIndex >= sequence.Count)
                        {
                            phase = Phase.Input;
                            inputIndex = 0;
                        }
                    }
                    break;

                case Phase.Between:
                    if (Time.time >= phaseUntil) StartRound();
                    break;
            }
        }

        // ---------- layout ----------

        private static Rect Panel
        {
            get
            {
                float H = Screen.height;
                float w = Mathf.Min(Screen.width * 0.96f, H * 1.25f);
                return new Rect((Screen.width - w) * 0.5f, H * 0.56f, w, H * 0.42f);
            }
        }

        private static Rect Pad(int i)
        {
            float H = Screen.height;
            Rect p = Panel;
            float size = H * 0.18f;
            float gap = H * 0.025f;
            float total = size * 4f + gap * 3f;
            return new Rect(p.center.x - total * 0.5f + i * (size + gap), p.y + H * 0.17f, size, size);
        }

        private static Rect OptionCard(int i, int count)
        {
            float H = Screen.height;
            Rect p = Panel;
            float gap = H * 0.02f;
            float w = (p.width - gap * (count + 1)) / count;
            return new Rect(p.x + gap + i * (w + gap), p.y + H * 0.15f, w, H * 0.25f);
        }

        private static Rect CloseRect
        {
            get
            {
                float H = Screen.height;
                Rect p = Panel;
                return new Rect(p.xMax - H * 0.2f, p.y + H * 0.012f, H * 0.18f, H * 0.05f);
            }
        }

        // ---------- input ----------

        private void OnTapped(Vector2 screenPosition)
        {
            if (!open) return;
            consumedFrame = Time.frameCount;

            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            if (CloseRect.Contains(gui) && phase != Phase.Result)
            {
                Close(-1);
                return;
            }

            if (mode == Mode.Choice)
            {
                for (int i = 0; i < options.Length; i++)
                {
                    if (!OptionCard(i, options.Length).Contains(gui)) continue;
                    Close(i);
                    return;
                }
                return;
            }

            if (mode != Mode.Memory || phase != Phase.Input) return;

            for (int i = 0; i < 4; i++)
            {
                if (!Pad(i).Contains(gui)) continue;

                flashPad = i;
                flashUntil = Time.time + 0.2f;

                if (sequence[inputIndex] == i)
                {
                    inputIndex++;
                    if (inputIndex >= sequence.Count)
                    {
                        round++;
                        if (round >= rounds) Finish(true, "ACCESS GRANTED");
                        else
                        {
                            phase = Phase.Between;
                            phaseUntil = Time.time + 0.8f;
                        }
                    }
                }
                else
                {
                    mistakes++;
                    if (mistakes >= maxMistakes) Finish(false, "ACCESS DENIED");
                    else
                    {
                        phase = Phase.Between;
                        phaseUntil = Time.time + 1f;
                    }
                }
                return;
            }
        }

        // ---------- drawing ----------

        private string StatusText()
        {
            if (phase == Phase.Result) return Loc.T(resultText);
            if (mode == Mode.Choice) return Loc.T(prompt);
            if (mode == Mode.Progress) return Loc.F("Uploading... {0}%", Mathf.RoundToInt(progress * 100f));

            switch (phase)
            {
                case Phase.Intro: return Loc.T("Get ready...");
                case Phase.Showing: return Loc.T("Watch the sequence");
                case Phase.Input: return Loc.F("Repeat it: {0} / {1}", inputIndex, sequence.Count);
                case Phase.Between: return Loc.T(mistakes > 0 && inputIndex < sequence.Count ? "Wrong! Watch again" : "Good! Next round");
                default: return "";
            }
        }

        private void OnGUI()
        {
            if (!open || Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            Rect p = Panel;
            Color accent = new Color(0.4f, 1f, 0.55f);
            UiKit.PanelOutlined(p, new Color(0.04f, 0.07f, 0.06f, 0.96f), new Color(accent.r, accent.g, accent.b, 0.6f), 3f, H * 0.025f);
            UiKit.Text(new Rect(p.x + H * 0.03f, p.y + H * 0.012f, p.width * 0.6f, H * 0.05f), Loc.T(title), Mathf.RoundToInt(H * 0.036f), accent, TextAnchor.MiddleLeft);

            if (phase != Phase.Result)
            {
                Rect close = CloseRect;
                UiKit.PanelOutlined(close, new Color(0.35f, 0.12f, 0.12f), new Color(1f, 1f, 1f, 0.25f), 2f, close.height * 0.35f);
                UiKit.Text(close, Loc.T("CANCEL"), Mathf.RoundToInt(H * 0.024f), Color.white);
            }

            bool fail = phase == Phase.Result && resultValue < 0;
            UiKit.Text(new Rect(p.x, p.y + H * 0.075f, p.width, H * 0.07f), StatusText(), Mathf.RoundToInt(H * 0.04f),
                fail ? new Color(1f, 0.5f, 0.45f) : new Color(0.85f, 1f, 0.9f));

            if (mode == Mode.Choice)
            {
                for (int i = 0; i < options.Length; i++)
                {
                    Rect r = OptionCard(i, options.Length);
                    UiKit.PanelOutlined(r, new Color(0.09f, 0.16f, 0.13f), new Color(accent.r, accent.g, accent.b, 0.45f), 2f, H * 0.02f);
                    UiKit.Text(new Rect(r.x + H * 0.015f, r.y + H * 0.015f, r.width - H * 0.03f, H * 0.09f), Loc.T(options[i]),
                        Mathf.RoundToInt(H * 0.03f), Color.white, TextAnchor.MiddleCenter, true, true);
                    UiKit.Text(new Rect(r.x + H * 0.015f, r.y + H * 0.115f, r.width - H * 0.03f, H * 0.125f), Loc.T(notes[i]),
                        Mathf.RoundToInt(H * 0.024f), new Color(0.75f, 0.88f, 0.8f), TextAnchor.UpperCenter, false, true, false);
                }
            }
            else if (mode == Mode.Memory)
            {
                int litPad = -1;
                if (phase == Phase.Showing && showIndex < sequence.Count && Time.time >= stepStart && Time.time - stepStart < 0.45f)
                    litPad = sequence[showIndex];
                if (flashPad >= 0 && Time.time < flashUntil) litPad = flashPad;

                for (int i = 0; i < 4; i++)
                {
                    bool lit = i == litPad;
                    Color c = PadColors[i];
                    Rect r = Pad(i);
                    UiKit.PanelOutlined(r, lit ? c : new Color(c.r * 0.42f, c.g * 0.42f, c.b * 0.42f), lit ? Color.white : new Color(1f, 1f, 1f, 0.15f), lit ? 5f : 2f, H * 0.02f);
                }

                UiKit.Text(new Rect(p.x + H * 0.03f, p.yMax - H * 0.06f, p.width * 0.6f, H * 0.045f),
                    Loc.F("Mistakes left: {0}", Mathf.Max(0, maxMistakes - mistakes)), Mathf.RoundToInt(H * 0.026f), new Color(0.75f, 0.85f, 0.8f), TextAnchor.MiddleLeft, false);
            }
            else
            {
                float w = p.width * 0.8f;
                var bar = new Rect(p.center.x - w * 0.5f, p.y + H * 0.2f, w, H * 0.07f);
                UiKit.PanelOutlined(bar, new Color(0.08f, 0.12f, 0.1f), new Color(1f, 1f, 1f, 0.25f), 2f, bar.height * 0.4f);
                UiKit.Panel(new Rect(bar.x + 4f, bar.y + 4f, (bar.width - 8f) * progress, bar.height - 8f), accent, bar.height * 0.3f);
            }
        }
    }
}
