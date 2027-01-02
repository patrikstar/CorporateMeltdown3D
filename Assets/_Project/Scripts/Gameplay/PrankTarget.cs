using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// An office object a prank works on (coffee machine, server rack). The player taps it (with the needed
    /// item selected, if any), walks up and uses it. The trigger collider on this object catches the tap.
    /// </summary>
    public abstract class PrankTarget : MonoBehaviour
    {
        [SerializeField] protected float reach = 1.8f;

        public float Reach => reach;
        public virtual bool NeedsItem => false;
        public virtual ItemKind RequiredItem => ItemKind.BananaPeel;

        /// <summary>Whether the selected item fits this object. Overridden when several items do.</summary>
        public virtual bool Accepts(ItemKind kind)
        {
            return NeedsItem && kind == RequiredItem;
        }

        /// <summary>Runs the prank. true if it worked (then the item, if one is needed, is spent).</summary>
        public abstract bool TryUse();
    }
}
