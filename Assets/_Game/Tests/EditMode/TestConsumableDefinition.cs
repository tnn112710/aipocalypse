using MB13.Aipocalypse.Core.EquipmentSystem;

namespace MB13.Aipocalypse.Tests
{
    // A stackable item that goes in a hotbar slot but isn't held, for EquipmentTests' stacking rules.
    public sealed class TestConsumableDefinition : ItemDefinition
    {
        public override ItemCategory Category => ItemCategory.Melee;
    }
}
