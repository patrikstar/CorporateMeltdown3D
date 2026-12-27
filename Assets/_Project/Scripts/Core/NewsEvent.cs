using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.Core
{
    public enum AttendeeRule { BossAndSome, BossAndAll, Workers, Everyone }

    /// <summary>Шаблон события компании: из них каждый день случайно собирается расписание.</summary>
    public class NewsTemplate
    {
        public string id, title, description;
        public VenueKind venue;
        public AttendeeRule attendees;
        public int maxAttendees = 4;
        public float leadMinutes;        // «окно подготовки»: до начала бонус получают только отмеченные пранки
        public float durationMinutes;
        public float multMin, multMax;
        public string[] boosted = new string[0];
        public string boostedHint;       // короткая подсказка для ленты
    }

    /// <summary>Событие дня с конкретным временем и множителем.</summary>
    public class NewsEvent
    {
        public NewsTemplate template;
        public float start, end, prepStart, announceAt;
        public float multiplier;
        public bool announced, prepAnnounced, reminded, started, ended, gathered;

        public string Title => template.title;
        public bool Important => multiplier >= 3f;
    }

    public static class NewsLibrary
    {
        public static readonly List<NewsTemplate> Templates = new List<NewsTemplate>
        {
            new NewsTemplate
            {
                id = "meeting", title = "Board meeting", venue = VenueKind.Conference, attendees = AttendeeRule.BossAndSome, maxAttendees = 3,
                description = "The boss and a few staff gather in the conference room.",
                leadMinutes = 90f, durationMinutes = 60f, multMin = 2f, multMax = 3f,
                boosted = new[] { PrankIds.Hack, PrankIds.Copy }, boostedHint = "Hack or copy the boss's PC before it starts"
            },
            new NewsTemplate
            {
                id = "presentation", title = "Investor presentation", venue = VenueKind.Conference, attendees = AttendeeRule.BossAndAll, maxAttendees = 6,
                description = "Everyone is called to present the quarter to investors.",
                leadMinutes = 60f, durationMinutes = 45f, multMin = 3f, multMax = 4f,
                boosted = new[] { PrankIds.FireAlarm, PrankIds.Hack, PrankIds.ServerCable }, boostedHint = "Fire alarm or a hacked PC is worth the most"
            },
            new NewsTemplate
            {
                id = "fundraiser", title = "Charity bake sale", venue = VenueKind.Kitchen, attendees = AttendeeRule.Workers, maxAttendees = 4,
                description = "Staff gather in the kitchen for cake and coffee.",
                leadMinutes = 30f, durationMinutes = 40f, multMin = 2f, multMax = 3f,
                boosted = new[] { PrankIds.SaltCoffee, PrankIds.WetFloor }, boostedHint = "Spoil the coffee or wet the floor"
            },
            new NewsTemplate
            {
                id = "announcement", title = "All-hands announcement", venue = VenueKind.Lobby, attendees = AttendeeRule.Everyone, maxAttendees = 8,
                description = "The boss makes an announcement and everyone listens.",
                leadMinutes = 0f, durationMinutes = 25f, multMin = 2f, multMax = 3f,
                boosted = new[] { PrankIds.Banana, PrankIds.FireAlarm }, boostedHint = "Everyone is on their feet: slips hurt more"
            },
            new NewsTemplate
            {
                id = "inspection", title = "Safety inspection", venue = VenueKind.LoadingDock, attendees = AttendeeRule.BossAndSome, maxAttendees = 4,
                description = "The boss shows an inspector how safe the loading dock is.",
                leadMinutes = 45f, durationMinutes = 45f, multMin = 2f, multMax = 3f,
                boosted = new[] { PrankIds.FallingBoxes, PrankIds.Conveyor, PrankIds.WetFloor }, boostedHint = "Falling boxes or a broken conveyor look terrible"
            }
        };

        public static readonly string[] Flavor =
        {
            "Reminder: the printer is not a toy.",
            "IT: please stop using 'password123'.",
            "Someone keeps taking food from the fridge. Again.",
            "HR: the new motivational poster is in the hallway.",
            "Rumor: the CEO bought a third yacht.",
            "Cleaning crew: mind the wet floors.",
            "The coffee machine has been refilled. Cheers!",
            "Market watch: analysts are 'cautiously optimistic'.",
            "Facilities: the elevator is still 'temporarily' out of order."
        };
    }
}
