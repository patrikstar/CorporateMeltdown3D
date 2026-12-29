using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Офисный компьютер, к которому можно вставить флешку. Игрок садится за стол (если место свободно) и:
    /// с вирусной флешкой заливает вирус (компьютер ломается, сотрудник паникует, когда вернётся);
    /// с пустой флешкой копирует данные в мини-игре (даёт очки акций сразу). Один компьютер используется один раз.
    /// </summary>
    public class ComputerTarget : PrankTarget
    {
        [SerializeField] private Renderer screen;
        [SerializeField] private float seatSearchRadius = 1.6f;
        [SerializeField] private float reactRadius = 1.9f;
        [SerializeField] private float reactDelay = 0.7f;

        private bool hacked;
        private bool copied;
        private bool busy;
        private bool watchOwner;
        private float arrivedAt = -1f;
        private NpcController arrivedNpc;
        private Color originalColor;

        public override bool NeedsItem => true;
        public override ItemKind RequiredItem => ItemKind.FlashDrive;

        public override bool Accepts(ItemKind kind)
        {
            return kind == ItemKind.FlashDrive || kind == ItemKind.BlankDrive;
        }

        public void Configure(Renderer screenRenderer)
        {
            screen = screenRenderer;
            reach = 1.6f;
        }

        private void Start()
        {
            if (screen != null) originalColor = screen.material.color;
        }

        private Seat FindSeat()
        {
            Seat best = null;
            float bestDistance = seatSearchRadius;
            foreach (Seat s in Seat.All)
            {
                if (s.Kind != SeatKind.Chair) continue;
                Vector3 d = s.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < bestDistance)
                {
                    bestDistance = d.magnitude;
                    best = s;
                }
            }
            return best;
        }

        public override bool TryUse()
        {
            PlayerController player = PlayerController.Instance;
            Inventory inventory = Inventory.Instance;
            if (player == null || inventory == null || !inventory.HasSelection || busy) return false;

            ItemKind kind = inventory.Selected;
            if (!Accepts(kind)) return false;

            // Каждой флешкой можно воспользоваться один раз на компьютер, но обеими на одном можно.
            if ((kind == ItemKind.FlashDrive && hacked) || (kind == ItemKind.BlankDrive && copied))
            {
                PlayerController.Notify(kind == ItemKind.FlashDrive ? "This computer is already hacked" : "Data already copied from this computer");
                return false;
            }

            Seat seat = FindSeat();
            if (seat == null) return false;

            bool seatedHere = seat.Occupant == player.transform;
            if (!seatedHere && seat.IsOccupied)
            {
                PlayerController.Notify("Someone is sitting here!");
                return false;
            }

            if (!seatedHere) player.Sit(seat);

            busy = true;
            if (kind == ItemKind.FlashDrive)
                HackTerminal.OpenProgress("UPLOADING VIRUS", 3.5f, result => OnHackDone(result));
            else
                HackTerminal.OpenMemory("COPYING DATA", 3, 2, 2, result => OnCopyDone(result));

            return false; // предмет тратится по результату, а не при тапе
        }

        private void OnHackDone(int result)
        {
            busy = false;
            if (result < 0) return;

            Inventory inventory = Inventory.Instance;
            if (inventory != null) inventory.Consume(ItemKind.FlashDrive);
            Progress.UseFlashDrive();
            Loadout.Refresh();

            hacked = true;
            watchOwner = true;
            if (screen != null) screen.material.color = new Color(0.9f, 0.1f, 0.12f);

            GameEvents.RaisePrankPerformed(PrankIds.Hack);
            GameEvents.RaisePrankScored(-2f, "SYSTEM HACKED!");
        }

        private void OnCopyDone(int mistakes)
        {
            busy = false;
            if (mistakes < 0) return;

            Inventory inventory = Inventory.Instance;
            if (inventory != null) inventory.Consume(ItemKind.BlankDrive);

            copied = true;
            if (screen != null && !hacked) screen.material.color = new Color(0.2f, 0.5f, 1f);

            string label = mistakes == 0 ? "PERFECT COPY!" : "DATA COPIED!";
            float delta = mistakes == 0 ? -2f : (mistakes == 1 ? -1.5f : -1f);

            GameEvents.RaisePrankPerformed(PrankIds.Copy);
            GameEvents.RaisePrankScored(delta, label);
        }

        private void Update()
        {
            if (!watchOwner) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            // Первый сотрудник, подошедший к сломанному компьютеру, пугается.
            NpcController near = null;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State != NpcState.Waiting && npc.State != NpcState.Patrol) continue;

                Vector3 d = npc.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude <= reactRadius)
                {
                    near = npc;
                    break;
                }
            }

            if (near == null)
            {
                arrivedNpc = null;
                arrivedAt = -1f;
                return;
            }

            if (near != arrivedNpc)
            {
                arrivedNpc = near;
                arrivedAt = Time.time;
                return;
            }

            if (Time.time - arrivedAt < reactDelay) return;

            near.Slip(2.8f);
            near.Say("MY COMPUTER! IT'S HACKED!!", 2.8f); // после Slip: он прячет облачко
            GameEvents.RaisePrankScored(near.SlipStockDelta, "PANIC!");
            watchOwner = false;
        }
    }
}
