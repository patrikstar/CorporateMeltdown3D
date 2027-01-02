using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    public enum CostumeRole { Shirt, Pants, Hair, Accent }

    /// <summary>Marks which costume colour a part of the player's model uses.</summary>
    public class CostumePart : MonoBehaviour
    {
        [SerializeField] private CostumeRole role;
        public CostumeRole Role { get => role; set => role = value; }
    }
}
