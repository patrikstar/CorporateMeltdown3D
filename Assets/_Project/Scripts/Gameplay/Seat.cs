using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    public enum SeatKind { Chair, Sofa, Bed }

    /// <summary>
    /// A place to sit: chair, sofa, bed. A tap on it: the player walks up and sits down. Reuses PrankTarget
    /// (tap on the trigger, approach, action). It is on the floor at the sitting point. The sitting person
    /// faces the Y rotation of the object.
    /// </summary>
    public class Seat : PrankTarget
    {
        public static readonly List<Seat> All = new List<Seat>();

        [SerializeField] private SeatKind kind;
        [SerializeField] private float sitHeight;

        public Transform Occupant { get; set; }
        public NpcController Reservation { get; set; }

        public SeatKind Kind => kind;
        public Vector3 SitPosition => transform.position + Vector3.up * sitHeight;
        public float Yaw => transform.eulerAngles.y;

        /// <summary>
        /// Where the person stands: behind the chair (the desk is in front) or in front of the sofa or bed.
        /// </summary>
        public Vector3 StandPosition
        {
            get
            {
                Vector3 fwd = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
                return kind == SeatKind.Chair ? transform.position - fwd * 0.75f : transform.position + fwd * 0.9f;
            }
        }

        public bool IsOccupied
        {
            get
            {
                if (Occupant != null || Reservation != null) return true;
                for (int i = 0; i < NpcController.All.Count; i++)
                {
                    Vector3 d = NpcController.All[i].transform.position - transform.position;
                    d.y = 0f;
                    if (d.magnitude < 0.55f) return true;
                }
                return false;
            }
        }

        public void Configure(SeatKind seatKind, float height)
        {
            kind = seatKind;
            sitHeight = height;
            reach = seatKind == SeatKind.Chair ? 1.0f : 1.4f;
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        /// <summary>An air horn can be hidden under any seat except a bed.</summary>
        public override bool Accepts(ItemKind item)
        {
            return item == ItemKind.AirHorn && kind != SeatKind.Bed;
        }

        public override bool TryUse()
        {
            PlayerController player = PlayerController.Instance;
            if (player == null) return false;

            Inventory inventory = Inventory.Instance;
            if (inventory != null && inventory.HasSelection && Accepts(inventory.Selected))
            {
                if (IsOccupied) PlayerController.Notify("Someone is sitting here!");
                else if (AirHornTrap.Plant(this, player.TrapMaterial)) inventory.ConsumeSelected();
                return false;
            }

            if (IsOccupied) return false;
            player.Sit(this);
            return true;
        }
    }
}
