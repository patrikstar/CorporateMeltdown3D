using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// PA microphone. A tap without an item: the player picks a silly announcement, and all guards run to the
    /// named place and search it for waitSeconds seconds.
    /// </summary>
    public class MicrophoneTarget : PrankTarget
    {
        private static readonly string[] StaffLines =
        {
            "Did you hear that?!", "Is this a joke?", "Who has the microphone?", "Best announcement ever."
        };

        [SerializeField] private string[] announcements = new string[0];
        [SerializeField] private string[] notes = new string[0];
        [SerializeField] private Vector3[] places = new Vector3[0];
        [SerializeField] private float cooldown = 50f;
        [SerializeField] private float waitSeconds = 14f;
        [SerializeField] private float stockDelta = -1f;

        private float nextUse;
        private string banner;
        private float bannerUntil;

        public void Configure(string[] texts, string[] explanations, Vector3[] spots)
        {
            announcements = texts;
            notes = explanations;
            places = spots;
        }

        public override bool TryUse()
        {
            if (Time.time < nextUse)
            {
                PlayerController.Notify(Loc.F("The microphone is off for {0} s", Mathf.CeilToInt(nextUse - Time.time)));
                return false;
            }
            HackTerminal.OpenChoice("PA SYSTEM", "Attention, everyone...", announcements, notes, OnChosen);
            return false;
        }

        private void OnChosen(int choice)
        {
            if (choice < 0 || choice >= places.Length) return;
            nextUse = Time.time + cooldown;
            banner = "\"" + Loc.T(announcements[choice]) + "\"";
            bannerUntil = Time.time + 4f;

            int speakers = 0;
            int line = Random.Range(0, StaffLines.Length);
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.Role == NpcRole.Guard)
                {
                    Vector3 side = Vector3.right * (0.9f * (i % 2));
                    if (npc.Dispatch(places[choice] + side, waitSeconds)) npc.Say("On my way!", 2.4f);
                }
                else if (npc.CanReact && npc.Role != NpcRole.Driver)
                {
                    npc.Gesture(NpcGesture.Laugh, 2.4f);
                    if (speakers < 3) npc.Say(StaffLines[(line + speakers++) % StaffLines.Length], 2.6f);
                }
            }

            GameEvents.RaisePrankPerformed(PrankIds.Announcement);
            GameEvents.RaisePrankScored(stockDelta, "SILLY ANNOUNCEMENT!");
        }

        private void OnGUI()
        {
            if (Time.time > bannerUntil || Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            int size = Mathf.RoundToInt(H * 0.036f);
            float w = UiKit.Measure(banner, size).x + size * 2f;
            var r = new Rect((Screen.width - w) * 0.5f, H * 0.28f, w, size * 2f);
            UiKit.PanelOutlined(r, new Color(0.07f, 0.1f, 0.18f, 0.92f), new Color(0.55f, 0.8f, 1f, 0.8f), 2f, size * 0.6f);
            UiKit.Text(r, banner, size, new Color(0.8f, 0.92f, 1f));
        }
    }
}
