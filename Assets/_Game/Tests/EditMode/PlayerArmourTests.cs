using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EquipmentSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public sealed class PlayerArmourTests
    {
        [Test]
        public void Vest_TakesItsShareOffAHit()
        {
            Assert.That(ArmourRule.Apply(100f, DamageType.Melee, Total(0.2f)), Is.EqualTo(80f).Within(1e-3f));
        }

        [Test]
        public void VestAndHelmet_AddUp()
        {
            Assert.That(ArmourRule.Apply(100f, DamageType.Melee, Total(0.2f, 0.1f)), Is.EqualTo(70f).Within(1e-3f));
        }

        [Test]
        public void Armour_NeverGoesBelowTheFloor()
        {
            Assert.That(ArmourRule.Apply(100f, DamageType.Projectile, Total(0.35f, 0.35f, 0.2f)), Is.EqualTo(40f).Within(1e-3f));
        }

        [Test]
        public void TakingArmourOff_RestoresFullDamage()
        {
            Assert.That(ArmourRule.Apply(100f, DamageType.Melee, Total()), Is.EqualTo(100f).Within(1e-3f));
        }

        [Test]
        public void FallDamage_IsNotReduced()
        {
            Assert.That(ArmourRule.Apply(100f, DamageType.Fall, Total(0.35f)), Is.EqualTo(100f).Within(1e-3f));
        }

        [Test]
        public void WornGear_AddsUpItsArmour()
        {
            ArmourDefinition vest = Piece(0.2f, ItemCategory.Body), helmet = Piece(0.1f, ItemCategory.Head);
            var gear = new ItemContainer(3);
            gear.TryPlace(0, vest.CreateInstance());
            gear.TryPlace(2, helmet.CreateInstance());
            Assert.That(ArmourRule.TotalReduction(gear), Is.EqualTo(0.3f).Within(1e-4f));
            Object.DestroyImmediate(vest);
            Object.DestroyImmediate(helmet);
        }

        [Test]
        public void ArmourPiece_IsWornInItsSlot()
        {
            ArmourDefinition helmet = Piece(0.1f, ItemCategory.Head);
            Assert.That(helmet.Category, Is.EqualTo(ItemCategory.Head));
            Object.DestroyImmediate(helmet);
        }

        // The total reduction of armour pieces with these shares, as worn gear gives it.
        static float Total(params float[] reductions)
        {
            var pieces = new ItemDefinition[reductions.Length + 1];
            for (int i = 0; i < reductions.Length; i++)
                pieces[i] = Piece(reductions[i], ItemCategory.Body);
            pieces[reductions.Length] = null;
            float total = ArmourRule.TotalReduction(pieces);
            foreach (ItemDefinition piece in pieces)
                if (piece != null)
                    Object.DestroyImmediate(piece);
            return total;
        }

        static ArmourDefinition Piece(float reduction, ItemCategory slot)
        {
            var piece = ScriptableObject.CreateInstance<ArmourDefinition>();
            var so = new SerializedObject(piece);
            so.FindProperty("_reduction").floatValue = reduction;
            so.FindProperty("_slot").intValue = (int)slot;
            so.ApplyModifiedPropertiesWithoutUndo();
            return piece;
        }
    }
}
