using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public sealed class HazardFieldTests
    {
        [Test]
        public void Inside_IsTheRadiusOnTheGround_WithinItsHeight()
        {
            var hazard = ScriptableObject.CreateInstance<GroundHazard>();
            hazard.Radius = 2f;
            hazard.Height = 1.5f;
            Assert.That(HazardField.Inside(hazard, Vector3.zero, new Vector3(1.9f, 0f, 0f)), Is.True, "inside the radius");
            Assert.That(HazardField.Inside(hazard, Vector3.zero, new Vector3(1.5f, 0f, 1.5f)), Is.False, "past the radius (diagonal)");
            Assert.That(HazardField.Inside(hazard, Vector3.zero, new Vector3(0f, 1.4f, 0f)), Is.True, "a step up");
            Assert.That(HazardField.Inside(hazard, Vector3.zero, new Vector3(0f, 2f, 0f)), Is.False, "on a ledge above");
            Object.DestroyImmediate(hazard);
        }

        [Test]
        public void Hazards_EndAfterTheirDuration()
        {
            var hazard = ScriptableObject.CreateInstance<GroundHazard>();
            hazard.Duration = 3f;
            var field = new HazardField(null, null, null);
            field.Spawn(hazard, Vector3.zero, null);
            field.Advance(Time.time + 1f);
            Assert.That(field.Count, Is.EqualTo(1), "still there after 1 s");
            field.Advance(Time.time + 3.1f);
            Assert.That(field.Count, Is.EqualTo(0), "gone after its duration");
            Object.DestroyImmediate(hazard);
        }
    }
}
