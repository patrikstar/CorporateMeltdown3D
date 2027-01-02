using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.Core
{
    public enum AttendeeRule { BossAndSome, BossAndAll, Workers, Everyone }

    /// <summary>Template of a company event: the daily schedule is picked from these at random.</summary>
    public class NewsTemplate
    {
        public string id, title, description;
        public VenueKind venue;
        public AttendeeRule attendees;
        public int maxAttendees = 4;
        public float leadMinutes;        // "preparation window": before the start only the marked pranks get the bonus
        public float durationMinutes;
        public float multMin, multMax;
        public string[] boosted = new string[0];
        public string boostedHint;       // short hint for the feed
        public string[] leadLines = new string[0];   // the boss leads the event
        public string[] staffLines = new string[0];  // other participants
        public string[] prankLines = new string[0];  // witnesses of a prank at this event
        public bool applause;                        // the boss gets applause sometimes
    }

    /// <summary>An event of the day with its time and multiplier.</summary>
    public class NewsEvent
    {
        public NewsTemplate template;
        public float start, end, prepStart, announceAt;
        public float multiplier;
        public bool announced, prepAnnounced, reminded, started, ended, gathered;

        /// <summary>Name in the current language.</summary>
        public string Title => Loc.T(template.title);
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
                boosted = new[] { PrankIds.Hack, PrankIds.Copy, PrankIds.SlideSwap, PrankIds.AirHorn }, boostedHint = "Hack or copy a PC before it starts, or swap the slides",
                leadLines = new[] { "Let's circle back to synergy.", "Who approved this budget?!", "Next slide, please.", "We need to do more with less." },
                staffLines = new[] { "Can we take this offline?", "I have a hard stop soon.", "Per my last email...", "Great point, boss.", "Sorry, I was on mute." },
                prankLines = new[] { "Is this on the agenda?", "Put that in the minutes!" }
            },
            new NewsTemplate
            {
                id = "presentation", title = "Investor presentation", venue = VenueKind.Conference, attendees = AttendeeRule.BossAndAll, maxAttendees = 6,
                description = "Everyone is called to present the quarter to investors.",
                leadMinutes = 60f, durationMinutes = 45f, multMin = 3f, multMax = 4f,
                boosted = new[] { PrankIds.SlideSwap, PrankIds.FireAlarm, PrankIds.Hack, PrankIds.ServerCable }, boostedHint = "Swapped slides, a fire alarm or a hacked PC are worth the most",
                leadLines = new[] { "This line goes up. Trust me.", "We are disrupting disruption!", "Ignore the red numbers.", "Our growth is mostly emotional." },
                staffLines = new[] { "Smile at the investors!", "Who made this chart?", "Is that number real?", "Very innovative." },
                prankLines = new[] { "Not in front of the investors!", "It's part of the demo!" },
                applause = true
            },
            new NewsTemplate
            {
                id = "fundraiser", title = "Charity bake sale", venue = VenueKind.Kitchen, attendees = AttendeeRule.Workers, maxAttendees = 4,
                description = "Staff gather in the kitchen for cake and coffee.",
                leadMinutes = 30f, durationMinutes = 40f, multMin = 2f, multMax = 3f,
                boosted = new[] { PrankIds.SaltCoffee, PrankIds.WetFloor, PrankIds.Laxative }, boostedHint = "Spoil the coffee or wet the floor",
                staffLines = new[] { "Who baked this?", "Is it gluten-free?", "It's for charity, take two!", "I'm only here for the cake.", "Best meeting of the week." },
                prankLines = new[] { "Save the cake!", "Not the muffins!" }
            },
            new NewsTemplate
            {
                id = "announcement", title = "All-hands announcement", venue = VenueKind.Lobby, attendees = AttendeeRule.Everyone, maxAttendees = 8,
                description = "The boss makes an announcement and everyone listens.",
                leadMinutes = 0f, durationMinutes = 25f, multMin = 2f, multMax = 3f,
                boosted = new[] { PrankIds.Banana, PrankIds.FireAlarm, PrankIds.Glue }, boostedHint = "Everyone is on their feet: slips hurt more",
                leadLines = new[] { "We are a family here!", "No bonuses. But pizza!", "Exciting changes are coming!", "Weekends are a mindset." },
                staffLines = new[] { "Are we getting fired?", "Did he say pizza?", "Could've been an email.", "I should update my resume." },
                prankLines = new[] { "Is that one of the changes?", "Now that's an announcement!" },
                applause = true
            },
            new NewsTemplate
            {
                id = "inspection", title = "Safety inspection", venue = VenueKind.LoadingDock, attendees = AttendeeRule.BossAndSome, maxAttendees = 4,
                description = "The boss shows an inspector how safe the loading dock is.",
                leadMinutes = 45f, durationMinutes = 45f, multMin = 2f, multMax = 3f,
                boosted = new[] { PrankIds.FallingBoxes, PrankIds.Conveyor, PrankIds.LabelSwap, PrankIds.WetFloor, PrankIds.Forklift, PrankIds.Cargo },
                boostedHint = "Falling boxes, flying pallets or a stolen forklift look terrible",
                leadLines = new[] { "Zero accidents this week. So far.", "That dent was always there.", "Every box is perfectly stable.", "Safety is our middle name." },
                staffLines = new[] { "Where's my hard hat?", "Nobody touch anything!", "Is the inspector writing that down?", "Those boxes look wobbly." },
                prankLines = new[] { "Don't write that down!", "That never happens here!" }
            },
            new NewsTemplate
            {
                id = "telethon", title = "Live telethon", venue = VenueKind.Studio, attendees = AttendeeRule.BossAndAll, maxAttendees = 6,
                description = "The boss and the crew gather in the studio to ask viewers for money.",
                leadMinutes = 30f, durationMinutes = 45f, multMin = 3f, multMax = 4f,
                boosted = new[] { PrankIds.Teleprompter, PrankIds.WindMachine, PrankIds.StudioLights, PrankIds.AirHorn },
                boostedHint = "Anything that breaks in the studio is worth the most",
                leadLines = new[] { "Call now! Operators are bored!", "Every dollar buys me... us a camera.", "Smile, we're live!", "We do it for the viewers. And the yacht." },
                staffLines = new[] { "Is my mic on?", "Which camera do I look at?", "The phones are so quiet.", "Hi, mom!" },
                prankLines = new[] { "Go to commercial!", "Did that go out live?!" },
                applause = true
            },
            new NewsTemplate
            {
                id = "maiden", title = "First flight ceremony", venue = VenueKind.Gate, attendees = AttendeeRule.BossAndAll, maxAttendees = 7,
                description = "The boss opens a new route at Gate B and everyone has to clap.",
                leadMinutes = 30f, durationMinutes = 45f, multMin = 2f, multMax = 3f,
                boosted = new[] { PrankIds.Tug, PrankIds.Carts, PrankIds.Luggage, PrankIds.GateSwap },
                boostedHint = "A crowd in the open hall and a tug with the keys in it",
                leadLines = new[] { "We are only three hours late!", "Legroom is a state of mind.", "The wings are included in the price!", "Please clap. It is in your contract." },
                staffLines = new[] { "Is that the whole plane?", "Do we get free peanuts?", "Who cuts the ribbon?", "I hear an engine." },
                prankLines = new[] { "Is this covered by insurance?", "My flight insurance!" },
                applause = true
            }
        };

        /// <summary>While people wait for the event to start.</summary>
        public static readonly string[] WaitingLines =
        {
            "Is everyone here?", "When do we start?", "Did you read the invite?", "I left my soup in the microwave."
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
