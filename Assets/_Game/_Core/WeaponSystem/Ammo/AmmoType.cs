using MB13.Aipocalypse.Core.EquipmentSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.WeaponSystem
{
    // A kind of round, carried as stacks in the backpack. Guns that take the same type reload from the same stacks
    // (AmmoReserve). Its Prefab is the ammo box lying in the world.
    [CreateAssetMenu(fileName = "Ammo", menuName = "Aipocalypse/Weapons/Ammo Type")]
    public sealed class AmmoType : ItemDefinition
    {
        [SerializeField, Min(0), Tooltip("Enemies a round goes on through after the first it hits (piercing rounds; user, " +
            "2026-12-11). 0 = it stops in the first. Parts can add more (AttachmentDefinition.Pierce)")]
        int _pierce;
        [SerializeField, Range(0f, 1f), Tooltip("Share of its damage, push and stagger a round keeps through each enemy it passes")]
        float _pierceDamage = 0.7f;

        public override ItemCategory Category => ItemCategory.Ammo;
        public int Pierce => _pierce;
        public float PierceDamage => _pierceDamage;
    }
}
