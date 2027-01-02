using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Gathers the staff for an event. Calls the participants while the event goes on (the busy, fallen and
    /// evacuated ones come as soon as they are free), runs the conversation in turns and lets everyone go at
    /// the end. Ticked by NewsDirector.
    /// </summary>
    public class EventGathering
    {
        private struct Slot
        {
            public NpcController npc;
            public Vector3 spot;
        }

        private const float InviteInterval = 1f;
        private const float LineSeconds = 2.8f;

        private readonly NewsTemplate template;
        private readonly Vector3 center;
        private readonly List<Slot> slots = new List<Slot>();
        private readonly List<NpcController> present = new List<NpcController>();

        private float nextInvite;
        private float nextLine;
        private NpcController lastSpeaker;
        private string lastLine;

        public NewsTemplate Template => template;

        public EventGathering(NewsTemplate newsTemplate, EventVenue venue, List<NpcController> attendees)
        {
            template = newsTemplate;
            center = venue.transform.position;

            List<Vector3> spots = venue.Spots(attendees.Count);
            for (int i = 0; i < attendees.Count; i++)
                slots.Add(new Slot { npc = attendees[i], spot = spots[i] });
        }

        /// <summary>started: the event has begun. Before that the participants just chat while they wait.</summary>
        public void Tick(bool started)
        {
            if (Time.time >= nextInvite)
            {
                nextInvite = Time.time + InviteInterval;
                foreach (Slot s in slots)
                    if (s.npc != null && !s.npc.InEvent) s.npc.JoinEvent(s.spot, center);
            }

            if (Time.time >= nextLine) Converse(started);
        }

        /// <summary>The event is over: the participants return to their own business.</summary>
        public void End()
        {
            foreach (Slot s in slots)
                if (s.npc != null) s.npc.LeaveEvent();
            slots.Clear();
        }

        private void Converse(bool started)
        {
            nextLine = Time.time + 1f;

            present.Clear();
            foreach (Slot s in slots)
            {
                if (s.npc == null || !s.npc.AtEvent) continue;
                if (s.npc.IsReacting) return; // everyone looks at the prank, the conversation waits
                present.Add(s.npc);
            }
            if (present.Count < 2) return;

            NpcController speaker = PickSpeaker();
            bool leads = started && speaker.Role == NpcRole.Boss && template.leadLines.Length > 0;
            string[] lines = !started ? NewsLibrary.WaitingLines : leads ? template.leadLines : template.staffLines;
            if (lines.Length == 0) return;

            string line = lines[Random.Range(0, lines.Length)];
            if (line == lastLine) line = lines[(System.Array.IndexOf(lines, line) + 1) % lines.Length];
            lastLine = line;
            lastSpeaker = speaker;

            speaker.LookInEvent(center);
            speaker.Say(line, LineSeconds);
            speaker.Gesture(leads && Random.value < 0.5f ? NpcGesture.Point : NpcGesture.Talk, LineSeconds);

            bool applause = leads && template.applause && Random.value < 0.35f;
            foreach (NpcController n in present)
            {
                if (n == speaker) continue;
                n.LookInEvent(speaker.transform.position);
                if (applause) n.Gesture(NpcGesture.Clap, 2.4f);
                else if (Random.value < 0.4f) n.Gesture(NpcGesture.Nod, 1.4f);
            }

            nextLine = Time.time + LineSeconds + Random.Range(0.6f, 2f);
        }

        /// <summary>The boss speaks every other time, the rest take turns; nobody speaks twice in a row.</summary>
        private NpcController PickSpeaker()
        {
            foreach (NpcController n in present)
                if (n.Role == NpcRole.Boss && n != lastSpeaker && Random.value < 0.8f) return n;

            int i = Random.Range(0, present.Count);
            if (present[i] == lastSpeaker) i = (i + 1) % present.Count;
            return present[i];
        }
    }
}
