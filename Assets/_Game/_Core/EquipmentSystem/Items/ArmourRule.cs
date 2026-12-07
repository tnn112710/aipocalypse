using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EquipmentSystem
{
    // Player armour (proposal of 2026-12-07, numbers on the ArmourDefinition assets): the worn pieces' shares add up, damage
    // taken never drops below Floor, and falls aren't reduced.
    public static class ArmourRule
    {
        public const float Floor = 0.4f;

        public static float TotalReduction(IReadOnlyList<ItemDefinition> worn)
        {
            float total = 0f;
            for (int i = 0; i < worn.Count; i++)
                if (worn[i] is ArmourDefinition armour)
                    total += armour.Reduction;
            return total;
        }

        // The total reduction of what's worn in `gear`.
        public static float TotalReduction(ItemContainer gear)
        {
            float total = 0f;
            for (int i = 0; i < gear.Count; i++)
                if (gear[i]?.Definition is ArmourDefinition armour)
                    total += armour.Reduction;
            return total;
        }

        public static float Apply(float amount, DamageType type, float totalReduction) =>
            type == DamageType.Fall ? amount : amount * Mathf.Max(Floor, 1f - totalReduction);
    }
}
