using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Departures board. A tap without an item: the player picks a new gate, and all passengers run there and
    /// crowd together. The boss goes to the board. A crowd at a gate is a set of pins for the tug.
    /// </summary>
    public class DeparturesBoardTarget : PrankTarget
    {
        private static readonly string[] PassengerLines =
        {
            "They changed the gate!", "Run, Susan, run!", "Again?!", "I just sat down!", "Hold the plane!"
        };

        [SerializeField] private string[] gates = new string[0];
        [SerializeField] private string[] notes = new string[0];
        [SerializeField] private Vector3[] places = new Vector3[0];
        [SerializeField] private List<NpcController> passengers = new List<NpcController>();
        [SerializeField] private Renderer[] rows = new Renderer[0];
        [SerializeField] private Vector3 bossPoint;
        [SerializeField] private float cooldown = 45f;
        [SerializeField] private float crowdSeconds = 15f;
        [SerializeField] private float stockDelta = -2f;

        private float nextUse;
        private string banner;
        private float bannerUntil;
        private Color[] rowColors;
        private bool flashing;

        public void Configure(string[] gateNames, string[] explanations, Vector3[] spots, List<NpcController> crowd, Renderer[] boardRows, Vector3 bossStandsAt)
        {
            gates = gateNames;
            notes = explanations;
            places = spots;
            passengers = crowd;
            rows = boardRows;
            bossPoint = bossStandsAt;
            reach = 2.2f;
        }

        public override bool TryUse()
        {
            if (Time.time < nextUse)
            {
                PlayerController.Notify(Loc.F("The board is rebooting: {0} s", Mathf.CeilToInt(nextUse - Time.time)));
                return false;
            }
            HackTerminal.OpenChoice("DEPARTURES", "All flights now leave from...", gates, notes, OnChosen);
            return false;
        }

        private void OnChosen(int choice)
        {
            if (choice < 0 || choice >= places.Length) return;
            nextUse = Time.time + cooldown;
            banner = Loc.F("All flights now depart from {0}!", Loc.T(gates[choice]));
            bannerUntil = Time.time + 4f;

            int ran = 0;
            for (int i = 0; i < passengers.Count; i++)
            {
                NpcController p = passengers[i];
                if (p == null || !p.isActiveAndEnabled) continue;

                // They crowd in rows of four, facing the desk.
                var offset = new Vector3((ran % 4 - 1.5f) * 0.95f, 0f, -(ran / 4) * 0.95f);
                if (!p.Rush(places[choice] + offset, places[choice] + Vector3.forward * 4f, crowdSeconds, 1.9f)) continue;
                if (ran < 3) p.Say(PassengerLines[Random.Range(0, PassengerLines.Length)], 2.6f);
                ran++;
            }

            foreach (NpcController npc in NpcController.All)
            {
                if (npc.Role != NpcRole.Boss) continue;
                npc.CallTo(bossPoint);
                npc.Say("Who touched my board?!", 3f);
            }

            GameEvents.RaisePrankPerformed(PrankIds.GateSwap);
            GameEvents.RaisePrankScored(stockDelta, "WRONG GATE!");
        }

        /// <summary>The board rows blink while the passengers run.</summary>
        private void Update()
        {
            bool flash = Time.time < bannerUntil;
            if (!flash && !flashing) return;

            if (rowColors == null)
            {
                rowColors = new Color[rows.Length];
                for (int i = 0; i < rows.Length; i++) rowColors[i] = rows[i].material.color;
            }
            flashing = flash;
            bool on = flash && Mathf.Repeat(Time.time, 0.5f) < 0.25f;
            for (int i = 0; i < rows.Length; i++) rows[i].material.color = on ? new Color(1f, 0.25f, 0.2f) : rowColors[i];
        }

        private void OnGUI()
        {
            if (Time.time > bannerUntil || Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            int size = Mathf.RoundToInt(H * 0.036f);
            float w = UiKit.Measure(banner, size).x + size * 2f;
            var r = new Rect((Screen.width - w) * 0.5f, H * 0.28f, w, size * 2f);
            UiKit.PanelOutlined(r, new Color(0.07f, 0.1f, 0.18f, 0.92f), new Color(1f, 0.8f, 0.3f, 0.8f), 2f, size * 0.6f);
            UiKit.Text(r, banner, size, new Color(1f, 0.92f, 0.65f));
        }
    }
}
