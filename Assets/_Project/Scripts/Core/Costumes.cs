using System;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>A costume: its look and the role it gives (see Disguise).</summary>
    public struct CostumeDef
    {
        public string id, title, hint;
        public Color shirt, pants, hair, accent;
        public bool cap, tie, glasses, wig;
        public string company;         // id of the company where it makes the player an insider: unlocks together with that level (or empty)
        public Standing standing;      // role of a costume that has no company of its own
        public string unlockCompany;   // id of the company that must be completed to unlock it (or empty)
        public int unlockCount;        // or the number of completed companies
    }

    /// <summary>The list of costumes, the player's choice and the unlock rules.</summary>
    public static class Costumes
    {
        public static event Action Changed;

        public static readonly CostumeDef[] All =
        {
            new CostumeDef
            {
                id = "intern", title = "Intern", hint = "The classic. Cap and a cheap shirt.",
                shirt = new Color(0.2f, 0.75f, 0.95f), pants = new Color(0.15f, 0.2f, 0.4f),
                hair = new Color(0.30f, 0.20f, 0.12f), accent = new Color(0.1f, 0.4f, 0.7f), cap = true
            },
            new CostumeDef
            {
                id = "janitor", title = "Janitor", hint = "Nobody looks at the cleaner. Anywhere.",
                shirt = new Color(0.32f, 0.5f, 0.62f), pants = new Color(0.28f, 0.42f, 0.54f),
                hair = new Color(0.12f, 0.10f, 0.09f), accent = new Color(0.95f, 0.78f, 0.2f), cap = true,
                standing = Standing.Invisible, unlockCompany = "garage"
            },
            new CostumeDef
            {
                id = "hacker", title = "IT Guy", hint = "Hoodie, glasses, zero social skills.",
                shirt = new Color(0.16f, 0.16f, 0.2f), pants = new Color(0.2f, 0.22f, 0.3f),
                hair = new Color(0.85f, 0.70f, 0.30f), accent = new Color(0.2f, 0.9f, 0.4f), glasses = true,
                company = "garage"
            },
            new CostumeDef
            {
                id = "loader", title = "Loader", hint = "Hi-vis shirt and a hard hat.",
                shirt = new Color(1f, 0.55f, 0.1f), pants = new Color(0.24f, 0.28f, 0.36f),
                hair = new Color(0.30f, 0.20f, 0.12f), accent = new Color(1f, 0.85f, 0.15f), cap = true,
                company = "warehouse"
            },
            new CostumeDef
            {
                id = "anchor", title = "TV Anchor", hint = "Navy suit, perfect hair, zero facts.",
                shirt = new Color(0.13f, 0.2f, 0.42f), pants = new Color(0.1f, 0.14f, 0.28f),
                hair = new Color(0.55f, 0.25f, 0.12f), accent = new Color(1f, 0.45f, 0.15f), tie = true,
                company = "tvstudio"
            },
            new CostumeDef
            {
                id = "pilot", title = "Pilot", hint = "Everyone trusts the captain's cap.",
                shirt = new Color(0.95f, 0.96f, 0.98f), pants = new Color(0.1f, 0.13f, 0.26f),
                hair = new Color(0.30f, 0.20f, 0.12f), accent = new Color(0.12f, 0.16f, 0.34f), cap = true, tie = true,
                company = "airport"
            },
            new CostumeDef
            {
                id = "executive", title = "Executive", hint = "Red tie. Must be from head office.",
                shirt = new Color(0.93f, 0.93f, 0.96f), pants = new Color(0.12f, 0.12f, 0.16f),
                hair = new Color(0.12f, 0.10f, 0.09f), accent = new Color(0.78f, 0.1f, 0.15f), tie = true,
                company = "acme"
            },
            new CostumeDef
            {
                id = "clown", title = "Party Clown", hint = "Bright wig. Maximum chaos.",
                shirt = new Color(1f, 0.85f, 0.2f), pants = new Color(0.85f, 0.2f, 0.3f),
                hair = new Color(0.25f, 0.85f, 0.5f), accent = new Color(0.9f, 0.2f, 0.2f), wig = true,
                standing = Standing.Spectacle, unlockCount = 2
            }
        };

        private const string Key = "costume";

        public static int Selected
        {
            get
            {
                string id = PlayerPrefs.GetString(Key, All[0].id);
                for (int i = 0; i < All.Length; i++)
                    if (All[i].id == id && IsUnlocked(i)) return i;
                return 0;
            }
        }

        public static void Select(int index)
        {
            if (index < 0 || index >= All.Length || !IsUnlocked(index)) return;
            PlayerPrefs.SetString(Key, All[index].id);
            PlayerPrefs.Save();
            if (Changed != null) Changed();
        }

        public static int CompaniesDone
        {
            get
            {
                CompanyDatabase db = CompanyDatabase.Instance;
                if (db == null) return 0;
                int n = 0;
                foreach (CompanyDefinition c in db.companies)
                    if (c != null && Progress.IsCompanyDone(c.id)) n++;
                return n;
            }
        }

        public static bool IsUnlocked(int index)
        {
            CostumeDef d = All[index];
            if (!string.IsNullOrEmpty(d.company))
            {
                CompanyDefinition c = FindCompany(d.company);
                return c != null && (CompanyDatabase.Instance.IsUnlocked(c) || Progress.IsCompanyDone(c.id));
            }
            if (!string.IsNullOrEmpty(d.unlockCompany)) return Progress.IsCompanyDone(d.unlockCompany);
            if (d.unlockCount > 0) return CompaniesDone >= d.unlockCount;
            return true;
        }

        public static string UnlockText(int index)
        {
            CostumeDef d = All[index];
            if (!string.IsNullOrEmpty(d.company))
            {
                CompanyDefinition c = FindCompany(d.company);
                return c != null ? Loc.F("Opens with {0}", Loc.T(c.displayName)) : Loc.T("Opens with its company");
            }
            if (!string.IsNullOrEmpty(d.unlockCompany))
            {
                CompanyDefinition c = FindCompany(d.unlockCompany);
                return c != null ? Loc.F("Beat {0}", Loc.T(c.displayName)) : Loc.T("Beat a company");
            }
            if (d.unlockCount > 0) return Loc.F("Beat {0} companies", d.unlockCount);
            return "";
        }

        private static CompanyDefinition FindCompany(string id)
        {
            CompanyDatabase db = CompanyDatabase.Instance;
            if (db == null) return null;
            foreach (CompanyDefinition c in db.companies)
                if (c != null && c.id == id) return c;
            return null;
        }

        /// <summary>The costume that makes the player an insider in this company, or -1.</summary>
        public static int ForCompany(CompanyDefinition company)
        {
            if (company == null) return -1;
            for (int i = 0; i < All.Length; i++)
                if (All[i].company == company.id) return i;
            return -1;
        }

        /// <summary>Unlocked, but the player has not seen it in the wardrobe yet.</summary>
        public static bool IsNew(int index)
        {
            return index > 0 && IsUnlocked(index) && PlayerPrefs.GetInt("costume_seen_" + All[index].id, 0) == 0;
        }

        public static void MarkAllSeen()
        {
            for (int i = 0; i < All.Length; i++)
                if (IsNew(i)) PlayerPrefs.SetInt("costume_seen_" + All[i].id, 1);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
        }
    }
}
