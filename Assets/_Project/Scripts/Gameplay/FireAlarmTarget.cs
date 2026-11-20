using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Пожарная кнопка. Тап без предмета: включается тревога, все сотрудники встают и бегут к выходу,
    /// охранник бежит к кнопке (игроку лучше успеть убежать). Тревога мигает красным по экрану.
    /// </summary>
    public class FireAlarmTarget : PrankTarget
    {
        [SerializeField] private Transform assemblyPoint;
        [SerializeField] private float cooldown = 45f;
        [SerializeField] private float evacuateSeconds = 9f;
        [SerializeField] private float stockDelta = -8f;

        private static readonly string[] Shouts =
        {
            "FIRE! Everybody out!",
            "Is this a drill?!",
            "My lunch!!",
            "Not again!",
            "Grab the laptops!"
        };

        private float nextUse;
        private float flashUntil;
        private GUIStyle style;

        public void Configure(Transform assembly)
        {
            assemblyPoint = assembly;
        }

        public override bool TryUse()
        {
            if (Time.time < nextUse) return false;
            nextUse = Time.time + cooldown;
            flashUntil = Time.time + evacuateSeconds + 2f;

            Vector3 center = assemblyPoint != null ? assemblyPoint.position : Vector3.zero;

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.RespondsToAlarms) continue; // охранник идёт к кнопке, а не к точке сбора

                Vector3 spot = center + new Vector3(Random.Range(-1.2f, 1.6f), 0f, Random.Range(-2.2f, 2.2f));
                npc.Evacuate(spot, evacuateSeconds);
                npc.Say(Shouts[Random.Range(0, Shouts.Length)], 2.4f);
            }

            Progress.SetPrankDone(PrankIds.FireAlarm);
            GameEvents.RaiseAlarm(transform.position);
            GameEvents.RaisePrankScored(stockDelta, "FIRE ALARM!");
            return true;
        }

        private void OnGUI()
        {
            if (Time.time > flashUntil) return;
            if (Event.current.type != EventType.Repaint) return;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);

            Color previous = GUI.color;
            GUI.color = new Color(1f, 0.1f, 0.1f, 0.05f + 0.10f * pulse);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;

            if (style == null)
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            style.fontSize = Mathf.RoundToInt(Screen.height * 0.035f);
            style.normal.textColor = new Color(1f, 0.25f, 0.2f, 0.6f + 0.4f * pulse);
            GUI.Label(new Rect(0f, Screen.height * 0.12f, Screen.width, Screen.height * 0.06f), "FIRE ALARM!", style);
        }
    }
}
