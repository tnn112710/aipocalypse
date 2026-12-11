using System;
using MB13.Aipocalypse.Core.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public sealed class HudPrefabTests
    {
        const string HudPath = "Assets/_Game/_Core/UI/Prefabs/HUD.prefab";

        // These views have no fallback style: an unassigned one would break the HUD at Awake.
        [TestCase(typeof(CrosshairHud))]
        [TestCase(typeof(HitFeedbackHud))]
        [TestCase(typeof(HurtFeedbackHud))]
        [TestCase(typeof(LowHealthHud))]
        public void Hud_ViewHasItsStyle(Type view)
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
            Component component = hud.GetComponentInChildren(view, true);
            Assert.IsNotNull(component, $"a {view.Name} in HUD.prefab");
            Assert.IsNotNull(new SerializedObject(component).FindProperty("_style").objectReferenceValue, $"{view.Name}: style");
        }
    
        // Item 90: the awareness eye and the health bars show the rank as three pips.
        [TestCase("EnemyAwareness/Icon")]
        [TestCase("EnemyHealthBars/Bar")]
        public void Hud_RankPipsOn(string node)
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
            Transform pips = hud.transform.Find(node + "/Pips");
            Assert.IsNotNull(pips, $"{node}/Pips in HUD.prefab");
            Assert.That(pips.GetComponentsInChildren<UnityEngine.UI.Image>(true).Length, Is.EqualTo(3), node + ": one pip per rank");
        }
}
}
