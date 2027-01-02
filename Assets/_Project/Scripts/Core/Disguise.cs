using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.Core
{
    /// <summary>Кем игрок кажется сотрудникам в этом костюме и в этой компании.</summary>
    public enum Standing
    {
        Neutral,   // стажёр: как обычно
        Trusted,   // костюм этой компании: свой человек
        Invisible, // уборщик: на него не смотрят нигде
        OutOfPlace,// костюм другой компании: чужой
        Spectacle  // клоун: его видно издалека
    }

    /// <summary>
    /// Роль игрока на уровне. Зависит от костюма и компании, задаёт дальность зрения NPC и их реплики.
    /// Костюм на уровне не меняется, поэтому PlayerCostume вызывает Refresh один раз при загрузке сцены.
    /// </summary>
    public static class Disguise
    {
        private sealed class Lines
        {
            public string[] staff, guard, boss, reception;
        }

        public static Standing Current { get; private set; }

        private static CostumeDef costume;
        private static Lines lines;

        /// <summary>Босс и ресепшен здороваются с игроком вместо того, чтобы ругать.</summary>
        public static bool IsWelcome => Current == Standing.Trusted;

        /// <summary>Множитель дальности зрения NPC.</summary>
        public static float SightFactor => FactorFor(Current);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = Standing.Neutral;
            costume = default;
            lines = null;
        }

        /// <summary>Пересчитывает роль для текущей сцены. Вне компаний (обучение, квартира) роль обычная.</summary>
        public static void Refresh()
        {
            costume = Costumes.All[Costumes.Selected];
            Current = For(costume, GameSession.Current);
            lines = LinesFor(Current, costume.id);
        }

        public static Standing For(CostumeDef d, CompanyDefinition company)
        {
            if (company == null) return Standing.Neutral;
            if (!string.IsNullOrEmpty(d.company)) return d.company == company.id ? Standing.Trusted : Standing.OutOfPlace;
            return d.standing;
        }

        private static float FactorFor(Standing s)
        {
            switch (s)
            {
                case Standing.Trusted: return 0.6f;
                case Standing.Invisible: return 0.8f;
                case Standing.OutOfPlace: return 1.2f;
                case Standing.Spectacle: return 1.35f;
                default: return 1f;
            }
        }

        /// <summary>Что костюм даёт в этой компании: одна строка для гардероба и начала уровня.</summary>
        public static string Describe(CostumeDef d, CompanyDefinition company)
        {
            string title = Loc.T(d.title);
            switch (For(d, company))
            {
                case Standing.Trusted: return Loc.F("{0}: one of their own. Guards see you only up close.", title);
                case Standing.Invisible: return Loc.F("{0}: people look past you. Guards see a bit less far.", title);
                case Standing.OutOfPlace: return Loc.F("{0}: out of place here. Guards spot you from farther away.", title);
                case Standing.Spectacle: return Loc.F("{0}: impossible to miss. Guards spot you from very far.", title);
                default: return Loc.F("{0}: nobody special. Guards see you as usual.", title);
            }
        }

        // ---------- реплики ----------

        /// <summary>Фраза для NPC этой роли: про костюм с вероятностью chance, иначе обычная из его профиля. null, если сказать нечего.</summary>
        public static string PickLine(NpcRole role, string[] usual, float chance)
        {
            string[] special = lines == null ? null
                : role == NpcRole.Guard ? lines.guard
                : role == NpcRole.Boss ? lines.boss
                : role == NpcRole.Secretary ? lines.reception
                : lines.staff;

            bool hasSpecial = special != null && special.Length > 0;
            string line = hasSpecial && Random.value < chance ? null : PickUsual(usual);
            if (line == null && hasSpecial) line = special[Random.Range(0, special.Length)];
            return line != null && line.Contains("{0}") ? Loc.F(line, Loc.T(costume.title)) : line;
        }

        /// <summary>Обычная фраза. Стажёром называют только того, кто одет стажёром.</summary>
        private static string PickUsual(string[] usual)
        {
            if (usual == null || usual.Length == 0) return null;

            int start = Random.Range(0, usual.Length);
            for (int i = 0; i < usual.Length; i++)
            {
                string line = usual[(start + i) % usual.Length];
                if (Current == Standing.Neutral || line.IndexOf("intern", System.StringComparison.OrdinalIgnoreCase) < 0) return line;
            }
            return null;
        }

        private static Lines LinesFor(Standing s, string costumeId)
        {
            switch (s)
            {
                case Standing.Trusted: return TrustedLines.TryGetValue(costumeId, out Lines own) ? own : null;
                case Standing.Invisible: return InvisibleLines;
                case Standing.Spectacle: return SpectacleLines;
                case Standing.OutOfPlace: return OutOfPlaceLines;
                default: return null;
            }
        }

        private static readonly Dictionary<string, Lines> TrustedLines = new Dictionary<string, Lines>
        {
            ["hacker"] = new Lines
            {
                staff = new[] { "The Wi-Fi is down again!", "I already turned it off and on.", "You're a wizard!", "Can you fix my laptop after lunch?" },
                guard = new[] { "Server room's that way.", "My password is 'password'. Is that bad?" },
                boss = new[] { "My favourite engineer!", "Is the app ready? Looks ready!", "Do whatever you need, genius." },
                reception = new[] { "IT? Finally!", "Go right in, the printer is waiting." }
            },
            ["executive"] = new Lines
            {
                staff = new[] { "Look busy, it's head office!", "Good morning! Great tie!", "I was just about to start working.", "Are we getting fired?" },
                guard = new[] { "All quiet today.", "Good to see you, boss.", "After you." },
                boss = new[] { "Head office! What a surprise!", "The numbers are great, I promise!", "Coffee? Golf? Anything?" },
                reception = new[] { "Welcome! No need to sign in.", "Mr. Hale will be delighted!" }
            },
            ["loader"] = new Lines
            {
                staff = new[] { "Morning! Dock three is yours.", "Lift with your legs!", "Nice hard hat.", "Break in ten?" },
                guard = new[] { "Shift started already?", "Watch the forklift.", "Carry on." },
                boss = new[] { "Finally, someone in a hard hat!", "That's how you dress for work!", "Keep those boxes moving!" },
                reception = new[] { "Deliveries on the left.", "Sign for this one later." }
            },
            ["anchor"] = new Lines
            {
                staff = new[] { "Love your show!", "You're on in five!", "That hair! How?", "Can I get an autograph?" },
                guard = new[] { "My mum watches you every night.", "Go ahead, star.", "Big fan." },
                boss = new[] { "There's my star!", "The ratings love you!", "Smile! Always smile!" },
                reception = new[] { "Makeup is ready for you!", "You're on the call sheet, go on.", "Quiet, please, talent walking!" }
            },
            ["pilot"] = new Lines
            {
                staff = new[] { "Captain, are we late?", "Is it going to be bumpy?", "Safe flight!", "Finally, a pilot!" },
                guard = new[] { "Morning, Captain.", "Crew lane is open.", "Fly safe." },
                boss = new[] { "Captain! Blame the weather, please!", "You do have a plane, right?", "On time? Don't spoil them!" },
                reception = new[] { "Crew goes first, Captain.", "Your plane is somewhere, Captain.", "No boarding pass needed!" }
            }
        };

        private static readonly Lines InvisibleLines = new Lines
        {
            staff = new[] { "You missed a spot.", "Careful, it's wet there.", "Was someone here?", "The bin is full." },
            guard = new[] { "Just the cleaner.", "Mind my boots." },
            boss = new[] { "Don't you have floors to clean?", "This floor could be shinier!", "Mop faster!" },
            reception = new[] { "The cleaning closet is back there.", "Wipe your feet!" }
        };

        private static readonly Lines SpectacleLines = new Lines
        {
            staff = new[] { "Whose birthday is it?", "Ha! Love the wig!", "I'm scared of clowns.", "Do the balloon thing!" },
            guard = new[] { "I can see you from space.", "I've got my eye on you, Bozo." },
            boss = new[] { "A clown?! We have enough of those!", "Who ordered this?!", "This is a serious company!" },
            reception = new[] { "The party is NOT here!", "Do you have an appointment... to juggle?" }
        };

        // {0}: название костюма.
        private static readonly Lines OutOfPlaceLines = new Lines
        {
            staff = new[] { "{0}? Here?", "Are you lost?", "Wrong building?", "Who are you again?" },
            guard = new[] { "{0}? I'll remember that face.", "You don't work here, do you?" },
            boss = new[] { "{0}?! Who let you in?!", "You're not one of mine!", "What is this costume?!" },
            reception = new[] { "{0}? You're not on my list.", "Nobody called for you!", "Wrong address, I think." }
        };
    }
}
