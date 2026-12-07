using UnityEngine;

namespace MB13.Aipocalypse.Core.EquipmentSystem
{
    // Worn in the Head, Body or Face gear slot: takes its share off every hit the player takes (ArmourRule).
    [CreateAssetMenu(fileName = "Armour", menuName = "Aipocalypse/Items/Armour")]
    public sealed class ArmourDefinition : ItemDefinition
    {
        [SerializeField, Tooltip("The gear slot it's worn in: Head, Body or Face")] ItemCategory _slot = ItemCategory.Body;
        [SerializeField, Range(0f, 0.9f), Tooltip("Share taken off every hit while worn (0.2 = 20% less damage)")] float _reduction = 0.2f;

        public float Reduction => _reduction;

        public override ItemCategory Category => _slot;
    }
}
