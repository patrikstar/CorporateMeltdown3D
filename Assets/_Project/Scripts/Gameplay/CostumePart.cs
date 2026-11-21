using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    public enum CostumeRole { Shirt, Pants, Hair, Accent }

    /// <summary>Метка на части модели игрока: какого цвета костюма она.</summary>
    public class CostumePart : MonoBehaviour
    {
        [SerializeField] private CostumeRole role;
        public CostumeRole Role { get => role; set => role = value; }
    }
}
