using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// NPC role for events and the change of day: who goes to a meeting, who goes home, who patrols at night.
    /// </summary>
    public enum NpcRole { Worker, Runner, Boss, Secretary, Guard, Driver }

    /// <summary>
    /// Data of an NPC role: speed, sight, reaction to pranks and lines. One profile per archetype (guard, boss,
    /// secretary, employee...). Assets are in Assets/_Project/Data/Npcs.
    /// </summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/NPC Profile", fileName = "NpcProfile")]
    public class NpcProfile : ScriptableObject
    {
        [Header("Identity")]
        public NpcRole role = NpcRole.Worker;

        [Header("Movement")]
        public float speed = 1.5f;

        [Header("Vision")]
        public bool canSeePlayer;
        public float viewDistance = 6f;
        public float viewAngle = 70f;
        [Tooltip("0 = does not look around, faces straight ahead")]
        public float scanAngle;
        public float scanSpeed = 1.5f;

        [Header("Role")]
        [Tooltip("Does not see or catch the player until the first prank")]
        public bool dormantUntilPrank;
        public bool respondsToAlarms;
        public float alarmSpeedMultiplier = 1.8f;
        public float investigateWait = 3f;

        [Header("Prank reaction")]
        public float slipStockDelta = -1f;
        public string slipLabel = "OOPS!";

        [Header("Daily routine")]
        public NpcRoutineKind routine = NpcRoutineKind.None;
        public float routineMinInterval = 25f;
        public float routineMaxInterval = 60f;

        [Header("Dialogue")]
        [Tooltip("true: stops and scolds the player instead of catching them")]
        public bool scoldsInsteadOfCatching;
        public string[] scoldPhrases;
        public float scoldCooldown = 8f;
        public float scoldDuration = 2.2f;
        public string[] chatterPhrases;
        public float chatterRadius = 2.6f;
        public float chatterCooldown = 14f;
    }
}
