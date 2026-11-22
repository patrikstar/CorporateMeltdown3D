using System;
using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Предметы, которые игрок берёт с собой из квартиры. Количество ограничено слотами сумки.
    /// Хранится в PlayerPrefs; на уровне компании инвентарь стартует с этими предметами.
    /// </summary>
    public static class Loadout
    {
        public const int Slots = 2;
        private const string Key = "loadout";

        private static List<ItemKind> cache;

        private static readonly ItemKind[] baseAvailable =
            { ItemKind.BananaPeel, ItemKind.WetFloorSign, ItemKind.SaltShaker, ItemKind.BlankDrive };
        private static readonly ItemKind[] withFlash =
            { ItemKind.BananaPeel, ItemKind.WetFloorSign, ItemKind.SaltShaker, ItemKind.BlankDrive, ItemKind.FlashDrive };

        /// <summary>Что можно положить в сумку. Вирусная флешка доступна, только если она сделана дома.</summary>
        public static ItemKind[] Available => Progress.FlashDrives > 0 ? withFlash : baseAvailable;

        /// <summary>Убирает из сумки флешку, которой больше нет в запасе.</summary>
        public static void Refresh()
        {
            if (cache == null) Load();
            if (Progress.FlashDrives <= 0 && cache.Remove(ItemKind.FlashDrive)) Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cache = null;
        }

        public static IReadOnlyList<ItemKind> Items
        {
            get
            {
                if (cache == null) Load();
                return cache;
            }
        }

        public static bool IsFull => Items.Count >= Slots;

        public static bool Contains(ItemKind kind)
        {
            if (cache == null) Load();
            return cache.Contains(kind);
        }

        /// <summary>Кладёт предмет в сумку или достаёт. false, если класть некуда.</summary>
        public static bool Toggle(ItemKind kind)
        {
            if (cache == null) Load();

            if (cache.Contains(kind))
            {
                cache.Remove(kind);
                Save();
                return true;
            }

            if (cache.Count >= Slots) return false;
            cache.Add(kind);
            Save();
            return true;
        }

        private static void Load()
        {
            cache = new List<ItemKind>();
            string raw = PlayerPrefs.GetString(Key, "");
            foreach (string part in raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!int.TryParse(part, out int v) || !Enum.IsDefined(typeof(ItemKind), v)) continue;
                var kind = (ItemKind)v;
                if (kind == ItemKind.FlashDrive && Progress.FlashDrives <= 0) continue;
                if (!cache.Contains(kind) && cache.Count < Slots) cache.Add(kind);
            }
        }

        private static void Save()
        {
            var parts = new string[cache.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = ((int)cache[i]).ToString();
            PlayerPrefs.SetString(Key, string.Join(",", parts));
            PlayerPrefs.Save();
        }
    }
}
