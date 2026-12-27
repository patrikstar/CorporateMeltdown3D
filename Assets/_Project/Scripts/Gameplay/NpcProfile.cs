using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>Роль NPC для событий и смены дня: кто идёт на встречу, кто уходит домой, кто патрулирует ночью.</summary>
    public enum NpcRole { Worker, Runner, Boss, Secretary, Guard, Driver }

    /// <summary>
    /// Данные роли NPC: скорость, зрение, реакция на пранки и реплики. Один профиль на архетип
    /// (охранник, босс, секретарь, сотрудник...). Ассеты лежат в Assets/_Project/Data/Npcs.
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
        [Tooltip("0 = не водит взглядом, стоит прямо")]
        public float scanAngle;
        public float scanSpeed = 1.5f;

        [Header("Role")]
        [Tooltip("Не видит и не ловит игрока, пока не сработает первый пранк")]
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
        [Tooltip("true: вместо поимки игрока останавливается и ругается")]
        public bool scoldsInsteadOfCatching;
        public string[] scoldPhrases;
        public float scoldCooldown = 8f;
        public float scoldDuration = 2.2f;
        public string[] chatterPhrases;
        public float chatterRadius = 2.6f;
        public float chatterCooldown = 14f;
    }
}
