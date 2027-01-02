using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    public enum HotspotKind { Door, PlanBoard, Stash, Wardrobe, Computer }

    /// <summary>
    /// Точка взаимодействия в квартире. Переиспользует механику PrankTarget: тап по триггеру, игрок
    /// подходит и действие срабатывает. Объект стоит в точке, откуда пользуются (на полу), а коллайдер охватывает мебель.
    /// </summary>
    public class ApartmentHotspot : PrankTarget
    {
        public static readonly List<ApartmentHotspot> All = new List<ApartmentHotspot>();

        [SerializeField] private HotspotKind kind;
        [SerializeField] private string label = "";
        [SerializeField] private Color accent = Color.white;
        [SerializeField] private Vector3 labelOffset = new Vector3(0f, 2.6f, 0f);

        public HotspotKind Kind => kind;
        public string Label => label;
        public Color Accent => accent;
        public Vector3 LabelWorldPosition => transform.position + labelOffset;

        public void Configure(HotspotKind hotspotKind, string text, Color color, Vector3 labelLocalOffset, float useReach)
        {
            kind = hotspotKind;
            label = text;
            accent = color;
            labelOffset = labelLocalOffset;
            reach = useReach;
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        /// <summary>Домашний компьютер: мини-игра, в награду готовая вирусная флешка (до MaxFlashDrives).</summary>
        private static void BuildVirus()
        {
            if (Progress.FlashDrives >= Progress.MaxFlashDrives)
            {
                ApartmentHud.Toast(Loc.F("The drive case is full ({0}). Use one at work first.", Progress.MaxFlashDrives));
                return;
            }

            HackTerminal.OpenMemory("BUILDING A VIRUS", 3, 3, 3, mistakes =>
            {
                if (mistakes < 0) return;
                Progress.AddFlashDrive();
                ApartmentHud.Toast("Virus drive ready! Take it from the gear closet.");
            });
        }

        public override bool TryUse()
        {
            switch (kind)
            {
                case HotspotKind.Door: ApartmentFlow.StartLevel(); break;
                case HotspotKind.PlanBoard: ApartmentFlow.RequestPlan(); break;
                case HotspotKind.Stash: ApartmentFlow.RequestStash(); break;
                case HotspotKind.Wardrobe: ApartmentFlow.RequestWardrobe(); break;
                case HotspotKind.Computer: BuildVirus(); break;
            }
            return true;
        }
    }
}
