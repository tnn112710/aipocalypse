using System.Linq;
using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public sealed class OffHandGripTests
    {
        [Test]
        public void Nearest_ProjectsOntoTheShaft_AndStopsAtItsEnds()
        {
            Vector3 a = Vector3.zero, b = new(0f, 0f, 2f);
            Assert.That(Vector3.Distance(OffHandGrip.Nearest(a, b, new Vector3(0.3f, 0f, 1f)), new Vector3(0f, 0f, 1f)), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(OffHandGrip.Nearest(a, b, new Vector3(0f, 1f, -3f)), a), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(OffHandGrip.Nearest(a, b, new Vector3(0f, 0f, 9f)), b), Is.LessThan(1e-5f));
        }

        // A grip on an enemy prefab only works with a weapon, some clips, and IK Pass on its controller's base layer.
        [Test]
        public void EnemyGrips_HaveAWeapon_Clips_AndAnIkPass()
        {
            int found = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Content/Enemies" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (OffHandGrip grip in prefab.GetComponentsInChildren<OffHandGrip>(true))
                {
                    found++;
                    var so = new SerializedObject(grip);
                    Assert.That(so.FindProperty("_weapon").objectReferenceValue, Is.Not.Null, prefab.name);
                    Assert.That(so.FindProperty("_gripClips").arraySize, Is.GreaterThan(0), prefab.name);
                    var controller = grip.GetComponent<Animator>().runtimeAnimatorController as AnimatorController;
                    Assert.That(controller != null && controller.layers[0].iKPass, prefab.name + ": IK Pass off on the base layer (animspec ikPass = true)");
                }
            }
            if (found == 0)
                Assert.Ignore("no enemy has an OffHandGrip");
        }
    }
}
