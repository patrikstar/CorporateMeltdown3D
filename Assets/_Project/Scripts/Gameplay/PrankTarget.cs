using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Объект в офисе, на котором работает пранк (кофемашина, серверная стойка).
    /// Игрок тапает по нему (если нужен предмет, предмет должен быть выбран), подходит и применяет.
    /// Тап ловит триггерный коллайдер на этом объекте.
    /// </summary>
    public abstract class PrankTarget : MonoBehaviour
    {
        [SerializeField] protected float reach = 1.8f;

        public float Reach => reach;
        public virtual bool NeedsItem => false;
        public virtual ItemKind RequiredItem => ItemKind.BananaPeel;

        /// <summary>Подходит ли выбранный предмет этому объекту. Для нескольких предметов переопределяется.</summary>
        public virtual bool Accepts(ItemKind kind)
        {
            return NeedsItem && kind == RequiredItem;
        }

        /// <summary>Применить пранк. true, если сработало (тогда предмет, если он нужен, тратится).</summary>
        public abstract bool TryUse();
    }
}
